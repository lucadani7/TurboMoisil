using System.Numerics;
using TurboMoisil.Algorithms;
using TurboMoisil.Language;
using TurboMoisil.Logic;
using TurboMoisil.SecondLook;
using TurboMoisil.Symbolic;

namespace TurboMoisil.Runtime;

public sealed partial class Interpreter
{
    private Value[] PrepareAll(IReadOnlyList<Expr> expressions) => [.. expressions.Select(PrepareValue)];

    private Argument[] PrepareArguments(IReadOnlyList<Expr> expressions) => [.. expressions.Select(PrepareArgument)];

    private Argument PrepareArgument(Expr expr)
    {
        if (!IsInteger(expr) || TryPrepareInteger(expr) is not { } integer) return new Argument(PrepareValue(expr), null);
        return new Argument(frame => integer(frame).ToObject(), integer);
    }

    private Value PrepareValue(Expr expr)
    {
        var value = PrepareUnconverted(expr);
        if (!_program.Conversions.TryGetValue(expr, out var wanted)) return value;
        var type = wanted.ToString()!;
        return frame =>
        {
            var result = value(frame);
            return result is null ? null : Operations.At(expr, () => Arithmetic.Convert(result, type));
        };
    }

    private Value PrepareUnconverted(Expr expr)
    {
        if (expr is IntegerExpr number) return Always(Operations.Box(number.Value));
        if (_program.Integers.Contains(expr) && TryPrepareInteger(expr) is { } integer) return frame => integer(frame).ToObject();
        if (_program.Formulas.Contains(expr)) return PrepareFormula(expr);
        if (_program.ThreeValued.Contains(expr))
        {
            var logic = PrepareLogic(expr);
            return frame => logic(frame);
        }
        switch (expr)
        {
            case DoubleExpr e: return Always(e.Value);
            case StringExpr e: return Always(e.Value);
            case BoolExpr e: return Always(Operations.Box(e.Value));
            case NullExpr: return Always(null);
            case ImaginaryExpr e:
                var factor = PrepareValue(e.Value);
                return frame => Expression.From(factor(frame)!) * Expression.ConstantNamed("i");
            case ListExpr e:
                var items = PrepareAll(e.Items);
                return frame =>
                {
                    var list = new List<object?>(items.Length);
                    foreach (var item in items) list.Add(item(frame));
                    return list;
                };
            case ListRuleExpr e: return PrepareListRule(e);
            case CallExpr e: return PrepareCall(e);
            case BinaryExpr e: return PrepareBinary(e);

            case HelpExpr e:
                return _ =>
                {
                    var help = FunctionHelp.For(e.Function, _program.Program);
                    Show(() => _print(help));
                    return null;
                };
            case NameExpr e: return PrepareName(e);
            case FieldExpr e:
                var target = PrepareValue(e.Target);
                return frame => ((MoiObject)target(frame)!)[e.Name];
            case MethodCallExpr e:
                var method = PrepareMethodCall(e);
                return frame => method(frame).Result;
            case IndexExpr e: return PrepareIndex(e);

            case UnaryExpr { Operator.Type: TokenType.Bang }: return PrepareBoxed(expr);
            case UnaryExpr e:
                var operand = PrepareValue(e.Operand);
                return frame => Arithmetic.Unary(e.Operator.Type, operand(frame)!);

            case ConditionalExpr e:
                var (condition, then, otherwise) = (PrepareTest(e.Condition), PrepareValue(e.Then), PrepareValue(e.Else));
                return frame => condition(frame) ? then(frame) : otherwise(frame);
            default: throw new ArgumentException($"Unknown expression {expr.GetType().Name}");
        }
    }

    private static Value Always(object? value) => _ => value;

    private Value PrepareName(NameExpr e)
    {
        // After a loop with the counter i, the name i is the imaginary unit again
        if (_program.Constants.Contains(e)) return Always(e.Name == Words.Possible ? Lukamoi.Possible : NumberSet.Named(e.Name) ?? (object)Expression.ConstantNamed(e.Name));
        if (_program.OwnMembers.Contains(e)) return frame => frame.Self![e.Name];

        // A variable is declared before it is used, so a name without a place is a constant from outside functions
        if (!_places.TryGetValue(e.Name, out var place)) return PrepareConstantName(e);
        var index = place.Index;
        return frame => frame.Variables[index];
    }

    // While the constants are created, a function like toString() may need one that comes later
    private Value PrepareConstantName(NameExpr e)
    {
        if (_constants.TryGetValue(e.Name, out var known)) return Always(known);
        return _ => _constants.TryGetValue(e.Name, out var value) ? value : throw new LanguageException(Messages.UsedBeforeValue(e.Name), e.Line, e.Column);
    }

