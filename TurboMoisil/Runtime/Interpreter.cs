using System.Numerics;
using System.Runtime.CompilerServices;
using TurboMoisil.Algorithms;
using TurboMoisil.Language;
using TurboMoisil.Symbolic;

namespace TurboMoisil.Runtime;

/// <summary>Runs a checked program by walking its syntax tree.</summary>
public sealed class Interpreter
{
    // What a statement asks the code around it to do
    private enum Signal { None, Break, Continue, Return, Success, Failure }

    private static bool LeavesLoops(Signal signal) => signal is Signal.Return or Signal.Success or Signal.Failure;

    private readonly CheckedProgram _program;
    private readonly Dictionary<string, FunctionNode> _functions;
    private readonly Dictionary<string, ClassNode> _classes;
    private readonly Action<string> _print;
    private readonly Action<string, string> _onStep;
    private readonly InputReader _input;
    private readonly Func<string> _openDocumentation;
    private readonly Action _clearScreen;
    private readonly Dictionary<string, object?> _constants = []; // those outside functions
    private readonly ConstantContents _constantContents = new();
    private readonly RandomNumbers _random = new();
    private bool _showSteps;
    private ChoiceSearch? _search; // the innermost one that is running

    // The checker makes sure that visible names are unique, so one table per call is enough
    private Dictionary<string, object?> _variables = [];
    private MoiObject? _self; // in a function of a class, the object it was called on
    private object? _result;

    private Interpreter(CheckedProgram program, Action<string> print, Action<string, string> onStep, InputReader input, Func<string> openDocumentation, Action clearScreen)
    {
        _program = program;
        _functions = program.Program.Functions.ToDictionary(function => function.Name);
        _classes = program.Program.Classes.ToDictionary(type => type.Name);
        _print = print;
        _onStep = onStep;
        _input = input;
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
        InputReader? input = null, Func<string>? openDocumentation = null, Action? clearScreen = null)
    {
        var interpreter = new Interpreter(program, print, onStep, input ?? InputReader.Empty, openDocumentation ?? Documentation.Open, clearScreen ?? (() => { }));
        interpreter.CreateConstants();
        interpreter.CallFunction(interpreter._functions["main"], [], 0, 0);
    }

    private void CreateConstants()
    {
        foreach (var constant in _program.Program.Constants) _constants[constant.Name] = EvaluateConstant(constant);
    }

    private object? EvaluateConstant(VariableStmt constant)
    {
        // A copy, so that const int[] w = v; does not stop the changes of v
        var value = Builtins.CopyInside(Evaluate(constant.Value!));
        _constantContents.Add(constant.Name, value);
        return value;
    }

