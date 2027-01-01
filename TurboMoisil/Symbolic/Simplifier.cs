using System.Numerics;
using TurboMoisil.Algorithms;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Symbolic;

/// <summary>Changes the form of a formula, but not its value.</summary>
public static class Simplifier
{
    private const int MaxTerms = 20_000;

    // Looking for common factors of larger polynomials may take too long
    private const int MaxTermsForGcd = 200;

    // ---------- Expanding ----------

    /// <summary>Works out the products: (x + 1)**2 becomes x**2 + 2*x + 1.</summary>
    public static Formula Expand(Formula formula)
    {
        switch (formula)
        {
            case Sum sum:
                return Algebra.Add(sum.Terms.Select(Expand));
            case Product product:
                var factors = product.Parts.Select(Expand).ToList();
                RequireFewTerms(factors.Aggregate(BigInteger.One, (count, factor) => count * Algebra.TermsOf(factor).Count));
                return Algebra.Distribute(factors);
            case Power power:
                var @base = Expand(power.Base);
                switch (@base)
                {
                    case Sum terms when power.Exponent is Number { Integer: { Sign: > 0 } exponent }:
                        return ExpandPower(terms, exponent);
                    case Sum inside when power.Exponent is Number { Fraction: { Denominator.IsOne: false } fraction } && fraction.Numerator > fraction.Denominator:
                    {
                        // (x + 1)**(5/2) is (x + 1)**2 * sqrt(x + 1), and the first part can be worked out
                        var whole = Radicals.Floor(fraction);
                        return Algebra.Distribute([ExpandPower(inside, whole), Algebra.Raise(inside, new Number(fraction - new Rational(whole, 1)))]);
                    }
                    default:
                        return Algebra.Raise(@base, Expand(power.Exponent));
                }

            case FunctionCall call:
                return Functions.Apply(call.Name, Expand(call.Argument));
            default:
                return formula;
        }
    }

    private static Formula ExpandPower(Sum sum, BigInteger exponent)
    {
        RequireFewTerms(exponent);
        var others = sum.Terms.Count - 1;
        RequireFewTerms(Combinatorics.Binomial(exponent + others, others));
        Formula result = Number.One;
        for (var i = 0; i < exponent; i++) result = Algebra.Distribute([result, sum]);
        return result;
    }

    private static void RequireFewTerms(BigInteger count)
    {
        if (count > MaxTerms) throw new RuntimeException(Messages.TooManyTerms);
    }

    // ---------- Fractions ----------

    /// <summary>
    /// Puts everything over one line and cancels the common factors: 1/(x - 1) - 1/(x + 1) becomes 2/(x**2 - 1).
    /// Keeps the first form if it is shorter.
    /// </summary>
    public static Formula Simplify(Formula formula, Action<string>? step = null)
    {
        try
        {
            var steps = new List<string>();
            var (numerator, denominator) = ToFraction(formula, step is null ? null : steps.Add);
            var fraction = SimplifyParts(Algebra.Divide(numerator, denominator));
            var parts = SimplifyParts(formula);
            var shortest = Size(fraction) < Size(parts) ? fraction : parts;
            if (Rewriter.HasTrigonometry(formula))
            {
                Formula[] forms = [shortest, WithoutSquares(formula, "sin"), WithoutSquares(formula, "cos")];
                shortest = forms.Select(Rewriter.UseTangents).MinBy(Size)!;
            }
            if (shortest.Equals(fraction) && !fraction.Equals(parts)) steps.ForEach(text => step!(text));
            return AbsoluteValue.Cancel(shortest);
        }
        catch (RuntimeException error) when (error.Message == Messages.TooManyTerms)
        {
            return formula;
        }
    }

    // Uses the formulas of trigonometry, and leaves no squares of the function
    private static Formula WithoutSquares(Formula formula, string function)
    {
        var (numerator, denominator) = ToFraction(Rewriter.Unify(formula));
        (numerator, denominator) = Cancel(
            Rewriter.RemoveSquares(numerator, function), Rewriter.RemoveSquares(denominator, function));
        return Algebra.Divide(numerator, denominator);
    }

