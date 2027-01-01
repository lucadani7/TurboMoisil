using System.Diagnostics;
using System.Numerics;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.SecondLook;

/// <summary>
/// A program can run without any error and still give other results than those expected. After it ends, this calls its functions once more,
/// with values close to those from main, and keeps the results that may surprise somebody. It never tells that something is wrong,
/// because only the author knows what was wanted.
/// </summary>
public sealed class OtherValues
{
    private const int MaxLines = 3; // for each function
    private const int MaxFunctions = 3;
    private const int MaxLength = 6; // of a list, so that a line is easy to read
    private const int ShortLength = 4;
    private const double FastSeconds = 0.05;

    /// <summary>What a call did. The value is null after an error.</summary>
    private sealed record Outcome(string Text, object? Value, bool IsError);

    private readonly CheckedProgram _program;
    private readonly List<List<string>> _found = []; // for each function
    private readonly Lock _lock = new();
    private string? _running; // the call that did not end yet

    private OtherValues(CheckedProgram program) => _program = program;

    /// <summary>The calls worth seeing, one on each line, like second([5, 10, 7]) gives 5.</summary>
    /// <param name="program">The program that ended.</param>
    /// <param name="notes">The calls that it made.</param>
    /// <param name="limit">How long all of it may take.</param>
    /// <param name="stackSize">For the functions of the program.</param>
    public static List<string> Find(CheckedProgram program, CallNotes notes, TimeSpan limit, int stackSize)
    {
        var values = new OtherValues(program);
        // A function that never ends stays in the background, and is stopped together with this program
        var thread = new Thread(() => values.Look(notes), stackSize) { IsBackground = true };
        thread.Start();
        var isFinished = thread.Join(limit);
        lock (values._lock)
        {
            if (!isFinished && values._running is { } call && values._found.Count > 0) values._found[^1].Add($"{call} does not end after {FormattableString.Invariant($"{limit.TotalSeconds:0.##}")} s");
            return [.. values._found.Where(lines => lines.Count > 0).Take(MaxFunctions).SelectMany(lines => lines.TakeLast(MaxLines))];
        }
    }

    private void Look(CallNotes notes)
    {
        LookAtFunctions(notes);
        if (notes.Typed is not { } typed) return;
        lock (_lock) _found.Add([]);
        new OtherData(_program, typed, Add, SetRunning).Look();

        void Add(string line)
        {
            lock (_lock) _found[^1].Add(line);
        }

        void SetRunning(string? run)
        {
            lock (_lock) _running = run;
        }
    }

    private void LookAtFunctions(CallNotes notes)
    {
        try
        {
            var runner = Interpreter.PrepareAgain(_program);
            foreach (var note in notes.All)
            {
                lock (_lock) _found.Add([]);
                Look(note, runner);
            }
        }
        catch (Exception error) when (error is LanguageException or RuntimeException)
        {
            // The constants of the program cannot be calculated without its data, so there is nothing to show
        }
    }

    private void Look(CallNotes.Note note, Interpreter.Again runner)
    {
        var isFast = false; // if the usual call is slow too, the time of another says nothing
        var clock = Stopwatch.StartNew();
        var (first, second) = (Call(note.Arguments), Call(note.Arguments));
        // It reads something, writes files, or uses random numbers
        if (first is not { IsError: false } || second?.Text != first.Text) return;
        isFast = clock.Elapsed.TotalSeconds < FastSeconds;

        switch (note.Arguments)
        {
            case [List<object?> { Count: > 0 } list]: LookAtList(list); break;
            case [string { Length: > 0 } text] when first.Value is not (null or string):
                ShowDifferent(first, [[text.ToUpperInvariant()], [text.ToLowerInvariant()]]);
                break;
            case var numbers when numbers.All(value => value is BigInteger):
                LookAtNumbers([.. numbers.Cast<BigInteger>()]);
                break;
            default: LookAtOthers(); break;
        }
        return;

        void LookAtList(List<object?> all)
        {
            var (list, normal) = (all, first);
            if (all.Count > MaxLength)
            {
                list = all[..ShortLength];
                if (Call([list]) is not { IsError: false } shorter) return;
                normal = shorter;
            }

            // The same values in another order
            var orders = ShowDifferent(normal, ListChanges.Orders(list).Select(order => (IReadOnlyList<object?>)[order]));
            if (orders && list.Count < all.Count) Insert(list, normal);

            // These matter only for a function that chooses one of the values, like the largest
            if (list.Contains(normal.Value))
            {
                ShowDifferent(normal, [[(List<object?>)[.. list, list.Max(Values.Order)]]]);
                if (Opposite(list) is { } opposite && Call([opposite]) is { IsError: false } other && !opposite.Contains(other.Value)) Show([opposite], other);
            }
            ShowErrors([[(List<object?>)[list[0]]]]);
        }

        void LookAtNumbers(BigInteger[] numbers)
        {
            foreach (var known in KnownFunctions.All)
            {
                if (known.Inputs[0].Length != numbers.Length || first.Value is null || !known.Run(known.Inputs[0]).GetType().Equals(first.Value.GetType())) continue;
                // 2024 is a year, but 7 is not
                if (known.Inputs[0][0] > 1 && numbers[0] < known.Inputs[0][0]) continue;
                var different = new List<(BigInteger[] Input, Outcome Outcome)>();
                foreach (var input in known.Inputs)
                {
                    if (Call([.. input.Cast<object?>()]) is not { } outcome) return;
                    if (!Equals(outcome.Value, known.Run(input))) different.Add((input, outcome));
                    if (different.Count > known.Inputs.Count * (1 - known.Likeness)) break;
                }
                if (different.Count > known.Inputs.Count * (1 - known.Likeness)) continue;
                foreach (var (input, outcome) in different.Take(MaxLines)) Show([.. input.Cast<object?>()], outcome);
                return;
            }
            // Like the largest of three numbers
            if (numbers.Length > 1 && first.Value is BigInteger chosen && numbers.Contains(chosen))
                ShowDifferent(first, ListChanges.Orders([.. numbers.Cast<object?>()]).Select(IReadOnlyList<object?> (order) => order));
            else if (numbers.Length == 1) ShowErrors([[BigInteger.Zero], [BigInteger.One]]);
        }

        // Like a search in a list, for each value from it and for two that are not there
        void LookAtOthers()
        {
            if (note.Arguments is not [List<object?> { Count: > 0 and <= MaxLength } list, BigInteger] || list[0] is not BigInteger) return;
            var numbers = list.Cast<BigInteger>().ToList();
            ShowErrors([.. numbers.Append(numbers.Min() - 1).Append(numbers.Max() + 1).Distinct().Select(IReadOnlyList<object?> (value) => [list, value])]);
        }

        // Each result only once. Tells whether something was shown.
        bool ShowDifferent(Outcome normal, IEnumerable<IReadOnlyList<object?>> all)
        {
            var known = new HashSet<string> { normal.Text };
            foreach (var arguments in all)
            {
                if (known.Count > MaxLines) break;
                if (Call(arguments) is { } outcome && known.Add(outcome.Text)) Show(arguments, outcome);
            }
            return known.Count > 1;
        }

        void ShowErrors(IReadOnlyList<IReadOnlyList<object?>> all)
        {
            foreach (var arguments in all)
            {
                if (Call(arguments) is not { IsError: true } outcome) continue;
                Show(arguments, outcome);
                return;
            }
        }

        void Show(IReadOnlyList<object?> arguments, Outcome outcome)
        {
            lock (_lock)
            {
                if (_found[^1].Count < MaxLines) _found[^1].Add($"{Describe(arguments)} {outcome.Text}");
            }
        }

        // For a shorter list, the first line is the usual result, so that the others can be compared with it
        void Insert(List<object?> list, Outcome normal)
        {
            lock (_lock)
            {
                _found[^1].Insert(0, $"{Describe([list])} {normal.Text}");
                if (_found[^1].Count > MaxLines) _found[^1].RemoveAt(MaxLines);
            }
        }

        string Describe(IReadOnlyList<object?> arguments) => $"{note.Function.Name}({Values.Format(arguments.ToList())[1..^1]})";

        // Null if it does something else than to calculate
        Outcome? Call(IReadOnlyList<object?> arguments)
        {
            List<object?> given = [.. arguments.Select(Builtins.CopyInside)];
            lock (_lock) _running = isFast ? Describe(arguments) : null;
            try
            {
                var result = runner(note.Function.Name, given);
                if (note.Function.ResultType is not NamedType { Name: "void" }) return new Outcome($"gives {Values.Format((List<object?>)[result])[1..^1]}", result, false);
                var changed = given.Find(value => value is List<object?>);
                return changed is null ? null : new Outcome($"makes it {Values.Format(changed)}", null, false);
            }
            catch (LanguageException error)
            {
                return new Outcome($"stops with an error: {error.Message}", null, true);
            }
            catch (NotRepeatableException)
            {
                return null;
            }
            finally
            {
                lock (_lock) _running = null;
            }
        }
    }

    // 3 and 8 become -3 and -8. Null if there are other values than positive numbers.
    private static List<object?>? Opposite(List<object?> list) => list.TrueForAll(value => value is BigInteger { Sign: > 0 } or Rational or double)
        ? list.ConvertAll(object? (value) => value switch { BigInteger n => -n, Rational r => -r, double d => -d, _ => value })
        : null;
}
