using System.Numerics;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Algorithms;

/// <summary>Counts things without making all of them.</summary>
public static class Counting
{
    private const int MaxFactors = 100_000;
    private const int MaxDerangements = 20_000;
    private const long MaxCells = 20_000_000;
    private const long MaxOperations = 100_000_000;
    private const int MaxShownPeople = 1_000;

    /// <summary>n*(n - 1)*...*(n - k + 1): the ordered choices of k of n items.</summary>
    public static BigInteger Arrangements(BigInteger n, BigInteger k, Action<string>? step)
    {
        if (n.Sign < 0) throw new RuntimeException(Messages.CannotBeNegative("n"));
        if (k.Sign < 0 || k > n) return 0;
        if (k > MaxFactors) throw new RuntimeException(Messages.NumberTooLarge);
        BigInteger result = 1;
        for (var i = 0; i < k; i++) result *= n - i;
        step?.Invoke(Steps.CountArrangements(n, k, result));
        return result;
    }

    /// <summary>(a + b + ...)!/(a!*b!*...): the different orders of a items of a kind, b of another kind and so on.</summary>
    public static BigInteger Multinomial(List<BigInteger> counts, Action<string>? step)
    {
        if (counts.Exists(count => count.Sign < 0)) throw new RuntimeException(Messages.CannotBeNegative("The number of items"));
        var total = counts.Aggregate(BigInteger.Zero, (sum, count) => sum + count);
        var below = counts.Aggregate(BigInteger.One, (product, count) => product * Combinatorics.Factorial(count, null));
        var result = Combinatorics.Factorial(total, null) / below;
        step?.Invoke(Steps.Multinomial(total, counts, result));
        return result;
    }

    /// <summary>The permutations where no element stays in its place.</summary>
    public static BigInteger Derangements(BigInteger n, Action<string>? step)
    {
        if (n.Sign < 0) throw new RuntimeException(Messages.CannotBeNegative("n"));
        if (n > MaxDerangements) throw new RuntimeException(Messages.NumberTooLarge);
        BigInteger result = 1;
        for (var i = 1; i <= n; i++)
        {
            var before = result;
            result = i * before + (i % 2 == 0 ? 1 : -1);
            step?.Invoke(Steps.Derangements(i, before, result));
        }
        return result;
    }

    /// <summary>The permutations of n elements where exactly k of them are followed by a larger one.</summary>
    public static BigInteger Eulerian(BigInteger n, BigInteger k, Action<string>? step)
    {
        if (n.Sign < 0) throw new RuntimeException(Messages.CannotBeNegative("n"));
        if (k.Sign < 0) throw new RuntimeException(Messages.CannotBeNegative("k"));
        if (k > n || k == n && !n.IsZero) return 0;
        if (n * (k + 1) > MaxCells) throw new RuntimeException(Messages.NumberTooLarge);

        var last = (int)k;
        var numbers = new BigInteger[last + 1];
        numbers[0] = 1;
        for (var row = 1; row <= n; row++)
        {
            // The new largest element can go in the middle of a rise, which changes nothing, or it makes one more
            for (var column = Math.Min(row - 1, last); column > 0; column--)
            {
                numbers[column] = (column + 1) * numbers[column] + (row - column) * numbers[column - 1];
            }
            step?.Invoke(Steps.StirlingRow(row, numbers[..(Math.Min(row - 1, last) + 1)]));
        }
        return numbers[last];
    }

