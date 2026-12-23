using System.Numerics;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Algorithms;

public static class DynamicProgramming
{
    private const int MaxSum = 100_000_000;
    private const int MaxMatrices = 500;

    /// <summary>The 0/1 knapsack: indexes of the items with the greatest total value that fit.</summary>
    public static List<int> Knapsack(
        List<BigInteger> weights, List<BigInteger> values, BigInteger capacity, Action<string>? step)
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
            step?.Invoke(Steps.KnapsackItem(i, weight, values[i], best));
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
    public static List<object?> LongestIncreasingSubsequence(List<object?> v, Action<string>? step)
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
            step?.Invoke(Steps.SubsequenceEnds(v[i], ends.Select(end => v[end])));
        }

        var result = new List<object?>();
        for (var i = ends.Count > 0 ? ends[^1] : -1; i >= 0; i = previous[i]) result.Add(v[i]);
        result.Reverse();
        return result;
    }

    /// <summary>Kadane's algorithm: the consecutive elements with the greatest sum.</summary>
    public static List<object?> MaxSubarray(List<object?> v, Action<string>? step)
    {
        if (v.Count == 0) throw new RuntimeException(Messages.EmptyList);
        var (bestFrom, bestTo, best) = (0, 0, v[0]!);
        var (from, sum) = (0, v[0]!);
        for (var i = 1; i < v.Count; i++)
        {
            // The best sum ending at i either continues the previous one or starts again
            var continued = Arithmetic.Binary(TokenType.Plus, sum, v[i]!);
            if (Values.Compare(continued, v[i]) >= 0) sum = continued;
            else (from, sum) = (i, v[i]!);

            if (Values.Compare(sum, best) > 0) (bestFrom, bestTo, best) = (from, i, sum);
            step?.Invoke(Steps.BestSum(i, sum, best));
        }
        return v[bestFrom..(bestTo + 1)];
    }

    /// <summary>
    /// Indexes of numbers that add up to a sum, each used at most once, or null if it is impossible.
    /// </summary>
    public static List<int>? SubsetSum(List<BigInteger> numbers, BigInteger sum, Action<string>? step)
    {
        if (numbers.Any(number => number.Sign < 0)) throw new RuntimeException(Messages.CannotBeNegative("number"));
        if (sum.Sign < 0 || sum > numbers.Aggregate(BigInteger.Zero, (total, number) => total + number)) return null;
        var limit = SumLimit(sum);

        // lastUsed[s]: the number that first made the sum s possible, or -1
        var lastUsed = new int[limit + 1];
        Array.Fill(lastUsed, -1);
        for (var i = 0; i < numbers.Count; i++)
        {
            if (numbers[i].IsZero || numbers[i] > limit) continue;
            var number = (int)numbers[i];

            // From large to small, so that each number is used at most once
            for (var s = limit; s >= number; s--)
            {
                if (lastUsed[s] < 0 && (s == number || lastUsed[s - number] >= 0)) lastUsed[s] = i;
            }
            step?.Invoke(Steps.PossibleSums(number, Enumerable.Range(0, limit + 1).Where(s => s == 0 || lastUsed[s] >= 0)));
        }
        if (limit > 0 && lastUsed[limit] < 0) return null;

        var chosen = new List<int>();
        for (var s = limit; s > 0; s -= (int)numbers[lastUsed[s]]) chosen.Add(lastUsed[s]);
        chosen.Reverse();
        return chosen;
    }

    /// <summary>The fewest coins that add up to a sum, each usable many times, or null if it is impossible.</summary>
    public static List<BigInteger>? CoinChange(List<BigInteger> coins, BigInteger sum, Action<string>? step)
    {
        if (coins.Any(coin => coin.Sign <= 0)) throw new RuntimeException(Messages.MustBePositive("coin"));
        if (sum.Sign < 0) return null;
        var limit = SumLimit(sum);

        var fewest = new int[limit + 1]; // -1 where the sum is impossible
        var lastCoin = new int[limit + 1];
        for (var s = 1; s <= limit; s++)
        {
            fewest[s] = -1;
            foreach (var coin in coins)
            {
                if (coin > s) continue;
                var rest = fewest[s - (int)coin];
                if (rest < 0 || (fewest[s] >= 0 && fewest[s] <= rest + 1)) continue;
                fewest[s] = rest + 1;
                lastCoin[s] = (int)coin;
            }
            step?.Invoke(Steps.FewestCoins(s, fewest[s], lastCoin[s]));
        }
        if (fewest[limit] < 0) return null;

        var chosen = new List<BigInteger>();
        for (var s = limit; s > 0; s -= lastCoin[s]) chosen.Add(lastCoin[s]);
        chosen.Sort();
        return chosen;
    }

    private static int SumLimit(BigInteger sum) =>
        sum <= MaxSum ? (int)sum : throw new RuntimeException(Messages.NumberTooLarge);

    /// <summary>
    /// The cheapest order to multiply matrices, where matrix i has sizes[i] rows and sizes[i + 1] columns.
    /// </summary>
    public static (BigInteger Cost, string Order) MatrixChain(List<BigInteger> sizes, Action<string>? step)
    {
        if (sizes.Count < 2) throw new RuntimeException(Messages.MatrixSizes);
        if (sizes.Any(size => size.Sign <= 0)) throw new RuntimeException(Messages.MustBePositive("size"));
        var count = sizes.Count - 1;
        if (count > MaxMatrices) throw new RuntimeException(Messages.MustBeBetween("the number of matrices", 1, MaxMatrices));

        var cost = new BigInteger[count, count]; // for the matrices from i to j
        var split = new int[count, count]; // the last multiplication is after this matrix
        for (var length = 2; length <= count; length++)
        {
            for (var i = 0; i + length <= count; i++)
            {
                var j = i + length - 1;
                split[i, j] = -1;
                for (var k = i; k < j; k++)
                {
                    var candidate = cost[i, k] + cost[k + 1, j] + sizes[i] * sizes[k + 1] * sizes[j + 1];
                    if (split[i, j] >= 0 && candidate >= cost[i, j]) continue;
                    cost[i, j] = candidate;
                    split[i, j] = k;
                }
                step?.Invoke(Steps.MatrixRange(Order(i, j), cost[i, j]));
            }
        }
        return (cost[0, count - 1], Order(0, count - 1));

        string Order(int i, int j) =>
            i == j ? $"A{i + 1}" : $"({Order(i, split[i, j])} * {Order(split[i, j] + 1, j)})";
    }
}
