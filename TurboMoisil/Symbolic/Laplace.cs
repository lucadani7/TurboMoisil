using System.Numerics;
using TurboMoisil.Algorithms;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Symbolic;

/// <summary>
/// The Laplace transform: the integral of f(t)*e**(-s*t) for t from 0 to infinity.
/// The products of t**n, e**(a*t), sin(b*t) and cos(b*t) follow the rules from the table.
/// </summary>
internal sealed class Laplace(Symbol time, Symbol variable, Action<string>? step)
{
    private const int MaxPower = 50;
    private const int MaxDepth = 5;

    // The integral has a value only for large s
    private readonly List<Condition> _conditions = [];
    private int _depth;

    public static (Formula Transform, List<Condition> Conditions) Find(Formula formula, Symbol time, Symbol variable, Action<string>? step)
    {
        if (time.Equals(variable) || Univariate.Depends(formula, variable)) throw new RuntimeException(Messages.NeedsNewSymbol(variable.Name));
        if (formula is Number { IsZero: true }) return (formula, []);
        var laplace = new Laplace(time, variable, step);
        var result = laplace.Transform(formula) ?? throw new RuntimeException(Messages.NoLaplace(formula.ToString()));
        return (result, [.. laplace._conditions.Distinct()]);
    }

    private bool Depends(Formula formula) => Univariate.Depends(formula, time);

    private Formula? Transform(Formula formula)
    {
        var terms = Algebra.TermsOf(Integrator.ProductsToSums(formula, time));

        // sin(t)/t is not a product from the table, and (1 - e**(-t))/t has a transform only as a whole
        var divided = terms.Where(term => Parse(term) is not { } parts || parts.Power is { Numerator.Sign: < 0, Denominator.IsOne: true }).ToList();
        var results = new List<Formula>();
        foreach (var term in terms.Except(divided))
        {
            if (TransformTerm(term, Parse(term)!) is not { } result) return null;
            results.Add(result);
        }
        if (divided.Count > 0)
        {
            if (TransformDivided(Algebra.Add([.. divided])) is not { } result) return null;
            results.Add(result);
        }
        return Algebra.Add([.. results]);
    }

    // ---------- The table ----------

    // constant * t**power * e**(speed*t) * name(angle*t + shift)
    private sealed record Parts(Formula Constant, Rational Power, Formula Speed, string? Name, Formula Angle, Formula Shift);

    private Parts? Parse(Formula term)
    {
        var parts = new Parts(Number.One, new Rational(0, 1), Number.Zero, null, Number.Zero, Number.Zero);
        foreach (var factor in Algebra.FactorsOf(term))
        {
            var (@base, exponent) = Algebra.Split(factor);
            if (!Depends(factor))
            {
                parts = parts with { Constant = Algebra.Multiply(parts.Constant, factor) };
            }
            else if (@base.Equals(time) && exponent is Number { Fraction: { } power })
            {
                parts = parts with { Power = parts.Power + power };
            }
            else if (!Depends(@base) && Line(exponent) is var (speed, start))
            {
                parts = parts with
                {
                    Constant = Algebra.Multiply(parts.Constant, Algebra.Raise(@base, start)),
                    Speed = Algebra.Add(parts.Speed, Algebra.Multiply(speed, Functions.Ln(@base)))
                };
            }
            else if (factor is FunctionCall { Name: "sin" or "cos" } call && parts.Name is null && Line(call.Argument) is var (angle, shift))
            {
                parts = parts with { Name = call.Name, Angle = angle, Shift = shift };
            }
            else
            {
                return null;
            }
        }
        return parts;
    }

    // a*t + b
    private (Formula Slope, Formula Constant)? Line(Formula formula) =>
        Univariate.Coefficients(Simplifier.Expand(formula), time) is [var constant, var slope] ? (slope, constant) : null;

