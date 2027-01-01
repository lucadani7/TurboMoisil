using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using System.Runtime.CompilerServices;
using TurboMoisil.Algorithms;
using TurboMoisil.Language;
using TurboMoisil.SecondLook;

namespace TurboMoisil.Runtime;

/// <summary>
/// Runs a checked program. Before a function runs for the first time, its syntax tree is turned into C# functions
/// that already know the places of the variables, so nothing is searched by name again.
/// </summary>
public sealed partial class Interpreter
{
    // What a statement asks the code around it to do
    private enum Signal { None, Break, Continue, Return, Success, Failure }

    private delegate Signal Step(Frame frame);
    private delegate object? Value(Frame frame);
    private delegate bool Test(Frame frame);

    /// <summary>A value for a parameter. Integer is null if the value comes as an object.</summary>
    private readonly record struct Argument(Value Value, IntegerValue? Integer);

    /// <summary>A function of the program. The body is prepared at its first call.</summary>
    private sealed class PreparedFunction(FunctionNode node)
    {
        public FunctionNode Node { get; } = node;
        public Step? Body { get; set; }
        public VariablePlace[] Parameters { get; set; } = [];
        public int VariableCount { get; set; }
        public int IntegerCount { get; set; }
        public bool ReturnsInteger { get; } = MoiType.From(node.ResultType) == MoiType.Int;
    }

    /// <summary>Where a variable is in a frame.</summary>
    private readonly record struct VariablePlace(bool IsInteger, int Index);

    private static bool LeavesLoops(Signal signal) => signal is Signal.Return or Signal.Success or Signal.Failure;

    private readonly CheckedProgram _program;
    private readonly Dictionary<string, PreparedFunction> _functions;
    private readonly Dictionary<string, ClassNode> _classes;
    private readonly Dictionary<string, Dictionary<string, PreparedFunction>> _classFunctions; // for the name of each class
    private readonly Action<string> _print;
    private readonly Action<string, string> _onStep;
    private readonly InputReader _firstInput; // the keyboard, or the file from the command
    private readonly ProgramFiles _files;
    private InputReader _input;
    private readonly Func<string> _openDocumentation;
    private readonly Action _clearScreen;
    private readonly Dictionary<string, object?> _constants = []; // those outside functions
    private readonly ConstantContents _constantContents = new();
    private readonly RandomNumbers _random = new();
    private bool _showSteps;
    private ChoiceSearch? _search; // the innermost one that is running

    // The places of the variables of the function that is being prepared. Visible names are unique, so the last variable with a name is the right one.
    private Dictionary<string, VariablePlace> _places = [];
    private int _variableCount;
    private int _integerCount;
    private string _prepared = ""; // the name of that function
    private bool _returnsInteger; // whether that function returns an int

    private Interpreter(CheckedProgram program, Action<string> print, Action<string, string> onStep, InputReader input, Func<string> openDocumentation, Action clearScreen, ProgramFiles files)
    {
        _program = program;
        _functions = program.Program.Functions.ToDictionary(function => function.Name, function => new PreparedFunction(function));
        _classes = program.Program.Classes.ToDictionary(type => type.Name);
        _classFunctions = program.Program.Classes.ToDictionary(
            type => type.Name,
            type => type.Functions.ToDictionary(function => function.Name, function => new PreparedFunction(function)));
        _print = print;
        _onStep = onStep;
        _firstInput = input;
        _files = files;
        ReadFrom(input);
        _openDocumentation = openDocumentation;
        _clearScreen = clearScreen;
    }

    /// <summary>
    /// Runs main. Print receives each line of output, and onStep receives the name of an algorithm
    /// and what it does, after showSteps(). Without an input, the program has no data to read.
    /// OpenDocumentation is what readDocs() does, and returns what to print. ClearScreen does nothing if it is missing.
    /// </summary>
    public static void Run(
        CheckedProgram program, Action<string> print, Action<string, string> onStep,
        InputReader? input = null, Func<string>? openDocumentation = null, Action? clearScreen = null, ProgramFiles? files = null, CallNotes? notes = null)
    {
        var interpreter = new Interpreter(program, print, onStep, input ?? InputReader.Empty, openDocumentation ?? Documentation.Open, clearScreen ?? (() => { }), files ?? ProgramFiles.None) { _notes = notes };
        interpreter.CreateConstants();
        var main = interpreter._functions["main"];
        interpreter.Prepare(main);
        Run(main, NewFrame(main, null));
    }

    private void CreateConstants()
    {
        foreach (var constant in _program.Program.Constants)
        {
            StartPreparing($"the constant {constant.Name}");
            var value = PrepareConstant(constant);
            _constants[constant.Name] = value(new Frame(_variableCount, _integerCount, null));
        }
    }

    private Value PrepareConstant(VariableStmt constant)
    {
        var value = PrepareValue(constant.Value!);
        return frame =>
        {
            // A copy, so that const int[] w = v; does not stop the changes of v
            var result = Builtins.CopyInside(value(frame));
            _constantContents.Add(constant.Name, result);
            return result;
        };
    }

    // ---------- Functions ----------