    // Inside roots and exponents: sqrt((x + 1)**2 - 2*x) becomes sqrt(x**2 + 1)
    private static Formula SimplifyParts(Formula formula) => formula switch
    {
        Sum sum => Algebra.Add(sum.Terms.Select(SimplifyParts)),
        Product product => AbsoluteValue.Cancel(Algebra.Multiply(product.Parts.Select(SimplifyParts))),
        Power { Exponent: Number { Integer: not null } } power => Algebra.Raise(SimplifyParts(power.Base), power.Exponent),
        Power power => Algebra.Raise(Simplify(power.Base), Simplify(power.Exponent)),
        FunctionCall call => Functions.Apply(call.Name, Simplify(call.Argument)),
        _ => formula
    };

    private static int Size(Formula formula) => formula.PrintedLength;

    /// <summary>The parts above and below the line. Both are expanded and have no common factor.</summary>
    public static (Formula Numerator, Formula Denominator) ToFraction(Formula formula, Action<string>? step = null)
    {
        switch (formula)
        {
            case Number { Fraction: { } number }:
                return (Number.Of(number.Numerator), Number.Of(number.Denominator));

            case Sum sum:
                var (top, bottom) = ((Formula)Number.Zero, (Formula)Number.One);
                foreach (var term in sum.Terms)
                {
                    var (numerator, denominator) = ToFraction(term, step);
                    if (denominator.Equals(bottom))
                    {
                        top = Algebra.Add(top, numerator);
                        continue;
                    }
                    var (first, second) = Cancel(bottom, denominator); // what each is missing from the common denominator
                    top = Algebra.Add(Expand(Algebra.Multiply(top, second)), Expand(Algebra.Multiply(numerator, first)));
                    bottom = Expand(Algebra.Multiply(bottom, second));
                }
                if (!bottom.Equals(Number.One) && sum.Terms.Count > 1) step?.Invoke(Steps.CommonDenominator(Algebra.Divide(top, bottom)));
                return Cancel(top, bottom, step);

            case Product product:
                var parts = product.Parts.Select(part => ToFraction(part, step)).ToList();
                return Cancel(
                    Expand(Algebra.Multiply(parts.Select(part => part.Numerator))),
                    Expand(Algebra.Multiply(parts.Select(part => part.Denominator))), step);

            case Power { Exponent: Number { Integer: { } exponent } } power:
                var (above, below) = ToFraction(power.Base, step);
                var positive = Number.Of(BigInteger.Abs(exponent));
                (above, below) = (Expand(Algebra.Raise(above, positive)), Expand(Algebra.Raise(below, positive)));
                return exponent.Sign > 0 ? (above, below) : (below, above);

            case Power { Exponent: Number { Sign: < 0 } exponent } power:
                return (Number.One, Expand(Algebra.Raise(ToOneFraction(power.Base), Algebra.Negate(exponent))));

            case Power power:
                return (Expand(Algebra.Raise(ToOneFraction(power.Base), ToOneFraction(power.Exponent))), Number.One);

            case FunctionCall call:
                return (Functions.Apply(call.Name, ToOneFraction(call.Argument)), Number.One);

            default:
                return (formula, Number.One);
        }
    }

    /// <summary>One expanded fraction, always the same for formulas without functions that are equal.</summary>
    public static Formula ToOneFraction(Formula formula)
    {
        var (numerator, denominator) = ToFraction(formula);
        return Algebra.Divide(numerator, denominator);
    }