    private Formula? TransformTerm(Formula term, Parts parts)
    {
        if (parts.Speed.HasImaginaryUnit || parts.Angle.HasImaginaryUnit) return null;
        Formula result;
        if (parts.Name is null)
        {
            // n!/s**(n + 1), and for roots the function gamma has the place of n!
            var next = parts.Power + new Rational(1, 1);
            if (Gamma(next) is not { } gamma) return null;
            result = Algebra.Multiply(gamma, Algebra.Raise(variable, new Number(-next)));
        }
        else
        {
            if (!parts.Power.Denominator.IsOne || parts.Power.Numerator.Sign < 0 || parts.Power.Numerator > MaxPower) return null;
            var bottom = Algebra.Add(Algebra.Raise(variable, Number.Of(2)), Algebra.Raise(parts.Angle, Number.Of(2)));
            var (sin, cos) = (Functions.Apply("sin", parts.Shift), Functions.Apply("cos", parts.Shift));

            // sin(b*t + c) = sin(b*t)*cos(c) + cos(b*t)*sin(c)
            var (withSin, withCos) = parts.Name == "sin" ? (cos, sin) : (Algebra.Negate(sin), cos);
            result = Algebra.Divide(Algebra.Add(Algebra.Multiply(withSin, parts.Angle), Algebra.Multiply(withCos, variable)), bottom);
            if (!parts.Power.Numerator.IsZero)
            {
                // Each t is a derivative with the sign changed
                for (var i = 0; i < parts.Power.Numerator; i++)
                {
                    result = Simplifier.Simplify(Algebra.Negate(Differentiator.Differentiate(result, variable, null)));
                }
                step?.Invoke(Steps.LaplaceTimes(time, (int)parts.Power.Numerator, result));
            }
        }

        if (parts.Speed is not Number { IsZero: true })
        {
            var moved = Algebra.Subtract(variable, parts.Speed);
            step?.Invoke(Steps.LaplaceShift(Algebra.Raise(Constant.E, Algebra.Multiply(parts.Speed, time)), result, variable, moved));
            result = Simplifier.Substitute(result, variable.Name, moved);
        }
        _conditions.AddRange(Condition.Positive(Algebra.Subtract(variable, parts.Speed)));
        result = Algebra.Multiply(parts.Constant, result);
        step?.Invoke(Steps.LaplaceOf(term, result));
        return result;
    }

    /// <summary>gamma(n) is (n - 1)!, and gamma(1/2) is sqrt(pi). Null for other fractions.</summary>
    private static Formula? Gamma(Rational value)
    {
        if (value.Numerator.Sign <= 0 || value.CompareTo(new Rational(MaxPower, 1)) > 0) return null;
        Formula result = Number.One;
        if (value.Denominator == 2) result = Algebra.SquareRoot(Constant.Pi);
        else if (!value.Denominator.IsOne) return null;
        var one = new Rational(1, 1);
        for (var x = value - one; x.Numerator.Sign > 0; x -= one) result = Algebra.Multiply(result, new Number(x));
        return result;
    }

    // If F is the transform of f, then the transform of f/t is the integral of F from s to infinity
    private Formula? TransformDivided(Formula formula)
    {
        if (_depth >= MaxDepth) return null;
        var multiplied = Simplifier.Expand(Algebra.Multiply(formula, time));
        if (multiplied.Contains(part => part is Power { Base: var @base, Exponent: Number } && Depends(@base) && !@base.Equals(time))) return null;
        if (!Limits.OneSided(formula, time, Number.Zero, Side.Right, null).IsFinite)
        {
            // Like 1/t or larger near 0, so the integral has no value. For ln(t) it has one, but not from these rules.
            var near = Limits.OneSided(multiplied, time, Number.Zero, Side.Right, null);
            return near is { IsKnown: true, IsZero: false } ? throw new RuntimeException(Messages.LaplaceDiverges(formula.ToString(), time.Name)) : null;
        }
        _depth++;
        var transform = Transform(multiplied);
        _depth--;
        if (transform is null || Integrator.Integrate(transform, variable, null) is not { } antiderivative) return null;
        if (Limits.OneSided(antiderivative, variable, Constant.Infinity, Side.Left, null) is not { IsFinite: true, Value: { } end }) return null;
        var result = Algebra.Subtract(end, antiderivative);
        step?.Invoke(Steps.LaplaceDivided(formula, transform, variable, result));
        return result;
    }

