using System.Numerics;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Algorithms;

/// <summary>Walks that use every edge once (Euler) or every node once (Hamilton).</summary>
public static class Tours
{
    private const int MaxHamiltonianSize = 18;

    // ---------- Every edge once ----------

    /// <summary>A walk that uses every edge once and returns to its start, or null.</summary>
    public static List<int>? EulerianCycle(Graph graph, Action<string>? step) => Eulerian(graph, mustReturn: true, step);

    /// <summary>A walk that uses every edge once, or null.</summary>
    public static List<int>? EulerianPath(Graph graph, Action<string>? step) => Eulerian(graph, mustReturn: false, step);

    // Hierholzer's algorithm: walk until stuck, then go back and insert detours where edges are left
    private static List<int>? Eulerian(Graph graph, bool mustReturn, Action<string>? step)
    {
        if (graph.Size == 0) return null;
        if (FindStart(graph, mustReturn) is not { } start)
        {
            step?.Invoke(Steps.WrongDegrees);
            return null;
        }

        var neighbours = Connectivity.Neighbours(graph);
        var nextEdge = new int[graph.Size];
        var used = new bool[graph.Edges.Count];
        var stack = new Stack<int>([start]);
        var walk = new List<int>();
        while (stack.TryPeek(out var node))
        {
            while (nextEdge[node] < neighbours[node].Count && used[neighbours[node][nextEdge[node]].Edge]) nextEdge[node]++;
            if (nextEdge[node] == neighbours[node].Count)
            {
                walk.Add(stack.Pop());
                step?.Invoke(Steps.WalkFromTheEnd(node, walk));
                continue;
            }
            var (next, edge) = neighbours[node][nextEdge[node]];
            used[edge] = true;
            stack.Push(next);
        }

        // Shorter when some edges are in another component
        if (walk.Count != graph.Edges.Count + 1) return null;
        walk.Reverse();
        return walk;
    }

    // Where the walk must start, or null if the degrees make it impossible
    private static int? FindStart(Graph graph, bool mustReturn)
    {
        // Undirected: the number of edges at the node. Directed: edges out minus edges in.
        var degree = new int[graph.Size];
        foreach (var edge in graph.Edges)
        {
            degree[edge.From]++;
            degree[edge.To] += graph.IsDirected ? -1 : 1;
        }

        var nodes = Enumerable.Range(0, graph.Size).ToList();
        var unbalanced = nodes.Where(node => graph.IsDirected ? degree[node] != 0 : degree[node] % 2 != 0).ToList();
        if (unbalanced.Count == 0) return graph.Edges.Count == 0 ? 0 : graph.Edges.Min(edge => edge.From);
        if (mustReturn || unbalanced.Count != 2) return null;
        if (!graph.IsDirected) return unbalanced[0];

        // One node with an extra edge out, where it starts, and one with an extra edge in
        if (unbalanced.Any(node => Math.Abs(degree[node]) != 1)) return null;
        return unbalanced.First(node => degree[node] == 1);
    }

    // ---------- Every node once ----------

    /// <summary>The cheapest cycle through every node, starting and ending at 0, or null if there is none.</summary>
    public static List<int>? HamiltonianCycle(Graph graph, Action<string>? step)
    {
        RequireSmall(graph);

        // Going back on the same edge is not a cycle
        if (graph.Size < (graph.IsDirected ? 2 : 3)) return null;
        return Hamiltonian(graph, [0], returnTo: 0, step);
    }

    /// <summary>The cheapest path through every node, or null if there is none.</summary>
    public static List<int>? HamiltonianPath(Graph graph, Action<string>? step)
    {
        RequireSmall(graph);
        return graph.Size == 0 ? null : Hamiltonian(graph, Enumerable.Range(0, graph.Size), returnTo: null, step);
    }

    private static void RequireSmall(Graph graph)
    {
        if (graph.Size > MaxHamiltonianSize) throw new RuntimeException(Messages.TooManyNodes(MaxHamiltonianSize));
    }

    // The Held-Karp algorithm. Each set of nodes is a number whose bits tell which nodes are in.
    private static List<int>? Hamiltonian(Graph graph, IEnumerable<int> starts, int? returnTo, Action<string>? step)
    {
        var n = graph.Size;
        var cost = CheapestEdges(graph);
        var all = (1 << n) - 1;
        var best = Tables.Create<BigInteger?>(1 << n, n); // cheapest path through a set that ends at a node
        var previous = new sbyte[1 << n, n];
        foreach (var start in starts) best[1 << start, start] = 0;

        for (var set = 1; set <= all; set++)
        {
            for (var last = 0; last < n; last++)
            {
                if (best[set, last] is not { } known) continue;
                for (var next = 0; next < n; next++)
                {
                    if ((set >> next & 1) == 1 || cost[last, next] is not { } edge) continue;
                    var larger = set | 1 << next;
                    if (best[larger, next] is { } old && old <= known + edge) continue;
                    best[larger, next] = known + edge;
                    previous[larger, next] = (sbyte)last;
                }
            }
        }

        var end = -1;
        BigInteger? total = null;
        for (var last = 0; last < n; last++)
        {
            var closing = returnTo is { } target ? cost[last, target] : 0;
            if (best[all, last] + closing is not { } candidate || total <= candidate) continue;
            (end, total) = (last, candidate);
        }
        if (total is null)
        {
            step?.Invoke(Steps.NoTour);
            return null;
        }

        var path = new List<int>();
        if (returnTo is { } home) path.Add(home);
        for (int set = all, node = end; set != 0;)
        {
            path.Add(node);
            (set, node) = (set & ~(1 << node), previous[set, node]);
        }
        path.Reverse();
        step?.Invoke(Steps.Tour(path, total.Value));
        return path;
    }

    private static BigInteger?[,] CheapestEdges(Graph graph)
    {
        var cost = new BigInteger?[graph.Size, graph.Size];
        for (var node = 0; node < graph.Size; node++)
        {
            foreach (var edge in graph.Leaving(node))
            {
                if (cost[node, edge.To] is { } old && old <= edge.Cost) continue;
                cost[node, edge.To] = edge.Cost;
            }
        }
        return cost;
    }
}
