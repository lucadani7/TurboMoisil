using System.Numerics;
using TurboMoisil.Runtime;

namespace TurboMoisil.Symbolic;

/// <summary>
/// Operations on polynomials in one variable with whole coefficients. A polynomial is an array
/// that starts with the constant: 2*x**2 - 3 is [-3, 0, 2]. The last coefficient is never 0.
/// </summary>
internal static class IntegerPolynomial
{
    public static int Degree(BigInteger[] f) => f.Length - 1;

    public static BigInteger[] Trim(IEnumerable<BigInteger> coefficients)
    {
        var list = coefficients.ToList();
        while (list.Count > 0 && list[^1].IsZero) list.RemoveAt(list.Count - 1);
        return [.. list];
    }

    /// <summary>Multiplies by a number, so that the coefficients become whole, have no common divisor, and the largest power is positive.</summary>
    public static BigInteger[] FromFractions(IReadOnlyList<Rational> coefficients)
    {
        var denominator = coefficients.Aggregate(BigInteger.One,
            (lcm, r) => lcm / BigInteger.GreatestCommonDivisor(lcm, r.Denominator) * r.Denominator);
        return Primitive(Trim(coefficients.Select(r => r.Numerator * (denominator / r.Denominator))));
    }

    public static BigInteger[] Primitive(BigInteger[] f)
    {
        if (f.Length == 0) return f;
        var divisor = f.Aggregate(BigInteger.Zero, BigInteger.GreatestCommonDivisor) * f[^1].Sign;
        return [.. f.Select(coefficient => coefficient / divisor)];
    }

    public static BigInteger[] Derivative(BigInteger[] f) => Trim(f.Skip(1).Select((coefficient, i) => coefficient * (i + 1)));

    public static BigInteger[] Multiply(BigInteger[] a, BigInteger[] b)
    {
        if (a.Length == 0 || b.Length == 0) return [];
        var result = new BigInteger[a.Length + b.Length - 1];
        for (var i = 0; i < a.Length; i++)
        {
            for (var j = 0; j < b.Length; j++) result[i + j] += a[i] * b[j];
        }
        return result;
    }

    /// <summary>The quotient, or null if the coefficients of the quotient are not whole or there is a remainder.</summary>
    public static BigInteger[]? DivideExactly(BigInteger[] a, BigInteger[] b)
    {
        if (a.Length < b.Length) return null;
        var rest = (BigInteger[])a.Clone();
        var quotient = new BigInteger[a.Length - b.Length + 1];
        for (var i = quotient.Length - 1; i >= 0; i--)
        {
            quotient[i] = BigInteger.DivRem(rest[i + b.Length - 1], b[^1], out var remainder);
            if (!remainder.IsZero) return null;
            for (var j = 0; j < b.Length; j++) rest[i + j] -= quotient[i] * b[j];
        }
        return rest.All(coefficient => coefficient.IsZero) ? quotient : null;
    }

    // Multiplied by a positive number, so that the coefficients stay whole and the signs do not change
    private static BigInteger[] Remainder(BigInteger[] a, BigInteger[] b)
    {
        while (a.Length >= b.Length)
        {
            var (factor, shift) = (a[^1] * b[^1].Sign, a.Length - b.Length);
            var next = a.Select(coefficient => coefficient * BigInteger.Abs(b[^1])).ToArray();
            for (var i = 0; i < b.Length; i++) next[i + shift] -= factor * b[i];
            a = Trim(next);
        }
        return a;
    }

    public static BigInteger[] Gcd(BigInteger[] a, BigInteger[] b)
    {
        while (b.Length > 0) (a, b) = (b, Primitive(Remainder(a, b)));
        return Primitive(a);
    }

    /// <summary>The same roots, but each only once.</summary>
    public static BigInteger[] WithoutRepeatedRoots(BigInteger[] f) => Primitive(DivideExactly(Primitive(f), Gcd(f, Derivative(f)))!);

