namespace TurboMoisil.Runtime;

/// <summary>
/// What one call of a function remembers. Each variable has its own place, found before the function runs.
/// The variables of the type int are separate from the others.
/// </summary>
public sealed class Frame(int variables, int integers, MoiObject? self)
{
    public object?[] Variables { get; } = variables == 0 ? [] : new object?[variables];
    public Integer[] Integers { get; } = integers == 0 ? [] : new Integer[integers];

    /// <summary>In a function of a class, the object it was called on.</summary>
    public MoiObject? Self { get; } = self;

    public object? Result { get; set; }

    /// <summary>The result of a function that returns an int.</summary>
    public Integer IntegerResult { get; set; }
}
