using System.Numerics;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Symbolic;

/// <summary>
/// Builds formulas and simplifies them on the way: like terms and powers of the same base are put together,
/// and exact numbers like (1 + sqrt(2)) * sqrt(2) are worked out. Products with symbols stay as they are.
/// </summary>
public static class Algebra
{
    // Larger powers of constant sums, like (1 + sqrt(2)) ** 5000, are not worked out
    private const int MaxExpandedPower = 1000;

    // ---------- Sums ----------

    public static Formula Add(params IEnumerable<Formula> formulas)
    {
        Number constant = Number.Zero;
        var terms = new Dictionary<Formula, Number>(); // 3*x is kept as x: 3
        foreach (var term in formulas.SelectMany(TermsOf))
        {
            var (coefficient, rest) = SplitCoefficient(term);
            if (rest is null) constant = Plus(constant, coefficient);
            else terms[rest] = terms.TryGetValue(rest, out var known) ? Plus(known, coefficient) : coefficient;
        }

        // Exact until a double appears: 0.5 + sqrt(2) is a double too
        if (constant.Value is double)
        {
            foreach (var (rest, coefficient) in terms.ToList())
            {
                if (ToDecimal(rest) is not { } value) continue;
                constant = Plus(constant, Times(coefficient, value));
                terms.Remove(rest);
            }
        }

        var result = terms.Where(term => !term.Value.IsZero).Select(term => WithCoefficient(term.Value, term.Key)).ToList();
        if (result.Count == 0) return constant;
        if (!constant.IsZero) result.Add(constant);
        if (result.Count == 1) return result[0];
        result.Sort(FormulaOrder.Terms);
        return new Sum(result);
    }

    public static Formula Subtract(Formula a, Formula b) => Add(a, Negate(b));
    public static Formula Negate(Formula formula) => Multiply(Number.MinusOne, formula);

    public static IReadOnlyList<Formula> TermsOf(Formula formula) => formula is Sum sum ? sum.Terms : [formula];

    /// <summary>Splits 3*x into 3 and x. A plain number has no rest.</summary>
    public static (Number Coefficient, Formula? Factor) SplitCoefficient(Formula term) => term switch
    {
        Number number => (number, null),
        Product { Factors: [var only] } product => (product.Coefficient, only),
        Product product => (product.Coefficient, new Product(Number.One, product.Factors)),
        _ => (Number.One, term)
    };

    // The rest is already simplified and has no coefficient
    private static Formula WithCoefficient(Number coefficient, Formula rest)
    {
        if (coefficient.IsOne) return rest;
        return new Product(coefficient, rest is Product product ? product.Factors : [rest]);
    }

    // ---------- Products ----------

    public static Formula Multiply(params IEnumerable<Formula> formulas)
    {
        while (true)
        {
            var coefficient = Number.One;
            var powers = new Dictionary<(Formula Base, bool IsNumeric), Formula>(); // x**2 is kept as x: 2
            var ready = new Dictionary<(Formula Base, bool IsNumeric), Power>(); // powers that appear only once stay as they are
            foreach (var factor in formulas.SelectMany(FactorsOf))
            {
                if (factor is Number number)
                {
                    coefficient = Times(coefficient, number);
                    continue;
                }

                var (@base, exponent) = Split(factor);
                if (@base is Sum sum && exponent is Number { Integer: { } power })
                {
                    // 2*x + 2 is 2*(x + 1) here, so that it meets other powers of x + 1
                    var (content, primitive) = TakeContent(sum);
                    coefficient = Times(coefficient, RaiseNumber(content, power));
                    @base = primitive;
                }

                // 2**x and 2**(1/2) stay apart, because the second one is a number
                var key = (@base, @base is not Number || exponent is Number);
                powers[key] = powers.TryGetValue(key, out var known) ? Add(known, exponent) : exponent;
                if (factor is Power same && known is null && @base.Equals(same.Base))
                    ready[key] = same;
                else
                    ready.Remove(key);
            }

            if (coefficient.IsZero) return coefficient;

            // Raising to the new exponents can give numbers or other products, as in sqrt(2) * sqrt(2)
            var factors = new List<Formula>();
            var isDone = true;
            foreach (var (key, exponent) in powers)
            {
                var factor = ready.GetValueOrDefault(key) ?? Raise(key.Base, exponent);
                if (factor is Number or Product || !Split(factor).Base.Equals(key.Base)) isDone = false;
                factors.Add(factor);
            }

            if (!isDone)
            {
                formulas = [coefficient, .. factors];
                continue;
            }

            if (coefficient.Value is double)
            {
                foreach (var factor in factors.ToList())
                {
                    if (ToDecimal(factor) is not { } value) continue;
                    coefficient = Times(coefficient, value);
                    factors.Remove(factor);
                }
            }

            if (factors.Count == 0) return coefficient;
            if (factors is [Sum single]) return Scale(coefficient, single);

            var constants = factors.Where(Radicals.IsAlgebraic).ToList();
            if (constants.Count > 1 && constants.Any(factor => factor is Sum))
            {
                formulas = [coefficient, Distribute(constants), .. factors.Except(constants)];
                continue;
            }

            if (coefficient.IsOne && factors.Count == 1) return factors[0];
            factors.Sort(FormulaOrder.Factors);
            return new Product(coefficient, factors);
        }
    }

