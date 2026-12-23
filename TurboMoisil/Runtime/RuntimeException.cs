namespace TurboMoisil.Runtime;

/// <summary>An error in an operation. The interpreter adds the place in the source.</summary>
public sealed class RuntimeException(string message) : Exception(message);
