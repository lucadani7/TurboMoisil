using System.Numerics;
using TurboMoisil.Language;
using static TurboMoisil.Runtime.IntegerOperators;

namespace TurboMoisil.Runtime;

// Most of the time of a program goes into loops with integers. The type checker knows which expressions are integers,
// so they are calculated without making an object for each result.
public sealed partial class Interpreter
{
    private delegate Integer IntegerValue(Frame frame);

    // Where an operator takes a number from. With variables and constants, there is no other function to call.
    private interface IOperand { Integer Of(Frame frame); }

    private readonly struct VariableOperand(int place) : IOperand
    {
        public Integer Of(Frame frame) => frame.Integers[place];
    }

    private readonly struct ConstantOperand(Integer value) : IOperand
    {
        public Integer Of(Frame frame) => value;
    }

    private readonly struct OtherOperand(IntegerValue value) : IOperand
    {
        public Integer Of(Frame frame) => value(frame);
    }

    // Not for the 5 in double x = 5; which becomes something else
    private bool IsInteger(Expr expr) => _program.Integers.Contains(expr) && !_program.Conversions.ContainsKey(expr);

    // For an expression that gives an int
    private IntegerValue PrepareInteger(Expr expr)
    {
        if (IsInteger(expr) && TryPrepareInteger(expr) is { } direct) return direct;
        var value = PrepareValue(expr);
        return frame => Integer.From(value(frame));
    }

    // Null for the integers that come as objects, for example from a map or from most functions
    private IntegerValue? TryPrepareInteger(Expr expr)
    {
        switch (expr)
        {
            case IntegerExpr e:
                var number = Integer.From(e.Value);
                return _ => number;
            case NameExpr e: return TryPrepareIntegerName(e);
            case IndexExpr e when IsInteger(e.Index): return PrepareIntegerElement(e);
            case UnaryExpr { Operator.Type: TokenType.Minus } e:
                var opposite = PrepareInteger(e.Operand);
                return frame => -opposite(frame);
            case UnaryExpr { Operator.Type: TokenType.Tilde } e:
                var bits = PrepareInteger(e.Operand);
                return frame => ~bits(frame);
            case BinaryExpr e when IsInteger(e.Left) && IsInteger(e.Right): return TryPrepareOperator(e.Operator.Type, e.Left, e.Right, e);
            case ConditionalExpr e:
                var (condition, then, otherwise) = (PrepareTest(e.Condition), PrepareInteger(e.Then), PrepareInteger(e.Else));
                return frame => condition(frame) ? then(frame) : otherwise(frame);
            case MethodCallExpr e:
                var method = PrepareMethodCall(e);
                return frame => method(frame).IntegerResult;
            case CallExpr e when TryPrepareOwnFunction(e) is { } call: return frame => call(frame).IntegerResult;
            case CallExpr e when IsBuiltin(e): return TryPrepareIntegerFunction(e);
            default: return null;
        }
    }

    private IntegerValue? TryPrepareIntegerName(NameExpr e)
    {
        if (_program.Constants.Contains(e) || _program.OwnMembers.Contains(e)) return null;
        if (_places.TryGetValue(e.Name, out var place))
        {
            var index = place.Index;
            return place.IsInteger ? frame => frame.Integers[index] : null;
        }
        if (!_constants.TryGetValue(e.Name, out var known)) return null;
        var constant = Integer.From(known);
        return _ => constant;
    }

    private IntegerValue PrepareIntegerElement(IndexExpr e)
    {
        var (target, index) = (PrepareValue(e.Target), PrepareInteger(e.Index));
        return frame =>
        {
            var container = target(frame)!;
            var position = index(frame);
            return container is List<object?> list && position.IsIndex(list.Count, out var i)
                ? Integer.From(list[i])
                : Integer.From(Read(FindElement(container, position, e.Index)));
        };
    }

    private IntegerValue? TryPrepareIntegerFunction(CallExpr e)
    {
        switch (e.Function, e.Arguments.Count)
        {
            case ("len", 1):
                var value = PrepareValue(e.Arguments[0]);
                return frame => value(frame) switch
                {
                    List<object?> list => list.Count,
                    string text => text.Length,
                    var other => Integer.From(Operations.At(e, () => Builtins.Call("len", [other], null)))
                };
            case ("abs", 1) when IsInteger(e.Arguments[0]):
                var number = PrepareInteger(e.Arguments[0]);
                return frame =>
                {
                    var result = number(frame);
                    return result < 0 ? -result : result;
                };
            case (_, 2) when IsInteger(e.Arguments[0]) && IsInteger(e.Arguments[1]):
                var (a, b) = (e.Arguments[0], e.Arguments[1]);
                return e.Function switch
                {
                    "intdiv" => Combine<Quotient>(a, b, e),
                    "mod" => Combine<Modulo>(a, b, e),
                    "min" => Combine<Smallest>(a, b, e),
                    "max" => Combine<Largest>(a, b, e),
                    _ => null
                };
            default: return null;
        }
    }

    // ---------- Operators ----------

    private IntegerValue? TryPrepareOperator(TokenType op, Expr left, Expr right, Expr place)
    {
        switch (op)
        {
            case TokenType.Plus: return Combine<Add>(left, right, place);
            case TokenType.Minus: return Combine<Subtract>(left, right, place);
            case TokenType.Star: return Combine<Multiply>(left, right, place);
            case TokenType.Percent: return Combine<Remainder>(left, right, place);
            case TokenType.Ampersand: return Combine<And>(left, right, place);
            case TokenType.Pipe: return Combine<Or>(left, right, place);
            case TokenType.Caret: return Combine<Xor>(left, right, place);
            case TokenType.StarStar when right is IntegerExpr exponent && exponent.Value == 2:
                var value = PrepareInteger(left);
                return frame =>
                {
                    var number = value(frame);
                    return number * number;
                };
            default: return null;
        }
    }