    /// <summary>Multiplies sums term by term.</summary>
    public static Formula Distribute(IEnumerable<Formula> factors) =>
        factors.Aggregate((a, b) => Add(TermsOf(a).SelectMany(x => TermsOf(b).Select(y => Multiply(x, y)))));

    /// <summary>The factors of a product, starting with its number. Anything else is its own factor.</summary>
    public static IReadOnlyList<Formula> FactorsOf(Formula formula) =>
        formula is Product product ? [product.Coefficient, .. product.Factors] : [formula];

    /// <summary>Splits x**2 into x and 2. Anything else is itself to the power 1.</summary>
    public static (Formula Base, Formula Exponent) Split(Formula factor) =>
        factor is Power power ? (power.Base, power.Exponent) : (factor, Number.One);

    private static Formula Scale(Number coefficient, Sum sum) =>
        coefficient.IsOne ? sum : Add(sum.Terms.Select(term => Multiply(coefficient, term)));

    /// <summary>Splits -4*x - 6 into -2 and 2*x + 3. The first term always becomes positive.</summary>
    public static (Number Content, Sum Primitive) TakeContent(Sum sum)
    {
        var coefficients = sum.Terms.Select(term => SplitCoefficient(term).Coefficient).ToList();
        if (coefficients.Any(coefficient => coefficient.Value is double)) return (Number.One, sum);

        var fractions = coefficients.Select(coefficient => coefficient.Fraction!.Value).ToList();
        var numerator = fractions.Aggregate(BigInteger.Zero, (gcd, r) => BigInteger.GreatestCommonDivisor(gcd, r.Numerator));
        var denominator = fractions.Aggregate(BigInteger.One,
            (lcm, r) => lcm / BigInteger.GreatestCommonDivisor(lcm, r.Denominator) * r.Denominator);
        var content = new Number(new Rational(numerator * fractions[0].Numerator.Sign, denominator));
        if (content.IsOne) return (content, sum);
        return (content, (Sum)Scale(RaiseNumber(content, -1), sum));
    }

    // ---------- Powers ----------

    public static Formula SquareRoot(Formula formula) => Raise(formula, Number.Half);

    public static Formula Divide(Formula a, Formula b) => Multiply(a, Raise(b, Number.MinusOne));

    public static Formula Raise(Formula @base, Formula exponent)
    {
        if (exponent is Number { IsZero: true } || @base is Number { IsOne: true }) return Number.One;
        if (exponent is Number { IsOne: true }) return @base;
        return exponent switch
        {
            Number { Integer: { } power } => RaiseToInteger(@base, power),
            Number number => RaiseToFraction(@base, number),
            _ => RaiseToFormula(@base, exponent)
        };
    }

