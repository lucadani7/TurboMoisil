using System.Globalization;
using System.Numerics;

namespace TurboMoisil.Tests;

/// <summary>
/// Compares algorithms with slow but obvious solutions, on many small random inputs.
/// The seed is fixed, so a failure can be repeated.
/// </summary>
public class RandomizedTests
{
    private const int Rounds = 200;

    private readonly Random _random = new(1906); // Grigore Moisil was born in 1906

    private int[] RandomList(int maxLength, int min, int max) =>
        [.. Enumerable.Range(0, _random.Next(maxLength + 1)).Select(_ => _random.Next(min, max + 1))];

    private static int[] ParseList(string text) =>
        text == "[]" ? [] : [.. text.Trim('[', ']').Split(", ").Select(int.Parse)];

    /// <summary>All subsets of the indexes from 0 to count - 1.</summary>
    private static IEnumerable<int[]> Subsets(int count) => Enumerable.Range(0, 1 << count)
        .Select(bits => Enumerable.Range(0, count).Where(i => (bits >> i & 1) == 1).ToArray());

    [Theory]
    [InlineData("sort")]
    [InlineData("bubbleSort")]
    [InlineData("insertionSort")]
    [InlineData("selectionSort")]
    [InlineData("mergeSort")]
    [InlineData("quickSort")]
    [InlineData("heapSort")]
    [InlineData("countingSort")]
    [InlineData("radixSort")]
    public void Sorts(string function)
    {
        for (var round = 0; round < Rounds; round++)
        {
            var list = RandomList(20, -200, 200);
            Assert.Equal(Moi.List(list.Order()), Moi.Run($"int[] v = {Moi.List(list)}; {function}(v); print(v);"));
        }
    }

