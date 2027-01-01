using TurboMoisil.Language;

namespace TurboMoisil.SecondLook;

/// <summary>The first calls that main makes to each function, with values like the ones in Values, because others could not be changed a little.</summary>
public sealed class CallNotes
{
    /// <summary>A call, with copies of the arguments from before it.</summary>
    public sealed record Note(FunctionNode Function, IReadOnlyList<object?> Arguments);

    private static readonly HashSet<MoiType> Values = [MoiType.Int, MoiType.Rational, MoiType.Double, MoiType.String];

    private readonly Dictionary<string, Note> _first = [];

    /// <summary>What was typed, or null if the data came from somewhere else.</summary>
    public TypedData? Typed { get; init; }

    public IEnumerable<Note> All => _first.Values;

    public bool Wants(FunctionNode function) =>
        !_first.ContainsKey(function.Name) && function.Parameters.Count > 0 && function.Parameters.All(parameter => IsKnown(MoiType.From(parameter.Type)));

    public void Add(FunctionNode function, IReadOnlyList<object?> arguments) => _first.TryAdd(function.Name, new Note(function, arguments));

    private static bool IsKnown(MoiType type) => Values.Contains(type) || type is ArrayType { Element: var element } && Values.Contains(element);
}
