namespace TurboMoisil.Language;

/// <summary>The type of a value, as understood by the type checker.</summary>
public abstract record MoiType
{
    public static readonly MoiType Int = new SimpleType("int");
    public static readonly MoiType Rational = new SimpleType("rational");
    public static readonly MoiType Double = new SimpleType("double");
    public static readonly MoiType Complex = new SimpleType("complex");
    public static readonly MoiType Expr = new SimpleType("expr");
    public static readonly MoiType Symbol = new SimpleType("symbol");
    public static readonly MoiType Bool = new SimpleType("bool");
    public static readonly MoiType Lukamoi = new SimpleType("lukamoi");
    public static readonly MoiType Formula = new SimpleType("formula");
    public static readonly MoiType BitSet = new SimpleType("bitset");
    public static readonly MoiType Graph = new SimpleType("graph");
    public static readonly MoiType Point = new SimpleType("point");
    public static readonly MoiType Date = new SimpleType("date");
    public static readonly MoiType NumberSet = new SimpleType("set of numbers");
    public static readonly MoiType Distribution = new SimpleType("distribution");
    public static readonly MoiType Trie = new SimpleType("trie");
    public static readonly MoiType Matrix = new SimpleType("matrix");
    public static readonly MoiType String = new SimpleType("string");
    public static readonly MoiType Void = new SimpleType("void");

    // Stands for "not known yet": null is Unknown?, and [] is Unknown[]
    public static readonly MoiType Unknown = new SimpleType("unknown");
    public static readonly MoiType Null = new OptionalType(Unknown);

    // From the narrowest to the widest
    private static readonly MoiType[] Numbers = [Int, Rational, Double, Complex];

    public static MoiType From(TypeNode node) => node switch
    {
        NamedType type => new SimpleType(type.Name),
        ClassTypeNode type => new ClassType(type.Name),
        ListType type => new ArrayType(From(type.Element)),
        NullableType type => new OptionalType(From(type.Inner)),
        GenericType { Name: "map" } type => new MapType(From(type.Arguments[0]), From(type.Arguments[1])),
        GenericType type => new CollectionType(type.Name, From(type.Arguments[0])),
        _ => throw new ArgumentException($"Unknown type {node.GetType().Name}")
    };

    public bool IsNumber => Array.IndexOf(Numbers, this) >= 0;
    public bool IsSymbolic => this == Expr || this == Symbol;

    /// <summary>True for numbers that can be compared with &lt; and &gt;.</summary>
    public bool IsRealNumber => IsNumber && this != Complex;

    /// <summary>True for values that can be sorted.</summary>
    public bool IsOrdered => IsRealNumber || this == String || this == Date || this == Unknown;

    /// <summary>True for values that can be in a set or be the key of a map: they have an order and never change.</summary>
    public bool IsKey => IsOrdered || this == Bool || this == Lukamoi || this == Point;

    /// <summary>True for values that a priority queue can order. Lists are compared like words in a dictionary.</summary>
    public bool HasPriority => IsOrdered || this is ArrayType { Element.HasPriority: true };

    public bool HasUnknown => this switch
    {
        ArrayType type => type.Element.HasUnknown,
        OptionalType type => type.Inner.HasUnknown,
        CollectionType type => type.Element.HasUnknown,
        MapType type => type.Key.HasUnknown || type.Value.HasUnknown,
        _ => this == Unknown
    };

    /// <summary>True if a value of this type can be used where the target type is expected.</summary>
    public bool ConvertsTo(MoiType target)
    {
        if (this == target || this == Unknown) return true;

        if (target is OptionalType optional)
        {
            return this is OptionalType own ? own.Inner.ConvertsTo(optional.Inner) : ConvertsTo(optional.Inner);
        }
        if (target == Expr) return IsNumber || this == Symbol;
        if (target == Lukamoi) return this == Bool;
        if (target == Formula) return this == Bool || this == Symbol;

        // A matrix is a copy of the list, so nothing is shared
        if (target == Matrix && this is ArrayType { Element: ArrayType { Element: var element } }) return element.IsNumber || element.IsSymbolic || element == Unknown;
        if (IsNumber && target.IsNumber) return Array.IndexOf(Numbers, this) <= Array.IndexOf(Numbers, target);

        // Lists are shared, so an int[] is not a double[]: someone could store 2.5 in it.
        // The same goes for the other collections.
        return this is ArrayType or CollectionType or MapType && Completes(target);
    }

    // [] fits any list, and [[], []] fits any list of lists
    private bool Completes(MoiType target) => (this, target) switch
    {
        (ArrayType own, ArrayType other) => own.Element.Completes(other.Element),
        (OptionalType own, OptionalType other) => own.Inner.Completes(other.Inner),
        (CollectionType own, CollectionType other) => own.Kind == other.Kind && own.Element.Completes(other.Element),
        (MapType own, MapType other) => own.Key.Completes(other.Key) && own.Value.Completes(other.Value),
        _ => this == target || this == Unknown
    };

    /// <summary>The narrowest type that fits both, or null if there is none.</summary>
    public static MoiType? Common(MoiType a, MoiType b)
    {
        if (a.ConvertsTo(b)) return b;
        if (b.ConvertsTo(a)) return a;
        if (a is OptionalType || b is OptionalType)
        {
            return Common(a.WithoutNull, b.WithoutNull) is { } inner ? new OptionalType(inner) : null;
        }
        return (a.IsNumber || a.IsSymbolic) && (b.IsNumber || b.IsSymbolic) ? Expr : null;
    }

    public MoiType WithNull => this is OptionalType ? this : new OptionalType(this);
    public MoiType WithoutNull => this is OptionalType optional ? optional.Inner : this;
}

public sealed record SimpleType(string Name) : MoiType
{
    public override string ToString() => Name;
}

public sealed record ArrayType(MoiType Element) : MoiType
{
    public override string ToString() => Element == Unknown ? "an empty list" : $"{Element}[]";
}

public sealed record OptionalType(MoiType Inner) : MoiType
{
    public override string ToString() => Inner == Unknown ? "null" : $"{Inner}?";
}

/// <summary>The kind is stack, queue, priorityQueue, set, segmentTree or fenwickTree.</summary>
public sealed record CollectionType(string Kind, MoiType Element) : MoiType
{
    public override string ToString() => Element == Unknown ? $"an empty {Kind}" : $"{Kind}<{Element}>";
}

public sealed record MapType(MoiType Key, MoiType Value) : MoiType
{
    public override string ToString() => Key == Unknown ? "an empty map" : $"map<{Key}, {Value}>";
}

public sealed record ClassType(string Name) : MoiType
{
    public override string ToString() => Name;
}
