using System.Numerics;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Algorithms;

public static class GraphAlgorithms
{
    private const int MaxDialCost = 10_000_000;

    // ---------- Traversals ----------

    /// <summary>The nodes reachable from start, nearest first.</summary>
    public static List<int> BreadthFirst(Graph graph, int start, Action<string>? step)
    {
        var order = new List<int> { start };
        var seen = new bool[graph.Size];
        seen[start] = true;
        for (var i = 0; i < order.Count; i++) // the list is also the queue
        {
            foreach (var edge in graph.Leaving(order[i]))
            {
                if (seen[edge.To]) continue;
                seen[edge.To] = true;
                order.Add(edge.To);
            }
            step?.Invoke(Steps.VisitQueue(order[i], order.Skip(i + 1)));
        }
        return order;
    }

    /// <summary>The nodes reachable from start, going as deep as possible first.</summary>
    public static List<int> DepthFirst(Graph graph, int start, Action<string>? step)
    {
        var order = new List<int>();
        var seen = new bool[graph.Size];
        var stack = new Stack<int>([start]);
        while (stack.TryPop(out var node))
        {
            if (seen[node]) continue;
            seen[node] = true;
            order.Add(node);

            // Backwards, so that the first edge is followed first
            for (var i = graph.Leaving(node).Count - 1; i >= 0; i--) stack.Push(graph.Leaving(node)[i].To);
            step?.Invoke(Steps.VisitStack(node, stack.Where(waiting => !seen[waiting]).Distinct()));
        }
        return order;
    }

    // ---------- Shortest paths ----------

    /// <summary>The distance from start to each node, or null where there is no path.</summary>
    public static BigInteger?[] Dijkstra(Graph graph, int start, Action<string>? step) =>
        Dijkstra(graph, start, step, out _);

    private static BigInteger?[] Dijkstra(Graph graph, int start, Action<string>? step, out int[] previous)
    {
        if (graph.Edges.Any(edge => edge.Cost.Sign < 0)) throw new RuntimeException(Messages.DijkstraNegativeCost);

        var distance = new BigInteger?[graph.Size];
        previous = new int[graph.Size];
        Array.Fill(previous, -1);
        var done = new bool[graph.Size];
        var queue = new PriorityQueue<int, BigInteger>();
        distance[start] = 0;
        queue.Enqueue(start, 0);
        while (queue.TryDequeue(out var node, out _))
        {
            if (done[node]) continue;
            done[node] = true;
            foreach (var edge in graph.Leaving(node))
            {
                var candidate = distance[node]!.Value + edge.Cost;
                if (distance[edge.To] is { } known && known <= candidate) continue;
                distance[edge.To] = candidate;
                previous[edge.To] = node;
                queue.Enqueue(edge.To, candidate);
            }
            step?.Invoke(Steps.Final(node, distance));
        }
        return distance;
    }

    /// <summary>The nodes of the shortest path, or null if there is none.</summary>
    public static List<int>? ShortestPath(Graph graph, int from, int to, Action<string>? step)
    {
        if (Dijkstra(graph, from, step, out var previous)[to] is null) return null;
        var path = new List<int>();
        for (var node = to; node >= 0; node = previous[node]) path.Add(node);
        path.Reverse();
        return path;
    }

    /// <summary>
    /// Dial's algorithm: like Dijkstra, but with one list of nodes for each distance instead of a priority queue.
    /// It is good for small costs. The lists are used in a circle, so there is one more than the greatest cost.
    /// </summary>
    public static BigInteger?[] Dial(Graph graph, int start, Action<string>? step)
    {
        if (graph.Edges.Any(edge => edge.Cost.Sign < 0)) throw new RuntimeException(Messages.DialNegativeCost);
        var greatest = graph.Edges.Select(edge => edge.Cost).DefaultIfEmpty().Max();
        if (greatest > MaxDialCost) throw new RuntimeException(Messages.DialLargeCost(MaxDialCost));

        var lists = new Stack<int>?[(int)greatest + 1];
        var distance = new BigInteger?[graph.Size];
        var done = new bool[graph.Size];
        distance[start] = 0;
        lists[0] = new Stack<int>([start]);
        var waiting = 1;
        for (long current = 0; waiting > 0; current++)
        {
            var nodes = lists[current % lists.Length];
            while (nodes is not null && nodes.TryPop(out var node))
            {
                waiting--;
                if (done[node]) continue; // it was found again, closer
                done[node] = true;
                foreach (var edge in graph.Leaving(node))
                {
                    var candidate = current + (long)edge.Cost;
                    if (distance[edge.To] is { } known && known <= candidate) continue;
                    distance[edge.To] = candidate;
                    (lists[candidate % lists.Length] ??= new Stack<int>()).Push(edge.To);
                    waiting++;
                }
                step?.Invoke(Steps.Final(node, distance));
            }
        }
        return distance;
    }