    private static Formula RaiseToInteger(Formula @base, BigInteger exponent)
    {
        var power = Number.Of(exponent);
        switch (@base)
        {
            case Number number:
                return RaiseNumber(number, exponent);
            case Constant { Name: "I" }:
                // I**2 is -1, so the powers repeat after 4 steps
                return (int)(((exponent % 4) + 4) % 4) switch
                {
                    0 => Number.One,
                    1 => Constant.I,
                    2 => Number.MinusOne,
                    _ => new Product(Number.MinusOne, [Constant.I])
                };
            case Power inner:
                return Raise(inner.Base, Multiply(inner.Exponent, power));
            case Product product:
                return Multiply(FactorsOf(product).Select(factor => Raise(factor, power)));
            case Sum sum when Radicals.IsAlgebraic(sum) && BigInteger.Abs(exponent) <= MaxExpandedPower:
                if (exponent.Sign > 0) return RaiseByMultiplying(sum, (int)exponent);
                if (Radicals.Invert(sum) is { } inverse) return Raise(inverse, Number.Of(-exponent));
                goto default;
            default:
                if (@base is not Sum other) return new Power(@base, power);
                var (content, primitive) = TakeContent(other);
                if (content.IsOne) return new Power(other, power);
                return Multiply(RaiseNumber(content, exponent), new Power(primitive, power));
        }
    }

    private static Formula RaiseByMultiplying(Formula value, int exponent)
    {
        Formula result = Number.One;
        for (; exponent > 0; exponent >>= 1)
        {
            if ((exponent & 1) == 1) result = Distribute([result, value]);
            if (exponent > 1) value = Distribute([value, value]);
        }
        return result;
    }

    // The exponent is a fraction like 1/2, or a double
    private static Formula RaiseToFraction(Formula @base, Number exponent)
    {
        if (@base is Number { IsZero: true })
        {
            return exponent.Sign > 0 ? @base : throw new RuntimeException(Messages.DivisionByZero);
        }
        if (exponent.Value is double || @base is Number { Value: double })
        {
            if (ToDecimal(@base) is not { } value) return new Power(@base, exponent);
            return new Number(Arithmetic.Binary(TokenType.StarStar, value.Value, exponent.Value));
        }

        if (!@base.HasSymbols && Evaluator.Sign(@base) < 0)
        {
            // sqrt(-8) is sqrt(8) * I
            var fraction = exponent.Fraction!.Value;
            if (fraction.Denominator != 2) throw new RuntimeException(Messages.NotRealPower);
            return Multiply(Raise(Constant.I, Number.Of(fraction.Numerator)), Raise(Negate(@base), exponent));
        }

        switch (@base)
        {
            case Number { Fraction: { } number }:
                return Radicals.Raise(number, exponent.Fraction!.Value);
            case Power inner when CanMultiplyExponents(inner, exponent):
                return Raise(inner.Base, Multiply(inner.Exponent, exponent));
            case Product product:
                // Positive factors can come out: sqrt(4*x) is 2*sqrt(x), but sqrt(x*y) stays
                var factors = FactorsOf(product);
                if (product.Coefficient.Sign < 0) factors = [Negate(product.Coefficient), Number.MinusOne, .. product.Factors];
                var positive = factors.Where(IsPositive).ToList();
                if (positive.All(factor => factor is Number { IsOne: true })) return new Power(product, exponent);
                var rest = Multiply(factors.Except(positive));
                return Multiply([.. positive.Select(factor => Raise(factor, exponent)), Raise(rest, exponent)]);
            case Sum sum:
                var (content, primitive) = TakeContent(sum);
                if (content.Sign < 0) (content, primitive) = ((Number)Negate(content), (Sum)Negate(primitive));
                if (content.IsOne) return new Power(sum, exponent);
                return Multiply(Raise(content, exponent), new Power(primitive, exponent));
            default:
                return new Power(@base, exponent);
        }
    }

