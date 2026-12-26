using System.Numerics;

namespace TurboMoisil.Algorithms;

public sealed record Edge(int From, int To, BigInteger Cost);

/// <summary>A graph with nodes numbered from 0.</summary>
public sealed class Graph
{
    private readonly List<Edge>[] _leaving;
    private readonly List<Edge> _edges = [];

    public Graph(int size, bool isDirected)
    {
        IsDirected = isDirected;
        _leaving = new List<Edge>[size];
        for (var i = 0; i < size; i++) _leaving[i] = [];
    }

    public int Size => _leaving.Length;
    public bool IsDirected { get; }

    /// <summary>The edges in the order they were added, each of them once.</summary>
    public IReadOnlyList<Edge> Edges => _edges;

    /// <summary>The edges that can be followed from a node. In an undirected graph, that is both ways.</summary>
    public IReadOnlyList<Edge> Leaving(int node) => _leaving[node];

    public void AddEdge(int from, int to, BigInteger cost)
    {
        var edge = new Edge(from, to, cost);
        _edges.Add(edge);
        _leaving[from].Add(edge);
        if (!IsDirected && from != to) _leaving[to].Add(new Edge(to, from, cost));
    }

    /// <summary>Returns what removes the edges added from now on.</summary>
    public Action SaveEdges()
    {
        var count = _edges.Count;
        var counts = _leaving.Select(edges => edges.Count).ToArray();
        return () =>
        {
            if (_edges.Count == count) return;
            _edges.RemoveRange(count, _edges.Count - count);
            for (var i = 0; i < counts.Length; i++) _leaving[i].RemoveRange(counts[i], _leaving[i].Count - counts[i]);
        };
    }

    public override string ToString()
    {
        var arrow = IsDirected ? "->" : "-";
        var edges = _edges.Select(edge => $"{edge.From}{arrow}{edge.To}: {edge.Cost}");
        return $"{(IsDirected ? "digraph" : "graph")}({Size}) {{{string.Join(", ", edges)}}}";
    }
}