    /// <summary>Like Dijkstra, but slower and with negative costs allowed.</summary>
    public static BigInteger?[] BellmanFord(Graph graph, int start, Action<string>? step)
    {
        var distance = new BigInteger?[graph.Size];
        distance[start] = 0;
        for (var round = 0; round < graph.Size; round++)
        {
            var changed = false;
            for (var node = 0; node < graph.Size; node++)
            {
                if (distance[node] is not { } known) continue;
                foreach (var edge in graph.Leaving(node))
                {
                    var candidate = known + edge.Cost;
                    if (distance[edge.To] is { } old && old <= candidate) continue;
                    distance[edge.To] = candidate;
                    changed = true;
                }
            }
            if (!changed) return distance;
            step?.Invoke(Steps.Round(round + 1, distance));
        }

        // Without a negative cycle, the last round would have changed nothing
        throw new RuntimeException(Messages.NegativeCycle);
    }

    /// <summary>The distances between all pairs of nodes, or null where there is no path.</summary>
    public static BigInteger?[,] FloydWarshall(Graph graph, Action<string>? step)
    {
        var distance = Tables.Create<BigInteger?>(graph.Size, graph.Size);
        for (var node = 0; node < graph.Size; node++)
        {
            distance[node, node] = 0;
            foreach (var edge in graph.Leaving(node))
            {
                if (distance[node, edge.To] is { } old && old <= edge.Cost) continue;
                distance[node, edge.To] = edge.Cost;
            }
        }

        for (var middle = 0; middle < graph.Size; middle++)
        {
            for (var from = 0; from < graph.Size; from++)
            {
                if (distance[from, middle] is not { } first) continue;
                for (var to = 0; to < graph.Size; to++)
                {
                    if (distance[middle, to] is not { } second) continue;
                    if (distance[from, to] is { } old && old <= first + second) continue;
                    distance[from, to] = first + second;
                }
            }
            step?.Invoke(Steps.Through(middle, distance));

            // Checked every round, because the numbers would grow very fast around a negative cycle
            for (var node = 0; node < graph.Size; node++)
            {
                if (distance[node, node]!.Value.Sign < 0) throw new RuntimeException(Messages.NegativeCycle);
            }
        }
        return distance;
    }

    // ---------- Minimum spanning trees ----------

    /// <summary>Takes the cheapest edges that do not close a cycle.</summary>
    public static Graph Kruskal(Graph graph, Action<string>? step)
    {
        RequireUndirected(graph, "kruskal");
        var parent = Enumerable.Range(0, graph.Size).ToArray();
        var tree = new Graph(graph.Size, isDirected: false);
        foreach (var edge in graph.Edges.OrderBy(edge => edge.Cost))
        {
            var (a, b) = (FindRoot(parent, edge.From), FindRoot(parent, edge.To));
            step?.Invoke(a == b ? Steps.SkipEdge(edge) : Steps.TakeEdge(edge));
            if (a == b) continue;
            parent[a] = b;
            tree.AddEdge(edge.From, edge.To, edge.Cost);
        }
        return RequireConnected(tree);
    }

    private static int FindRoot(int[] parent, int node)
    {
        while (parent[node] != node)
        {
            parent[node] = parent[parent[node]]; // shorten the way for next time
            node = parent[node];
        }
        return node;
    }

    /// <summary>Grows the tree from node 0, always with the cheapest edge that leaves it.</summary>
    public static Graph Prim(Graph graph, Action<string>? step)
    {
        RequireUndirected(graph, "prim");
        var tree = new Graph(graph.Size, isDirected: false);
        if (graph.Size == 0) return tree;

        var inTree = new bool[graph.Size];
        var queue = new PriorityQueue<Edge, BigInteger>();
        Include(0);
        while (queue.TryDequeue(out var edge, out _))
        {
            if (inTree[edge.To]) continue;
            step?.Invoke(Steps.TakeEdge(edge));
            tree.AddEdge(edge.From, edge.To, edge.Cost);
            Include(edge.To);
        }
        return RequireConnected(tree);

        void Include(int node)
        {
            inTree[node] = true;
            foreach (var edge in graph.Leaving(node)) queue.Enqueue(edge, edge.Cost);
        }
    }

    private static void RequireUndirected(Graph graph, string function)
    {
        if (graph.IsDirected) throw new RuntimeException(Messages.NeedsUndirected(function));
    }

    private static Graph RequireConnected(Graph tree) =>
        tree.Edges.Count >= tree.Size - 1 ? tree : throw new RuntimeException(Messages.NotConnected);

    // ---------- Ordering ----------

