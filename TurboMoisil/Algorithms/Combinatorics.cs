using System.Numerics;
using TurboMoisil.Language;
using TurboMoisil.Runtime;
using TurboMoisil.Symbolic;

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

    private const long MaxStirlingCells = 20_000_000;

    /// <summary>
    /// The signed Stirling numbers of the first kind: the coefficient of x**k in x*(x - 1)*...*(x - n + 1).
    /// Without its sign, it counts the permutations of n elements that have k cycles.
    /// </summary>
    public static BigInteger StirlingFirst(BigInteger n, BigInteger k, Action<string>? step) =>
        Stirling(n, k, (row, _) => 1 - row, step);

    /// <summary>The Stirling numbers of the second kind: in how many ways n elements can be put in k groups that are not empty.</summary>
    public static BigInteger StirlingSecond(BigInteger n, BigInteger k, Action<string>? step) =>
        Stirling(n, k, (_, column) => column, step);

    // Both kinds have the rule S(n, k) = S(n - 1, k - 1) + factor*S(n - 1, k), and only the factor is different
    private static BigInteger Stirling(BigInteger n, BigInteger k, Func<int, int, int> factor, Action<string>? step)
    {
        if (n.Sign < 0) throw new RuntimeException(Messages.CannotBeNegative("n"));
        if (k.Sign < 0) throw new RuntimeException(Messages.CannotBeNegative("k"));
        if (k > n) return 0;
        if (n * (k + 1) > MaxStirlingCells) throw new RuntimeException(Messages.NumberTooLarge);

        var (rows, last) = ((int)n, (int)k);
        var numbers = new BigInteger[last + 1];
        numbers[0] = 1;
        for (var row = 1; row <= rows; row++)
        {
            // From right to left, so that the numbers of the row before are still there
            for (var column = Math.Min(row, last); column > 0; column--)
            {
                numbers[column] = numbers[column - 1] + factor(row, column) * numbers[column];
            }
            numbers[0] = 0;
            step?.Invoke(Steps.StirlingRow(row, numbers[..(Math.Min(row, last) + 1)]));
        }
        return numbers[last];
    }

    private const int MaxFactorial = 1_000_000;
    private const int MaxBell = 5_000;
    private const int MaxCatalan = 100_000;
    private const int MaxBinomialPower = 2_000;

    /// <summary>1*2*...*n: in how many orders n items can be put.</summary>
    public static BigInteger Factorial(BigInteger n, Action<string>? step)
    {
        RequireUpTo(n, MaxFactorial);
        var result = Multiply(1, (int)n);
        step?.Invoke(Steps.Factorial(n, result));
        return result;

        // In halves, because it is faster to multiply large numbers of the same size
        static BigInteger Multiply(int from, int to)
        {
            if (from > to) return 1;
            if (from == to) return from;
            var middle = from + (to - from) / 2;
            return Multiply(from, middle) * Multiply(middle + 1, to);
        }
    }

    /// <summary>In how many ways n elements can be put in groups, by the triangle of Bell.</summary>
    public static BigInteger Bell(BigInteger n, Action<string>? step)
    {
        RequireUpTo(n, MaxBell);

        // Each row starts with the last number of the row before, and then each number is the one on the left
        // plus the one above that. The first number of a row is the answer for that row.
        var row = new List<BigInteger> { 1 };
        for (var i = 1; i <= n; i++)
        {
            var next = new List<BigInteger>(row.Count + 1) { row[^1] };
            foreach (var above in row) next.Add(next[^1] + above);
            row = next;
            step?.Invoke(Steps.BellRow(i, row));
        }
        return row[0];
    }

    /// <summary>In how many ways n pairs of parentheses can be written correctly.</summary>
    public static BigInteger Catalan(BigInteger n, Action<string>? step)
    {
        RequireUpTo(n, MaxCatalan);
        BigInteger choices = 1;
        for (var i = 1; i <= n; i++) choices = choices * (n + i) / i; // binomial(n + i, i), always exact
        var result = choices / (n + 1);
        step?.Invoke(Steps.Catalan(n, choices, result));
        return result;
    }

    /// <summary>The terms of (a + b)**n by Newton's formula, from a**n to b**n.</summary>
    public static List<Expression> BinomialTerms(Expression a, Expression b, BigInteger n, Action<string>? step)
    {
        RequireUpTo(n, MaxBinomialPower);
        var terms = new List<Expression>();
        BigInteger coefficient = 1;
        for (var k = 0; k <= n; k++)
        {
            var (first, second) = (Expression.From(n - k), Expression.From((BigInteger)k));
            var term = Expression.From(coefficient) * Expression.Power(a, first) * Expression.Power(b, second);
            step?.Invoke(Steps.BinomialTerm(k + 1, n, k, a, b, term));
            terms.Add(term);
            coefficient = coefficient * (n - k) / (k + 1);
        }
        return terms;
    }

    private static void RequireUpTo(BigInteger n, int max)
    {
        if (n.Sign < 0) throw new RuntimeException(Messages.CannotBeNegative("n"));
        if (n > max) throw new RuntimeException(Messages.NumberTooLarge);
    }

    /// <summary>All the different orders, in dictionary order. Equal items do not count as different here.</summary>
    public static List<List<object?>> DistinctPermutations(List<object?> items)
    {
        var current = items.Order(Values.Order).ToList();
        var counts = new List<BigInteger>();
        for (var i = 0; i < current.Count; i++)
        {
            if (i > 0 && Values.AreEqual(current[i - 1], current[i])) counts[^1]++;
            else counts.Add(1);
        }
        RequireReasonable(Counting.Multinomial(counts, null), items.Count);
        var results = new List<List<object?>>();
        do
        {
            results.Add([.. current]);
        } while (ListOrder.MovePermutation(current, true, null));
        return results;
    }

    /// <summary>All the choices of k items, where the order does not matter and an item can be chosen again.</summary>
    public static List<List<object?>> CombinationsWithRepetition(List<object?> items, BigInteger size)
    {
        if (size.Sign < 0) throw new RuntimeException(Messages.CannotBeNegative("k"));
        if (items.Count == 0) return size.IsZero ? [[]] : [];
        RequireReasonable(Binomial(items.Count + size - 1, size), size);
        var results = new List<List<object?>>();
        var chosen = new int[(int)size];
        while (true)
        {
            results.Add([.. chosen.Select(index => items[index])]);

            // Advance the last index that still has room, and bring the ones after it to the same value
            var i = chosen.Length - 1;
            while (i >= 0 && chosen[i] == items.Count - 1) i--;
            if (i < 0) return results;
            Array.Fill(chosen, chosen[i] + 1, i, chosen.Length - i);
        }
    }

    /// <summary>All the ways to take one item from each list.</summary>
    public static List<List<object?>> CartesianProduct(List<List<object?>> lists)
    {
        RequireReasonable(lists.Aggregate(BigInteger.One, (count, list) => count * list.Count), lists.Count);
        return lists.Aggregate(new List<List<object?>> { new() }, (results, list) =>
            [.. results.SelectMany(start => list.Select(item => new List<object?>(start) { item }))]);
    }

    /// <summary>All the ways to write n pairs of parentheses correctly.</summary>
    public static List<string> Parentheses(BigInteger n)
    {
        RequireUpTo(n, MaxCatalan);
        RequireReasonable(Catalan(n, null), 2 * n);
        var results = new List<string>();
        var text = new char[2 * (int)n];
        Write(0, 0);
        return results;

        void Write(int place, int open)
        {
            if (place == text.Length)
            {
                results.Add(new string(text));
                return;
            }
            if (open < text.Length - place)
            {
                text[place] = '(';
                Write(place + 1, open + 1);
            }
            if (open == 0) return;
            text[place] = ')';
            Write(place + 1, open - 1);
        }
    }

    /// <summary>All the texts of n bits, where each differs from the one before in a single place. The same is true for the last and the first.</summary>
    public static List<string> GrayCode(BigInteger n)
    {
        RequireUpTo(n, MaxGrayBits);
        var bits = (int)n;
        return [.. Enumerable.Range(0, 1 << bits).Select(i => bits == 0 ? "" : Convert.ToString(i ^ (i >> 1), 2).PadLeft(bits, '0'))];
    }

    private const int MaxGrayBits = 18;
}