    [Fact]
    public void Steps_do_not_change_results()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var list = $"int[] v = {Moi.List(RandomList(12, -20, 20))};";
            const string work = "quickSort(v); print(v, binarySearch(v, 3), longestIncreasingSubsequence(v), gcd(1071, 462), powMod(7, 50, 13));";
            Assert.Equal(Moi.Run($"{list} {work}"), Moi.Run($"showSteps(); {list} {work}"));
        }
    }

    [Fact]
    public void Factorizes()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var n = _random.Next(2, 1_000_000_000);
            var factors = ParseList(Moi.Eval($"keys(factorize({n}))"));
            Assert.Equal($"{n}", Moi.Run($"int product = 1; var f = factorize({n}); for (p in f) {{ product *= p ** (f[p] ?? 0); }} print(product);"));
            Assert.All(factors, factor => Assert.Equal("true", Moi.Eval($"isPrime({factor})")));
        }
    }

    [Fact]
    public void Recognizes_primes()
    {
        var primes = Enumerable.Range(0, 2000).Where(n => n > 1 && Enumerable.Range(2, n - 2).All(d => n % d != 0)).ToList();
        Assert.Equal(Moi.List(primes), Moi.Eval("primes(1999)"));
        Assert.Equal(
            string.Join("\n", primes),
            Moi.Run("for (n in range(0, 2000)) { if (isPrime(n)) { print(n); } }"));
    }

    [Fact]
    public void Divides_exactly_and_rounds_doubles_correctly()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var (a, b) = (_random.NextInt64(-1L << 52, 1L << 52), _random.NextInt64(1, 1L << 52));
            Assert.Equal((double)a / b, double.Parse(Moi.Eval($"double(div({a}, {b}))"), CultureInfo.InvariantCulture));
            Assert.Equal(a.ToString(), Moi.Eval($"int(div({a}, {b}) * {b})"));
        }
    }

    [Fact]
    public void Fills_the_knapsack()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var count = _random.Next(9);
            var weights = Enumerable.Range(0, count).Select(_ => _random.Next(10)).ToArray();
            var values = Enumerable.Range(0, count).Select(_ => _random.Next(20)).ToArray();
            var capacity = _random.Next(30);

            var chosen = ParseList(Moi.Eval($"knapsack({Moi.List(weights)}, {Moi.List(values)}, {capacity})"));
            var best = Subsets(count).Where(items => items.Sum(i => weights[i]) <= capacity).Max(items => items.Sum(i => values[i]));
            Assert.True(chosen.Sum(i => weights[i]) <= capacity);
            Assert.Equal(best, chosen.Sum(i => values[i]));
        }
    }

    [Fact]
    public void Finds_subset_sums()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var numbers = RandomList(8, 0, 12);
            var sum = _random.Next(40);
            var result = Moi.Eval($"subsetSum({Moi.List(numbers)}, {sum})");
            var isPossible = Subsets(numbers.Length).Any(items => items.Sum(i => numbers[i]) == sum);
            Assert.Equal(isPossible, result != "null");
            if (isPossible) Assert.Equal(sum, ParseList(result).Distinct().Sum(i => numbers[i]));
        }
    }

    [Fact]
    public void Finds_the_best_subarray()
    {
        for (var round = 0; round < Rounds; round++)
        {
            int[] list = [_random.Next(-9, 10), .. RandomList(10, -9, 9)];
            var best = Enumerable.Range(0, list.Length)
                .Max(from => Enumerable.Range(from + 1, list.Length - from).Max(to => list[from..to].Sum()));
            Assert.Equal(best, ParseList(Moi.Eval($"maxSubarray({Moi.List(list)})")).Sum());
        }
    }

    [Fact]
    public void Solves_congruences()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var moduli = Enumerable.Range(0, 3).Select(_ => _random.Next(1, 13)).ToArray();
            var remainders = moduli.Select(modulus => _random.Next(modulus)).ToArray();
            var solutions = Enumerable.Range(0, moduli.Aggregate((a, b) => a * b))
                .Where(x => moduli.Zip(remainders).All(pair => x % pair.First == pair.Second));
            var expected = solutions.Select(x => x.ToString()).FirstOrDefault("null");
            Assert.Equal(expected, Moi.Eval($"chineseRemainder({Moi.List(remainders)}, {Moi.List(moduli)})"));
        }
    }

    [Fact]
    public void Solves_linear_systems()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var size = _random.Next(1, 5);
            var solution = Enumerable.Range(0, size).Select(_ => _random.Next(-9, 10)).ToArray();
            var rows = solution.Select(_ => solution.Select(_ => _random.Next(-5, 6)).ToArray()).ToArray();
            var constants = rows.Select(row => row.Zip(solution, (a, x) => a * x).Sum());

            // null is right when the rows depend on each other, and then the determinant is 0
            var result = Moi.Eval($"gauss({Moi.List(rows.Select(Moi.List))}, {Moi.List(constants)})");
            Assert.Equal(Determinant(rows) == 0 ? "null" : Moi.List(solution), result);
        }
    }

    private static long Determinant(int[][] rows) => rows.Length == 1
        ? rows[0][0]
        : Enumerable.Range(0, rows.Length).Sum(column =>
            (column % 2 == 0 ? 1 : -1) * rows[0][column]
            * Determinant([.. rows.Skip(1).Select(row => row.Where((_, j) => j != column).ToArray())]));

    [Fact]
    public void Shortest_path_algorithms_agree()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var size = _random.Next(1, 8);
            var graph = $"var g = {(_random.Next(2) == 0 ? "graph" : "digraph")}({size}); " + string.Concat(
                Enumerable.Range(0, _random.Next(15))
                    .Select(_ => $"addEdge(g, {_random.Next(size)}, {_random.Next(size)}, {_random.Next(10)}); "));
            var start = _random.Next(size);

            var distances = Moi.Run($"{graph} print(dijkstra(g, {start}));");
            Assert.Equal(distances, Moi.Run($"{graph} print(bellmanFord(g, {start}));"));
            Assert.Equal(distances, Moi.Run($"{graph} print(floydWarshall(g)[{start}]);"));

            // Traversals reach exactly the nodes that have a distance
            var reachable = Enumerable.Range(0, size).Where(node => distances.Trim('[', ']').Split(", ")[node] != "null").ToList();
            Assert.Equal(reachable, ParseList(Moi.Run($"{graph} print(bfs(g, {start}));")).Order());
            Assert.Equal(reachable, ParseList(Moi.Run($"{graph} print(dfs(g, {start}));")).Order());
        }
    }

    [Fact]
    public void Spanning_tree_algorithms_agree()
    {
        for (var round = 0; round < Rounds; round++)
        {
            // Edges to an earlier node keep the graph connected
            var size = _random.Next(1, 9);
            var graph = $"var g = graph({size}); " + string.Concat(Enumerable.Range(1, size - 1)
                .Concat(Enumerable.Range(1, size - 1))
                .Select(node => $"addEdge(g, {node}, {_random.Next(node)}, {_random.Next(10)}); "));
            var costs = Moi.Run($"{graph} print(totalCost(kruskal(g))); print(totalCost(prim(g)));").Split('\n');
            Assert.Equal(costs[0], costs[1]);
        }
    }

    [Fact]
    public void Counts_agree_with_the_generated_results()
    {
        for (var n = 0; n <= 7; n++)
        {
            Assert.Equal("true", Moi.Eval($"len(partitions({n})) == countPartitions({n})"));
            Assert.Equal("true", Moi.Eval($"len(subsets(range(0, {n}))) == 2 ** {n}"));
            for (var k = 0; k <= n + 1; k++)
            {
                Assert.Equal("true", Moi.Eval($"len(combinations(range(0, {n}), {k})) == binomial({n}, {k})"));
            }
        }

        // The Bell numbers
        BigInteger[] bell = [1, 1, 2, 5, 15, 52, 203, 877];
        for (var n = 0; n < bell.Length; n++) Assert.Equal($"{bell[n]}", Moi.Eval($"len(setPartitions(range(0, {n})))"));
    }
}
