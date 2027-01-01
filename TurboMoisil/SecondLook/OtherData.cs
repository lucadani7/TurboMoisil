using System.Diagnostics;
using System.Numerics;
using System.Text.RegularExpressions;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.SecondLook;

/// <summary>Runs a whole program once more, as if something else had been typed. So a program with everything in main can be looked at too.</summary>
/// <param name="program">The program that ended.</param>
/// <param name="typed">What was typed.</param>
/// <param name="show">Receives a line worth seeing.</param>
/// <param name="startRun">Receives the name of each run before it starts, for the case that it never ends.</param>
public sealed partial class OtherData(CheckedProgram program, TypedData typed, Action<string> show, Action<string?> startRun)
{
    private const int MaxLines = 3;
    private const int MaxLetters = 100;
    private const int MaxPrinted = 100_000;
    private const double FastSeconds = 0.05;

    private sealed class PrintsTooMuchException : Exception;

    private sealed record Outcome(List<string> Lines, string? Error)
    {
        /// <summary>The text without its numbers. If it is the same for other data, the program did what it usually does.</summary>
        public string Shape => Number().Replace(string.Join("\n", Lines), "#");

        /// <summary>The last number printed, which is most often the result.</summary>
        public BigInteger? Result => Lines.Count > 0 && Number().Matches(Lines[^1]) is { Count: > 0 } numbers && BigInteger.TryParse(numbers[^1].Value, out var value) ? value : null;
    }

    private bool _isFast;
    private int _shown;

    public void Look()
    {
        if (typed.Lines.Count == 0 || !TryRead(out var numbers)) return;
        var clock = Stopwatch.StartNew();
        // If the two are not the same, it uses random numbers
        if (Run(numbers) is not { Error: null } usual || Run(numbers) is not { } again || !usual.Lines.SequenceEqual(again.Lines)) return;
        _isFast = clock.Elapsed.TotalSeconds < FastSeconds;

        if (numbers.Count == 1) LookAtNumber(numbers[0], usual);
        else if (FindList(numbers) is { } start) LookAtList(numbers[..start], numbers[start..], usual);
        else ShowErrors(numbers.Select((_, i) => (List<BigInteger>)[.. numbers[..i], 0, .. numbers[(i + 1)..]]));
    }

    private void LookAtNumber(BigInteger number, Outcome usual)
    {
        if (CompareWithKnown(number)) return;

        // A negative number is most often a mistake of the one who types. If the program answers as for any other, its author may not have thought of it.
        if (number.Sign > 0 && Run([-number]) is { } negative && (negative.Error is not null || negative.Shape == usual.Shape)) Show([-number], negative, usual);
        ShowErrors([[0], [1]]);
    }

    // For example, a program that tells whether a number is prime prints one of two texts, or one that calculates a factorial prints a number
    private bool CompareWithKnown(BigInteger number)
    {
        foreach (var known in KnownFunctions.All.Where(known => known.Inputs[0].Length == 1 && (known.Inputs[0][0] <= 1 || number >= known.Inputs[0][0])))
        {
            var outcomes = new List<(BigInteger Input, Outcome Outcome, object Right)>();
            foreach (var input in known.Inputs)
            {
                if (Run([input[0]]) is not { } outcome) return false;
                outcomes.Add((input[0], outcome, known.Run(input)));
            }
            var different = outcomes[0].Right is bool ? FindOtherAnswers(outcomes) : outcomes.FindAll(item => !Equals(item.Outcome.Result, item.Right));
            if (different.Count == 0 || different.Count > outcomes.Count * (1 - known.Likeness)) continue;
            foreach (var (input, outcome, _) in different.Take(MaxLines)) Show([input], outcome, null);
            return true;
        }
        return false;
    }

    // The most frequent text for yes and the one for no show what the program means
    private static List<(BigInteger, Outcome, object)> FindOtherAnswers(List<(BigInteger Input, Outcome Outcome, object Right)> outcomes)
    {
        var texts = outcomes.GroupBy(item => (bool)item.Right).ToDictionary(group => group.Key, group => group.CountBy(item => item.Outcome.Shape).MaxBy(pair => pair.Value).Key);
        return texts.Count < 2 || texts[true] == texts[false] ? outcomes : outcomes.FindAll(item => item.Outcome.Shape != texts[(bool)item.Right]);
    }

