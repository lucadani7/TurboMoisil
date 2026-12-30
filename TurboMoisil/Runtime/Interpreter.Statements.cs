using System.Numerics;
using TurboMoisil.Language;
using TurboMoisil.Symbolic;

namespace TurboMoisil.Runtime;

public sealed partial class Interpreter
{
    // A variable, an element of a list, bitset or map, or a field of an object. The container and index are evaluated only once.
    private readonly record struct Place(string? Field, object? Container, int Index, object? Key = null); // variables have the container Frame.Variables or Frame.Integers

    private delegate Place PlaceFinder(Frame frame);

    private Step PrepareBlock(BlockStmt block)
    {
        Step[] steps = [.. block.Statements.Select(Prepare)];
        if (steps.Length == 1) return steps[0];
        return frame =>
        {
            foreach (var step in steps)
            {
                var signal = step(frame);
                if (signal != Signal.None) return signal;
            }
            return Signal.None;
        };
    }

    private Step Prepare(Stmt stmt)
    {
        switch (stmt)
        {
            case VariableStmt s: return PrepareVariable(s);
            case AssignStmt s: return PrepareAssign(s);
            case SwapStmt s: return PrepareSwap(s);
            case ExpressionStmt s:
                var expression = PrepareValue(s.Expression);
                return frame =>
                {
                    expression(frame);
                    return Signal.None;
                };

            case BlockStmt s: return PrepareBlock(s);
            case IfStmt s: return PrepareIf(s);
            case SwitchStmt s: return PrepareSwitch(s);

            case WhileStmt s: return PrepareWhile(s);
            case DoWhileStmt s: return PrepareDoWhile(s);
            case ForStmt s: return PrepareFor(s);
            case ForEachStmt s: return PrepareForEach(s);

            case SearchStmt s: return PrepareSearch(s);
            case ProofStmt: return _ => Signal.None; // checked before the program runs
            case SuccessStmt: return _ => Signal.Success;
            case FailureStmt s:
                return _ => _search is null ? throw new LanguageException(Messages.FailureOutsideSearch, s.Line, s.Column) : Signal.Failure;

            case BreakStmt: return _ => Signal.Break;
            case ContinueStmt: return _ => Signal.Continue;
            case ReturnStmt { Value: null }: return _ => Signal.Return;
            case ReturnStmt s:
                if (_returnsInteger)
                {
                    var number = PrepareInteger(s.Value!);
                    return frame =>
                    {
                        frame.IntegerResult = number(frame);
                        return Signal.Return;
                    };
                }
                var result = PrepareValue(s.Value!);
                return frame =>
                {
                    frame.Result = result(frame);
                    return Signal.Return;
                };

            default: throw new ArgumentException($"Unknown statement {stmt.GetType().Name}");
        }
    }

    // ---------- Variables ----------

    private static void Assign(Frame frame, VariablePlace place, object? value)
    {
        if (place.IsInteger) frame.Integers[place.Index] = Integer.From(value);
        else frame.Variables[place.Index] = value;
    }

    // An integer is not something that a constant has to protect, so const int is like int
    private Step PrepareVariable(VariableStmt s)
    {
        if (s.Value is not null && _program.IntegerNames.Contains(s))
        {
            var number = PrepareInteger(s.Value);
            var index = Declare(s.Name, s).Index;
            return frame =>
            {
                frame.Integers[index] = number(frame);
                return Signal.None;
            };
        }

        Value value;
        if (s.IsConstant)
        {
            value = PrepareConstant(s);
        }
        else if (s.Value is not null)
        {
            value = PrepareValue(s.Value);
        }
        else if (s.Argument is not null)
        {
            var argument = PrepareValue(s.Argument);
            value = frame => Expression.FunctionNamed(s.Name, (Expression)argument(frame)!);
        }
        else if (s.Type is NamedType { Name: "symbol" })
        {
            var symbol = Expression.SymbolNamed(s.Name);
            value = _ => symbol;
        }
        else
        {
            Declare(s.Name, s);
            return _ => Signal.None;
        }

        var place = Declare(s.Name, s).Index;
        return frame =>
        {
            frame.Variables[place] = value(frame);
            return Signal.None;
        };
    }

