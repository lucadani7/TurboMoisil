namespace TurboMoisil.Tests;

/// <summary>Compares graph algorithms with slow but obvious solutions, on many small random graphs.</summary>
public class RandomizedGraphTests
{
    private const int Rounds = 200;

    private readonly Random _random = new(1906);

    private sealed record TestGraph(bool IsDirected, int Size, List<(int From, int To, int Cost)> Edges)
    {
        public string Code => $"var g = {(IsDirected ? "digraph" : "graph")}({Size}); "
            + string.Concat(Edges.Select(edge => $"addEdge(g, {edge.From}, {edge.To}, {edge.Cost}); "));

        public string Eval(string expression) => Moi.Run($"{Code} print({expression});");

        /// <summary>The cost of the cheapest edge that goes from one node to another, or null.</summary>
        public int? Cost(int from, int to) => Edges
            .Where(edge => (edge.From, edge.To) == (from, to) || (!IsDirected && (edge.To, edge.From) == (from, to)))
            .Min(edge => (int?)edge.Cost);

        /// <summary>The cost of a walk, or null if one of its edges does not exist.</summary>
        public int? CostOf(IReadOnlyList<int> walk) =>
            walk.Zip(walk.Skip(1), Cost).Aggregate((int?)0, (total, cost) => total + cost);

        public bool[] ReachableFrom(int start)
        {
            var seen = new bool[Size];
            Visit(start);
            return seen;

            void Visit(int node)
            {
                if (seen[node]) return;
                seen[node] = true;
                for (var next = 0; next < Size; next++) if (Cost(node, next) is not null) Visit(next);
            }
        }
    }

    private TestGraph RandomGraph(bool isDirected, int maxSize = 6)
    {
        var size = _random.Next(1, maxSize + 1);
        var edges = Enumerable.Range(0, _random.Next(9)).Select(_ => (_random.Next(size), _random.Next(size), _random.Next(10)));
        return new TestGraph(isDirected, size, [.. edges]);
    }

    private static int[] ParseList(string text) => text == "[]" ? [] : [.. text.Trim('[', ']').Split(", ").Select(int.Parse)];

    private static int[][] ParseRows(string text) =>
        text == "[]" ? [] : [.. text[1..^1].Split("], [").Select(row => ParseList(row.Trim('[', ']')))];

    private static IEnumerable<int[]> Permutations(int[] items) => items.Length == 0
        ? [[]]
        : items.SelectMany(first => Permutations([.. items.Where(item => item != first)]).Select(rest => (int[])[first, .. rest]));