    /// <summary>binomial(n, k) % p for a prime p, by the theorem of Lucas: multiply the binomials of the digits in base p.</summary>
    public static BigInteger BinomialMod(BigInteger n, BigInteger k, BigInteger p, Action<string>? step)
    {
        if (n.Sign < 0) throw new RuntimeException(Messages.CannotBeNegative("n"));
        if (p.Sign <= 0 || !NumberTheory.IsPrime(p)) throw new RuntimeException(Messages.NeedsPrime(p));
        if (k.Sign < 0 || k > n) return 0;

        BigInteger result = 1;
        while (!k.IsZero)
        {
            n = BigInteger.DivRem(n, p, out var nDigit);
            k = BigInteger.DivRem(k, p, out var kDigit);
            var part = SmallBinomial(nDigit, kDigit);
            step?.Invoke(Steps.LucasDigit(nDigit, kDigit, p, part));
            if (part.IsZero) return 0;
            result = result * part % p;
        }
        return result;

        // Both are below p, so the denominator can be inverted
        BigInteger SmallBinomial(BigInteger top, BigInteger bottom)
        {
            if (bottom > top) return 0;
            bottom = BigInteger.Min(bottom, top - bottom);
            if (bottom > MaxCells) throw new RuntimeException(Messages.NumberTooLarge);
            var (above, below) = (BigInteger.One, BigInteger.One);
            for (var i = 1; i <= bottom; i++)
            {
                above = above * (top - bottom + i) % p;
                below = below * i % p;
            }
            return above * BigInteger.ModPow(below, p - 2, p) % p;
        }
    }

    /// <summary>
    /// People numbered from 1 to n stand in a circle, and every k-th one leaves. Returns the number of the last one.
    /// </summary>
    public static BigInteger Josephus(BigInteger n, BigInteger k, Action<string>? step)
    {
        if (n.Sign <= 0) throw new RuntimeException(Messages.MustBePositive("n"));
        if (k.Sign <= 0) throw new RuntimeException(Messages.MustBePositive("k"));
        if (n > MaxOperations || k > long.MaxValue / 2) throw new RuntimeException(Messages.NumberTooLarge);
        if (step is not null && n <= MaxShownPeople) ShowLeaving((int)n, (long)k, step);

        // With one more person, everybody moves k places further in the circle
        var (count, jump, last) = ((long)n, (long)k, 0L);
        for (long people = 2; people <= count; people++) last = (last + jump) % people;
        return last + 1;
    }

    private static void ShowLeaving(int n, long k, Action<string> step)
    {
        var circle = Enumerable.Range(1, n).ToList();
        var place = 0;
        while (circle.Count > 1)
        {
            place = (int)((place + k - 1) % circle.Count);
            var leaving = circle[place];
            circle.RemoveAt(place);
            step(Steps.Leaves(leaving, circle));
        }
    }

    /// <summary>
    /// How many of the numbers 1..n are divisible by at least one of the divisors, by inclusion and exclusion:
    /// add those of each divisor, subtract those of each pair, add those of each three and so on.
    /// </summary>
    public static BigInteger CountDivisible(BigInteger n, List<BigInteger> divisors, Action<string>? step)
    {
        if (n.Sign < 0) throw new RuntimeException(Messages.CannotBeNegative("n"));
        if (divisors.Exists(divisor => divisor.Sign <= 0)) throw new RuntimeException(Messages.MustBePositive("Each divisor"));

        // A multiple of 2 brings nothing new when 2 is there
        var useful = divisors.Distinct().Order().ToList();
        useful = useful.FindAll(divisor => !useful.Exists(other => other < divisor && (divisor % other).IsZero));
        var operations = 0;
        BigInteger total = 0;
        Add(0, 1, []);
        return total;

        void Add(int start, BigInteger multiple, List<BigInteger> chosen)
        {
            for (var i = start; i < useful.Count; i++)
            {
                var next = multiple / BigInteger.GreatestCommonDivisor(multiple, useful[i]) * useful[i];
                if (next > n) continue; // no number is divisible by all of them
                if (++operations > MaxCells) throw new RuntimeException(Messages.TooManyDivisors);
                chosen.Add(useful[i]);
                var count = n / next;
                total += chosen.Count % 2 == 1 ? count : -count;
                step?.Invoke(Steps.InclusionExclusion(chosen, count));
                Add(i + 1, next, chosen);
                chosen.RemoveAt(chosen.Count - 1);
            }
        }
    }
}