    private Test? TryPrepareComparison(BinaryExpr e)
    {
        if (!IsInteger(e.Left) || !IsInteger(e.Right)) return null;
        return e.Operator.Type switch
        {
            TokenType.EqualEqual => Compare<IsEqual>(e),
            TokenType.BangEqual => Compare<IsDifferent>(e),
            TokenType.Less => Compare<IsLess>(e),
            TokenType.LessEqual => Compare<IsLessOrEqual>(e),
            TokenType.Greater => Compare<IsGreater>(e),
            TokenType.GreaterEqual => Compare<IsGreaterOrEqual>(e),
            _ => null
        };
    }

    // The left one is prepared first, because it is also calculated first
    private IOperand PrepareOperand(Expr expr) => expr switch
    {
        IntegerExpr number => new ConstantOperand(Integer.From(number.Value)),
        NameExpr name when !_program.OwnMembers.Contains(name) && _places.TryGetValue(name.Name, out var place) && place.IsInteger => new VariableOperand(place.Index),
        _ => new OtherOperand(PrepareInteger(expr))
    };

    private IntegerValue Combine<TOperator>(Expr left, Expr right, Expr place) where TOperator : struct, IIntegerOperator
    {
        return (PrepareOperand(left), PrepareOperand(right)) switch
        {
            (VariableOperand a, VariableOperand b) => With(a, b),
            (VariableOperand a, ConstantOperand b) => With(a, b),
            (VariableOperand a, var b) => With(a, Other(b)),
            (var a, VariableOperand b) => With(Other(a), b),
            (var a, ConstantOperand b) => With(Other(a), b),
            var (a, b) => With(Other(a), Other(b))
        };

        IntegerValue With<TLeft, TRight>(TLeft a, TRight b) where TLeft : struct, IOperand where TRight : struct, IOperand =>
            frame => TOperator.Apply(a.Of(frame), b.Of(frame), place);
    }

    private Test Compare<TComparison>(BinaryExpr e) where TComparison : struct, IIntegerComparison
    {
        return (PrepareOperand(e.Left), PrepareOperand(e.Right)) switch
        {
            (VariableOperand a, VariableOperand b) => With(a, b),
            (VariableOperand a, ConstantOperand b) => With(a, b),
            (VariableOperand a, var b) => With(a, Other(b)),
            (var a, VariableOperand b) => With(Other(a), b),
            (var a, ConstantOperand b) => With(Other(a), b),
            var (a, b) => With(Other(a), Other(b))
        };

        static Test With<TLeft, TRight>(TLeft a, TRight b) where TLeft : struct, IOperand where TRight : struct, IOperand =>
            frame => TComparison.Apply(a.Of(frame), b.Of(frame));
    }

    private static OtherOperand Other(IOperand operand) => operand is OtherOperand other ? other : new OtherOperand(operand.Of);

    // ---------- Assignments ----------

    // For x += value; where x is an integer
    private Step PrepareIntegerChange(int place, AssignStmt s, TokenType op)
    {
        return op switch
        {
            TokenType.Plus => Change<Add>(),
            TokenType.Minus => Change<Subtract>(),
            TokenType.Star => Change<Multiply>(),
            _ => Change<Remainder>()
        };

        Step Change<TOperator>() where TOperator : struct, IIntegerOperator => PrepareOperand(s.Value) switch
        {
            ConstantOperand number => With<TOperator, ConstantOperand>(number),
            VariableOperand variable => With<TOperator, VariableOperand>(variable),
            var other => With<TOperator, OtherOperand>(Other(other))
        };

        Step With<TOperator, TOperand>(TOperand value) where TOperator : struct, IIntegerOperator where TOperand : struct, IOperand => frame =>
        {
            frame.Integers[place] = TOperator.Apply(frame.Integers[place], value.Of(frame), s.Value);
            return Signal.None;
        };
    }

    // For v[i] += value; where the elements are integers
    private Step PrepareElementChange(IndexExpr element, AssignStmt s, TokenType op)
    {
        return op switch
        {
            TokenType.Plus => Change<Add>(),
            TokenType.Minus => Change<Subtract>(),
            TokenType.Star => Change<Multiply>(),
            _ => Change<Remainder>()
        };

        Step Change<TOperator>() where TOperator : struct, IIntegerOperator
        {
            var (container, index, value) = (PrepareValue(element.Target), PrepareInteger(element.Index), PrepareInteger(s.Value));
            return frame =>
            {
                var found = container(frame)!;
                var position = index(frame);
                if (found is List<object?> list && position.IsIndex(list.Count, out var i))
                {
                    RequireChangeable(found, element);
                    var result = TOperator.Apply(Integer.From(list[i]), value(frame), s.Value).ToObject();
                    if (i < list.Count) list[i] = result;
                    else Write(new Place(null, found, i), result, element);
                    return Signal.None;
                }
                var target = Changeable(FindElement(found, position, element.Index), element);
                var current = Integer.From(Read(target));
                Write(target, TOperator.Apply(current, value(frame), s.Value).ToObject(), element);
                return Signal.None;
            };
        }
    }
}
