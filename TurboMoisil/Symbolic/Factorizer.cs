using System.Numerics;
using TurboMoisil.Algorithms;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Symbolic;

/// <summary>
/// Splits polynomials with whole coefficients into factors that cannot be split further.
/// It works modulo a prime larger than any possible coefficient, where factors are easy to find
/// (the algorithm of Cantor and Zassenhaus), and then puts together the ones that belong to the same real factor.
/// </summary>
internal static class Factorizer
{
    private const int MaxDegree = 100;
    private const int MaxModularFactors = 18; // all their groups are tried
    private const int PrimesToTry = 4;

    /// <summary>The factors and how many times each appears, the smallest degree first. A number has no factors.</summary>
    public static List<(BigInteger[] Factor, int Times)> Factorize(BigInteger[] f)
    {
        if (IntegerPolynomial.Degree(f) > MaxDegree) throw new RuntimeException(Messages.DegreeTooLarge(MaxDegree));
        f = IntegerPolynomial.Primitive(f);
        var factors = new List<(BigInteger[] Factor, int Times)>();
        if (IntegerPolynomial.Degree(f) < 1) return factors;
        foreach (var factor in SplitDifferent(IntegerPolynomial.WithoutRepeatedRoots(f)))
        {
            var times = 0;
            while (IntegerPolynomial.DivideExactly(f, factor) is { } rest)
            {
                f = rest;
                times++;
            }
            factors.Add((factor, times));
        }
        return [.. factors.OrderBy(item => item.Factor.Length).ThenBy(item => item.Factor, Comparer<BigInteger[]>.Create(Compare))];
    }

    // Small coefficients first: x - 1, x + 1, x - 2, ...
    private static int Compare(BigInteger[] a, BigInteger[] b) => a.Reverse().Zip(b.Reverse(), (x, y) =>
        BigInteger.Abs(x) == BigInteger.Abs(y) ? x.CompareTo(y) : BigInteger.Abs(x).CompareTo(BigInteger.Abs(y))).FirstOrDefault(order => order != 0);

    // The polynomial has no repeated roots
    private static List<BigInteger[]> SplitDifferent(BigInteger[] f)
    {
        var degree = IntegerPolynomial.Degree(f);
        if (degree == 1) return [f];

        // Mignotte: no factor has coefficients larger than this
        var bound = (BigInteger.One << degree) * (degree + 1) * f.Max(BigInteger.Abs) * f[^1];
        var random = new Random(1);
        var prime = 2 * bound + 1;
        List<BigInteger[]>? pieces = null;
        BigInteger modulus = 0;
        for (var tries = 0; tries < PrimesToTry; prime += 2)
        {
            if (!NumberTheory.IsPrime(prime)) continue;
            var field = new ModularPolynomials(prime);
            var monic = field.MakeMonic(f);
            if (field.Gcd(monic, field.Reduce(IntegerPolynomial.Derivative(f))).Length > 1) continue;
            tries++;
            var found = field.Split(monic, random);
            if (pieces is null || found.Count < pieces.Count) (pieces, modulus) = (found, prime);
            if (pieces.Count == 1) return [f];
        }
        return pieces!.Count > MaxModularFactors ? throw new RuntimeException(Messages.TooHardToFactor) : Combine(f, pieces, modulus);
    }

    // A real factor is a product of some of the pieces, so try the small groups first
    private static List<BigInteger[]> Combine(BigInteger[] f, List<BigInteger[]> pieces, BigInteger modulus)
    {
        var field = new ModularPolynomials(modulus);
        var factors = new List<BigInteger[]>();
        for (var size = 1; 2 * size <= pieces.Count; size++)
        {
            var found = true;
            while (found && 2 * size <= pieces.Count)
            {
                found = false;
                foreach (var group in Groups(pieces.Count, size))
                {
                    var product = group.Aggregate(field.Reduce([f[^1]]), (result, i) => field.Multiply(result, pieces[i]));
                    var candidate = IntegerPolynomial.Primitive(field.Center(product));
                    if (IntegerPolynomial.DivideExactly(f, candidate) is not { } rest) continue;
                    factors.Add(candidate);
                    f = IntegerPolynomial.Primitive(rest);
                    pieces = [.. pieces.Where((_, i) => !group.Contains(i))];
                    found = true;
                    break;
                }
            }
        }
        if (IntegerPolynomial.Degree(f) > 0) factors.Add(f);
        return factors;
    }

    private static IEnumerable<int[]> Groups(int count, int size)
    {
        var group = Enumerable.Range(0, size).ToArray();
        while (true)
        {
            yield return [.. group];
            var i = size - 1;
            while (i >= 0 && group[i] == count - size + i) i--;
            if (i < 0) yield break;
            group[i]++;
            for (var j = i + 1; j < size; j++) group[j] = group[j - 1] + 1;
        }
    }
}

