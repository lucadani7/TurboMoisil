using System.Numerics;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Algorithms;

/// <summary>Moving as much as possible through a network, and pairing nodes.</summary>
public static class Flows
{
    /// <summary>What can still be sent along each edge. Arcs come in pairs: arc ^ 1 is the way back.</summary>
    private sealed class Network(int size)
    {
        private readonly List<int>[] _leaving = [.. Enumerable.Range(0, size).Select(_ => new List<int>())];
        private readonly List<(int To, BigInteger Cost)> _arcs = [];
        private readonly List<BigInteger> _room = [];

        public int Size => size;
        public IReadOnlyList<int> Leaving(int node) => _leaving[node];
        public int To(int arc) => _arcs[arc].To;
        public BigInteger Cost(int arc) => _arcs[arc].Cost;
        public bool HasRoom(int arc) => _room[arc].Sign > 0;

        public void AddEdge(int from, int to, BigInteger capacity, BigInteger backCapacity, BigInteger cost)
        {
            _leaving[from].Add(_arcs.Count);
            _arcs.Add((to, cost));
            _room.Add(capacity);
            _leaving[to].Add(_arcs.Count);
            _arcs.Add((from, -cost));
            _room.Add(backCapacity);
        }

        /// <summary>Sends as much as fits along a path, given by the arc that enters each node.</summary>
        public (BigInteger Amount, List<int> Path) Send(int source, int sink, int[] entering)
        {
            var path = new List<int> { sink };
            var amount = _room[entering[sink]];
            for (var node = sink; node != source; node = path[^1])
            {
                amount = BigInteger.Min(amount, _room[entering[node]]);
                path.Add(To(entering[node] ^ 1));
            }
            for (var node = sink; node != source; node = To(entering[node] ^ 1))
            {
                _room[entering[node]] -= amount;
                _room[entering[node] ^ 1] += amount; // so that a later path can undo this
            }
            path.Reverse();
            return (amount, path);
        }
    }

    private static void RequireDifferentEnds(int source, int sink)
    {
        if (source == sink) throw new RuntimeException(Messages.SameSourceAndSink);
    }

    /// <summary>
    /// The Edmonds-Karp algorithm: the most that can flow from source to sink.
    /// The cost of each edge is its capacity.
    /// </summary>
    public static BigInteger MaxFlow(Graph graph, int source, int sink, Action<string>? step)
    {
        RequireDifferentEnds(source, sink);
        if (graph.Edges.Any(edge => edge.Cost.Sign < 0)) throw new RuntimeException(Messages.CannotBeNegative("capacity"));

        var network = new Network(graph.Size);
        foreach (var edge in graph.Edges)
        {
            network.AddEdge(edge.From, edge.To, edge.Cost, graph.IsDirected ? 0 : edge.Cost, 0);
        }

        BigInteger flow = 0;
        while (FewestEdges(network, source, sink) is { } entering)
        {
            var (amount, path) = network.Send(source, sink, entering);
            flow += amount;
            step?.Invoke(Steps.SendFlow(amount, path, flow));
        }
        return flow;
    }

    // Breadth-first search over the arcs that still have room
    private static int[]? FewestEdges(Network network, int source, int sink)
    {
        var entering = new int[network.Size];
        Array.Fill(entering, -1);
        var queue = new Queue<int>([source]);
        while (queue.TryDequeue(out var node))
        {
            foreach (var arc in network.Leaving(node))
            {
                var next = network.To(arc);
                if (next == source || entering[next] >= 0 || !network.HasRoom(arc)) continue;
                entering[next] = arc;
                if (next == sink) return entering;
                queue.Enqueue(next);
            }
        }
        return null;
    }