    [Fact]
    public void Finds_strong_components()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var graph = RandomGraph(isDirected: true);
            var reachable = Enumerable.Range(0, graph.Size).Select(graph.ReachableFrom).ToArray();
            var components = ParseRows(graph.Eval("strongComponents(g)"));
            Assert.Equal(Enumerable.Range(0, graph.Size), components.SelectMany(component => component).Order());
            foreach (var a in components)
            {
                foreach (var b in components)
                {
                    Assert.Equal(a == b, reachable[a[0]][b[0]] && reachable[b[0]][a[0]]);
                    Assert.True(a.All(node => reachable[a[0]][node] && reachable[node][a[0]]));
                }
            }
        }
    }

    [Fact]
    public void Finds_critical_nodes_and_edges()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var graph = RandomGraph(isDirected: false);
            var count = CountComponents(graph);

            // Without its edges, a node stays behind as one more component
            var nodes = Enumerable.Range(0, graph.Size).Where(node =>
            {
                var rest = graph with { Edges = [.. graph.Edges.Where(edge => edge.From != node && edge.To != node)] };
                return CountComponents(rest) - 1 > count;
            });
            Assert.Equal(Moi.List(nodes), graph.Eval("criticalNodes(g)"));

            var edges = Enumerable.Range(0, graph.Edges.Count)
                .Where(i => CountComponents(graph with { Edges = [.. graph.Edges.Where((_, j) => j != i)] }) > count)
                .Select(i => $"[{graph.Edges[i].From}, {graph.Edges[i].To}]");
            Assert.Equal(Moi.List(edges), graph.Eval("criticalEdges(g)"));
        }
    }

    private static int CountComponents(TestGraph graph) =>
        Enumerable.Range(0, graph.Size).Count(node => Array.IndexOf(graph.ReachableFrom(node), true) == node);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Finds_eulerian_walks(bool isDirected)
    {
        for (var round = 0; round < Rounds; round++)
        {
            var graph = RandomGraph(isDirected, maxSize: 4);
            Verify("eulerianPath", mustReturn: false);
            Verify("eulerianCycle", mustReturn: true);

            void Verify(string function, bool mustReturn)
            {
                var result = graph.Eval($"{function}(g)");
                var exists = Enumerable.Range(0, graph.Size).Any(start => CanWalk(start, graph.Edges, mustReturn ? start : null));
                Assert.Equal(exists, result != "null");
                if (!exists) return;

                var walk = ParseList(result);
                Assert.True(!mustReturn || walk[0] == walk[^1]);
                Assert.Equal(
                    graph.Edges.Select(edge => Key(edge.From, edge.To)).Order(),
                    walk.Zip(walk.Skip(1), Key).Order());
            }
        }

        (int, int) Key(int from, int to) => isDirected || from < to ? (from, to) : (to, from);

        // Tries every order of the edges
        bool CanWalk(int node, List<(int From, int To, int Cost)> left, int? end) => left.Count == 0
            ? end is null || end == node
            : Enumerable.Range(0, left.Count).Any(i =>
            {
                var rest = left.Where((_, j) => j != i).ToList();
                return (left[i].From == node && CanWalk(left[i].To, rest, end))
                    || (!isDirected && left[i].To == node && CanWalk(left[i].From, rest, end));
            });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Finds_the_cheapest_hamiltonian_walks(bool isDirected)
    {
        for (var round = 0; round < Rounds; round++)
        {
            var graph = RandomGraph(isDirected, maxSize: 5);
            var orders = Permutations([.. Enumerable.Range(0, graph.Size)]).ToList();
            Verify("hamiltonianPath", orders);
            Verify("hamiltonianCycle", graph.Size < (isDirected ? 2 : 3)
                ? []
                : orders.Where(order => order[0] == 0).Select(order => (int[])[.. order, 0]));

            void Verify(string function, IEnumerable<int[]> candidates)
            {
                var best = candidates.Min(graph.CostOf);
                var result = graph.Eval($"{function}(g)");
                Assert.Equal(best, result == "null" ? null : graph.CostOf(ParseList(result)));
            }
        }
    }

    [Fact]
    public void Maximum_flow_equals_minimum_cut()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var graph = RandomGraph(isDirected: _random.Next(2) == 0);
            if (graph.Size == 1) continue;

            // Each cut is a set of nodes with the source 0 but without the sink 1
            var cut = Enumerable.Range(0, 1 << graph.Size)
                .Where(set => Contains(set, 0) && !Contains(set, 1))
                .Min(set => graph.Edges
                    .Where(edge => graph.IsDirected
                        ? Contains(set, edge.From) && !Contains(set, edge.To)
                        : Contains(set, edge.From) != Contains(set, edge.To))
                    .Sum(edge => edge.Cost));
            Assert.Equal(cut.ToString(), graph.Eval("maxFlow(g, 0, 1)"));
            if (!graph.IsDirected) continue;

            // With the capacities given separately, and no costs
            var free = graph with { Edges = [.. graph.Edges.Select(edge => edge with { Cost = 0 })] };
            Assert.Equal($"[{cut}, 0]", free.Eval($"minCostMaxFlow(g, {Moi.List(graph.Edges.Select(edge => edge.Cost))}, 0, 1)"));
        }

        static bool Contains(int set, int node) => (set >> node & 1) == 1;
    }

    [Fact]
    public void Finds_the_largest_matching()
    {
        for (var round = 0; round < Rounds; round++)
        {
            // Edges only between even and odd nodes
            var graph = RandomGraph(isDirected: false);
            graph = graph with { Edges = [.. graph.Edges.Where(edge => (edge.From + edge.To) % 2 == 1)] };

            var best = Enumerable.Range(0, 1 << graph.Edges.Count)
                .Select(set => graph.Edges.Where((_, i) => (set >> i & 1) == 1).ToList())
                .Where(edges => edges.SelectMany(edge => (int[])[edge.From, edge.To]).Distinct().Count() == 2 * edges.Count)
                .Max(edges => edges.Count);
            var pairs = ParseRows(graph.Eval("maxMatching(g)"));
            Assert.Equal(best, pairs.Length);
            Assert.Equal(2 * best, pairs.SelectMany(pair => pair).Distinct().Count());
            Assert.All(pairs, pair => Assert.True(graph.Cost(pair[0], pair[1]) is not null));
        }
    }

    [Fact]
    public void Walks_through_mazes_like_through_graphs()
    {
        for (var round = 0; round < Rounds; round++)
        {
            const int side = 4;
            var walls = Enumerable.Range(0, side * side).Select(i => i is not (0 or side * side - 1) && _random.Next(3) == 0).ToArray();
            var maze = Enumerable.Range(0, side).Select(row => Moi.List(walls[(row * side)..((row + 1) * side)].Select(wall => wall ? 1 : 0)));

            var graph = new TestGraph(false, side * side, [.. Enumerable.Range(0, side * side)
                .SelectMany(i => ((int, int, int)[])[(i, i + 1, 1), (i, i + side, 1)])
                .Where(edge => edge.Item2 < side * side && (edge.Item2 - edge.Item1 == side || edge.Item2 % side != 0))
                .Where(edge => !walls[edge.Item1] && !walls[edge.Item2])]);
            var expected = graph.Eval($"dijkstra(g, 0)[{side * side - 1}]");

            var path = Moi.Eval($"lee({Moi.List(maze)}, 0, 0, {side - 1}, {side - 1})");
            Assert.Equal(expected, path == "null" ? "null" : $"{ParseRows(path).Length - 1}");
        }
    }
}