    private void LookAtList(List<BigInteger> before, List<BigInteger> list, Outcome usual)
    {
        var known = new HashSet<string> { string.Join("\n", usual.Lines) };
        foreach (var order in ListChanges.Orders([.. list.Cast<object?>()]))
        {
            if (known.Count > MaxLines) return;
            List<BigInteger> data = [.. before, .. order.Cast<BigInteger>()];
            if (Run(data) is { } outcome && known.Add(outcome.Error ?? string.Join("\n", outcome.Lines))) Show(data, outcome, usual);
        }

        // These matter only for a program that chooses one of the numbers, like the largest
        if (usual.Result is not { } chosen || !list.Contains(chosen)) return;
        if (before.Count == 0 || before is [var count] && count == list.Count)
        {
            List<BigInteger> data = [.. before.Select(size => size + 1), .. list, list.Max()];
            if (Run(data) is { } repeated && (repeated.Error is not null || repeated.Result != chosen)) Show(data, repeated, usual);
        }
        if (!list.TrueForAll(number => number.Sign > 0)) return;
        List<BigInteger> opposite = [.. before, .. list.Select(number => -number)];
        if (Run(opposite) is { Error: null, Result: { } result } other && !opposite.Contains(result)) Show(opposite, other, usual);
    }

    private void ShowErrors(IEnumerable<List<BigInteger>> all)
    {
        foreach (var data in all)
        {
            if (Run(data) is not { Error: not null } outcome) continue;
            Show(data, outcome, null);
            return;
        }
    }

    private void Show(List<BigInteger> data, Outcome outcome, Outcome? usual)
    {
        if (_shown == MaxLines) return;
        var text = outcome.Error is { } error ? $"stops with an error: {error}"
            : outcome.Lines.Where((line, i) => line != "" && (usual is null || i >= usual.Lines.Count || usual.Lines[i] != line)).LastOrDefault() ?? outcome.Lines.LastOrDefault();
        if (text is null) return;
        _shown++;
        show($"{Describe(data)}: {(text.Length <= MaxLetters ? text : text[..MaxLetters] + "...")}");
    }

    // With the question of the program, if there was only one: n = -3
    private string Describe(List<BigInteger> data) => data.Count == 1 && typed.Questions is [var question] && question.Trim() != ""
        ? $"{question.TrimEnd()} {data[0]}"
        : $"with {string.Join(" ", data)}";

    // Null if it does more than to read, to calculate and to print, or if it needs more data than what was typed
    private Outcome? Run(List<BigInteger> numbers)
    {
        var data = new TypedData(new StringReader(Write(numbers)));
        var lines = new List<string>();
        startRun(_isFast ? Describe(numbers) : null);
        try
        {
            Interpreter.RunAgain(program, new InputReader(data), Print);
            return new Outcome(lines, null);
        }
        catch (LanguageException error)
        {
            return data.IsOver ? null : new Outcome(lines, error.Message);
        }
        catch (PrintsTooMuchException)
        {
            return new Outcome([], $"it prints more than {MaxPrinted} lines");
        }
        catch (NotRepeatableException)
        {
            return null;
        }
        finally
        {
            startRun(null);
        }

        void Print(string line)
        {
            if (lines.Count == MaxPrinted) throw new PrintsTooMuchException();
            lines.Add(line);
        }
    }

    // On the same number of lines as they were typed, and the last line takes the rest, because a program can read a whole line
    private string Write(List<BigInteger> numbers)
    {
        var (text, next) = (new List<string>(), 0);
        foreach (var line in typed.Lines)
        {
            var count = text.Count == typed.Lines.Count - 1 ? numbers.Count - next : Math.Min(CountWords(line), numbers.Count - next);
            text.Add(string.Join(' ', numbers.GetRange(next, count)));
            next += count;
        }
        return string.Join("\n", text);
    }

    private static int CountWords(string line) => line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;

    private bool TryRead(out List<BigInteger> numbers)
    {
        numbers = [];
        foreach (var word in typed.Lines.SelectMany(line => line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)))
        {
            if (!BigInteger.TryParse(word, out var number)) return false;
            numbers.Add(number);
        }
        return numbers.Count > 0;
    }

    // Where a list starts: after its length, or from the beginning if all of it is on one line. Null if the numbers do not look like a list.
    private int? FindList(List<BigInteger> numbers)
    {
        if (numbers.Count > 2 && numbers[0] == numbers.Count - 1) return 1;
        return numbers.Count > 2 && typed.Lines.Count(line => line.Trim() != "") == 1 ? 0 : null;
    }

    [GeneratedRegex(@"-?\d+")]
    private static partial Regex Number();
}
