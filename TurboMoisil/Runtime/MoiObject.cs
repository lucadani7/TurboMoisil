using TurboMoisil.Language;

namespace TurboMoisil.Runtime;

/// <summary>An object made from a class. Variables share it, like a list.</summary>
public sealed class MoiObject(ClassNode type, IReadOnlyList<object?> values)
{
    // Objects inside other objects, before the rest is shown as ...
    private const int MaxDepth = 100;
    private const int MaxNested = 10_000;

    // Objects can contain each other, so remember which ones are being shown or compared
    [ThreadStatic] private static List<MoiObject>? _shown;
    [ThreadStatic] private static int _nested;
    [ThreadStatic] private static Comparison? _comparison;

    private readonly Dictionary<string, object?> _values =
        type.Fields.Zip(values).ToDictionary(pair => pair.First.Name, pair => pair.Second);

    public ClassNode Type { get; } = type;

    /// <summary>Calls toString() of the class, or is null if there is no such function.</summary>
    public Func<MoiObject, string>? CustomText { get; init; }

    public object? this[string field]
    {
        get => _values[field];
        set => _values[field] = value;
    }

    public IEnumerable<object?> Values => _values.Values;

    /// <summary>Returns what brings back the values of now.</summary>
    public Action SaveValues()
    {
        var saved = _values.ToArray();
        return () =>
        {
            foreach (var (field, value) in saved) _values[field] = value;
        };
    }

    /// <summary>A new object, whose fields are made from the ones of this.</summary>
    public MoiObject Copy(Func<object?, object?> copyField) => new(Type, [.. Type.Fields.Select(field => copyField(_values[field.Name]))]) { CustomText = CustomText };

    /// <summary>What toString() of the class returns, or else Student(name: "Ana", mark: 10), or Account(...) for a final class, which hides its fields.</summary>
    public string ToText(Func<object?, string> format)
    {
        if (CustomText is not null) return CustomText(this);
        if (Type.Fields.Count == 0) return $"{Type.Name}()";
        var shown = _shown ??= [];
        if (shown.Count == 0) _nested = 0;
        else _nested++;
        if (!Type.IsOpen || shown.Count >= MaxDepth || _nested > MaxNested || shown.Contains(this)) return $"{Type.Name}(...)";

        shown.Add(this);
        try
        {
            return $"{Type.Name}({string.Join(", ", Type.Fields.Select(field => $"{field.Name}: {format(_values[field.Name])}"))})";
        }
        finally
        {
            shown.RemoveAt(shown.Count - 1);
        }
    }

    /// <summary>True for the same object, or for two objects of the same class with equal fields.</summary>
    public bool HasSameValues(MoiObject other)
    {
        // An object inside another one waits for its turn, because a linked list can be too long for recursion
        if (_comparison is { } running) return running.Add(this, other);

        var comparison = _comparison = new Comparison();
        try
        {
            return comparison.Add(this, other) && comparison.IsTrue();
        }
        finally
        {
            _comparison = null;
        }
    }

    private bool HasSameFields(MoiObject other) =>
        Type.Fields.All(field => Runtime.Values.AreEqual(_values[field.Name], other._values[field.Name]));

    // The pairs of objects that must be equal, so that the first two are equal
    private sealed class Comparison
    {
        private readonly HashSet<(MoiObject, MoiObject)> _met = [];
        private readonly Queue<(MoiObject, MoiObject)> _waiting = [];

        // Two objects met again are equal if nothing else differs
        public bool Add(MoiObject a, MoiObject b)
        {
            if (ReferenceEquals(a, b)) return true;
            if (a.Type != b.Type) return false;
            if (_met.Add((a, b))) _waiting.Enqueue((a, b));
            return true;
        }

        public bool IsTrue()
        {
            while (_waiting.TryDequeue(out var pair))
            {
                if (!pair.Item1.HasSameFields(pair.Item2)) return false;
            }
            return true;
        }
    }
}
