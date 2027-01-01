namespace TurboMoisil.SecondLook;

/// <summary>Remembers what somebody types while a program runs, and the questions that were answered.</summary>
public sealed class TypedData(TextReader reader) : TextReader
{
    private readonly List<string> _lines = [];
    private readonly List<string> _questions = [];

    public IReadOnlyList<string> Lines => _lines;
    public IReadOnlyList<string> Questions => _questions;

    /// <summary>Whether something was asked for after the end.</summary>
    public bool IsOver { get; private set; }

    public void Ask(string question) => _questions.Add(question);

    public override string? ReadLine()
    {
        var line = reader.ReadLine();
        if (line is null) IsOver = true;
        else _lines.Add(line);
        return line;
    }
}
