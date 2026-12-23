using System.Numerics;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Algorithms;

public static class DynamicProgramming
{
    /// <summary>The 0/1 knapsack: indexes of the items with the greatest total value that fit.</summary>
    public static List<int> Knapsack(List<BigInteger> weights, List<BigInteger> values, BigInteger capacity)
    {
        if (weights.Count != values.Count) throw new RuntimeException(Messages.KnapsackSizes(weights.Count, values.Count));
        if (weights.Any(weight => weight.Sign < 0)) throw new RuntimeException(Messages.CannotBeNegative("weight"));
        if (capacity.Sign < 0) throw new RuntimeException(Messages.CannotBeNegative("capacity"));

        // More capacity than the total weight changes nothing
        capacity = BigInteger.Min(capacity, weights.Aggregate(BigInteger.Zero, (sum, weight) => sum + weight));
        if (capacity > int.MaxValue - 1) throw new RuntimeException(Messages.NumberTooLarge);
        var limit = (int)capacity;

        var taken = Tables.Create<bool>(weights.Count, limit + 1L);
        var best = new BigInteger[limit + 1]; // best[c]: greatest value that fits in c
        for (var i = 0; i < weights.Count; i++)
        {
            if (weights[i] > limit) continue;
            var weight = (int)weights[i];

            // From large to small, so that each item is used at most once
            for (var c = limit; c >= weight; c--)
            {
                var value = best[c - weight] + values[i];
                if (value <= best[c]) continue;
                best[c] = value;
                taken[i, c] = true;
            }
        }

        var chosen = new List<int>();
        for (int i = weights.Count - 1, c = limit; i >= 0; i--)
        {
            if (!taken[i, c]) continue;
            chosen.Add(i);
            c -= (int)weights[i];
        }
        chosen.Reverse();
        return chosen;
    }

    /// <summary>The longest strictly increasing subsequence, in O(n log n).</summary>
    public static List<object?> LongestIncreasingSubsequence(List<object?> v)
    {
        // ends[k]: index of the smallest value that ends a subsequence of length k + 1
        var ends = new List<int>();
        var previous = new int[v.Count];
        for (var i = 0; i < v.Count; i++)
        {
            var (low, high) = (0, ends.Count);
            while (low < high)
            {
                var middle = (low + high) / 2;
                if (Values.Compare(v[ends[middle]], v[i]) < 0) low = middle + 1;
                else high = middle;
            }
            previous[i] = low > 0 ? ends[low - 1] : -1;
            if (low == ends.Count) ends.Add(i);
            else ends[low] = i;
        }

        var result = new List<object?>();
        for (var i = ends.Count > 0 ? ends[^1] : -1; i >= 0; i = previous[i]) result.Add(v[i]);
        result.Reverse();
        return result;
    }
}
