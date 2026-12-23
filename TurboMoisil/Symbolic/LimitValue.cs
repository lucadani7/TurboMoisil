namespace TurboMoisil.Symbolic;

internal enum LimitKind
{
    Finite,
    Infinity,
    MinusInfinity,

    /// <summary>Goes up and down forever between two numbers, like sin(x).</summary>
    Oscillates,

    /// <summary>Stays between two numbers, but it may have a limit or not.</summary>
    Bounded,

    /// <summary>There is surely no limit.</summary>
    None,

    /// <summary>The rules tried are not enough.</summary>
    Unknown
}

/// <summary>What happens with a function near a point.</summary>
internal sealed record LimitValue(LimitKind Kind, Formula? Value = null)
{
    public static readonly LimitValue Unknown = new(LimitKind.Unknown);
    public static readonly LimitValue None = new(LimitKind.None);
    public static readonly LimitValue Oscillates = new(LimitKind.Oscillates);
    public static readonly LimitValue Bounded = new(LimitKind.Bounded);

    public static LimitValue Of(Formula value) => new(LimitKind.Finite, value);
    public static LimitValue Infinite(int sign) => new(sign > 0 ? LimitKind.Infinity : LimitKind.MinusInfinity);

    public bool IsFinite => Kind == LimitKind.Finite;
    public bool IsInfinite => Kind is LimitKind.Infinity or LimitKind.MinusInfinity;
    public bool IsZero => Value is not null && Simplifier.IsZero(Value) == true;

    /// <summary>The limit exists, as a number or as an infinity.</summary>
    public bool IsKnown => IsFinite || IsInfinite;

    /// <summary>For a limit that exists.</summary>
    public Formula ToFormula() => Kind switch
    {
        LimitKind.Finite => Value!,
        LimitKind.Infinity => Constant.Infinity,
        LimitKind.MinusInfinity => Algebra.Negate(Constant.Infinity),
        _ => throw new InvalidOperationException("There is no limit")
    };

    public bool IsSameAs(LimitValue other)
    {
        if (Kind != other.Kind) return false;
        if (!IsFinite || Value!.Equals(other.Value)) return true;

        // 4**(3/ln(4)) and e**3 are the same number, but the difference cannot be written as 0
        var difference = Algebra.Subtract(Value!, other.Value!);
        return Simplifier.IsZero(difference) ?? !difference.HasSymbols && Evaluator.Sign(difference) is null or 0;
    }

    public override string ToString() => IsKnown ? ToFormula().ToString() : Kind.ToString();
}
