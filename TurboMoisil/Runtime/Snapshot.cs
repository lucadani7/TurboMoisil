using TurboMoisil.Algorithms;

namespace TurboMoisil.Runtime;

/// <summary>
/// Remembers some variables and everything that can be reached from them. Going back changes the
/// same lists and objects, because other parts of the program may share them.
/// </summary>
public sealed class Snapshot
{
    private readonly List<Action> _undo = [];
    private readonly Frame _frame;
    private readonly object?[] _variables;
    private readonly Integer[] _integers;

    public Snapshot(Frame frame)
    {
        _frame = frame;
        _variables = [.. frame.Variables];
        _integers = [.. frame.Integers];

        // A queue and not recursion, because a linked list can be very long
        var visited = new HashSet<object>(ReferenceEqualityComparer.Instance);
        var waiting = new Queue<object?>(_variables.Append(frame.Self));
        while (waiting.TryDequeue(out var value))
        {
            if (value is null or string || !visited.Add(value) || Save(value) is not { } undo) continue;
            _undo.Add(undo);
            foreach (var item in ItemsInside(value))
            {
                if (item is not null and not string and not ValueType) waiting.Enqueue(item);
            }
        }
    }

    /// <summary>Brings back the variables, and the contents of the lists and objects.</summary>
    public void Restore()
    {
        foreach (var undo in _undo) undo();
        _variables.CopyTo(_frame.Variables, 0);
        _integers.CopyTo(_frame.Integers, 0);
    }

    /// <summary>The values inside a list, a collection or an object.</summary>
    public static IEnumerable<object?> ItemsInside(object value) => value switch
    {
        MoiObject item => item.Values,
        SortedDictionary<object, object?> map => map.Values,
        SortedSet<object?> or Trie or RangeTree => [], // only numbers, texts and points, which never change
        _ => Values.Items(value) ?? []
    };

    // What to do to go back, or null for a value that never changes
    private static Action? Save(object value)
    {
        switch (value)
        {
            case MoiObject item: return item.SaveValues();
            case BitSet bits: return bits.SaveBits();
            case Graph graph: return graph.SaveEdges();
            case RangeTree tree: return tree.SaveValues();
            case Trie trie: return trie.SaveWords();
            case List<object?> list:
                var items = list.ToArray();
                return () =>
                {
                    list.Clear();
                    list.AddRange(items);
                };
            case Stack<object?> stack:
                var fromBottom = stack.Reverse().ToArray();
                return () =>
                {
                    stack.Clear();
                    foreach (var item in fromBottom) stack.Push(item);
                };
            case Queue<object?> queue:
                var waiting = queue.ToArray();
                return () =>
                {
                    queue.Clear();
                    foreach (var item in waiting) queue.Enqueue(item);
                };
            case PriorityQueue<object?, object?> queue:
                var pairs = queue.UnorderedItems.ToArray();
                return () =>
                {
                    queue.Clear();
                    queue.EnqueueRange(pairs);
                };
            case SortedSet<object?> set:
                var members = set.ToArray();
                return () =>
                {
                    set.Clear();
                    set.UnionWith(members);
                };
            case SortedDictionary<object, object?> map:
                var entries = map.ToArray();
                return () =>
                {
                    map.Clear();
                    foreach (var (key, item) in entries) map.Add(key, item);
                };
            default: return null;
        }
    }
}
