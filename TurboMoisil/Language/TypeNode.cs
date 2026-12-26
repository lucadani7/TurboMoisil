namespace TurboMoisil.Language;

/// <summary>A type as written in the source: int, int[], int?, map&lt;string, int&gt;</summary>
public abstract record TypeNode(int Line, int Column);

public sealed record NamedType(string Name, int Line, int Column) : TypeNode(Line, Column)
{
    public override string ToString() => Name;
}

public sealed record ListType(TypeNode Element, int Line, int Column) : TypeNode(Line, Column)
{
    public override string ToString() => $"{Element}[]";
}

public sealed record NullableType(TypeNode Inner, int Line, int Column) : TypeNode(Line, Column)
{
    public override string ToString() => $"{Inner}?";
}

public sealed record GenericType(string Name, IReadOnlyList<TypeNode> Arguments, int Line, int Column) : TypeNode(Line, Column)
{
    public override string ToString() => $"{Name}<{string.Join(", ", Arguments)}>";
}

public sealed record ClassTypeNode(string Name, int Line, int Column) : TypeNode(Line, Column)
{
    public override string ToString() => Name;
}
