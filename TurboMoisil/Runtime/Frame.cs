namespace TurboMoisil.Runtime;

/// <summary>What one call of a function remembers. Each variable has its own place, found before the function runs.</summary>
public sealed class Frame(int size, MoiObject? self)
{
    public object?[] Variables { get; } = new object?[size];

    /// <summary>In a function of a class, the object it was called on.</summary>
    public MoiObject? Self { get; } = self;

    public object? Result { get; set; }
}