    private void Prepare(PreparedFunction function)
    {
        if (function.Body is not null) return;
        StartPreparing(function.Node.Name);
        _returnsInteger = function.ReturnsInteger;
        function.Parameters = [.. function.Node.Parameters.Select(parameter => Declare(parameter.Name, parameter))];
        function.Body = PrepareBlock(function.Node.Body);
        (function.VariableCount, function.IntegerCount) = (_variableCount, _integerCount);
    }

    private void StartPreparing(string name)
    {
        _places = [];
        (_variableCount, _integerCount) = (0, 0);
        _prepared = name;
    }

    private static Frame NewFrame(PreparedFunction function, MoiObject? self) => new(function.VariableCount, function.IntegerCount, self);

    // A new variable. A name can appear again after its block ends, and then it can have another type.
    private VariablePlace Declare(string name, object declaration)
    {
        var isInteger = _program.IntegerNames.Contains(declaration);
        if (_places.TryGetValue(name, out var known) && known.IsInteger == isInteger) return known;
        return _places[name] = new VariablePlace(isInteger, isInteger ? _integerCount++ : _variableCount++);
    }

    // The result is in the frame that is returned
    private Frame Call(PreparedFunction function, Argument[] arguments, Frame frame, MoiObject? self, Expr call, string caller, Action<PreparedFunction, Frame>? note = null)
    {
        Prepare(function);
        var inside = NewFrame(function, self);
        for (var i = 0; i < arguments.Length; i++)
        {
            var ((isInteger, index), argument) = (function.Parameters[i], arguments[i]);
            if (!isInteger) inside.Variables[index] = argument.Value(frame);
            else inside.Integers[index] = argument.Integer is { } integer ? integer(frame) : Integer.From(argument.Value(frame));
        }
        try
        {
            if (!RuntimeHelpers.TryEnsureSufficientExecutionStack()) throw new LanguageException(Messages.TooManyCalls, call.Line, call.Column);
            note?.Invoke(function, inside);
            Run(function, inside);
            return inside;
        }
        catch (LanguageException error) when (Remember(error))
        {
            throw; // never reached, because the filter only takes notes
        }

        bool Remember(LanguageException error)
        {
            error.AddCall(caller, call.Line);
            return false;
        }
    }

    private static void Run(PreparedFunction function, Frame frame)
    {
        if (function.Body!(frame) == Signal.Failure) throw new BranchFailedException();
    }

    // The value of a field that was not given. It has its own variables, because it is not a part of the function that creates the object.
    private Value PrepareDefault(ParameterNode field)
    {
        Value? value = null;
        var (variables, integers) = (0, 0);
        return _ =>
        {
            if (!RuntimeHelpers.TryEnsureSufficientExecutionStack()) throw new LanguageException(Messages.TooManyCalls, field.Line, field.Column);
            if (value is null)
            {
                StartPreparing($"the field {field.Name}");
                value = PrepareValue(field.Default!);
                (variables, integers) = (_variableCount, _integerCount);
            }
            return value(new Frame(variables, integers, null));
        };
    }

    // For print and concat, which know only the object
    private string TextOf(MoiObject item)
    {
        var function = _classFunctions[item.Type.Name][item.Type.Text!.Name];
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack()) throw new LanguageException(Messages.TooManyCalls, function.Node.Line, function.Node.Column);
        Prepare(function);
        var frame = NewFrame(function, item);
        Run(function, frame);
        return (string)frame.Result!;
    }

    // ---------- Input and output ----------

    // Inside a search, only a branch with success is shown
    private void Show(params IReadOnlyList<Action> output)
    {
        if (_search is not null) _search.Output.AddRange(output);
        else foreach (var action in output) action();
    }

    private void OpenCalendar(object?[] arguments)
    {
        if (_search is not null) throw new RuntimeException(Messages.NoReadingInSearch);
        var today = Date.Today();
        var start = arguments is [BigInteger year, BigInteger month] ? new Date(year, month, 1) : today;
        new MonthCalendar(today, _input, _print, _clearScreen).Open(start);
    }

    [MemberNotNull(nameof(_input))]
    private void ReadFrom(InputReader input)
    {
        _input = input;
        _input.OnlyNumbers = !_program.ReadsTexts;
    }

    private void ReadFromFile(string? name)
    {
        if (_search is not null) throw new RuntimeException(Messages.NoReadingInSearch);
        ReadFrom(name is null ? _firstInput : _files.Open(name));
    }

    private object? Read(string function, object?[] arguments)
    {
        if (_search is not null) throw new RuntimeException(Messages.NoReadingInSearch);
        if (arguments is [.., string question]) _input.Ask(question);
        return function switch
        {
            "readInt" => _input.ReadInt(),
            "readRational" => _input.ReadRational(),
            "readDouble" => _input.ReadDouble(),
            "readWord" => _input.ReadWord(),
            "readLine" => _input.ReadLine(),
            "readKey" => _input.ReadKey(),
            _ => arguments is [BigInteger count, ..] ? _input.ReadInts(count) : _input.ReadInts()
        };
    }
}
