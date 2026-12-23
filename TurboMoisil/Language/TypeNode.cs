namespace TurboMoisil.Language;

/// <summary>A type as written in the source: int, int[], int?</summary>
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
