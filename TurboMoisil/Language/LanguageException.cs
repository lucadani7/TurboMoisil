namespace TurboMoisil.Language;

/// <summary>An error in the user's program, with the place where it was found.</summary>
public sealed class LanguageException(string message, int line, int column) : Exception(message)
{
    public int Line { get; } = line;
    public int Column { get; } = column;

    /// <summary>An earlier place that the error is about too, as the first of two cases with the same value.</summary>
    public (int Line, int Column)? Earlier { get; init; }

    private const int MaxCalls = 5;
    private readonly List<(string Caller, int Line)> _calls = [];

    /// <summary>How the program got to the error: the function that made each call and the line of the call, from the last one to main.</summary>
    public IReadOnlyList<(string Caller, int Line)> Calls => _calls;

    /// <summary>In a deep recursion, only the last calls are kept, and the others are counted.</summary>
    public int OtherCalls { get; private set; }

    public void AddCall(string caller, int line)
    {
        if (_calls.Count < MaxCalls) _calls.Add((caller, line));
        else OtherCalls++;
    }
}
