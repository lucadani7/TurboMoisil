using System.Text;

namespace TurboMoisil.Language;

/// <summary>Shows an error with its line from the program, and with the calls that led to it.</summary>
public static class ErrorReport
{
    public static string Describe(LanguageException error, string source)
    {
        var text = new StringBuilder(Messages.AtPosition(error.Line, error.Column, error.Message));
        var lines = source.ReplaceLineEndings("\n").Split('\n');
        var width = error.Line.ToString().Length;
        if (error.Earlier is { } earlier && earlier.Line != error.Line) ShowLine(earlier.Line, earlier.Column);
        ShowLine(error.Line, error.Column);
        foreach (var (caller, place) in error.Calls) text.Append($"\n  {Messages.CalledFrom(caller, place)}");
        if (error.OtherCalls > 0) text.Append($"\n  {Messages.OtherCalls(error.OtherCalls)}");
        return text.ToString();

        void ShowLine(int place, int column)
        {
            if (place < 1 || place > lines.Length || lines[place - 1].Trim() == "") return;
            var line = lines[place - 1].TrimEnd();
            var before = line[..Math.Clamp(column - 1, 0, line.Length)];

            // Tabs stay tabs, so that the arrow is under the right letter
            var spaces = string.Concat(before.Select(letter => letter == '\t' ? '\t' : ' '));
            text.Append($"\n  {place.ToString().PadLeft(width)} | {line}\n  {new string(' ', width)} | {spaces}^");
        }
    }
}
