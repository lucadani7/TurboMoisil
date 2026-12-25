using System.Numerics;
using System.Runtime.CompilerServices;
using TurboMoisil.Language;
using TurboMoisil.Symbolic;

namespace TurboMoisil.Runtime;

/// <summary>Runs a checked program by walking its syntax tree.</summary>
public sealed class Interpreter
{
    // What a statement asks the code around it to do
    private enum Signal { None, Break, Continue, Return }

    private readonly CheckedProgram _program;
    private readonly Dictionary<string, FunctionNode> _functions;
    private readonly Action<string> _print;
    private readonly Action<string, string> _onStep;
    private bool _showSteps;

    // The checker makes sure that visible names are unique, so one table per call is enough
    private Dictionary<string, object?> _variables = [];
    private object? _result;

    private Interpreter(CheckedProgram program, Action<string> print, Action<string, string> onStep)
    {
        _program = program;
        _functions = program.Program.Functions.ToDictionary(function => function.Name);
        _print = print;
        _onStep = onStep;
    }

    /// <summary>
    /// Runs main. Print receives each line of output, and onStep receives the name of an algorithm
    /// and what it does, after showSteps().
    /// </summary>
    public static void Run(CheckedProgram program, Action<string> print, Action<string, string> onStep)
    {
        var interpreter = new Interpreter(program, print, onStep);
        interpreter.CallFunction(interpreter._functions["main"], [], 0, 0);
    }

    private object? CallFunction(FunctionNode function, object?[] arguments, int line, int column)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack())
        {
            throw new LanguageException(Messages.TooManyCalls, line, column);
        }

        var caller = _variables;
        _variables = [];
        for (var i = 0; i < arguments.Length; i++) _variables[function.Parameters[i].Name] = arguments[i];

        _result = null;
        ExecuteBlock(function.Body);
        _variables = caller;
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
                if (s.Value is not null) _variables[s.Name] = Evaluate(s.Value);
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
            case ForStmt s: return ExecuteFor(s);
            case ForEachStmt s: return ExecuteForEach(s);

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
        var target = FindPlace(s.Target);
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
        var left = FindPlace(s.Left);
        var right = FindPlace(s.Right);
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

    private Signal ExecuteWhile(WhileStmt s)
    {
        while (IsTrue(s.Condition))
        {
            var signal = ExecuteBlock(s.Body);
            if (signal == Signal.Break) break;
            if (signal == Signal.Return) return signal;
        }
        return Signal.None;
    }

    private Signal ExecuteFor(ForStmt s)
    {
        for (Execute(s.Initializer); IsTrue(s.Condition); Execute(s.Step))
        {
            var signal = ExecuteBlock(s.Body);
            if (signal == Signal.Break) break;
            if (signal == Signal.Return) return signal;
        }
        return Signal.None;
    }

    private Signal ExecuteForEach(ForEachStmt s)
    {
        // Loop over a copy, so that the body can change the collection safely
        object?[] items = Evaluate(s.Source) switch
        {
            string text => [.. text.Select(character => character.ToString())],
            SortedDictionary<object, object?> map => [.. map.Keys],
            var collection => [.. Values.Items(collection)!]
        };
        foreach (var item in items)
        {
            _variables[s.Name] = item;
            var signal = ExecuteBlock(s.Body);
            if (signal == Signal.Break) break;
            if (signal == Signal.Return) return signal;
        }
        return Signal.None;
    }

    // ---------- Places that can change ----------

    // A variable, or an element of a list, bitset or map. The container and index are evaluated only once.
    private readonly record struct Place(string? Name, object? Container, int Index, object? Key = null);

    private Place FindPlace(Expr target)
    {
        if (target is NameExpr name) return new Place(name.Name, null, 0);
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
        List<object?> list => list[place.Index],
        SortedDictionary<object, object?> map => map.GetValueOrDefault(place.Key!),
        var bits => ((BitSet)bits)[place.Index]
    };

    private void Write(Place place, object? value)
    {
        switch (place.Container)
        {
            case null: _variables[place.Name!] = value; break;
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
            case CallExpr e: return EvaluateCall(e);
            case BinaryExpr e: return EvaluateBinary(e);

            // After a loop with the counter i, the name i is the imaginary unit again
            case NameExpr e:
                return _program.Constants.Contains(e) ? NumberSet.Named(e.Name) ?? (object)Expression.ConstantNamed(e.Name) : _variables[e.Name];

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
        }

        var left = Evaluate(e.Left)!;
        var right = Evaluate(e.Right)!;
        return At(e, () => Arithmetic.Binary(e.Operator.Type, left, right));
    }

    private bool AreEqual(BinaryExpr e)
    {
        var (left, right) = (Evaluate(e.Left), Evaluate(e.Right));
        return At(e, () => Values.AreEqual(left, right));
    }

    private object? EvaluateCall(CallExpr e)
    {
        var arguments = new object?[e.Arguments.Count];
        for (var i = 0; i < arguments.Length; i++) arguments[i] = Evaluate(e.Arguments[i]);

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
                _print(string.Join(" ", arguments.Select(Values.Format)));
                return null;
            case "showSteps" or "hideSteps":
                _showSteps = e.Function == "showSteps";
                return null;
        }
        Action<string>? step = _showSteps ? description => _onStep(e.Function, description) : null;
        return At(e, () => Builtins.Call(e.Function, arguments, step));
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
