using System.Numerics;
using TurboMoisil.Algorithms;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Symbolic;

/// <summary>
/// The Z transform: the sum of f(n)/z**n for n = 0, 1, 2, ... It works for sums of products
/// of n**p, a**n, sin(b*n) and cos(b*n).
/// </summary>
internal sealed class ZTransform(Symbol index, Symbol variable, Action<string>? step)
{
    private const int MaxPower = 50;

    // The sum has a value only for large z
    private readonly List<Condition> _conditions = [];

    public static (Formula Transform, List<Condition> Conditions) Find(Formula formula, Symbol index, Symbol variable, Action<string>? step)
    {
        if (index.Equals(variable) || Univariate.Depends(formula, variable)) throw new RuntimeException(Messages.NeedsNewSymbol(variable.Name));
        if (formula is Number { IsZero: true }) return (formula, []);
        var transform = new ZTransform(index, variable, step);
        var terms = Algebra.TermsOf(Integrator.ProductsToSums(formula, index)).Select(term =>
            transform.TransformTerm(term) ?? throw new RuntimeException(Messages.NoZTransform(formula.ToString())));
        return (Algebra.Add([.. terms]), [.. transform._conditions.Distinct()]);
    }

    private bool Depends(Formula formula) => Univariate.Depends(formula, index);

    // a*n + b
    private (Formula Slope, Formula Constant)? Line(Formula formula) =>
        Univariate.Coefficients(Simplifier.Expand(formula), index) is [var constant, var slope] ? (slope, constant) : null;

    // constant * n**power * ratio**n * name(angle*n + shift)
    private Formula? TransformTerm(Formula term)
    {
        Formula constant = Number.One, ratio = Number.One, angle = Number.Zero, shift = Number.Zero;
        var power = 0;
        string? name = null;
        foreach (var factor in Algebra.FactorsOf(term))
        {
            var (@base, exponent) = Algebra.Split(factor);
            if (!Depends(factor))
            {
                constant = Algebra.Multiply(constant, factor);
            }
            else if (@base.Equals(index) && exponent is Number { Integer: { Sign: > 0 } whole } && whole <= MaxPower)
            {
                power += (int)whole;
            }
            else if (!Depends(@base) && Line(exponent) is var (slope, start))
            {
                constant = Algebra.Multiply(constant, Algebra.Raise(@base, start));
                ratio = Algebra.Multiply(ratio, Algebra.Raise(@base, slope));
            }
            else if (factor is FunctionCall { Name: "sin" or "cos" } call && name is null && Line(call.Argument) is var (speed, first))
            {
                (name, angle, shift) = (call.Name, speed, first);
            }
            else
            {
                return null;
            }
        }
        if (angle.HasImaginaryUnit) return null;

        var result = name is null
            ? Algebra.Divide(variable, Algebra.Subtract(variable, ratio))
            : TransformWave(name, angle, shift, ratio);
        if (ratio is not Number { IsOne: true } || name is not null)
        {
            step?.Invoke(Steps.ZTransformOf(Algebra.Divide(term, Algebra.Multiply(constant, Algebra.Raise(index, Number.Of(power)))), result));
        }
        for (var i = 0; i < power; i++)
        {
            // Each n is a derivative multiplied by -z
            var derivative = Differentiator.Differentiate(result, variable, null);
            result = Simplifier.Simplify(Algebra.Negate(Algebra.Multiply(variable, derivative)));
        }
        if (power > 0 && name is null)
        {
            // Without this, n**2*3**n has (z - 3)**4 below, and z**2 - 9 above
            var bottom = Algebra.Raise(Algebra.Subtract(variable, ratio), Number.Of(power + 1));
            result = Algebra.Divide(Univariate.Factor(Simplifier.ToOneFraction(Algebra.Multiply(result, bottom))), bottom);
        }
        if (power > 0) step?.Invoke(Steps.ZTransformTimes(index, variable, power, result));
        _conditions.Add(Condition.Outside(variable, ratio));
        result = Algebra.Multiply(constant, result);
        step?.Invoke(Steps.LaplaceOf(term, result));
        return result;
    }