    private Value PrepareIndex(IndexExpr e)
    {
        var target = PrepareValue(e.Target);
        if (IsInteger(e.Index))
        {
            var place = PrepareInteger(e.Index);
            return frame =>
            {
                var container = target(frame)!;
                var position = place(frame);
                return container is List<object?> list && position.IsIndex(list.Count, out var i) ? list[i] : ElementOf(container, position.ToObject(), e.Index);
            };
        }
        var index = PrepareValue(e.Index);
        return frame => ElementOf(target(frame)!, index(frame)!, e.Index);
    }

    private static object? ElementOf(object container, object position, Expr place)
    {
        if (container is Matrix matrix) container = matrix.ToLists();
        return container is string text
            ? text[FindIndex(container, Integer.From(position), place)].ToString()
            : Read(FindElement(container, position, place));
    }

    private Value PrepareListRule(ListRuleExpr e)
    {
        var source = PrepareValue(e.Source);
        var place = Declare(e.Name, e);
        var condition = e.Condition is null ? null : PrepareTest(e.Condition);
        var value = PrepareValue(e.Value);
        return frame =>
        {
            var result = new List<object?>();
            foreach (var item in LoopItems(source(frame)!))
            {
                Assign(frame, place, item);
                if (condition is null || condition(frame)) result.Add(value(frame));
            }
            return result;
        };
    }

    // ---------- Operators ----------

    private Value PrepareBinary(BinaryExpr e)
    {
        var op = e.Operator.Type;
        if (op is TokenType.AmpersandAmpersand or TokenType.PipePipe or TokenType.In || Operations.ComparisonFor(op) is not null) return PrepareBoxed(e);

        var (left, right) = (PrepareValue(e.Left), PrepareValue(e.Right));
        if (op == TokenType.QuestionQuestion) return frame => left(frame) ?? right(frame);
        var operation = Operations.For(op);
        return frame => operation(left(frame)!, right(frame)!, e);
    }

    private Value PrepareBoxed(Expr expr)
    {
        var test = PrepareTest(expr);
        return frame => Operations.Box(test(frame));
    }

    // A condition gives a bool directly, without making an object from it
    private Test PrepareTest(Expr expr)
    {
        switch (expr)
        {
            case UnaryExpr { Operator.Type: TokenType.Bang } e:
                var opposite = PrepareTest(e.Operand);
                return frame => !opposite(frame);
            case BinaryExpr { Operator.Type: TokenType.AmpersandAmpersand } e:
                var (all, also) = (PrepareTest(e.Left), PrepareTest(e.Right));
                return frame => all(frame) && also(frame);
            case BinaryExpr { Operator.Type: TokenType.PipePipe } e:
                var (any, other) = (PrepareTest(e.Left), PrepareTest(e.Right));
                return frame => any(frame) || other(frame);
            case BinaryExpr { Operator.Type: TokenType.In } e:
                var (item, collection) = (PrepareValue(e.Left), PrepareValue(e.Right));
                return frame => IsIn(item(frame), collection(frame), e);
            case BinaryExpr e when TryPrepareComparison(e) is { } integers: return integers;
            case BinaryExpr e when Operations.ComparisonFor(e.Operator.Type) is { } comparison:
                var (left, right) = (PrepareValue(e.Left), PrepareValue(e.Right));
                return frame => comparison(left(frame), right(frame), e);
            default:
                var value = PrepareValue(expr);
                return frame => (bool)value(frame)!;
        }
    }

    // A formula is only written, so both sides are always needed
    private Value PrepareFormula(Expr expr)
    {
        if (expr is UnaryExpr not)
        {
            var operand = PrepareValue(not.Operand);
            return frame => new Proposition.Not(Proposition.From(operand(frame)!));
        }
        var e = (BinaryExpr)expr;
        var connective = e.Operator.Type == TokenType.AmpersandAmpersand ? Connective.And : Connective.Or;
        var (left, right) = (PrepareValue(e.Left), PrepareValue(e.Right));
        return frame => new Proposition.Pair(connective, Proposition.From(left(frame)!), Proposition.From(right(frame)!));
    }

    // The right side of && and || is calculated only if it can still change the result, as for bool
    private Func<Frame, Lukamoi> PrepareLogic(Expr expr)
    {
        if (!_program.ThreeValued.Contains(expr))
        {
            var value = PrepareValue(expr);
            return frame => LukamoiLogic.From(value(frame));
        }
        if (expr is UnaryExpr not)
        {
            var opposite = PrepareLogic(not.Operand);
            return frame => LukamoiLogic.Not(opposite(frame));
        }

        var e = (BinaryExpr)expr;
        var (left, right) = (PrepareLogic(e.Left), PrepareLogic(e.Right));
        if (e.Operator.Type == TokenType.AmpersandAmpersand)
        {
            return frame => left(frame) is var a and not Lukamoi.False ? LukamoiLogic.And(a, right(frame)) : Lukamoi.False;
        }
        return frame => left(frame) is var a and not Lukamoi.True ? LukamoiLogic.Or(a, right(frame)) : Lukamoi.True;
    }