    /// <summary>Divides two expanded formulas by their greatest common divisor.</summary>
    private static (Formula Numerator, Formula Denominator) Cancel(Formula numerator, Formula denominator, Action<string>? step = null)
    {
        if (denominator is Number || numerator is Number) return (numerator, denominator);

        var variables = new List<Formula>();
        if (Polynomial.From(numerator, variables) is not { } a || Polynomial.From(denominator, variables) is not { } b || a.IsZero || b.IsZero || a.TermCount > MaxTermsForGcd || b.TermCount > MaxTermsForGcd)
        {
            return (numerator, denominator);
        }

        (a, b) = (a.WithVariables(variables.Count), b.WithVariables(variables.Count));
        if (Polynomial.Gcd(a, b) is not { IsNumber: false } gcd) return (numerator, denominator);
        var common = gcd.ToFormula(variables);
        if (common is Sum sum) common = Algebra.TakeContent(sum).Primitive;
        var (top, bottom) = (a.DivideExactly(gcd)!.ToFormula(variables), b.DivideExactly(gcd)!.ToFormula(variables));
        step?.Invoke(Steps.CommonFactor(common, Algebra.Divide(top, bottom)));
        return (top, bottom);
    }

    /// <summary>The greatest common divisor, up to a number, or 1 if there is none.</summary>
    public static Formula CommonFactor(Formula a, Formula b)
    {
        var rest = Cancel(Expand(a), Expand(b)).Numerator;
        var common = Algebra.Divide(Expand(a), rest);
        return rest.Equals(Expand(a)) ? Number.One : ToOneFraction(common);
    }

    /// <summary>
    /// Divides, and cancels the common factors if there are any: (x**2 - 1)/(x - 1) is x + 1.
    /// Also returns the factors of b, which cannot be 0.
    /// </summary>
    public static (Formula Quotient, Formula[] NonZero) Divide(Formula a, Formula b, Action<string>? step)
    {
        var quotient = Algebra.Divide(a, b);
        if (!a.HasSymbols || !b.HasSymbols || !(a.Contains(part => part is Sum) || b.Contains(part => part is Sum)))
        {
            return (quotient, [b]);
        }
        try
        {
            var (numerator, denominator) = (Expand(a), Expand(b));
            var (top, bottom) = Cancel(numerator, denominator, step);
            if (top.Equals(numerator)) return (quotient, [b]);
            return (Algebra.Divide(top, bottom), [Cancel(denominator, bottom).Numerator, bottom]);
        }
        catch (RuntimeException error) when (error.Message == Messages.TooManyTerms)
        {
            return (quotient, [b]);
        }
    }

    /// <summary>True if the second formula is one of the factors of the first.</summary>
    public static bool HasFactor(Formula formula, Formula factor)
    {
        if (formula.Equals(factor)) return true;
        var variables = new List<Formula>();
        return Polynomial.From(formula, variables) is { IsZero: false } a && Polynomial.From(factor, variables) is { IsZero: false } b
            && a.WithVariables(variables.Count).DivideExactly(b.WithVariables(variables.Count)) is not null;
    }

    // ---------- Zero ----------

    /// <summary>True if the formula is always 0, false if it is not, and null if this cannot be decided.</summary>
    public static bool? IsZero(Formula formula)
    {
        switch (formula)
        {
            case Number number: return number.IsZero;
            case Symbol or Constant or UnknownFunction: return false;
            case Product product: return Any(product.Factors.Select(IsZero));
            case Power { Exponent: Number } power: return IsZero(power.Base); // 0 to a negative power is already an error
            case Power { Base.HasSymbols: false } power when Evaluator.Sign(power.Base) > 0: return false;
        }

        // A value different from 0 settles it. Many digits are needed only if the quick ways fail.
        if (IsNotZeroSomewhere(formula, attempts: 1, Evaluator.QuickBits)) return false;
        try
        {
            var numerator = Rewriter.RemoveSquares(ToFraction(Rewriter.UnifyForComparing(formula)).Numerator, "sin");
            if (numerator is Number number) return number.IsZero;
        }
        catch (RuntimeException)
        {
            // Too large to work out, but a value may still help
        }
        if (IsNotZeroSomewhere(formula, attempts: 8, Evaluator.MaxBits)) return false;

        // i under a line hides that something is 0, so look at the real and the imaginary part
        if (!formula.HasImaginaryUnit || Complexes.Split(Complexes.TakeOut(formula)) is not var (real, imaginary)) return null;
        return IsZero(real) == true && IsZero(imaginary) == true ? true : null;
    }

