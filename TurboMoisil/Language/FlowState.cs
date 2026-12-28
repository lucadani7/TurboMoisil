using System.Collections.Immutable;

namespace TurboMoisil.Language;

/// <summary>A declared variable. Two variables with the same name are still different.</summary>
public sealed class Variable(string name, MoiType type)
{
    public string Name { get; } = name;
    public MoiType Type { get; } = type;

    /// <summary>A field can be changed by any function of the class, so a null check on it proves nothing later.</summary>
    public bool IsField { get; init; }

    /// <summary>A constant keeps its first value, and nothing in it can change.</summary>
    public bool IsConstant { get; init; }

    /// <summary>Its declaration is wrong, so its type is not known.</summary>
    public bool IsBroken { get; init; }

    /// <summary>Where it is declared, or 0 if it does not matter whether it is used.</summary>
    public int Line { get; init; }
    public int Column { get; init; }
    public bool IsUsed { get; set; }

    /// <summary>For symbol y(t) it is t, and for other variables it is null.</summary>
    public string? Argument { get; init; }
}

/// <summary>What is known about variables at one point of a function.</summary>
/// <param name="Assigned">Variables that surely have a value.</param>
/// <param name="NotNull">Variables of a nullable type that surely are not null.</param>
/// <param name="IsReachable">False after return, break or continue.</param>
public sealed record FlowState(ImmutableHashSet<Variable> Assigned, ImmutableHashSet<Variable> NotNull, bool IsReachable)
{
    public static readonly FlowState Start = new([], [], true);
    public static readonly FlowState Unreachable = new([], [], false);

    public bool HasValue(Variable variable) => !IsReachable || Assigned.Contains(variable);
    public bool IsNotNull(Variable variable) => !IsReachable || NotNull.Contains(variable);

    public FlowState Assign(Variable variable, bool notNull) => this with
    {
        Assigned = Assigned.Add(variable),
        NotNull = notNull && !variable.IsField ? NotNull.Add(variable) : NotNull.Remove(variable)
    };

    public FlowState WithNotNull(Variable variable) => variable.IsField ? this : this with { NotNull = NotNull.Add(variable) };

    /// <summary>Drops the null checks of variables that a loop changes.</summary>
    public FlowState ForgetNullChecks(IReadOnlySet<string> names) => this with
    {
        NotNull = NotNull.Except(NotNull.Where(variable => names.Contains(variable.Name)))
    };

    /// <summary>What is known when the program can arrive from either state.</summary>
    public FlowState Join(FlowState other)
    {
        if (!IsReachable) return other;
        return !other.IsReachable ? this : new FlowState(Assigned.Intersect(other.Assigned), NotNull.Intersect(other.NotNull), true);
    }
}
