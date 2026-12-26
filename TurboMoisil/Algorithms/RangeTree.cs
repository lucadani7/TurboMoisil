using System.Numerics;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Algorithms;

/// <summary>
/// A list of numbers that can quickly answer questions about any range, even after its elements change.
/// </summary>
public abstract class RangeTree(IEnumerable<object> items)
{
    protected object[] Values { get; } = [.. items];

    public IReadOnlyList<object> Items => Values;

    /// <summary>The answer for positions from..to-1.</summary>
    public object Query(BigInteger from, BigInteger to, Action<string>? step)
    {
        if (from.Sign < 0 || to > Values.Length || from > to)
        {
            throw new RuntimeException(Messages.InvalidRange(from, to, Values.Length));
        }
        if (from == to) throw new RuntimeException(Messages.EmptyRange(from));
        return FindAnswer((int)from, (int)to, step);
    }

    public void Update(BigInteger position, object value, Action<string>? step) => Change(RequirePosition(position), value, step);

    public void Increase(BigInteger position, object amount, Action<string>? step)
    {
        var index = RequirePosition(position);
        Change(index, Arithmetic.Binary(TokenType.Plus, Values[index], amount), step);
    }

    private int RequirePosition(BigInteger position) => position.Sign >= 0 && position < Values.Length
        ? (int)position
        : throw new RuntimeException(Messages.NoSuchIndex(position, Values.Length));

    /// <summary>Returns what brings back the numbers of now.</summary>
    public Action SaveValues()
    {
        var (values, nodes) = ((object[])Values.Clone(), (object?[])Nodes.Clone());
        return () =>
        {
            values.CopyTo(Values, 0);
            nodes.CopyTo(Nodes, 0);
        };
    }

    // The answers kept for parts of the list
    protected abstract object?[] Nodes { get; }
    protected abstract object FindAnswer(int from, int to, Action<string>? step);
    protected abstract void Change(int index, object value, Action<string>? step);
    public abstract RangeTree Copy();
}

/// <summary>
/// Each node keeps the answer for a range, and its two children for the halves of that range.
/// </summary>
public sealed class SegmentTree : RangeTree
{
    /// <summary>What the tree answers: sum, min or max.</summary>
    public string Kind { get; }

    // The root is node 1, and the children of a node are 2 * node and 2 * node + 1.
    // The leaves start at _size, a power of 2. Those past the end of the list are null.
    private readonly object?[] _nodes;
    private readonly int _size = 1;
    protected override object?[] Nodes => _nodes;

    public SegmentTree(string kind, IEnumerable<object> items) : base(items)
    {
        Kind = kind;
        while (_size < Values.Length) _size *= 2;
        _nodes = new object?[2 * _size];
        Values.CopyTo(_nodes, _size);
        for (var node = _size - 1; node >= 1; node--) _nodes[node] = Combine(_nodes[2 * node], _nodes[2 * node + 1]);
    }

    private object? Combine(object? a, object? b)
    {
        if (a is null || b is null) return a ?? b;
        if (Kind == "sum") return Arithmetic.Binary(TokenType.Plus, a, b);
        var isFirst = Kind == "min" ? Runtime.Values.Compare(a, b) <= 0 : Runtime.Values.Compare(a, b) >= 0;
        return isFirst ? a : b;
    }

    // Takes the largest nodes that fit in the range: climbs from both ends, and takes
    // a node on the way whenever its parent would also cover something outside.
    protected override object FindAnswer(int from, int to, Action<string>? step)
    {
        object? answer = null;
        var used = new List<int>();
        for (int left = from + _size, right = to + _size; left < right; left /= 2, right /= 2)
        {
            if (left % 2 == 1) Take(left++);
            if (right % 2 == 1) Take(--right);
        }
        step?.Invoke(Steps.TreeQuery(used.Order().Select(Describe), answer!));
        return answer!;

        void Take(int node)
        {
            answer = Combine(answer, _nodes[node]);
            if (step is not null) used.Add(node);
        }
    }

    protected override void Change(int index, object value, Action<string>? step)
    {
        Values[index] = value;
        var node = index + _size;
        _nodes[node] = value;
        step?.Invoke(Steps.TreeUpdate(Describe(node)));
        for (node /= 2; node >= 1; node /= 2)
        {
            _nodes[node] = Combine(_nodes[2 * node], _nodes[2 * node + 1]);
            step?.Invoke(Steps.TreeUpdate(Describe(node)));
        }
    }

    // The positions that a node covers, and its answer
    private (int From, int To, object? Answer) Describe(int node)
    {
        var (first, last) = (node, node);
        while (first < _size) (first, last) = (2 * first, 2 * last + 1);
        return (first - _size, Math.Min(last - _size, Values.Length - 1), _nodes[node]);
    }

    public override RangeTree Copy() => new SegmentTree(Kind, Values);
}

/// <summary>
/// Fenwick's binary indexed tree, only for sums. Cells are numbered from 1, and cell i keeps
/// the sum of the last (i &amp; -i) elements up to element i.
/// </summary>
public sealed class FenwickTree : RangeTree
{
    private readonly object[] _cells;
    protected override object?[] Nodes => _cells;

    public FenwickTree(IEnumerable<object> items) : base(items)
    {
        _cells = [.. Values.Take(1), .. Values]; // cell 0 is not used
        for (var cell = 1; cell <= Values.Length; cell++)
        {
            var next = cell + (cell & -cell);
            if (next <= Values.Length) _cells[next] = Arithmetic.Binary(TokenType.Plus, _cells[next], _cells[cell]);
        }
    }

    protected override object FindAnswer(int from, int to, Action<string>? step)
    {
        var sum = PrefixSum(to, step)!; // the range is not empty, so to is at least 1
        return PrefixSum(from, step) is { } before ? Arithmetic.Binary(TokenType.Minus, sum, before) : sum;
    }

    // The sum of the first elements, or null for none
    private object? PrefixSum(int count, Action<string>? step)
    {
        if (count == 0) return null;
        object? sum = null;
        var used = new List<int>();
        for (var cell = count; cell > 0; cell -= cell & -cell)
        {
            sum = sum is null ? _cells[cell] : Arithmetic.Binary(TokenType.Plus, sum, _cells[cell]);
            used.Add(cell);
        }
        step?.Invoke(Steps.FenwickSum(count, used, sum!));
        return sum;
    }

    protected override void Change(int index, object value, Action<string>? step)
    {
        var difference = Arithmetic.Binary(TokenType.Minus, value, Values[index]);
        Values[index] = value;
        for (var cell = index + 1; cell <= Values.Length; cell += cell & -cell)
        {
            _cells[cell] = Arithmetic.Binary(TokenType.Plus, _cells[cell], difference);
            step?.Invoke(Steps.FenwickChange(cell, _cells[cell]));
        }
    }

    public override RangeTree Copy() => new FenwickTree(Values);
}
