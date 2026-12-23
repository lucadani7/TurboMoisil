using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Algorithms;

/// <summary>How the nodes of a graph hold together.</summary>
public static class Connectivity
{
    /// <summary>
    /// For each node, the edges that can be followed: the other end, and the position in graph.Edges.
    /// The position tells apart several edges between the same nodes.
    /// </summary>
    internal static List<(int To, int Edge)>[] Neighbours(Graph graph)
    {
        var neighbours = Enumerable.Range(0, graph.Size).Select(_ => new List<(int, int)>()).ToArray();
        for (var i = 0; i < graph.Edges.Count; i++)
        {
            var edge = graph.Edges[i];
            neighbours[edge.From].Add((edge.To, i));
            if (!graph.IsDirected && edge.From != edge.To) neighbours[edge.To].Add((edge.From, i));
        }
        return neighbours;
    }

    /// <summary>The groups of nodes that are linked to each other, in an undirected graph.</summary>
    public static List<List<int>> Components(Graph graph, Action<string>? step)
    {
        if (graph.IsDirected) throw new RuntimeException(Messages.UseStrongComponents);
        var components = new List<List<int>>();
        var seen = new bool[graph.Size];
        for (var start = 0; start < graph.Size; start++)
        {
            if (seen[start]) continue;
            var component = GraphAlgorithms.BreadthFirst(graph, start, null);
            foreach (var node in component) seen[node] = true;
            component.Sort();
            components.Add(component);
            step?.Invoke(Steps.Component(start, component));
        }
        return components;
    }

    /// <summary>
    /// Kosaraju's algorithm: the groups where each node can reach all the others.
    /// Edges between groups only go from earlier to later ones.
    /// </summary>
    public static List<List<int>> StrongComponents(Graph graph, Action<string>? step)
    {
        if (!graph.IsDirected) throw new RuntimeException(Messages.NeedsDirected("strongComponents"));

        var order = FinishOrder(graph);
        order.Reverse();
        step?.Invoke(Steps.FinishedLast(order));

        // Following the edges backwards, a node reaches only its own group and earlier ones
        var backwards = new Graph(graph.Size, isDirected: true);
        foreach (var edge in graph.Edges) backwards.AddEdge(edge.To, edge.From, edge.Cost);

        var components = new List<List<int>>();
        var seen = new bool[graph.Size];
        foreach (var start in order)
        {
            if (seen[start]) continue;
            seen[start] = true;
            var component = new List<int> { start };
            for (var i = 0; i < component.Count; i++) // the list is also the queue
            {
                foreach (var edge in backwards.Leaving(component[i]))
                {
                    if (seen[edge.To]) continue;
                    seen[edge.To] = true;
                    component.Add(edge.To);
                }
            }
            component.Sort();
            components.Add(component);
            step?.Invoke(Steps.Component(start, component));
        }
        return components;
    }

    // The order in which a depth-first traversal leaves the nodes for the last time
    private static List<int> FinishOrder(Graph graph)
    {
        var order = new List<int>();
        var seen = new bool[graph.Size];
        var nextEdge = new int[graph.Size];
        var stack = new Stack<int>();
        for (var start = 0; start < graph.Size; start++)
        {
            if (seen[start]) continue;
            seen[start] = true;
            stack.Push(start);
            while (stack.TryPeek(out var node))
            {
                if (nextEdge[node] == graph.Leaving(node).Count)
                {
                    order.Add(stack.Pop());
                    continue;
                }
                var next = graph.Leaving(node)[nextEdge[node]++].To;
                if (seen[next]) continue;
                seen[next] = true;
                stack.Push(next);
            }
        }
        return order;
    }

    /// <summary>The nodes that would split their component if removed.</summary>
    public static List<int> CriticalNodes(Graph graph, Action<string>? step) =>
        FindCritical(graph, "criticalNodes", step).Nodes;

