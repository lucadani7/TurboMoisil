namespace TurboMoisil.Tests;

/// <summary>Known results. The random checks are in RandomizedTests.</summary>
public class AlgorithmTests
{
    [Theory]
    [InlineData("lcm(4, 6)", "12")]
    [InlineData("primes(30)", "[2, 3, 5, 7, 11, 13, 17, 19, 23, 29]")]
    [InlineData("isPrime(2 ** 89 - 1)", "true")]
    [InlineData("isPrime(2 ** 89 + 1)", "false")]
    [InlineData("factorize(360)", "[2, 2, 2, 3, 3, 5]")]
    [InlineData("factorize(1000000007 * 998244353)", "[998244353, 1000000007]")]
    [InlineData("powMod(3, 200, 13)", "9")]
    [InlineData("powMod(-2, 3, 5)", "2")]
    [InlineData("fibonacci(100)", "354224848179261915075")]
    [InlineData("extendedGcd(48, 18)", "[6, -1, 3]")]
    [InlineData("modInverse(3, 11)", "4")]
    [InlineData("modInverse(2, 4)", "null")]
    [InlineData("totient(36)", "12")]
    [InlineData("chineseRemainder([2, 3, 2], [3, 5, 7])", "23")]
    [InlineData("chineseRemainder([1, 2], [4, 6])", "null")]
    [InlineData("gauss([[2, 1], [1, 3]], [3, 5])", "[0.8, 1.4]")]
    [InlineData("gauss([[1, 1], [2, 2]], [3, 5])", "null")]
    [InlineData("binomial(10, 3)", "120")]
    [InlineData("countPartitions(100)", "190569292")]
    [InlineData("partitions(4)", "[[4], [3, 1], [2, 2], [2, 1, 1], [1, 1, 1, 1]]")]
    [InlineData("permutations([1, 2, 3])", "[[1, 2, 3], [1, 3, 2], [2, 1, 3], [2, 3, 1], [3, 1, 2], [3, 2, 1]]")]
    [InlineData("arrangements([1, 2, 3], 2)", "[[1, 2], [1, 3], [2, 1], [2, 3], [3, 1], [3, 2]]")]
    [InlineData("combinations([\"a\", \"b\", \"c\"], 2)", "[[\"a\", \"b\"], [\"a\", \"c\"], [\"b\", \"c\"]]")]
    [InlineData("subsets([1, 2])", "[[], [1], [2], [1, 2]]")]
    [InlineData("setPartitions([1, 2, 3])", "[[[1, 2, 3]], [[1, 2], [3]], [[1, 3], [2]], [[1], [2, 3]], [[1], [2], [3]]]")]
    [InlineData("queens(4)", "[[1, 3, 0, 2], [2, 0, 3, 1]]")]
    [InlineData("len(queens(8))", "92")]
    [InlineData("hanoi(2)", "[[1, 2], [1, 3], [2, 3]]")]
    [InlineData("knightTour(4)", "null")]
    [InlineData("kmp(\"ababa\", \"aba\")", "[0, 2]")]
    [InlineData("levenshtein(\"kitten\", \"sitting\")", "3")]
    [InlineData("longestCommonSubsequence(\"abcb\", \"bcb\")", "bcb")]
    [InlineData("longestIncreasingSubsequence([3, 1, 4, 1, 5])", "[1, 4, 5]")]
    [InlineData("knapsack([3, 4, 5], [30, 50, 60], 8)", "[0, 2]")]
    [InlineData("maxSubarray([2, -5, 4, -1, 3, -6, 1])", "[4, -1, 3]")]
    [InlineData("subsetSum([8, 3, 2, 5, 7, 3, 10], 23)", "[0, 1, 3, 4]")]
    [InlineData("subsetSum([5, 10], 7)", "null")]
    [InlineData("coinChange([8, 3, 2, 5, 7, 10], 23)", "[7, 8, 8]")]
    [InlineData("coinChange([2], 3)", "null")]
    [InlineData("matrixChain([10, 30, 5, 60])", "4500")]
    [InlineData("matrixChainOrder([10, 30, 5, 60])", "((A1 * A2) * A3)")]
    [InlineData("activitySelection([1, 2, 4], [3, 5, 6])", "[0, 2]")]
    [InlineData("lee([[0, 1, 0], [0, 0, 0], [1, 1, 0]], 0, 0, 2, 2)", "[[0, 0], [1, 0], [1, 1], [1, 2], [2, 2]]")]
    [InlineData("lee([[0, 1], [1, 0]], 0, 0, 1, 1)", "null")]
    [InlineData("lee([[0]], 0, 0, 0, 0)", "[[0, 0]]")]
    [InlineData("lee([[0, 0, 0], [0, 1, 0], [0, 1, 0]], 2, 0, 2, 2)", "[[2, 0], [1, 0], [0, 0], [0, 1], [0, 2], [1, 2], [2, 2]]")]
    public void Gives_known_results(string expression, string expected) => Assert.Equal(expected, Moi.Eval(expression));

    private const string Graph =
        "var g = graph(5); addEdge(g, 0, 1, 4); addEdge(g, 0, 2, 1); addEdge(g, 2, 1, 2); addEdge(g, 1, 3, 5); ";