    private object? CallFunction(FunctionNode function, object?[] arguments, int line, int column, MoiObject? self = null)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            throw new LanguageException(Messages.TooManyCalls, line, column);
        }

        var (caller, callerSelf) = (_variables, _self);
        (_variables, _self) = ([], self);
        for (var i = 0; i < arguments.Length; i++) _variables[function.Parameters[i].Name] = arguments[i];

        _result = null;
        if (ExecuteBlock(function.Body) == Signal.Failure) throw new BranchFailedException();
        (_variables, _self) = (caller, callerSelf);
        return _result;
    }

    // ---------- Statements ----------

    private Signal ExecuteBlock(BlockStmt block)
    {
        foreach (var statement in block.Statements)
        {
            var signal = Execute(statement);
            if (signal != Signal.None) return signal;
        }
        return Signal.None;
    }

    private Signal Execute(Stmt stmt)
    {
        switch (stmt)
        {
            case VariableStmt s:
                if (s.IsConstant) _variables[s.Name] = EvaluateConstant(s);
                else if (s.Value is not null) _variables[s.Name] = Evaluate(s.Value);
                else if (s.Argument is not null) _variables[s.Name] = Expression.FunctionNamed(s.Name, (Expression)_variables[s.Argument.Name]!);
                else if (s.Type is NamedType { Name: "symbol" }) _variables[s.Name] = Expression.SymbolNamed(s.Name);
                return Signal.None;
            case AssignStmt s:
                ExecuteAssign(s);
                return Signal.None;
            case SwapStmt s:
                ExecuteSwap(s);
                return Signal.None;
            case ExpressionStmt s:
                Evaluate(s.Expression);
                return Signal.None;

            case BlockStmt s: return ExecuteBlock(s);
            case IfStmt s:
                if (IsTrue(s.Condition)) return ExecuteBlock(s.Then);
                return s.Else is null ? Signal.None : Execute(s.Else);
            case SwitchStmt s: return ExecuteSwitch(s);

            case WhileStmt s: return ExecuteWhile(s);
            case DoWhileStmt s: return ExecuteDoWhile(s);
            case ForStmt s: return ExecuteFor(s);
            case ForEachStmt s: return ExecuteForEach(s);

            case SearchStmt s: return ExecuteSearch(s);
            case SuccessStmt: return Signal.Success;
            case FailureStmt s:
                return _search is null ? throw new LanguageException(Messages.FailureOutsideSearch, s.Line, s.Column) : Signal.Failure;

            case BreakStmt: return Signal.Break;
            case ContinueStmt: return Signal.Continue;
            case ReturnStmt s:
                _result = s.Value is null ? null : Evaluate(s.Value);
                return Signal.Return;

            default: throw new ArgumentException($"Unknown statement {stmt.GetType().Name}");
        }
    }

    private void ExecuteAssign(AssignStmt s)
    {
        var target = FindChangeable(s.Target);
        if (s.Operator.Type == TokenType.Equal)
        {
            Write(target, Evaluate(s.Value));
            return;
        }

        var op = s.Operator.Type switch
        {
            TokenType.PlusEqual => TokenType.Plus,
            TokenType.MinusEqual => TokenType.Minus,
            TokenType.StarEqual => TokenType.Star,
            TokenType.PercentEqual => TokenType.Percent,
            _ => throw new ArgumentException($"Unknown operator {s.Operator.Text}")
        };
        var current = Read(target);
        var value = Evaluate(s.Value);
        Write(target, At(s.Value, () => Arithmetic.Binary(op, current!, value!)));
    }

    private void ExecuteSwap(SwapStmt s)
    {
        var left = FindChangeable(s.Left);
        var right = FindChangeable(s.Right);
        var (a, b) = (Read(left), Read(right));
        Write(left, b);
        Write(right, a);
    }

    private Signal ExecuteSwitch(SwitchStmt s)
    {
        var value = Evaluate(s.Value);
        foreach (var item in s.Cases)
        {
            foreach (var candidate in item.Values)
            {
                var other = Evaluate(candidate);
                if (At(candidate, () => Values.AreEqual(value, other))) return ExecuteBlock(item.Body);
            }
        }
        return s.Default is null ? Signal.None : ExecuteBlock(s.Default);
    }

    // Goes through the branches in order. A failed one leaves no trace.
    private Signal ExecuteSearch(SearchStmt s)
    {
        var (outer, self, showSteps) = (_search, _self, _showSteps);
        var search = new ChoiceSearch();
        var restoreRandom = _random.SaveState();
        var snapshot = new Snapshot(_variables, _self);
        var isFound = false;
        do
        {
            StartAgain();
            search.StartBranch();
            _search = search;
            Signal signal;
            try
            {
                signal = ExecuteBlock(s.Body);
            }
            catch (BranchFailedException)
            {
                signal = Signal.Failure;
            }
            catch (LanguageException)
            {
                // What was printed before the error helps to find it
                _search = outer;
                Show(search.Output);
                throw;
            }
            _search = outer;
            if (signal == Signal.Failure) continue;

            Show(search.Output);
            if (!s.IsAll) return signal == Signal.Return ? signal : Signal.None;
            isFound = true;
            restoreRandom = _random.SaveState();
            showSteps = _showSteps;
            snapshot = new Snapshot(_variables, _self);
        } while (search.MoveNext());

        StartAgain();
        return isFound || s.Else is null ? Signal.None : ExecuteBlock(s.Else);

        void StartAgain()
        {
            (_variables, _self, _showSteps, _search) = (snapshot.Restore(), self, showSteps, outer);
            restoreRandom();
        }
    }

    // Inside a search, only a branch with success is shown
    private void Show(params IReadOnlyList<Action> output)
    {
        if (_search is not null) _search.Output.AddRange(output);
        else foreach (var action in output) action();
    }

    private Signal ExecuteWhile(WhileStmt s)
    {
        while (IsTrue(s.Condition))
        {
            var signal = ExecuteBlock(s.Body);
            if (signal == Signal.Break) break;
            if (LeavesLoops(signal)) return signal;
        }
        return Signal.None;
    }

    private Signal ExecuteDoWhile(DoWhileStmt s)
    {
        do
        {
            var signal = ExecuteBlock(s.Body);
            if (signal == Signal.Break) break;
            if (LeavesLoops(signal)) return signal;
        } while (IsTrue(s.Condition));
        return Signal.None;
    }

    private Signal ExecuteFor(ForStmt s)
    {
        for (Execute(s.Initializer); IsTrue(s.Condition); Execute(s.Step))
        {
            var signal = ExecuteBlock(s.Body);
            if (signal == Signal.Break) break;
            if (LeavesLoops(signal)) return signal;
        }
        return Signal.None;
    }

    private Signal ExecuteForEach(ForEachStmt s)
    {
        foreach (var item in LoopItems(Evaluate(s.Source)!))
        {
            _variables[s.Name] = item;
            var signal = ExecuteBlock(s.Body);
            if (signal == Signal.Break) break;
            if (LeavesLoops(signal)) return signal;
        }
        return Signal.None;
    }

    // A copy, so that the body of the loop can change the collection safely
    private object?[] LoopItems(object source) => source switch
    {
        string text => [.. text.Select(character => character.ToString())],
        SortedDictionary<object, object?> map => [.. map.Keys],
        var collection => [.. Values.Items(collection)!]
    };

    // ---------- Places that can change ----------

    // A variable, an element of a list, bitset or map, or a field of an object. The container and index are evaluated only once.
    private readonly record struct Place(string? Name, object? Container, int Index, object? Key = null);

    // The checker finds most changes of a constant, but a list can also have another name
    private Place FindChangeable(Expr target)
    {
        var place = FindPlace(target);
        RequireChangeable(place.Container, target);
        return place;
    }

    private void RequireChangeable(object? container, Expr position)
    {
        if (_constantContents.OwnerOf(container) is { } constant)
        {
            throw new LanguageException(Messages.ConstantContents(constant), position.Line, position.Column);
        }
    }

    private Place FindPlace(Expr target)
    {
        if (target is NameExpr name) return new Place(name.Name, _program.OwnMembers.Contains(name) ? _self : null, 0);
        if (target is FieldExpr field) return new Place(field.Name, Evaluate(field.Target), 0);
        var index = (IndexExpr)target;
        var container = Evaluate(index.Target)!;
        return FindElement(container, index.Index);
    }

    private Place FindElement(object container, Expr position) => container is SortedDictionary<object, object?>
        ? new Place(null, container, 0, Evaluate(position))
        : new Place(null, container, FindIndex(container, position));

    private object? Read(Place place) => place.Container switch
    {
        null => _variables[place.Name!],
        MoiObject item => item[place.Name!],
        List<object?> list => list[place.Index],
        SortedDictionary<object, object?> map => map.GetValueOrDefault(place.Key!),
        var bits => ((BitSet)bits)[place.Index]
    };

    private void Write(Place place, object? value)
    {
        switch (place.Container)
        {
            case null: _variables[place.Name!] = value; break;
            case MoiObject item: item[place.Name!] = value; break;
            case List<object?> list: list[place.Index] = value; break;
            case SortedDictionary<object, object?> map: map[place.Key!] = value; break;
            case BitSet bits: bits[place.Index] = (bool)value!; break;
        }
    }

    private int FindIndex(object container, Expr position)
    {
        var index = (BigInteger)Evaluate(position)!;
        if (container is BitSet) return At(position, () => Builtins.BitIndex(index));

        var count = container is string text ? text.Length : ((List<object?>)container).Count;
        return index.Sign >= 0 && index < count
            ? (int)index
            : throw new LanguageException(Messages.NoSuchIndex(index, count), position.Line, position.Column);
    }

    // ---------- Expressions ----------

    private bool IsTrue(Expr condition) => (bool)Evaluate(condition)!;

    private object? Evaluate(Expr expr)
    {
        var value = EvaluateRaw(expr);
        return value is not null && _program.Conversions.TryGetValue(expr, out var type)
            ? At(expr, () => Arithmetic.Convert(value, type.ToString()!))
            : value;
    }

    private object? EvaluateRaw(Expr expr)
    {
        switch (expr)
        {
            case ImaginaryExpr e: return Expression.From(Evaluate(e.Value)!) * Expression.ConstantNamed("i");
            case IntegerExpr e: return e.Value;
            case DoubleExpr e: return e.Value;
            case StringExpr e: return e.Value;
            case BoolExpr e: return e.Value;
            case NullExpr: return null;
            case ListExpr e: return e.Items.Select(Evaluate).ToList();
            case ListRuleExpr e: return EvaluateListRule(e);
            case CallExpr e: return EvaluateCall(e);
            case BinaryExpr e: return EvaluateBinary(e);

            case HelpExpr e:
                var help = FunctionHelp.For(e.Function, _program.Program);
                Show(() => _print(help));
                return null;
            case NameExpr e when _program.OwnMembers.Contains(e): return _self![e.Name];
            case FieldExpr e: return ((MoiObject)Evaluate(e.Target)!)[e.Name];
            case MethodCallExpr e:
                var target = (MoiObject)Evaluate(e.Target)!;
                return CallMethod(target, e.Function, [.. e.Arguments.Select(Evaluate)], e);

            // After a loop with the counter i, the name i is the imaginary unit again
            case NameExpr e:
                return _program.Constants.Contains(e)
                    ? NumberSet.Named(e.Name) ?? (object)Expression.ConstantNamed(e.Name)
                    : _variables.TryGetValue(e.Name, out var known) ? known : _constants[e.Name];

            case IndexExpr e:
                var container = Evaluate(e.Target)!;
                if (container is Matrix matrix) container = matrix.ToLists();
                return container is string text
                    ? text[FindIndex(container, e.Index)].ToString()
                    : Read(FindElement(container, e.Index));

            case UnaryExpr e:
                var operand = Evaluate(e.Operand)!;
                return Arithmetic.Unary(e.Operator.Type, operand);

            case ConditionalExpr e: return Evaluate(IsTrue(e.Condition) ? e.Then : e.Else);
            default: throw new ArgumentException($"Unknown expression {expr.GetType().Name}");
        }
    }

    private List<object?> EvaluateListRule(ListRuleExpr e)
    {
        var result = new List<object?>();
        foreach (var item in LoopItems(Evaluate(e.Source)!))
        {
            _variables[e.Name] = item;
            if (e.Condition is null || IsTrue(e.Condition)) result.Add(Evaluate(e.Value));
        }
        return result;
    }

    private object? EvaluateBinary(BinaryExpr e)
    {
        switch (e.Operator.Type)
        {
            // These may skip the right side
            case TokenType.AmpersandAmpersand: return IsTrue(e.Left) && IsTrue(e.Right);
            case TokenType.PipePipe: return IsTrue(e.Left) || IsTrue(e.Right);
            case TokenType.QuestionQuestion: return Evaluate(e.Left) ?? Evaluate(e.Right);
            case TokenType.EqualEqual: return AreEqual(e);
            case TokenType.BangEqual: return !AreEqual(e);
            case TokenType.In: return IsIn(e);
        }

        var left = Evaluate(e.Left)!;
        var right = Evaluate(e.Right)!;
        return At(e, () => Arithmetic.Binary(e.Operator.Type, left, right));
    }

    private bool IsIn(BinaryExpr e)
    {
        var (item, collection) = (Evaluate(e.Left), Evaluate(e.Right));
        var function = collection is SortedDictionary<object, object?> ? "containsKey" : "contains";
        return (bool)At(e, () => Builtins.Call(function, [collection, item], null))!;
    }

    private bool AreEqual(BinaryExpr e)
    {
        var (left, right) = (Evaluate(e.Left), Evaluate(e.Right));
        return At(e, () => Values.AreEqual(left, right));
    }

    private object? CallMethod(MoiObject target, string name, object?[] arguments, Expr call) =>
        CallFunction(target.Type.Functions.First(function => function.Name == name), arguments, call.Line, call.Column, target);

    private object? EvaluateCall(CallExpr e)
    {
        var arguments = new object?[e.Arguments.Count];
        for (var i = 0; i < arguments.Length; i++) arguments[i] = Evaluate(e.Arguments[i]);

        if (_classes.TryGetValue(e.Function, out var type)) return new MoiObject(type, arguments);
        if (_program.OwnMembers.Contains(e)) return CallMethod(_self!, e.Function, arguments, e);

        // f(n + 1), where f is an unknown function of n
        if (_program.Applications.TryGetValue(e, out var argument))
        {
            return At(e, () => ((Expression)_variables[e.Function]!).Substitute(Expression.SymbolNamed(argument), (Expression)arguments[0]!));
        }

        if (_functions.TryGetValue(e.Function, out var function))
        {
            return CallFunction(function, arguments, e.Line, e.Column);
        }
        switch (e.Function)
        {
            case "print":
                var line = string.Join(" ", arguments.Select(Values.Format));
                Show(() => _print(line));
                return null;
            case "showSteps" or "hideSteps":
                _showSteps = e.Function == "showSteps";
                return null;
            case "random":
                return arguments is [BigInteger from, BigInteger to] ? At(e, object () => _random.Next(from, to)) : _random.NextDouble();
            case "randomSeed":
                _random.Seed((BigInteger)arguments[0]!);
                return null;
            case "choose":
                if (_search is null) throw new LanguageException(Messages.ChooseOutsideSearch, e.Line, e.Column);
                return At(e, () => _search.Choose(LoopItems(arguments[0]!)));
            case "readDocs":
                Show(() => _print(At(e, _openDocumentation)));
                return null;
            case "calendar":
                At<object?>(e, () =>
                {
                    OpenCalendar(arguments);
                    return null;
                });
                return null;
            case "clearScreen":
                Show(_clearScreen);
                return null;
            case "hasInput":
                return _input.HasInput();
            case "readInt" or "readRational" or "readDouble" or "readWord" or "readLine" or "readInts" or "readKey":
                return At(e, () => Read(e.Function, arguments));
        }
        if (ChangingFunctions.Contains(e.Function)) RequireChangeable(arguments[0], e);
        Action<string>? step = _showSteps ? description => Show(() => _onStep(e.Function, description)) : null;
        switch (e.Function)
        {
            case "shuffle":
                _random.Shuffle((List<object?>)arguments[0]!, step);
                return null;
            case "geneticSearch":
                return At(e, () => Builtins.GeneticSearch(arguments, _random, step));
        }
        return At(e, () => Builtins.Call(e.Function, arguments, step));
    }

    private void OpenCalendar(object?[] arguments)
    {
        if (_search is not null) throw new RuntimeException(Messages.NoReadingInSearch);
        var today = Date.Today();
        var start = arguments is [BigInteger year, BigInteger month] ? new Date(year, month, 1) : today;
        new MonthCalendar(today, _input, _print, _clearScreen).Open(start);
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

    // Adds the place in the source to an error from an operation
    private static T At<T>(Expr expr, Func<T> operation)
    {
        try
        {
            return operation();
        }
        catch (RuntimeException error)
        {
            throw new LanguageException(error.Message, expr.Line, expr.Column);
        }
    }
}
