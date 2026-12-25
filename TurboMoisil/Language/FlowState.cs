using System.Collections.Immutable;

namespace TurboMoisil.Language;

/// <summary>A declared variable. Two variables with the same name are still different.</summary>
public sealed class Variable(string name, MoiType type)
{
    public string Name { get; } = name;
    public MoiType Type { get; } = type;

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
        NotNull = notNull ? NotNull.Add(variable) : NotNull.Remove(variable)
    };

    public FlowState WithNotNull(Variable variable) => this with { NotNull = NotNull.Add(variable) };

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