    private Step PrepareAssign(AssignStmt s)
    {
        var isSimple = s.Operator.Type == TokenType.Equal;
        var op = s.Operator.Type switch
        {
            TokenType.Equal or TokenType.PlusEqual => TokenType.Plus, // not used for =
            TokenType.MinusEqual => TokenType.Minus,
            TokenType.StarEqual => TokenType.Star,
            TokenType.PercentEqual => TokenType.Percent,
            _ => throw new ArgumentException($"Unknown operator {s.Operator.Text}")
        };

        if (s.Target is NameExpr name && !_program.OwnMembers.Contains(name)) return PrepareVariableAssign(_places[name.Name], s, op, isSimple);
        if (s.Target is IndexExpr element && IsInteger(element.Index))
        {
            if (isSimple) return PrepareElementAssign(element, s);
            if (IsInteger(element) && IsInteger(s.Value)) return PrepareElementChange(element, s, op);
        }

        var find = PrepareChangeable(s.Target);
        var (value, operation) = (PrepareValue(s.Value), Operations.For(op));
        if (isSimple)
        {
            return frame =>
            {
                var target = find(frame);
                Write(target, value(frame), s.Target);
                return Signal.None;
            };
        }
        return frame =>
        {
            var target = find(frame);
            var current = Read(target)!;
            Write(target, operation(current, value(frame)!, s.Value), s.Target);
            return Signal.None;
        };
    }

    private Step PrepareVariableAssign(VariablePlace variable, AssignStmt s, TokenType op, bool isSimple)
    {
        var place = variable.Index;
        if (variable.IsInteger)
        {
            if (!isSimple) return PrepareIntegerChange(place, s, op);
            var number = PrepareInteger(s.Value);
            return frame =>
            {
                frame.Integers[place] = number(frame);
                return Signal.None;
            };
        }

        var (value, operation) = (PrepareValue(s.Value), Operations.For(op));
        if (isSimple)
        {
            return frame =>
            {
                frame.Variables[place] = value(frame);
                return Signal.None;
            };
        }
        return frame =>
        {
            var current = frame.Variables[place]!;
            frame.Variables[place] = operation(current, value(frame)!, s.Value);
            return Signal.None;
        };
    }

    // The most common case, v[i] = x;
    private Step PrepareElementAssign(IndexExpr element, AssignStmt s)
    {
        var (container, index, value) = (PrepareValue(element.Target), PrepareInteger(element.Index), PrepareValue(s.Value));
        return frame =>
        {
            var found = container(frame)!;
            var position = index(frame);
            if (found is List<object?> list && position.IsIndex(list.Count, out var i))
            {
                RequireChangeable(found, element);
                var result = value(frame);
                if (i < list.Count) list[i] = result;
                else Write(new Place(null, found, i), result, element);
                return Signal.None;
            }
            var target = Changeable(FindElement(found, position, element.Index), element);
            Write(target, value(frame), element);
            return Signal.None;
        };
    }

    private Step PrepareSwap(SwapStmt s)
    {
        var (findLeft, findRight) = (PrepareChangeable(s.Left), PrepareChangeable(s.Right));
        return frame =>
        {
            var (left, right) = (findLeft(frame), findRight(frame));
            if (left.Container is List<object?> list && right.Container is List<object?> other)
            {
                (list[left.Index], other[right.Index]) = (other[right.Index], list[left.Index]);
                return Signal.None;
            }
            var (a, b) = (Read(left), Read(right));
            Write(left, b, s.Left);
            Write(right, a, s.Right);
            return Signal.None;
        };
    }