    [Theory]
    [InlineData("bfs(g, 0)", "[0, 1, 2, 3]")]
    [InlineData("dfs(g, 0)", "[0, 1, 2, 3]")]
    [InlineData("dijkstra(g, 0)", "[0, 3, 1, 8, null]")]
    [InlineData("bellmanFord(g, 0)", "[0, 3, 1, 8, null]")]
    [InlineData("floydWarshall(g)[3]", "[8, 5, 7, 0, null]")]
    [InlineData("shortestPath(g, 0, 3)", "[0, 2, 1, 3]")]
    [InlineData("shortestPath(g, 0, 4)", "null")]
    [InlineData("g", "graph(5) {0-1: 4, 0-2: 1, 2-1: 2, 1-3: 5}")]
    [InlineData("components(g)", "[[0, 1, 2, 3], [4]]")]
    [InlineData("criticalNodes(g)", "[1]")]
    [InlineData("criticalEdges(g)", "[[1, 3]]")]
    [InlineData("isBipartite(g)", "false")]
    [InlineData("bipartition(g)", "null")]
    [InlineData("eulerianPath(g)", "[1, 0, 2, 1, 3]")]
    [InlineData("eulerianCycle(g)", "null")]
    [InlineData("hamiltonianPath(g)", "null")]
    [InlineData("maxFlow(g, 0, 3)", "5")]
    public void Gives_known_results_on_a_graph(string expression, string expected) =>
        Assert.Equal(expected, Moi.Run(Graph + $"print({expression});"));

    private const string Digraph =
        "var g = digraph(4); addEdge(g, 0, 1, 3); addEdge(g, 1, 0, 1); addEdge(g, 1, 2, 2); addEdge(g, 0, 2, 2); addEdge(g, 2, 3, 3); ";

    [Theory]
    [InlineData("strongComponents(g)", "[[0, 1], [2], [3]]")]
    [InlineData("isBipartite(g)", "false")]
    [InlineData("eulerianPath(g)", "null")]
    [InlineData("hamiltonianPath(g)", "[1, 0, 2, 3]")]
    [InlineData("hamiltonianCycle(g)", "null")]
    [InlineData("maxFlow(g, 0, 3)", "3")]
    [InlineData("minCostMaxFlow(g, [2, 1, 2, 1, 5], 0, 3)", "[3, 21]")]
    public void Gives_known_results_on_a_directed_graph(string expression, string expected) =>
        Assert.Equal(expected, Moi.Run(Digraph + $"print({expression});"));

    [Fact]
    public void Maximum_flow_can_undo_an_earlier_path() =>
        // The first path is 0 -> 1 -> 4 -> 5, and it blocks both others until 1 -> 4 is taken back
        Assert.Equal("2", Moi.Run(
            "var g = digraph(6); addEdge(g, 0, 1); addEdge(g, 0, 2); addEdge(g, 1, 4); addEdge(g, 1, 3); addEdge(g, 2, 4); "
            + "addEdge(g, 3, 5); addEdge(g, 4, 5); print(maxFlow(g, 0, 5));"));

    [Fact]
    public void Finds_minimum_spanning_trees() =>
        Assert.Equal("4 4", Moi.Run(
            "var g = graph(3); addEdge(g, 0, 1, 9); addEdge(g, 0, 2, 1); addEdge(g, 2, 1, 3); print(totalCost(kruskal(g)), totalCost(prim(g)));"));

    [Fact]
    public void Sorts_topologically() =>
        Assert.Equal("[2, 0, 1]", Moi.Run("var g = digraph(3); addEdge(g, 2, 0); addEdge(g, 0, 1); print(topologicalSort(g));"));

    [Fact]
    public void Finds_a_knight_tour()
    {
        // Read the board back as positions, in the order of the moves
        var rows = Moi.Eval("knightTour(6)").Trim('[', ']').Split("], [").Select(row => row.Split(", ").Select(int.Parse).ToList()).ToList();
        var positions = Enumerable.Range(0, 36).ToDictionary(square => rows[square / 6][square % 6], square => (Row: square / 6, Column: square % 6));
        Assert.Equal(Enumerable.Range(1, 36), positions.Keys.Order());
        for (var move = 1; move < 36; move++)
        {
            var (from, to) = (positions[move], positions[move + 1]);
            Assert.Equal(2, Math.Abs((from.Row - to.Row) * (from.Column - to.Column))); // 1 * 2 or 2 * 1
        }
    }

    [Theory]
    [InlineData("quickSort([5, 2, 9, 1, 7]);", "quickSort: split positions 0 to 4 around 9: [5, 2, 7, 1, 9]\nquickSort: split positions 0 to 3 around 2: [1, 2, 7, 5, 9]\nquickSort: split positions 2 to 3 around 7: [1, 2, 5, 7, 9]")]
    [InlineData("print(gcd(48, 18));", "gcd: 48 % 18 = 12\ngcd: 18 % 12 = 6\ngcd: 12 % 6 = 0")]
    [InlineData("hanoi(2);", "hanoi: move disk 1 from peg 1 to peg 2\nhanoi: move disk 2 from peg 1 to peg 3\nhanoi: move disk 1 from peg 2 to peg 3")]
    [InlineData("print(binarySearch([1, 4, 6], 6));", "binarySearch: look between positions 0 and 2: the middle one, 1, holds 4\nbinarySearch: look between positions 2 and 2: the middle one, 2, holds 6")]
    public void Shows_steps(string statements, string expected) =>
        Assert.Equal(expected, Moi.Steps(statements));

    [Fact]
    public void Shows_no_steps_after_hideSteps() => Assert.Equal("", Moi.Steps("hideSteps(); print(gcd(48, 18));"));
}
