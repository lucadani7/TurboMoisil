namespace TurboMoisil.SecondLook;

/// <summary>A function does more than to calculate: it uses random numbers, the time, files or data. So it cannot be called once more.</summary>
public sealed class NotRepeatableException : Exception;