    // For a**n*cos(b*n) it is z*(z - a*cos(b))/(z**2 - 2*a*z*cos(b) + a**2), and for a**n*sin(b*n) it is a*z*sin(b) over the same bottom
    private Formula TransformWave(string name, Formula angle, Formula shift, Formula ratio)
    {
        var (sin, cos) = (Functions.Apply("sin", angle), Functions.Apply("cos", angle));
        var bottom = Algebra.Add(Algebra.Raise(variable, Number.Of(2)), Algebra.Multiply(Number.Of(-2), ratio, cos, variable), Algebra.Raise(ratio, Number.Of(2)));
        var ofCosine = Algebra.Multiply(variable, Algebra.Subtract(variable, Algebra.Multiply(ratio, cos)));
        var ofSine = Algebra.Multiply(ratio, sin, variable);

        // sin(b*n + c) = sin(b*n)*cos(c) + cos(b*n)*sin(c)
        var (sinOfShift, cosOfShift) = (Functions.Apply("sin", shift), Functions.Apply("cos", shift));
        var (withSine, withCosine) = name == "sin" ? (cosOfShift, sinOfShift) : (Algebra.Negate(sinOfShift), cosOfShift);
        return Simplifier.Simplify(Algebra.Divide(Algebra.Add(Algebra.Multiply(withSine, ofSine), Algebra.Multiply(withCosine, ofCosine)), bottom));
    }

    // ---------- Back to n ----------

    /// <summary>
    /// The sequence with this transform. The formula may not be good for the first values of n, and then these are returned too.
    /// </summary>
    public static (Formula Sequence, List<(int Place, Formula Value)> Exceptions) FindInverse(Formula formula, Symbol variable, Symbol index, Action<string>? step)
    {
        if (index.Equals(variable) || Univariate.Depends(formula, index)) throw new RuntimeException(Messages.NeedsNewSymbol(index.Name));
        if (formula is Number { IsZero: true }) return (formula, []);
        var steps = new List<string>();
        var result = new ZTransform(index, variable, steps.Add).InvertTogether(formula) ?? throw new RuntimeException(Messages.NoInverseZTransform(formula.ToString()));
        if (step is not null) steps.ForEach(step);
        return result;
    }

    // With numbers like cos(1), the whole fraction is hard to work with, so take each term alone
    private (Formula Sequence, List<(int Place, Formula Value)> Exceptions)? InvertTogether(Formula formula)
    {
        var terms = Algebra.TermsOf(formula);
        if (terms.Count == 1 && formula is Product { Factors: var factors } && factors.OfType<Sum>().FirstOrDefault() is { } sum)
        {
            terms = [.. sum.Terms.Select(term => Algebra.Multiply(term, Algebra.Divide(formula, sum)))];
        }
        if (terms.Count == 1 || !formula.Contains(part => part is FunctionCall or Constant { Name: "e" or "pi" }) || !terms.All(IsProper)) return Invert(formula);
        var parts = terms.Select(Invert).ToList();
        if (!parts.TrueForAll(part => part is { Exceptions.Count: 0 })) return Invert(formula);
        return (Algebra.Add([.. parts.Select(part => part!.Value.Sequence)]), []);
    }

    private bool IsProper(Formula formula)
    {
        var (top, bottom) = Simplifier.ToFraction(formula);
        return Univariate.Coefficients(top, variable) is { } above && Univariate.Coefficients(bottom, variable) is { } below && above.Count <= below.Count;
    }

