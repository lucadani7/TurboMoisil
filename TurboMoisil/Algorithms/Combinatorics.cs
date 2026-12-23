using System.Numerics;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Algorithms;

/// <summary>Generates all arrangements of some items. Equal items count as different.</summary>
public static class Combinatorics
{
    private const int MaxResultSize = 10_000_000;
    private const int MaxPartitionCount = 20_000;

    /// <summary>Stops before building a result that would not fit in memory.</summary>
    private static void RequireReasonable(BigInteger count, BigInteger itemsEach)
    {
        if (count * (itemsEach + 1) > MaxResultSize) throw new RuntimeException(Messages.TooManyResults(count));
    }

    // Growing by multiplication would be slow for huge n, so stop as soon as the answer is clear
    private static BigInteger CountArrangements(int n, int k)
    {
        BigInteger count = 1;
        for (var i = 0; i < k; i++)
        {
            count *= n - i;
            RequireReasonable(count, 0);
        }
        return count;
    }

    /// <summary>Binomial coefficient: in how many ways k of n items can be chosen.</summary>
    public static BigInteger Binomial(BigInteger n, BigInteger k)
    {
        if (n.Sign < 0) throw new RuntimeException(Messages.CannotBeNegative("n"));
        if (k.Sign < 0 || k > n) return 0;
        k = BigInteger.Min(k, n - k);
        if (k > MaxPartitionCount) throw new RuntimeException(Messages.NumberTooLarge);

        BigInteger result = 1;
        for (BigInteger i = 1; i <= k; i++) result = result * (n - k + i) / i; // always exact
        return result;
    }

    public static List<List<object?>> Permutations(List<object?> items) => Arrangements(items, items.Count);

    /// <summary>All ordered choices of k items.</summary>
    public static List<List<object?>> Arrangements(List<object?> items, BigInteger size)
    {
        if (size.Sign < 0) throw new RuntimeException(Messages.CannotBeNegative("k"));
        if (size > items.Count) return [];
        var k = (int)size;
        RequireReasonable(CountArrangements(items.Count, k), k);

        var results = new List<List<object?>>();
        var current = new List<object?>();
        var used = new bool[items.Count];
        Extend();
        return results;

        void Extend()
        {
            if (current.Count == k)
            {
                results.Add([.. current]);
                return;
            }
            for (var i = 0; i < items.Count; i++)
            {
                if (used[i]) continue;
                used[i] = true;
                current.Add(items[i]);
                Extend();
                current.RemoveAt(current.Count - 1);
                used[i] = false;
            }
        }
    }

    /// <summary>All choices of k items, where the order does not matter.</summary>
    public static List<List<object?>> Combinations(List<object?> items, BigInteger size)
    {
        if (size.Sign < 0) throw new RuntimeException(Messages.CannotBeNegative("k"));
        if (size > items.Count) return [];
        var k = (int)size;
        RequireReasonable(Binomial(items.Count, k), k);

        var results = new List<List<object?>>();
        var chosen = Enumerable.Range(0, k).ToArray();
        while (true)
        {
            results.Add([.. chosen.Select(index => items[index])]);

            // Advance the last index that still has room, and put the ones after it right behind
            var i = k - 1;
            while (i >= 0 && chosen[i] == items.Count - k + i) i--;
            if (i < 0) return results;
            chosen[i]++;
            for (var j = i + 1; j < k; j++) chosen[j] = chosen[j - 1] + 1;
        }
    }

    /// <summary>All subsets. The bits of a counter tell which items are in.</summary>
    public static List<List<object?>> Subsets(List<object?> items)
    {
        RequireReasonable(BigInteger.One << Math.Min(items.Count, 64), items.Count / 2);
        var results = new List<List<object?>>();
        for (var bits = 0; bits < 1 << items.Count; bits++)
        {
            var bits1 = bits;
            results.Add([.. items.Where((_, i) => (bits1 >> i & 1) == 1)]);
        }
        return results;
    }

    /// <summary>All ways to write n as a sum, with the parts from large to small.</summary>
    public static List<List<BigInteger>> Partitions(BigInteger n)
    {
        if (n.Sign < 0) throw new RuntimeException(Messages.CannotBeNegative("n"));
        if (n > MaxPartitionCount) throw new RuntimeException(Messages.NumberTooLarge);
        RequireReasonable(CountPartitions(n), n / 2);

        var results = new List<List<BigInteger>>();
        var parts = new List<BigInteger>();
        Extend((int)n, (int)n);
        return results;

        void Extend(int rest, int largest)
        {
            if (rest == 0)
            {
                results.Add([.. parts]);
                return;
            }
            for (var part = Math.Min(rest, largest); part >= 1; part--)
            {
                parts.Add(part);
                Extend(rest - part, part);
                parts.RemoveAt(parts.Count - 1);
            }
        }
    }

    public static BigInteger CountPartitions(BigInteger n)
    {
        if (n.Sign < 0) throw new RuntimeException(Messages.CannotBeNegative("n"));
        if (n > MaxPartitionCount) throw new RuntimeException(Messages.NumberTooLarge);
        var limit = (int)n;

        // ways[s]: sums equal to s, using only the parts seen so far
        var ways = new BigInteger[limit + 1];
        ways[0] = 1;
        for (var part = 1; part <= limit; part++)
        {
            for (var sum = part; sum <= limit; sum++) ways[sum] += ways[sum - part];
        }
        return ways[limit];
    }

    /// <summary>All ways to split items into groups that are not empty.</summary>
    public static List<List<List<object?>>> SetPartitions(List<object?> items)
    {
        var results = new List<List<List<object?>>>();
        var groups = new List<List<object?>>();
        Place(0);
        return results;

        void Place(int index)
        {
            if (index == items.Count)
            {
                results.Add([.. groups.Select(group => new List<object?>(group))]);
                RequireReasonable(results.Count, items.Count);
                return;
            }

            // Into each existing group, then alone in a new one
            // ToList, because the recursive calls add groups and remove them again
            foreach (var group in groups.ToList())
            {
                group.Add(items[index]);
                Place(index + 1);
                group.RemoveAt(group.Count - 1);
            }
            groups.Add([items[index]]);
            Place(index + 1);
            groups.RemoveAt(groups.Count - 1);
        }
    }
}