    /// <summary>
    /// The largest flow, and the smallest cost for it. Capacities are in the order the edges were added.
    /// The cost of an edge is paid for each unit that passes through.
    /// </summary>
    public static (BigInteger Flow, BigInteger Cost) MinCostMaxFlow(
        Graph graph, List<BigInteger> capacities, int source, int sink, Action<string>? step)
    {
        RequireDifferentEnds(source, sink);
        if (!graph.IsDirected) throw new RuntimeException(Messages.NeedsDirected("minCostMaxFlow"));
        if (capacities.Count != graph.Edges.Count)
        {
            throw new RuntimeException(Messages.CapacitySizes(graph.Edges.Count, capacities.Count));
        }
        if (capacities.Any(capacity => capacity.Sign < 0)) throw new RuntimeException(Messages.CannotBeNegative("capacity"));

        var network = new Network(graph.Size);
        for (var i = 0; i < capacities.Count; i++)
        {
            network.AddEdge(graph.Edges[i].From, graph.Edges[i].To, capacities[i], 0, graph.Edges[i].Cost);
        }

        BigInteger flow = 0, cost = 0;
        while (Cheapest(network, source, sink) is var (entering, pathCost))
        {
            var (amount, path) = network.Send(source, sink, entering);
            flow += amount;
            cost += amount * pathCost;
            step?.Invoke(Steps.SendFlowAtCost(amount, path, pathCost, flow, cost));
        }
        return (flow, cost);
    }

    // Bellman-Ford, because the ways back have negative costs
    private static (int[] Entering, BigInteger Cost)? Cheapest(Network network, int source, int sink)
    {
        var entering = new int[network.Size];
        var distance = new BigInteger?[network.Size];
        distance[source] = 0;
        for (var round = 0; round < network.Size; round++)
        {
            var changed = false;
            for (var node = 0; node < network.Size; node++)
            {
                if (distance[node] is not { } known) continue;
                foreach (var arc in network.Leaving(node))
                {
                    if (!network.HasRoom(arc)) continue;
                    var candidate = known + network.Cost(arc);
                    if (distance[network.To(arc)] is { } old && old <= candidate) continue;
                    distance[network.To(arc)] = candidate;
                    entering[network.To(arc)] = arc;
                    changed = true;
                }
            }
            if (!changed) return distance[sink] is { } cost ? (entering, cost) : null;
        }
        throw new RuntimeException(Messages.NegativeCycle);
    }

    /// <summary>
    /// The largest set of edges in a bipartite graph where no two share a node.
    /// Each search looks for a path that alternates between free and used edges, and swaps them.
    /// </summary>
    public static List<(int Left, int Right)> MaxMatching(Graph graph, Action<string>? step)
    {
        if (Connectivity.Bipartition(graph, null) is not var (left, _)) throw new RuntimeException(Messages.NotBipartite);

        var isLeft = new bool[graph.Size];
        foreach (var node in left) isLeft[node] = true;
        var neighbours = Enumerable.Range(0, graph.Size).Select(_ => new List<int>()).ToArray();
        foreach (var edge in graph.Edges)
        {
            var (from, to) = isLeft[edge.From] ? (edge.From, edge.To) : (edge.To, edge.From);
            neighbours[from].Add(to);
        }

        var partner = new int[graph.Size];
        Array.Fill(partner, -1);
        var cameFrom = new int[graph.Size]; // for nodes on the right, in the current search
        foreach (var start in left)
        {
            Array.Fill(cameFrom, -1);
            if (FindFree(start) is not { } free) continue;

            // Swap along the path, from its end
            var path = new List<int>();
            for (int right = free, next; right >= 0; right = next)
            {
                var node = cameFrom[right];
                path.AddRange([right, node]);
                next = partner[node];
                (partner[node], partner[right]) = (right, node);
            }
            path.Reverse();
            step?.Invoke(Steps.Augment(path));
        }
        return [.. left.Where(node => partner[node] >= 0).Select(node => (node, partner[node]))];

        int? FindFree(int start)
        {
            var queue = new Queue<int>([start]);
            while (queue.TryDequeue(out var node))
            {
                foreach (var right in neighbours[node])
                {
                    if (cameFrom[right] >= 0) continue;
                    cameFrom[right] = node;
                    if (partner[right] < 0) return right;
                    queue.Enqueue(partner[right]);
                }
            }
            return null;
        }
    }
}
