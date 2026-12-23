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
                if (@base is Sum terms && power.Exponent is Number { Integer: { Sign: > 0 } exponent }) return ExpandPower(terms, exponent);
                return Algebra.Raise(@base, Expand(power.Exponent));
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
            if (Size(fraction) >= Size(parts)) return parts;
            foreach (var text in steps) step!(text);
            return fraction;
        }
        catch (RuntimeException error) when (error.Message == Messages.TooManyTerms)
        {
            return formula;
        }
    }

    // Inside roots and exponents: sqrt((x + 1)**2 - 2*x) becomes sqrt(x**2 + 1)
    private static Formula SimplifyParts(Formula formula) => formula switch
    {
        Sum sum => Algebra.Add(sum.Terms.Select(SimplifyParts)),
        Product product => Algebra.Multiply(product.Parts.Select(SimplifyParts)),
        Power { Exponent: Number { Integer: not null } } power => Algebra.Raise(SimplifyParts(power.Base), power.Exponent),
        Power power => Algebra.Raise(Simplify(power.Base), Simplify(power.Exponent)),
        _ => formula
    };

    private static int Size(Formula formula) => FormulaPrinter.Print(formula).Length;

    // Both parts are expanded and have no common factor
    private static (Formula Numerator, Formula Denominator) ToFraction(Formula formula, Action<string>? step = null)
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

            default:
                return (formula, Number.One);
        }
    }

    private static Formula ToOneFraction(Formula formula)
    {
        var (numerator, denominator) = ToFraction(formula);
        return Algebra.Divide(numerator, denominator);
    }

    /// <summary>Divides two expanded formulas by their greatest common divisor.</summary>
    private static (Formula Numerator, Formula Denominator) Cancel(Formula numerator, Formula denominator, Action<string>? step = null)
    {
        if (denominator is Number || numerator is Number) return (numerator, denominator);

        var variables = new List<Formula>();
        if (Polynomial.From(numerator, variables) is not { } a || Polynomial.From(denominator, variables) is not { } b)
        {
            return (numerator, denominator);
        }
        if (a.IsZero || b.IsZero || a.TermCount > MaxTermsForGcd || b.TermCount > MaxTermsForGcd) return (numerator, denominator);

        (a, b) = (a.WithVariables(variables.Count), b.WithVariables(variables.Count));
        var gcd = Polynomial.Gcd(a, b);
        if (gcd.IsNumber) return (numerator, denominator);
        var common = gcd.ToFormula(variables);
        if (common is Sum sum) common = Algebra.TakeContent(sum).Primitive;
        step?.Invoke(Steps.CommonFactor(common));
        return (a.DivideExactly(gcd)!.ToFormula(variables), b.DivideExactly(gcd)!.ToFormula(variables));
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
            case Symbol or Constant: return false;
            case Product product: return Any(product.Factors.Select(IsZero));
            case Power { Exponent: Number } power: return IsZero(power.Base); // 0 to a negative power is already an error
            case Power power when !power.Base.HasSymbols && Evaluator.Sign(power.Base) > 0: return false;
        }

        // A value different from 0 settles it. Many digits are needed only if the quick ways fail.
        if (IsNotZeroSomewhere(formula, attempts: 1, Evaluator.QuickBits)) return false;
        try
        {
            var numerator = ToFraction(formula).Numerator;
            if (numerator is Number number) return number.IsZero;
        }
        catch (RuntimeException error) when (error.Message == Messages.TooManyTerms)
        {
            // Too large to work out, but a value may still help
        }
        return IsNotZeroSomewhere(formula, attempts: 4, Evaluator.MaxBits) ? false : null;
    }

    private static bool? Any(IEnumerable<bool?> values)
    {
        bool? result = false;
        foreach (var value in values)
        {
            if (value == true) return true;
            if (value is null) result = null;
        }
        return result;
    }

    // Tries a few values for the symbols
    private static bool IsNotZeroSomewhere(Formula formula, int attempts, int maxBits)
    {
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
                    value = Substitute(value, symbols[i], new Number(number));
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
        if (!constant.HasImaginaryUnit && Evaluator.Sign(constant, maxBits) is { } sign) return sign != 0;

        // A double has about 16 digits, so only a value far from 0 is a proof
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
        _ => formula
    };
}