    // F(z)/z is a sum of fractions c/(z - a)**j, and each z/(z - a)**j belongs to binomial(n, j - 1)*a**(n - j + 1)
    private (Formula Sequence, List<(int Place, Formula Value)> Exceptions)? Invert(Formula formula)
    {
        var (top, bottom) = Simplifier.ToFraction(formula);
        if (Univariate.Coefficients(top, variable) is not { } above || Univariate.Coefficients(bottom, variable) is not { } below) return null;
        if (above.Count > below.Count) throw new RuntimeException(Messages.NeedsNegativePlaces(formula.ToString()));

        // Divide by z
        if (above[0] is Number { IsZero: true }) top = Univariate.ToFormula(above.Skip(1), variable);
        else bottom = Simplifier.Expand(Algebra.Multiply(bottom, variable));

        var poles = new Poles(top, bottom, variable, Algebra.Divide(formula, variable));
        var results = new List<Formula>();
        var atZero = new List<Formula>();
        var known = new List<Formula>();
        foreach (var pole in poles.Find())
        {
            if (known.Exists(item => IsSame(item, pole))) continue;
            if (poles.PartAt(pole) is not { } part) return null;
            if (part.Count == 0) continue;
            if (pole is Number { IsZero: true })
            {
                atZero = part; // c/z**j belongs to a sequence that is c for one n, and 0 for all others
                continue;
            }

            // The poles a + b*i and a - b*i give the same real sequence together
            if (!formula.HasImaginaryUnit && pole is { HasImaginaryUnit: true, HasSymbols: false } && Complexes.Split(pole) is var (real, imaginary))
            {
                var other = Algebra.Subtract(real, Algebra.Multiply(imaginary, Constant.I));
                known.Add(other);
                if (PairOfPoles(pole, part, real, imaginary) is not { } pair) return null;
                step?.Invoke(Steps.TwoPoles(variable, pole, other, pair));
                results.Add(pair);
                continue;
            }
            var result = Algebra.Multiply(PolynomialAt(pole, part), Algebra.Raise(pole, index));
            step?.Invoke(Steps.OnePole(variable, pole, part.Count, result));
            results.Add(result);
        }

        var sequence = Algebra.Add([.. results]);
        var exceptions = new List<(int Place, Formula Value)>();
        for (var n = 0; n < atZero.Count; n++)
        {
            if (atZero[n] is Number { IsZero: true }) continue;
            var value = Simplifier.Simplify(Algebra.Add(atZero[n], Simplifier.Expand(Simplifier.Substitute(sequence, index.Name, Number.Of(n)))));
            exceptions.Add((n, value));
            step?.Invoke(Steps.FirstValue(index, n, value));
        }
        return (sequence, exceptions);
    }

    private static bool IsSame(Formula a, Formula b)
    {
        var difference = Algebra.Subtract(a, b);
        return difference is { HasDecimals: true, HasSymbols: false }
            ? Complex.Abs(Evaluator.ToComplex(difference)) < 1e-9
            : Simplifier.IsZero(difference) == true;
    }

    // c1 + c2*n/a + c3*n*(n - 1)/(2*a**2) + ..., which is multiplied by a**n
    private Formula PolynomialAt(Formula pole, List<Formula> part)
    {
        Formula binomial = Number.One;
        var terms = new List<Formula>();
        for (var j = 0; j < part.Count; j++)
        {
            if (j > 0) binomial = Algebra.Divide(Algebra.Multiply(binomial, Algebra.Subtract(index, Number.Of(j - 1))), Number.Of(j));
            terms.Add(Algebra.Multiply(part[j], binomial, Algebra.Raise(pole, Number.Of(-j))));
        }
        var expanded = Simplifier.Expand(Algebra.Add([.. terms]));
        return Shortest(expanded);
    }

    private static Formula Shortest(Formula formula)
    {
        var simple = Simplifier.Simplify(formula);
        return simple.PrintedLength < formula.PrintedLength ? simple : formula;
    }

    // With a = r*(cos(t) + sin(t)*i), the sum of p*a**n and its conjugate is 2*r**n*(re(p)*cos(n*t) - im(p)*sin(n*t))
    private Formula? PairOfPoles(Formula pole, List<Formula> part, Formula real, Formula imaginary)
    {
        var polynomial = PolynomialAt(pole, part);
        if ((Complexes.Split(polynomial) ?? Complexes.Split(Complexes.TakeOut(polynomial))) is not var (p, q)) return null;
        (p, q) = (Shortest(p), Shortest(q));
        var size = Simplifier.Simplify(Algebra.SquareRoot(Simplifier.Expand(Algebra.Add(Algebra.Multiply(real, real), Algebra.Multiply(imaginary, imaginary)))));
        var angle = Functions.Apply("arccos", Simplifier.Simplify(Algebra.Divide(real, size)));
        if (Evaluator.Sign(imaginary) < 0) angle = Algebra.Negate(angle);
        var wave = Algebra.Multiply(index, angle);
        var sum = Algebra.Subtract(Algebra.Multiply(p, Functions.Apply("cos", wave)), Algebra.Multiply(q, Functions.Apply("sin", wave)));
        return Algebra.Multiply(Simplifier.Expand(Algebra.Multiply(Number.Of(2), sum)), Algebra.Raise(size, index));
    }
}