/// <summary>Polynomials whose coefficients are the remainders of the division by a prime.</summary>
internal sealed class ModularPolynomials(BigInteger prime)
{
    public BigInteger[] Reduce(IEnumerable<BigInteger> f) => IntegerPolynomial.Trim(f.Select(Remainder));

    private BigInteger Remainder(BigInteger value)
    {
        var remainder = value % prime;
        return remainder.Sign < 0 ? remainder + prime : remainder;
    }

    /// <summary>Moves the coefficients from 0..p-1 to -p/2..p/2.</summary>
    public BigInteger[] Center(BigInteger[] f) => [.. f.Select(coefficient => 2 * coefficient > prime ? coefficient - prime : coefficient)];

    public BigInteger[] Multiply(BigInteger[] a, BigInteger[] b) => Reduce(IntegerPolynomial.Multiply(a, b));

    /// <summary>Divides by the coefficient of the largest power.</summary>
    public BigInteger[] MakeMonic(BigInteger[] f)
    {
        f = Reduce(f);
        if (f.Length == 0 || f[^1].IsOne) return f;
        var inverse = BigInteger.ModPow(f[^1], prime - 2, prime);
        return Reduce(f.Select(coefficient => coefficient * inverse));
    }

    // The divisor is monic
    private (BigInteger[] Quotient, BigInteger[] Remainder) Divide(BigInteger[] a, BigInteger[] b)
    {
        if (a.Length < b.Length) return ([], a);
        var rest = (BigInteger[])a.Clone();
        var quotient = new BigInteger[a.Length - b.Length + 1];
        for (var i = quotient.Length - 1; i >= 0; i--)
        {
            quotient[i] = Remainder(rest[i + b.Length - 1]);
            if (quotient[i].IsZero) continue;
            for (var j = 0; j < b.Length; j++) rest[i + j] -= quotient[i] * b[j];
        }
        return (Reduce(quotient), Reduce(rest.Take(b.Length - 1)));
    }

    public BigInteger[] Gcd(BigInteger[] a, BigInteger[] b)
    {
        while (b.Length > 0)
        {
            b = MakeMonic(b);
            (a, b) = (b, Divide(a, b).Remainder);
        }
        return MakeMonic(a);
    }

    private BigInteger[] Power(BigInteger[] value, BigInteger exponent, BigInteger[] modulus)
    {
        BigInteger[] result = [BigInteger.One];
        for (var bit = (int)exponent.GetBitLength() - 1; bit >= 0; bit--)
        {
            result = Divide(Multiply(result, result), modulus).Remainder;
            if (!(exponent >> bit).IsEven) result = Divide(Multiply(result, value), modulus).Remainder;
        }
        return result;
    }

    private BigInteger[] Subtract(BigInteger[] a, BigInteger[] b) => Reduce(Enumerable.Range(0, Math.Max(a.Length, b.Length))
        .Select(i => (i < a.Length ? a[i] : 0) - (i < b.Length ? b[i] : 0)));

    /// <summary>All factors of a monic polynomial without repeated roots.</summary>
    public List<BigInteger[]> Split(BigInteger[] f, Random random)
    {
        // x**(p**d) - x contains exactly the factors whose degree divides d
        var factors = new List<BigInteger[]>();
        BigInteger[] x = [BigInteger.Zero, BigInteger.One];
        var power = x;
        for (var degree = 1; 2 * degree <= IntegerPolynomial.Degree(f); degree++)
        {
            power = Power(power, prime, f);
            var group = Gcd(f, Subtract(power, x));
            if (group.Length <= 1) continue;
            SplitSameDegree(group, degree, random, factors);
            f = Divide(f, group).Quotient;
            power = Divide(power, f).Remainder;
        }
        if (f.Length > 1) factors.Add(f);
        return factors;
    }

    // Raising a random polynomial to (p**degree - 1)/2 gives 1 for about half of the factors
    private void SplitSameDegree(BigInteger[] f, int degree, Random random, List<BigInteger[]> factors)
    {
        if (IntegerPolynomial.Degree(f) == degree)
        {
            factors.Add(f);
            return;
        }
        while (true)
        {
            var value = Reduce(Enumerable.Range(0, f.Length - 1).Select(_ => new BigInteger(random.NextInt64())));
            if (value.Length < 2) continue;
            var power = Power(value, (BigInteger.Pow(prime, degree) - 1) / 2, f);
            var part = Gcd(f, Subtract(power, [BigInteger.One]));
            if (part.Length <= 1 || part.Length == f.Length) continue;
            SplitSameDegree(part, degree, random, factors);
            SplitSameDegree(Divide(f, part).Quotient, degree, random, factors);
            return;
        }
    }
}
