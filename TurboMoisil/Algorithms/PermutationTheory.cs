using System.Numerics;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Algorithms;

/// <summary>What can be told about one permutation. It can use the numbers 0..n-1, like the positions of a list, or 1..n.</summary>
public static class PermutationTheory
{
    private const int MaxRankSize = 10_000;

    /// <summary>How many pairs are in the wrong order, counted while the list is sorted by merging.</summary>
    public static BigInteger CountInversions(List<object?> v, Action<string>? step)
    {
        var items = v.ToArray();
        return Sort(0, items.Length, new object?[items.Length]);

        long Sort(int from, int to, object?[] spare)
        {
            if (to - from < 2) return 0;
            var middle = from + (to - from) / 2;
            var before = Sort(from, middle, spare) + Sort(middle, to, spare);
            long count = 0;
            var (left, right) = (from, middle);
            for (var i = from; i < to; i++)
            {
                if (right == to || left < middle && Values.Compare(items[left], items[right]) <= 0)
                {
                    spare[i] = items[left++];
                }
                else
                {
                    // It comes before everything that is left in the first half
                    count += middle - left;
                    spare[i] = items[right++];
                }
            }
            Array.Copy(spare, from, items, from, to - from);
            if (count > 0) step?.Invoke(Steps.InversionsBetween(from, middle, to, count));
            return before + count;
        }
    }

    /// <summary>The cycles of a permutation, each from its smallest number: [2, 0, 1, 3] has 0 -> 2 -> 1 -> 0 and 3.</summary>
    public static List<List<int>> Cycles(List<BigInteger> permutation, Action<string>? step)
    {
        var (numbers, first) = Read(permutation);
        var cycles = new List<List<int>>();
        var seen = new bool[numbers.Length];
        for (var start = 0; start < numbers.Length; start++)
        {
            if (seen[start]) continue;
            var cycle = new List<int>();
            for (var i = start; !seen[i]; i = numbers[i])
            {
                seen[i] = true;
                cycle.Add(i + first);
            }
            step?.Invoke(Steps.Cycle(cycle));
            cycles.Add(cycle);
        }
        return cycles;
    }

    /// <summary>1 for an even permutation and -1 for an odd one. A cycle of length L is made of L - 1 swaps.</summary>
    public static int Sign(List<BigInteger> permutation, Action<string>? step)
    {
        var swaps = permutation.Count - Cycles(permutation, null).Count;
        step?.Invoke(Steps.PermutationSwaps(permutation.Count, permutation.Count - swaps, swaps));
        return swaps % 2 == 0 ? 1 : -1;
    }

    /// <summary>The position in the dictionary order of all the permutations, from 0.</summary>
    public static BigInteger Rank(List<BigInteger> permutation, Action<string>? step)
    {
        RequireSize(permutation.Count);
        var (numbers, first) = Read(permutation);
        BigInteger rank = 0;
        for (var i = 0; i < numbers.Length; i++)
        {
            // Each smaller number that is still free would give (n - i - 1)! permutations before this one
            var smaller = 0;
            for (var j = i + 1; j < numbers.Length; j++)
            {
                if (numbers[j] < numbers[i]) smaller++;
            }
            rank = rank * (numbers.Length - i) + smaller;
            step?.Invoke(Steps.SmallerAfter(numbers[i] + first, smaller));
        }
        return rank;
    }

    /// <summary>The permutation of 0..n-1 at a position in the dictionary order.</summary>
    public static List<int> At(BigInteger size, BigInteger rank, Action<string>? step)
    {
        if (size.Sign < 0) throw new RuntimeException(Messages.CannotBeNegative("n"));
        RequireSize(size);
        var n = (int)size;

        // The digits of the rank, where the last one counts for 1!, the one before for 2! and so on
        var digits = new int[n];
        var rest = rank;
        for (var i = 1; i <= n; i++)
        {
            rest = BigInteger.DivRem(rest, i, out var digit);
            digits[n - i] = (int)digit;
        }
        if (rank.Sign < 0 || !rest.IsZero) throw new RuntimeException(Messages.NoSuchPermutation(size, rank));

        var free = Enumerable.Range(0, n).ToList();
        var result = new List<int>();
        foreach (var place in digits)
        {
            step?.Invoke(Steps.TakeFree(place, free));
            result.Add(free[place]);
            free.RemoveAt(place);
        }
        return result;
    }

    // The numbers from 0, and what was subtracted from them
    private static (int[] Numbers, int First) Read(List<BigInteger> permutation)
    {
        var first = permutation.Contains(0) ? 0 : 1;
        var seen = new bool[permutation.Count];
        foreach (var place in permutation.Select(number => number - first))
        {
            if (place.Sign < 0 || place >= seen.Length || seen[(int)place]) throw new RuntimeException(Messages.NotPermutation(seen.Length));
            seen[(int)place] = true;
        }
        return ([.. permutation.Select(number => (int)number - first)], first);
    }

    private static void RequireSize(BigInteger size)
    {
        if (size > MaxRankSize) throw new RuntimeException(Messages.NumberTooLarge);
    }
}