    private static bool? Any(IEnumerable<bool?> values)
    {
        bool? result = false;
        foreach (var value in values)
        {
            switch (value)
            {
                case true:
                    return true;
                case null:
                    result = null;
                    break;
            }
        }
        return result;
    }

    // Some formulas are defined only for large or small values, like ln(x - 5)
    private static readonly Rational[] FarValues = [new(1009, 10), new(1, 97), new(-1013, 10), new(29, 4)];

    // y(t) and y'(t) can have any values, so they are like other symbols
    private static Formula WithoutUnknownFunctions(Formula formula)
    {
        var found = new List<Formula>();
        formula.Contains(part =>
        {
            if (part is UnknownFunction && !found.Contains(part)) found.Add(part);
            return false;
        });
        return found.Aggregate(formula, (result, function) => Solver.Replace(result, function, new Symbol(function.Key)));
    }

    // Tries a few values for the symbols
    private static bool IsNotZeroSomewhere(Formula formula, int attempts, int maxBits)
    {
        formula = WithoutUnknownFunctions(formula);
        var symbols = new List<string>();
        formula.Contains(part =>
        {
            if (part is Symbol symbol && !symbols.Contains(symbol.Name)) symbols.Add(symbol.Name);
            return false;
        });
        for (var attempt = 0; attempt < (symbols.Count == 0 ? 1 : attempts); attempt++)
        {
            try
            {
                var value = formula;
                for (var i = 0; i < symbols.Count; i++)
                {
                    var number = new Rational((attempt % 2 == 0 ? 1 : -1) * (17 + 14 * attempt + 6 * i), 11 + 2 * i);
                    value = Substitute(value, symbols[i], new Number(attempt < 4 ? number : FarValues[(attempt + i) % 4]));
                }
                if (IsNotZero(value, maxBits)) return true;
            }
            catch (RuntimeException)
            {
                // Not defined here, like 1/x at 0
            }
        }
        return false;
    }

    private static bool IsNotZero(Formula constant, int maxBits)
    {
        if (constant is Number number) return !number.IsZero;
        if (!constant.HasImaginaryUnit) return Evaluator.Sign(constant, maxBits) is not (null or 0);

        // a + b*i is 0 only when both parts are
        if (Complexes.Split(Complexes.TakeOut(constant)) is var (real, imaginary)) return IsNotZero(real, maxBits) || IsNotZero(imaginary, maxBits);

        // I inside a root or a function. A double has about 16 digits, so only a value far from 0 is a proof.
        if (constant.Contains(part => part is FunctionCall)) return false;
        var size = Algebra.TermsOf(constant).Sum(term => Complex.Abs(Evaluator.ToComplex(term)));
        return Complex.Abs(Evaluator.ToComplex(constant)) > 1e-9 * size && double.IsFinite(size);
    }

    // ---------- Substitution ----------

    public static Formula Substitute(Formula formula, string symbol, Formula value) => formula switch
    {
        Symbol own => own.Name == symbol ? value : own,
        Sum sum => Algebra.Add(sum.Terms.Select(term => Substitute(term, symbol, value))),
        Product product => Algebra.Multiply(product.Parts.Select(factor => Substitute(factor, symbol, value))),
        Power power => Algebra.Raise(Substitute(power.Base, symbol, value), Substitute(power.Exponent, symbol, value)),
        FunctionCall call => Functions.Apply(call.Name, Substitute(call.Argument, symbol, value)),
        UnknownFunction function => function.At(Substitute(function.Argument, symbol, value)),
        _ => formula
    };
}
