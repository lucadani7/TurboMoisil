using System.Runtime.CompilerServices;

namespace TurboMoisil.Runtime;

/// <summary>Remembers the lists, collections and objects inside constants, because nothing may change them, not even through another name.</summary>
public sealed class ConstantContents
{
    // For each of them, the name of its constant. The table does not keep alive what the program no longer uses.
    private readonly ConditionalWeakTable<object, string> _names = [];
    private bool _isEmpty = true;

    public void Add(string constant, object? value)
    {
        var waiting = new Queue<object?>([value]);
        while (waiting.TryDequeue(out var item))
        {
            if (item is null or string or ValueType || !_names.TryAdd(item, constant)) continue;
            _isEmpty = false;
            foreach (var inside in Snapshot.ItemsInside(item)) waiting.Enqueue(inside);
        }
    }

    /// <summary>The name of the constant that contains a list, a collection or an object, or null if it can change.</summary>
    public string? OwnerOf(object? value) => _isEmpty || value is null ? null : _names.TryGetValue(value, out var constant) ? constant : null;
}
