using System.Text;

namespace TurboMoisil.Language;

/// <summary>Shows an error with its line from the program, and with the calls that led to it.</summary>
public static class ErrorReport
{
    public static string Describe(LanguageException error, string source)
    {
        var text = new StringBuilder(Messages.AtPosition(error.Line, error.Column, error.Message));
        var lines = source.ReplaceLineEndings("\n").Split('\n');
        if (error.Line >= 1 && error.Line <= lines.Length && lines[error.Line - 1].Trim() != "")
        {
            var line = lines[error.Line - 1].TrimEnd();
            var before = line[..Math.Clamp(error.Column - 1, 0, line.Length)];

            // Tabs stay tabs, so that the arrow is under the right letter
            var spaces = string.Concat(before.Select(letter => letter == '\t' ? '\t' : ' '));
            var number = error.Line.ToString();
            text.Append($"\n  {number} | {line}\n  {new string(' ', number.Length)} | {spaces}^");
        }
        foreach (var (caller, place) in error.Calls) text.Append($"\n  {Messages.CalledFrom(caller, place)}");
        if (error.OtherCalls > 0) text.Append($"\n  {Messages.OtherCalls(error.OtherCalls)}");
        return text.ToString();
    }
}
