using System.Numerics;
using TurboMoisil.Algorithms;
using TurboMoisil.Runtime;

namespace TurboMoisil.Symbolic;

/// <summary>Roots of fractions. They are kept as powers of primes: sqrt(72) is 6 * 2**(1/2).</summary>
public static class Radicals
{
    // Larger numbers may take too long to factorize completely
    private const int MaxBits = 90;
    private const int TrialLimit = 1 << 16;

    // (1 + sqrt(2)) * ... with 6 different roots already has 64 terms
    private const int MaxRoots = 6;

    /// <param name="value">Must be positive.</param>
    public static Formula Raise(Rational value, Rational exponent)
    {
        var factors = new List<Formula>();
        var outside = new Rational(1, 1);
        foreach (var (prime, count) in PrimePowers(value))
        {
            // Whole powers come out of the root
            var power = exponent * new Rational(count, 1);
            var whole = Floor(power);
            outside *= (Rational)Arithmetic.Binary(Language.TokenType.StarStar, new Rational(prime, 1), whole);
            var rest = power - new Rational(whole, 1);
            if (!rest.Numerator.IsZero) factors.Add(new Power(Number.Of(prime), new Number(rest)));
        }

        var coefficient = new Number(outside);
        if (factors.Count == 0) return coefficient;
        if (coefficient.IsOne && factors.Count == 1) return factors[0];
        factors.Sort(FormulaOrder.Factors);
        return new Product(coefficient, factors);
    }

    // 12/5 is 2**2 * 3 * 5**(-1)
    private static IEnumerable<(BigInteger Prime, int Count)> PrimePowers(Rational value) =>
        Factors(value.Numerator).Select(prime => (Prime: prime, Sign: 1))
            .Concat(Factors(value.Denominator).Select(prime => (Prime: prime, Sign: -1)))
            .GroupBy(factor => factor.Prime, (prime, group) => (prime, group.Sum(factor => factor.Sign)))
            .OrderBy(factor => factor.prime);

    private static List<BigInteger> Factors(BigInteger n)
    {
        if (n.GetBitLength() <= MaxBits) return NumberTheory.Factorize(n, null);

        // Take out the small primes, and keep the rest in one piece unless it is a square
        var factors = new List<BigInteger>();
        for (var divisor = 2; divisor < TrialLimit; divisor++)
        {
            while (n % divisor == 0)
            {
                factors.Add(divisor);
                n /= divisor;
            }
        }
        if (n.GetBitLength() <= MaxBits) return [.. factors, .. NumberTheory.Factorize(n, null)];
        var root = SquareRoot(n);
        return root * root == n ? [.. factors, .. Factors(root), .. Factors(root)] : [.. factors, n];
    }

    // Newton's method, rounded down
    private static BigInteger SquareRoot(BigInteger n)
    {
        var x = BigInteger.One << (int)((n.GetBitLength() + 1) / 2);
        while (true)
        {
            var next = (x + n / x) >> 1;
            if (next >= x) return x;
            x = next;
        }
    }

    public static BigInteger Floor(Rational value)
    {
        var quotient = BigInteger.DivRem(value.Numerator, value.Denominator, out var remainder);
        return remainder.Sign < 0 ? quotient - 1 : quotient;
    }

    /// <summary>True for exact numbers made of fractions, their roots and the imaginary unit.</summary>
    public static bool IsAlgebraic(Formula formula) => formula switch
    {
        Number number => number.Value is Rational,
        Constant constant => constant.Name == "I",
        Power power => power is { Base: Number { Value: Rational }, Exponent: Number { Value: Rational } },
        _ => formula is Product or Sum && formula.Parts.All(IsAlgebraic)
    };

    /// <summary>
    /// Works out 1 / sum without roots in the denominator: 1 / (1 + sqrt(2)) is -1 + sqrt(2).
    /// Returns null if this needs more than square roots.
    /// </summary>
    public static Formula? Invert(Sum sum)
    {
        Formula numerator = Number.One;
        Formula denominator = sum;
        for (var i = 0; denominator is Sum current; i++)
        {
            if (i > MaxRoots || FindSquareRoot(current) is not { } root) return null;

            // Multiplying by the conjugate makes the root disappear: (a + sqrt(b)) * (a - sqrt(b)) = a**2 - b
            var conjugate = Algebra.Add(current.Terms.Select(term => HasFactor(term, root) ? Algebra.Negate(term) : term));
            numerator = Algebra.Distribute([numerator, conjugate]);
            denominator = Algebra.Distribute([current, conjugate]);
            if (denominator is Number { IsZero: true }) return null;
        }
        return Algebra.Multiply(numerator, Algebra.Raise(denominator, Number.MinusOne));
    }

    // A square root, or I, that appears in the sum and does not appear under other roots
    private static Formula? FindSquareRoot(Sum sum)
    {
        var roots = sum.Terms.SelectMany(FactorsOf).Distinct().ToList();
        return roots.Find(root => root is Constant
            || root is Power { Exponent: Number { Fraction: { } exponent } } power
                && exponent.Denominator == 2
                && !roots.Exists(other => other is Power own && own.Base.Equals(power.Base) && !own.Equals(root)));
    }

    private static bool HasFactor(Formula term, Formula factor) => FactorsOf(term).Contains(factor);

    private static IReadOnlyList<Formula> FactorsOf(Formula term) => term switch
    {
        Product product => product.Factors,
        Number => [],
        _ => [term]
    };
}