    // ---------- Back to t ----------

    /// <summary>The function with this transform, for t > 0.</summary>
    public static Formula FindInverse(Formula formula, Symbol variable, Symbol time, Action<string>? step)
    {
        if (time.Equals(variable) || Univariate.Depends(formula, time)) throw new RuntimeException(Messages.NeedsNewSymbol(time.Name));
        var result = new Laplace(time, variable, step).Invert(formula) ?? throw new RuntimeException(Messages.NoInverseLaplace(formula.ToString()));
        var simpler = Simplifier.Expand(result);
        return $"{simpler}".Length < $"{result}".Length ? simpler : result;
    }

    private Formula? Invert(Formula formula)
    {
        if (formula is Number { IsZero: true }) return formula;
        if (InvertFraction(formula) is { } fraction) return fraction;

        // Fractions, powers like 1/sqrt(s - a), and the rest
        var (fractions, others) = (new List<Formula>(), new List<Formula>());
        var results = new List<Formula>();
        foreach (var term in Algebra.TermsOf(Simplifier.Expand(formula)))
        {
            if (IsFraction(term)) fractions.Add(term);
            else if (InvertPower(term) is { } power) results.Add(power);
            else others.Add(term);
        }
        if (others.Count > 0)
        {
            // In pi/2 - arctan(s), only the whole goes to 0 at infinity
            others.AddRange(fractions.Where(term => !Univariate.Depends(term, variable)));
            fractions.RemoveAll(others.Contains);
        }
        if (others.Count > 0 && fractions.Count > 0 || results.Count > 0)
        {
            foreach (var part in new[] { Algebra.Add([.. fractions]), Algebra.Add([.. others]) })
            {
                if (Invert(part) is not { } result) return null;
                results.Add(result);
            }
            return Algebra.Add([.. results]);
        }

        // The derivative of F belongs to -t*f(t), so ln and arctan disappear
        if (_depth > 0) return null;
        if (!Limits.OneSided(formula, variable, Constant.Infinity, Side.Left, null).IsZero) return null;
        var derivative = Simplifier.Simplify(Differentiator.Differentiate(formula, variable, null));
        step?.Invoke(Steps.InverseByDerivative(formula, derivative, time));
        _depth++;
        var inverse = Invert(derivative);
        _depth--;
        return inverse is null ? null : Algebra.Negate(Algebra.Divide(inverse, time));
    }

    private bool IsFraction(Formula formula)
    {
        var (top, bottom) = Simplifier.ToFraction(formula);
        return Univariate.Coefficients(top, variable) is not null && Univariate.Coefficients(bottom, variable) is not null;
    }

    // 1/(s - a)**p belongs to t**(p - 1)*e**(a*t)/gamma(p)
    private Formula? InvertPower(Formula term)
    {
        var constant = Algebra.Multiply(Algebra.FactorsOf(term).Where(factor => !Univariate.Depends(factor, variable)));
        if (Algebra.FactorsOf(term).Where(factor => Univariate.Depends(factor, variable)).ToList() is not [Power { Exponent: Number { Fraction: { } exponent } } power]) return null;
        if (Univariate.Coefficients(power.Base, variable) is not [var start, var slope] || Gamma(-exponent) is not { } gamma) return null;
        var speed = Algebra.Negate(Algebra.Divide(start, slope));
        return Algebra.Multiply(constant, Algebra.Raise(slope, power.Exponent), Algebra.Raise(gamma, Number.MinusOne),
            Algebra.Raise(time, new Number(-exponent - new Rational(1, 1))), Algebra.Raise(Constant.E, Algebra.Multiply(speed, time)));
    }

