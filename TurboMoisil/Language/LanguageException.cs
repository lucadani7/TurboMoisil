namespace TurboMoisil.Language;

/// <summary>An error in the user's program, with the place where it was found.</summary>
public sealed class LanguageException(string message, int line, int column) : Exception(message)
{
    public int Line { get; } = line;
    public int Column { get; } = column;
}