    private static bool IsIn(object? item, object? collection, Expr place)
    {
        var function = collection is SortedDictionary<object, object?> ? "containsKey" : "contains";
        return (bool)Operations.At(place, () => Builtins.Call(function, [collection, item], null))!;
    }

    // ---------- Calls ----------

    // A call of a function of the program gives the frame of that function, with its result
    private Func<Frame, Frame> PrepareMethodCall(MethodCallExpr e)
    {
        var target = PrepareValue(e.Target);
        var values = PrepareArguments(e.Arguments);
        var caller = _prepared;
        return frame =>
        {
            var item = (MoiObject)target(frame)!;
            return Call(_classFunctions[item.Type.Name][e.Function], values, frame, item, e, caller);
        };
    }

    private Value PrepareCall(CallExpr e)
    {
        if (_classes.TryGetValue(e.Function, out var type))
        {
            var given = PrepareAll(e.Arguments);
            Value[] fields = [.. given, .. type.Fields.Skip(given.Length).Select(PrepareDefault)];
            Func<MoiObject, string>? text = type.Text is null ? null : TextOf;
            if (type.Check is null) return frame => new MoiObject(type, Evaluate(fields, frame)) { CustomText = text };

            var check = _classFunctions[type.Name][type.Check.Name];
            var creator = _prepared;
            return frame =>
            {
                var created = new MoiObject(type, Evaluate(fields, frame)) { CustomText = text };
                Call(check, [], frame, created, e, creator);
                return created;
            };
        }
        if (TryPrepareOwnFunction(e) is { } call) return frame => call(frame).Result;

        // f(n + 1), where f is an unknown function of n
        if (_program.Applications.TryGetValue(e, out var argument))
        {
            var (place, value) = (_places[e.Function].Index, PrepareValue(e.Arguments[0]));
            return frame =>
            {
                var actual = (Expression)value(frame)!;
                return Operations.At(e, () => ((Expression)frame.Variables[place]!).Substitute(Expression.SymbolNamed(argument), actual));
            };
        }

        return PrepareBuiltin(e);
    }

    private bool IsBuiltin(CallExpr e) =>
        !_classes.ContainsKey(e.Function) && !_program.OwnMembers.Contains(e) && !_program.Applications.ContainsKey(e) && !_functions.ContainsKey(e.Function);

    // For a function written in the program, or null for the others
    private Func<Frame, Frame>? TryPrepareOwnFunction(CallExpr e)
    {
        if (_classes.ContainsKey(e.Function) || _program.Applications.ContainsKey(e)) return null;
        var isInClass = _program.OwnMembers.Contains(e);
        if (!_functions.TryGetValue(e.Function, out var function) && !isInClass) return null;

        var values = PrepareArguments(e.Arguments);
        var caller = _prepared;
        if (!isInClass) return _notes is not null && caller == "main"
            ? frame => Call(function!, values, frame, null, e, caller, Note)
            : frame => Call(function!, values, frame, null, e, caller);

        // Called from another function of the same class
        function = null;
        return frame =>
        {
            function ??= _classFunctions[frame.Self!.Type.Name][e.Function];
            return Call(function, values, frame, frame.Self, e, caller);
        };
    }

    private static object?[] Evaluate(Value[] values, Frame frame)
    {
        var results = new object?[values.Length];
        for (var i = 0; i < results.Length; i++) results[i] = values[i](frame);
        return results;
    }

