using System.Numerics;
using TurboMoisil.Language;
using TurboMoisil.SecondLook;

namespace TurboMoisil.Runtime;

// Calling the functions of a program after it ended, to see what they do for other values
public sealed partial class Interpreter
{
    /// <summary>Calls a function. The lists from the arguments can be changed by it. What it prints is not shown.</summary>
    public delegate object? Again(string function, IReadOnlyList<object?> arguments);

    // Built-in functions that do more than to calculate
    private static readonly HashSet<string> NotRepeatable =
    [
        "random", "randomFrom", "randomSeed", "shuffle", "geneticSearch", "timeInSeconds", "today", "calendar", "clearScreen", "readDocs",
        "readKey", "readFrom", "readLines", "fileExists", "printTo"
    ];

    // Only the whole program can read again, from its own data
    private static readonly HashSet<string> Reading = ["readInt", "readRational", "readDouble", "readWord", "readLine", "readInts", "hasInput"];

    private bool _isAgain;
    private bool _hasData;
    private CallNotes? _notes; // of the calls from main

    public static Again PrepareAgain(CheckedProgram program)
    {
        var interpreter = new Interpreter(program, _ => { }, (_, _) => { }, InputReader.Empty, () => "", () => { }, ProgramFiles.None) { _isAgain = true };
        try
        {
            interpreter.CreateConstants();
        }
        catch (NotRepeatableException)
        {
            return (_, _) => throw new NotRepeatableException();
        }
        return interpreter.CallAgain;
    }

    /// <summary>Runs the whole program with other data.</summary>
    public static void RunAgain(CheckedProgram program, InputReader input, Action<string> print)
    {
        var interpreter = new Interpreter(program, print, (_, _) => { }, input, () => "", () => { }, ProgramFiles.None) { _isAgain = true, _hasData = true };
        interpreter.CreateConstants();
        interpreter.CallAgain("main", []);
    }

    private bool CanRepeat(string function) => !_isAgain || !NotRepeatable.Contains(function) && (_hasData || !Reading.Contains(function));

    private object? CallAgain(string name, IReadOnlyList<object?> arguments)
    {
        var function = _functions[name];
        Prepare(function);
        var frame = NewFrame(function, null);
        foreach (var ((isInteger, index), argument) in function.Parameters.Zip(arguments))
        {
            if (isInteger) frame.Integers[index] = Integer.From((BigInteger)argument!);
            else frame.Variables[index] = argument;
        }
        try
        {
            Run(function, frame);
        }
        catch (BranchFailedException)
        {
            throw new NotRepeatableException(); // it is made to be used inside a search
        }
        return function.ReturnsInteger ? frame.IntegerResult.ToObject() : frame.Result;
    }

    private void Note(PreparedFunction function, Frame inside)
    {
        if (!_notes!.Wants(function.Node)) return;
        _notes.Add(function.Node, [.. function.Parameters.Select(place => place.IsInteger ? inside.Integers[place.Index].ToObject() : Builtins.CopyInside(inside.Variables[place.Index]))]);
    }
}