    /// <summary>The edges that would split their component if removed.</summary>
    public static List<Edge> CriticalEdges(Graph graph, Action<string>? step) =>
        FindCritical(graph, "criticalEdges", step).Edges;

    // Tarjan's idea: number the nodes in depth-first order, and find for each one the lowest number
    // that its subtree can reach by an edge outside the tree. If that is not above the node, it is critical.
    // Uses its own stack, so that long paths do not need deep recursion.
    private static (List<int> Nodes, List<Edge> Edges) FindCritical(Graph graph, string function, Action<string>? step)
    {
        if (graph.IsDirected) throw new RuntimeException(Messages.NeedsUndirected(function));
        var neighbours = Neighbours(graph);
        var number = new int[graph.Size]; // 0 means not visited
        var lowest = new int[graph.Size];
        var nextEdge = new int[graph.Size];
        var isCritical = new bool[graph.Size];
        var bridges = new List<int>();
        var count = 0;

        for (var root = 0; root < graph.Size; root++)
        {
            if (number[root] > 0) continue;
            var rootChildren = 0;
            var stack = new Stack<(int Node, int Edge)>();
            Enter(root, -1);
            while (stack.TryPeek(out var top))
            {
                var node = top.Node;
                if (nextEdge[node] < neighbours[node].Count)
                {
                    var (next, edge) = neighbours[node][nextEdge[node]++];
                    if (edge == top.Edge) continue; // the edge we came on
                    if (number[next] > 0) lowest[node] = Math.Min(lowest[node], number[next]);
                    else Enter(next, edge);
                    continue;
                }

                stack.Pop();
                step?.Invoke(Steps.Lowest(node, number[node], lowest[node]));
                if (!stack.TryPeek(out var above)) continue;

                var parent = above.Node;
                lowest[parent] = Math.Min(lowest[parent], lowest[node]);
                if (lowest[node] > number[parent]) bridges.Add(top.Edge);
                if (parent == root) rootChildren++;
                else if (lowest[node] >= number[parent]) isCritical[parent] = true;
            }

            // Nothing is above the root, so it matters only if it links several subtrees
            if (rootChildren > 1) isCritical[root] = true;

            void Enter(int node, int edge)
            {
                number[node] = lowest[node] = ++count;
                stack.Push((node, edge));
            }
        }

        bridges.Sort();
        return ([.. Enumerable.Range(0, graph.Size).Where(node => isCritical[node])],
            [.. bridges.Select(edge => graph.Edges[edge])]);
    }

    /// <summary>
    /// Two groups so that every edge goes from one to the other, or null if that is impossible.
    /// The direction of the edges does not matter.
    /// </summary>
    public static (List<int> First, List<int> Second)? Bipartition(Graph graph, Action<string>? step)
    {
        var neighbours = Enumerable.Range(0, graph.Size).Select(_ => new List<int>()).ToArray();
        foreach (var edge in graph.Edges)
        {
            neighbours[edge.From].Add(edge.To);
            neighbours[edge.To].Add(edge.From);
        }

        var group = new int[graph.Size]; // 0 means not decided, then 1 or 2
        for (var start = 0; start < graph.Size; start++)
        {
            if (group[start] > 0) continue;
            group[start] = 1;
            step?.Invoke(Steps.Group(start, 1));
            var queue = new Queue<int>([start]);
            while (queue.TryDequeue(out var node))
            {
                foreach (var next in neighbours[node])
                {
                    if (group[next] == group[node])
                    {
                        step?.Invoke(Steps.SameGroup(node, next, group[node]));
                        return null;
                    }
                    if (group[next] > 0) continue;
                    group[next] = 3 - group[node];
                    step?.Invoke(Steps.Group(next, group[next]));
                    queue.Enqueue(next);
                }
            }
        }
        return (NodesOf(1), NodesOf(2));

        List<int> NodesOf(int which) => [.. Enumerable.Range(0, graph.Size).Where(node => group[node] == which)];
    }
}