    private Value PrepareBuiltin(CallExpr e)
    {
        if (!CanRepeat(e.Function)) return _ => throw new NotRepeatableException();
        var values = PrepareAll(e.Arguments);
        var function = e.Function;
        switch (function)
        {
            case "print":
                return frame =>
                {
                    var line = string.Join(" ", Evaluate(values, frame).Select(Values.Format));
                    Show(() => _print(line));
                    return null;
                };
            case "printTable":
                return frame =>
                {
                    var arguments = Evaluate(values, frame);
                    var lines = Operations.At(e, () => Table.Lines(arguments.Length == 2 ? (List<object?>)arguments[0]! : null, (List<object?>)arguments[^1]!));
                    foreach (var line in lines) Show(() => _print(line));
                    return null;
                };
            case "truthTable" or "lukamoiTable":
                return frame =>
                {
                    var formulas = Evaluate(values, frame).Cast<Proposition>().ToList();
                    foreach (var line in Operations.At(e, () => PropositionalLogic.Table(formulas, function == "lukamoiTable"))) Show(() => _print(line));
                    return null;
                };
            case "syntaxTree":
                return frame =>
                {
                    var formula = (Proposition)values[0](frame)!;
                    foreach (var line in Operations.At(e, () => FormulaStructure.Draw(formula))) Show(() => _print(line));
                    return null;
                };
            case "showFactors":
                return frame =>
                {
                    var n = (BigInteger)values[0](frame)!;
                    var line = Operations.At(e, () => Steps.Factors(n, NumberTheory.FactorizeToPowers(n, null)));
                    Show(() => _print(line));
                    return null;
                };
            case "showSteps" or "hideSteps":
                return _ =>
                {
                    _showSteps = function == "showSteps";
                    return null;
                };
            case "random":
                return frame => Evaluate(values, frame) is [BigInteger from, BigInteger to]
                    ? Operations.At(e, object () => _random.Next(from, to))
                    : _random.NextDouble();
            case "randomFrom":
                return frame =>
                {
                    var distribution = (Distribution)values[0](frame)!;
                    return Operations.At(e, () => distribution.Pick(_random));
                };
            case "randomSeed":
                return frame =>
                {
                    _random.Seed((BigInteger)values[0](frame)!);
                    return null;
                };
            case "choose":
                return frame =>
                {
                    var choices = values[0](frame)!;
                    if (_search is null) throw new LanguageException(Messages.ChooseOutsideSearch, e.Line, e.Column);
                    return Operations.At(e, () => _search.Choose(LoopItems(choices)));
                };
            case "readDocs":
                return _ =>
                {
                    Show(() => _print(Operations.At(e, _openDocumentation)));
                    return null;
                };
            case "calendar":
                return frame =>
                {
                    var arguments = Evaluate(values, frame);
                    return Operations.At<object?>(e, () =>
                    {
                        OpenCalendar(arguments);
                        return null;
                    });
                };
            case "clearScreen":
                return _ =>
                {
                    Show(_clearScreen);
                    return null;
                };
            case "readFrom":
                return frame =>
                {
                    var name = values.Length == 0 ? null : (string)values[0](frame)!;
                    return Operations.At<object?>(e, () =>
                    {
                        ReadFromFile(name);
                        return null;
                    });
                };
            case "readLines":
                return frame =>
                {
                    var name = (string)values[0](frame)!;
                    return Operations.At(e, () => _files.ReadLines(name));
                };
            case "fileExists":
                return frame =>
                {
                    var name = (string)values[0](frame)!;
                    return Operations.At(e, () => Operations.Box(_files.Exists(name)));
                };
            case "printTo":
                return frame =>
                {
                    var arguments = Evaluate(values, frame);
                    var line = arguments.Length == 2 ? Values.Format(arguments[1]) : string.Join(" ", arguments.Skip(1).Select(Values.Format));
                    if (_search is null) Write();
                    else Show(Write);
                    return null;

                    void Write() => Operations.At<object?>(e, () =>
                    {
                        _files.Write((string)arguments[0]!, line);
                        return null;
                    });
                };
            case "hasInput":
                return _ => Operations.Box(_input.HasInput());
            case "readInt" or "readRational" or "readDouble" or "readWord" or "readLine" or "readInts" or "readKey":
                return frame =>
                {
                    var arguments = Evaluate(values, frame);
                    return Operations.At(e, () => Read(function, arguments));
                };
            case "append" when values.Length == 2:
                return frame =>
                {
                    var (list, item) = ((List<object?>)values[0](frame)!, values[1](frame));
                    RequireChangeable(list, e);
                    list.Add(item);
                    return null;
                };
            case "shuffle":
                return frame =>
                {
                    var list = (List<object?>)values[0](frame)!;
                    RequireChangeable(list, e);
                    _random.Shuffle(list, StepsOf(function));
                    return null;
                };
            case "geneticSearch":
                return frame =>
                {
                    var arguments = Evaluate(values, frame);
                    return Operations.At(e, () => Builtins.GeneticSearch(arguments, _random, StepsOf(function)));
                };
        }

        var isChanging = ChangingFunctions.Contains(function);
        return frame =>
        {
            var arguments = Evaluate(values, frame);
            if (isChanging) RequireChangeable(arguments[0], e);
            try
            {
                return Builtins.Call(function, arguments, StepsOf(function));
            }
            catch (RuntimeException error)
            {
                throw new LanguageException(error.Message, e.Line, e.Column);
            }
        };
    }

    private Action<string>? StepsOf(string function) =>
        _showSteps ? description => Show(() => _onStep(function, description)) : null;
}