    /// <summary>Kahn's algorithm: an order where every edge goes forward.</summary>
    public static List<int> TopologicalSort(Graph graph, Action<string>? step)
    {
        if (!graph.IsDirected) throw new RuntimeException(Messages.NeedsDirected("topologicalSort"));
        var incoming = new int[graph.Size];
        foreach (var edge in graph.Edges) incoming[edge.To]++;

        var order = Enumerable.Range(0, graph.Size).Where(node => incoming[node] == 0).ToList();
        for (var i = 0; i < order.Count; i++) // the list is also the queue
        {
            foreach (var edge in graph.Leaving(order[i]))
            {
                if (--incoming[edge.To] == 0) order.Add(edge.To);
            }
            step?.Invoke(Steps.TakeNode(order[i], order.Skip(i + 1)));
        }
        return order.Count == graph.Size ? order : throw new RuntimeException(Messages.HasCycle);
    }

    // ---------- Trees ----------

    /// <summary>The deepest node that has both a and b below it, or is one of them.</summary>
    public static int LowestCommonAncestor(Graph tree, int root, int a, int b, Action<string>? step)
    {
        var order = TreeOrder(tree, root, "lowestCommonAncestor");

        // Parents come before their children in this order
        var parent = new int[tree.Size];
        var depth = new int[tree.Size];
        parent[root] = -1;
        foreach (var node in order)
        {
            foreach (var edge in tree.Leaving(node))
            {
                if (edge.To == parent[node]) continue;
                parent[edge.To] = node;
                depth[edge.To] = depth[node] + 1;
            }
        }

        // Climb from the deeper one until they meet
        while (a != b)
        {
            step?.Invoke(Steps.Climb(a, depth[a], b, depth[b]));
            if (depth[a] >= depth[b]) a = parent[a];
            else b = parent[b];
        }
        return a;
    }

    // All the nodes of a tree, with parents before their children
    private static List<int> TreeOrder(Graph tree, int root, string function)
    {
        RequireUndirected(tree, function);
        if (tree.Size == 0) throw new RuntimeException(Messages.NotATree);
        var order = BreadthFirst(tree, root, null);
        return tree.Edges.Count == tree.Size - 1 && order.Count == tree.Size ? order : throw new RuntimeException(Messages.NotATree);
    }

    /// <summary>
    /// The longest path of a tree, by its costs. The farthest node from any node is one end of it,
    /// and the farthest node from that one is the other end.
    /// </summary>
    public static List<int> TreeDiameter(Graph tree, Action<string>? step)
    {
        TreeOrder(tree, 0, "treeDiameter");
        if (tree.Edges.Any(edge => edge.Cost.Sign < 0)) throw new RuntimeException(Messages.CannotBeNegative("The cost of an edge"));
        var (end, _) = Farthest(0);
        var (otherEnd, parent) = Farthest(end);
        var path = new List<int>();
        for (var node = otherEnd; node >= 0; node = parent[node]) path.Add(node);
        path.Reverse();
        return path;

        (int Node, int[] Parent) Farthest(int from)
        {
            var distance = new BigInteger[tree.Size];
            var parents = new int[tree.Size];
            parents[from] = -1;
            var best = from;
            foreach (var node in BreadthFirst(tree, from, null))
            {
                if (distance[node] > distance[best]) best = node;
                foreach (var edge in tree.Leaving(node).Where(edge => edge.To != parents[node]))
                {
                    parents[edge.To] = node;
                    distance[edge.To] = distance[node] + edge.Cost;
                }
            }
            step?.Invoke(Steps.Farthest(from, best, distance[best]));
            return (best, parents);
        }
    }

    /// <summary>The number of edges of each node. In a digraph, only the edges that leave it.</summary>
    public static int[] Degrees(Graph graph)
    {
        var degrees = new int[graph.Size];
        foreach (var edge in graph.Edges)
        {
            degrees[edge.From]++;
            if (!graph.IsDirected) degrees[edge.To]++;
        }
        return degrees;
    }

    /// <summary>A cycle, with its first node again at the end, or null. It is found by a depth-first search.</summary>
    public static List<int>? FindCycle(Graph graph, Action<string>? step)
    {
        const int unseen = 0, open = 1, closed = 2;
        var state = new int[graph.Size];
        var next = new int[graph.Size]; // the next edge to try from each node
        var skippedParent = new bool[graph.Size];
        for (var start = 0; start < graph.Size; start++)
        {
            if (state[start] != unseen) continue;
            var path = new List<int> { start };
            state[start] = open;
            while (path.Count > 0)
            {
                var node = path[^1];
                if (next[node] == graph.Leaving(node).Count)
                {
                    state[node] = closed;
                    path.RemoveAt(path.Count - 1);
                    continue;
                }
                var to = graph.Leaving(node)[next[node]++].To;

                // An undirected edge can be seen from both ends, but that is not a cycle. Two edges between the same nodes are.
                if (!graph.IsDirected && path.Count > 1 && to == path[^2] && !skippedParent[node])
                {
                    skippedParent[node] = true;
                    continue;
                }
                switch (state[to])
                {
                    case open:
                        step?.Invoke(Steps.EdgeBack(node, to));
                        return [.. path[path.IndexOf(to)..], to];
                    case closed:
                        continue;
                    default:
                        state[to] = open;
                        path.Add(to);
                        break;
                }
            }
        }
        return null;
    }
}