    // ---------- Real roots ----------

    /// <summary>The number of different real roots, found with Sturm's theorem.</summary>
    public static int CountRealRoots(BigInteger[] f)
    {
        var sequence = SturmSequence(WithoutRepeatedRoots(f));
        return SignChanges(sequence.Select(p => Degree(p) % 2 == 0 ? p[^1].Sign : -p[^1].Sign))
            - SignChanges(sequence.Select(p => p[^1].Sign));
    }

    /// <summary>The different real roots, in order, each closer to the exact value than a double can show.</summary>
    public static List<Rational> RealRoots(BigInteger[] f)
    {
        f = WithoutRepeatedRoots(f);
        var sequence = SturmSequence(f);

        // Cauchy: every root is between -bound and bound
        var bound = BigInteger.One << (int)(1 + f.Max(BigInteger.Abs).GetBitLength());
        var roots = new List<Rational>();
        Search(new Rational(-bound, 1), new Rational(bound, 1), Changes(new Rational(-bound, 1)), Changes(new Rational(bound, 1)));
        return roots;

        int Changes(Rational x) => SignChanges(sequence.Select(p => SignAt(p, x)));

        // The roots in (low, high]
        void Search(Rational low, Rational high, int changesLow, int changesHigh)
        {
            while (true)
            {
                if (changesLow == changesHigh) return;
                if (changesLow - changesHigh == 1)
                {
                    roots.Add(Narrow(f, low, high));
                    return;
                }

                var middle = Middle(low, high);
                var changes = Changes(middle);
                Search(low, middle, changesLow, changes);
                low = middle;
                changesLow = changes;
            }
        }
    }

    private static Rational Middle(Rational a, Rational b) => (a + b) * new Rational(1, 2);

    // Halves the interval until it is much shorter than the distance to 0
    private static Rational Narrow(BigInteger[] f, Rational low, Rational high)
    {
        var zero = new Rational(0, 1);
        if (SignAt(f, high) == 0) return high;
        if (low.CompareTo(zero) < 0 && high.CompareTo(zero) >= 0)
        {
            if (f[0].IsZero) return zero;
            if (SignAt(f, zero) == SignAt(f, high)) high = zero;
            else low = zero;
        }
        var signHigh = SignAt(f, high);
        while (true)
        {
            var width = (high - low) * new Rational(BigInteger.One << 70, 1);
            if (width.CompareTo(Abs(low)) < 0 && width.CompareTo(Abs(high)) < 0) return Middle(low, high);
            var middle = Middle(low, high);
            var sign = SignAt(f, middle);
            if (sign == 0) return middle;
            if (sign == signHigh) high = middle;
            else low = middle;
        }
    }

    private static Rational Abs(Rational r) => r.Numerator.Sign < 0 ? -r : r;

    // Horner's scheme, without fractions
    private static int SignAt(BigInteger[] f, Rational x)
    {
        var (result, power) = (BigInteger.Zero, BigInteger.One);
        foreach (var coefficient in f.Reverse())
        {
            result = result * x.Numerator + coefficient * power;
            power *= x.Denominator;
        }
        return result.Sign;
    }

    private static List<BigInteger[]> SturmSequence(BigInteger[] f)
    {
        var sequence = new List<BigInteger[]> { f };
        var next = Derivative(f);
        while (next.Length > 0)
        {
            sequence.Add(next);
            var remainder = Remainder(sequence[^2], next);
            if (remainder.Length == 0) break;
            var divisor = remainder.Aggregate(BigInteger.Zero, BigInteger.GreatestCommonDivisor);
            next = [.. remainder.Select(coefficient => -coefficient / divisor)];
        }
        return sequence;
    }

    private static int SignChanges(IEnumerable<int> signs)
    {
        var (changes, last) = (0, 0);
        foreach (var sign in signs.Where(sign => sign != 0))
        {
            if (sign == -last) changes++;
            last = sign;
        }
        return changes;
    }
}