    // Symbols are real, so sqrt(x**4) is x**2. But sqrt(x**2) is not x, because x may be negative.
    private static bool CanMultiplyExponents(Power inner, Number exponent)
    {
        if (inner.Exponent is not Number { Fraction: { } own })
        {
            return IsPositive(inner.Base) && !inner.Exponent.HasImaginaryUnit;
        }
        if (IsPositive(inner.Base)) return true;
        var minusOne = new Rational(-1, 1);
        if (!own.Denominator.IsOne) return own.CompareTo(minusOne) > 0 && own.CompareTo(new Rational(1, 1)) <= 0;
        return inner.Base is Symbol && own.Numerator.IsEven
            && Multiply(inner.Exponent, exponent) is Number { Integer.IsEven: true };
    }

    /// <summary>True for a constant greater than 0.</summary>
    public static bool IsPositive(Formula formula) => !formula.HasSymbols && Evaluator.Sign(formula) > 0;

    // The exponent has symbols, or it is an exact number like pi
    private static Formula RaiseToFormula(Formula @base, Formula exponent)
    {
        return @base switch
        {
            Power inner when IsPositive(inner.Base) && !inner.Exponent.HasImaginaryUnit => Raise(inner.Base,
                Multiply(inner.Exponent, exponent)),
            // e**(2*ln(x)) is x**2
            Constant { Name: "e" } when FindLogarithm(exponent) is var (term, logarithm) => Multiply(
                Raise(logarithm.Argument, Divide(term, logarithm)), Raise(@base, Subtract(exponent, term))),
            // e**(pi*I) is -1
            Constant { Name: "e" } when exponent.HasImaginaryUnit && FindTurn(exponent) is var (turn, value) => Multiply(
                value, Raise(@base, Subtract(exponent, turn))),
            Number { Value: double } decimalBase when ToDecimal(exponent) is { } value => new Number(
                Arithmetic.Binary(TokenType.StarStar, decimalBase.Value, value.Value)),
            // 2**(x + 1) is 2 * 2**x
            Number { IsZero: false } when exponent is Sum sum &&
                                          sum.Terms.OfType<Number>().FirstOrDefault() is { } constant => Multiply(
                Raise(@base, constant), Raise(@base, Subtract(sum, constant))),
            _ => new Power(@base, exponent)
        };
    }

    // A term like pi*I/2, where the sine and the cosine have exact values
    private static (Formula Term, Formula Value)? FindTurn(Formula formula)
    {
        foreach (var term in TermsOf(formula))
        {
            if (term is not Product { Factors: { Count: 2 } factors, Coefficient.Fraction: not null } || !factors.Contains(Constant.Pi) || !factors.Contains(Constant.I)) continue;
            var angle = Divide(term, Constant.I);
            var value = Add(Functions.Apply("cos", angle), Multiply(Functions.Apply("sin", angle), Constant.I));
            if (!value.Contains(part => part is FunctionCall)) return (term, value);
        }
        return null;
    }

    // A term with ln as a factor
    private static (Formula Term, FunctionCall Logarithm)? FindLogarithm(Formula formula)
    {
        foreach (var term in TermsOf(formula))
        {
            if (FactorsOf(term).OfType<FunctionCall>().FirstOrDefault(factor => factor.Name == "ln") is { } logarithm) return (term, logarithm);
        }
        return null;
    }

    // ---------- Numbers ----------

    private static Number Plus(Number a, Number b) => new(Arithmetic.Binary(TokenType.Plus, a.Value, b.Value));
    private static Number Times(Number a, Number b) => new(Arithmetic.Binary(TokenType.Star, a.Value, b.Value));
    private static Number RaiseNumber(Number a, BigInteger exponent) =>
        new(Arithmetic.Binary(TokenType.StarStar, a.Value, exponent));

    // The value of a real constant as a double, or null if it is not one
    private static Number? ToDecimal(Formula formula)
    {
        if (formula is Number { Value: double } number) return number;
        return !formula.HasSymbols && Evaluator.ToRational(formula) is { } value ? new Number(Arithmetic.Convert(value, "double")) : null;
    }
}