    // Each pole a gives c1*e**(a*t) + c2*t*e**(a*t) + c3*t**2/2!*e**(a*t) + ..., where c1, c2, c3 are from its Laurent series
    private Formula? InvertFraction(Formula formula)
    {
        var (top, bottom) = Simplifier.ToFraction(formula);
        if (Univariate.Coefficients(top, variable) is not { } above || Univariate.Coefficients(bottom, variable) is not { } below) return null;
        if (above.Count >= below.Count) throw new RuntimeException(Messages.NeedsImpulse(formula.ToString()));

        List<Formula> poles;
        try
        {
            poles = Solver.Solve(bottom, [], variable, NumberSet.Complex, null, null).Solutions;
        }
        catch (RuntimeException)
        {
            throw new RuntimeException(Messages.PolesNotFound(formula.ToString()));
        }

        var fraction = Algebra.Divide(top, bottom);
        var results = new List<Formula>();
        var isReal = !formula.HasImaginaryUnit;
        var known = new List<Formula>();
        foreach (var pole in poles)
        {
            // The poles a + b*i and a - b*i give the same real function together
            if (isReal && pole.HasImaginaryUnit)
            {
                if (Complexes.Split(pole) is not var (real, imaginary)) return null;
                var other = Algebra.Subtract(real, Algebra.Multiply(imaginary, Constant.I));
                if (known.Exists(item => Simplifier.IsZero(Algebra.Subtract(item, other)) == true)) continue;
                known.Add(pole);
                if (PartAt(pole) is not { } coefficients || PairOfPoles(coefficients, real, imaginary) is not { } pair) return null;
                step?.Invoke(Steps.TwoPoles(variable, other, pole, pair));
                results.Add(pair);
            }
            else
            {
                if (PartAt(pole) is not { } coefficients) return null;
                var part = Algebra.Multiply(Algebra.Add([.. coefficients.Select((coefficient, i) => Algebra.Multiply(coefficient, PowerOfTime(i)))]),
                    Algebra.Raise(Constant.E, Algebra.Multiply(pole, time)));
                step?.Invoke(Steps.OnePole(variable, pole, coefficients.Count, part));
                results.Add(part);
            }
        }
        return Algebra.Add([.. results]);

        List<Formula>? PartAt(Formula pole)
        {
            if (!bottom.HasDecimals && !pole.HasDecimals) return Laurent.PrincipalPart(fraction, variable, pole) is { Count: < MaxPower } part ? part : null;

            // An approximate pole is never exactly a zero of the bottom, so divide by the derivative of the bottom there
            var slope = Simplifier.Substitute(Differentiator.Differentiate(bottom, variable, null), variable.Name, pole);
            if (slope.HasSymbols || Complex.Abs(Evaluator.ToComplex(slope)) < 1e-6) return null;
            var value = Evaluator.ToComplex(Algebra.Divide(Simplifier.Substitute(top, variable.Name, pole), slope));
            return [Algebra.Add(new Number(value.Real), Algebra.Multiply(new Number(value.Imaginary), Constant.I))];
        }
    }

    // t**k/k!
    private Formula PowerOfTime(int k) => Algebra.Divide(Algebra.Raise(time, Number.Of(k)), Gamma(new Rational(k + 1, 1))!);

    // c*e**((a + b*i)*t) and its conjugate have the sum 2*e**(a*t)*(p*cos(b*t) - q*sin(b*t)), where c = p + q*i
    private Formula? PairOfPoles(List<Formula> coefficients, Formula real, Formula imaginary)
    {
        var angle = Algebra.Multiply(imaginary, time);
        var (sin, cos) = (Functions.Apply("sin", angle), Functions.Apply("cos", angle));
        var terms = new List<Formula>();
        for (var i = 0; i < coefficients.Count; i++)
        {
            if (Complexes.Split(coefficients[i]) is not var (p, q)) return null;
            terms.Add(Algebra.Multiply(Number.Of(2), PowerOfTime(i), Algebra.Subtract(Algebra.Multiply(p, cos), Algebra.Multiply(q, sin))));
        }
        return Algebra.Multiply(Simplifier.Expand(Algebra.Add([.. terms])), Algebra.Raise(Constant.E, Algebra.Multiply(real, time)));
    }
}