    // The checker finds most changes of a constant, but a list can also have another name
    private PlaceFinder PrepareChangeable(Expr target)
    {
        switch (target)
        {
            case NameExpr name when _program.OwnMembers.Contains(name):
                return frame => Changeable(new Place(name.Name, frame.Self, 0), target);
            case NameExpr name:
                var (isInteger, variable) = _places[name.Name];
                return isInteger ? frame => new Place(null, frame.Integers, variable) : frame => new Place(null, frame.Variables, variable);
            case FieldExpr field:
                var item = PrepareValue(field.Target);
                return frame => Changeable(new Place(field.Name, item(frame), 0), target);
            default:
                var index = (IndexExpr)target;
                var (container, position) = (PrepareValue(index.Target), PreparePosition(index));
                return frame =>
                {
                    var found = container(frame)!;
                    return Changeable(position(found, frame), target);
                };
        }
    }

    private Place Changeable(Place place, Expr position)
    {
        RequireChangeable(place.Container, position);
        return place;
    }

    private void RequireChangeable(object? container, Expr position)
    {
        if (_constantContents.OwnerOf(container) is { } constant)
        {
            throw new LanguageException(Messages.ConstantContents(constant), position.Line, position.Column);
        }
    }

    // Finds an element in its container, which is already known
    private Func<object, Frame, Place> PreparePosition(IndexExpr element)
    {
        if (IsInteger(element.Index))
        {
            var number = PrepareInteger(element.Index);
            return (container, frame) => FindElement(container, number(frame), element.Index);
        }
        var position = PrepareValue(element.Index);
        return (container, frame) => FindElement(container, position(frame)!, element.Index);
    }

    private static Place FindElement(object container, Integer position, Expr expr) => container is SortedDictionary<object, object?>
        ? new Place(null, container, 0, position.ToObject())
        : new Place(null, container, FindIndex(container, position, expr));

    private static Place FindElement(object container, object position, Expr expr) => container is SortedDictionary<object, object?>
        ? new Place(null, container, 0, position)
        : new Place(null, container, FindIndex(container, Integer.From(position), expr));

    private static object? Read(Place place) => place.Container switch
    {
        List<object?> list => list[place.Index],
        object?[] variables => variables[place.Index],
        Integer[] integers => integers[place.Index].ToObject(),
        MoiObject item => item[place.Field!],
        SortedDictionary<object, object?> map => map.GetValueOrDefault(place.Key!),
        var bits => Operations.Box(((BitSet)bits!)[place.Index])
    };

    private static void Write(Place place, object? value, Expr target)
    {
        switch (place.Container)
        {
            case List<object?> list:
                // In v[2] = removeAt(v, 0); the list is shorter by now
                if (place.Index >= list.Count) throw new LanguageException(Messages.NoSuchIndex(place.Index, list.Count), target.Line, target.Column);
                list[place.Index] = value;
                break;
            case object?[] variables: variables[place.Index] = value; break;
            case Integer[] integers: integers[place.Index] = Integer.From(value); break;
            case MoiObject item: item[place.Field!] = value; break;
            case SortedDictionary<object, object?> map: map[place.Key!] = value; break;
            case BitSet bits: bits[place.Index] = (bool)value!; break;
        }
    }

    private static int FindIndex(object container, Integer index, Expr position)
    {
        if (container is BitSet) return Operations.At(position, () => Builtins.BitIndex(index.ToBigInteger()));

        var count = container is string text ? text.Length : ((List<object?>)container).Count;
        return index.IsIndex(count, out var place)
            ? place
            : throw new LanguageException(Messages.NoSuchIndex(index.ToBigInteger(), count), position.Line, position.Column);
    }

    // ---------- Choices ----------

    private Step PrepareIf(IfStmt s)
    {
        var (condition, then) = (PrepareTest(s.Condition), PrepareBlock(s.Then));
        if (s.Else is null) return frame => condition(frame) ? then(frame) : Signal.None;
        var otherwise = Prepare(s.Else);
        return frame => condition(frame) ? then(frame) : otherwise(frame);
    }

    private Step PrepareSwitch(SwitchStmt s)
    {
        var value = PrepareValue(s.Value);
        var areEqual = Operations.ComparisonFor(TokenType.EqualEqual)!;
        var cases = s.Cases.Select(item => (Values: PrepareAll(item.Values), Places: item.Values, Body: PrepareBlock(item.Body))).ToArray();
        var otherwise = s.Default is null ? null : PrepareBlock(s.Default);
        return frame =>
        {
            var wanted = value(frame);
            foreach (var (values, places, body) in cases)
            {
                for (var i = 0; i < values.Length; i++)
                {
                    if (areEqual(wanted, values[i](frame), places[i])) return body(frame);
                }
            }
            return otherwise is null ? Signal.None : otherwise(frame);
        };
    }

    // Goes through the branches in order. A failed one leaves no trace.
    private Step PrepareSearch(SearchStmt s)
    {
        var body = PrepareBlock(s.Body);
        var otherwise = s.Else is null ? null : PrepareBlock(s.Else);
        return frame => ExecuteSearch(frame, s.IsAll, body, otherwise);
    }

    private Signal ExecuteSearch(Frame frame, bool isAll, Step body, Step? otherwise)
    {
        var (outer, showSteps) = (_search, _showSteps);
        var search = new ChoiceSearch();
        var restoreRandom = _random.SaveState();
        var snapshot = new Snapshot(frame);
        var isFound = false;
        do
        {
            StartAgain();
            search.StartBranch();
            _search = search;
            Signal signal;
            try
            {
                signal = body(frame);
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
            if (!isAll) return signal == Signal.Return ? signal : Signal.None;
            isFound = true;
            restoreRandom = _random.SaveState();
            showSteps = _showSteps;
            snapshot = new Snapshot(frame);
        } while (search.MoveNext());

        StartAgain();
        return isFound || otherwise is null ? Signal.None : otherwise(frame);

        void StartAgain()
        {
            snapshot.Restore();
            (_showSteps, _search) = (showSteps, outer);
            restoreRandom();
        }
    }

    // ---------- Loops ----------

    private Step PrepareWhile(WhileStmt s)
    {
        var (condition, body) = (PrepareTest(s.Condition), PrepareBlock(s.Body));
        return frame =>
        {
            while (condition(frame))
            {
                var signal = body(frame);
                if (signal == Signal.Break) break;
                if (LeavesLoops(signal)) return signal;
            }
            return Signal.None;
        };
    }

    private Step PrepareDoWhile(DoWhileStmt s)
    {
        var body = PrepareBlock(s.Body);
        var condition = PrepareTest(s.Condition);
        return frame =>
        {
            do
            {
                var signal = body(frame);
                if (signal == Signal.Break) break;
                if (LeavesLoops(signal)) return signal;
            } while (condition(frame));
            return Signal.None;
        };
    }

    private Step PrepareFor(ForStmt s)
    {
        var initializer = Prepare(s.Initializer);
        var condition = PrepareTest(s.Condition);
        var body = PrepareBlock(s.Body);
        var next = Prepare(s.Step);
        return frame =>
        {
            for (initializer(frame); condition(frame); next(frame))
            {
                var signal = body(frame);
                if (signal == Signal.Break) break;
                if (LeavesLoops(signal)) return signal;
            }
            return Signal.None;
        };
    }

    private Step PrepareForEach(ForEachStmt s)
    {
        var source = PrepareValue(s.Source);
        var place = Declare(s.Name, s);
        var body = PrepareBlock(s.Body);
        return frame =>
        {
            foreach (var item in LoopItems(source(frame)!))
            {
                Assign(frame, place, item);
                var signal = body(frame);
                if (signal == Signal.Break) break;
                if (LeavesLoops(signal)) return signal;
            }
            return Signal.None;
        };
    }

    // A copy, so that the body of the loop can change the collection safely
    private static object?[] LoopItems(object source) => source switch
    {
        string text => [.. text.Select(character => character.ToString())],
        SortedDictionary<object, object?> map => [.. map.Keys],
        var collection => [.. Values.Items(collection)!]
    };
}
