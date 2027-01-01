using System.Numerics;
using TurboMoisil.Algorithms;
using TurboMoisil.Language;
using TurboMoisil.Logic;
using TurboMoisil.Symbolic;

namespace TurboMoisil.Runtime;

/// <summary>Operators on numbers, formulas, strings, lists and bitsets. The type checker has already checked the operands.</summary>
public static class Arithmetic
{
    // Keeps a mistake like 9 ** 999999999 from using all the memory
    private const long MaxBits = 100_000_000;

    // Up to here, every integer is also a double
    private const long LargestExact = 1L << 53;

    // ---------- Conversions ----------

    // int, rational, double, complex: each fits in the next
    private static int Rank(object number) => number switch
    {
        BigInteger => 0,
        Rational => 1,
        double => 2,
        Complex => 3,
        _ => throw new ArgumentException($"{number.GetType().Name} is not a number")
    };

    private static object ToRank(object number, int rank) => rank switch
    {
        0 => number,
        1 => ToRational(number),
        2 => ToDouble(number),
        _ => ToComplex(number)
    };

    /// <summary>Converts the narrower of two numbers, so that both have the same type.</summary>
    public static (object, object) Widen(object a, object b)
    {
        var (rankA, rankB) = (Rank(a), Rank(b));
        if (rankA == rankB) return (a, b);
        var rank = Math.Max(rankA, rankB);
        return (ToRank(a, rank), ToRank(b, rank));
    }

    /// <summary>Changes a number or a formula to int, rational, double, complex or expr, a bool to lukamoi, and a bool or a symbol to a formula of logic.</summary>
    public static object Convert(object number, string type) => type switch
    {
        "matrix" => Matrix.From(number),
        "lukamoi" => LukamoiLogic.From(number),
        "formula" => Proposition.From(number),
        "expr" => Expression.From(number),
        _ when number is Expression formula => formula.ToNumber(type),
        "int" => ToInt(number),
        "rational" => ToRational(number),
        "double" => ToDouble(number),
        "complex" => ToComplex(number),
        _ => throw new ArgumentException($"{type} is not a type of number")
    };

    // Drops the decimals: 2.7 is 2, and -2.7 is -2
    private static BigInteger ToInt(object number)
    {
        if (number is BigInteger n) return n;
        var r = ToRational(number);
        return BigInteger.Divide(r.Numerator, r.Denominator);
    }

    private static Rational ToRational(object number) => number switch
    {
        BigInteger n => new Rational(n, 1),
        Rational r => r,
        _ => Rational.FromDouble((double)number)
    };

    private static double ToDouble(object number) => number switch
    {
        double d => d,
        BigInteger n when n >= -LargestExact && n <= LargestExact => (double)n,
        _ => RequireFinite(ToRational(number).ToDouble())
    };

    private static Complex ToComplex(object number) => number is Complex c ? c : new Complex(ToDouble(number), 0);

    // Infinity and NaN would spread silently, so stop where they appear
    private static double RequireFinite(double value) =>
        double.IsFinite(value) ? value : throw new RuntimeException(Messages.DoubleOverflow);

    private static Complex RequireFinite(Complex value) =>
        Complex.IsFinite(value) ? value : throw new RuntimeException(Messages.DoubleOverflow);

    // ---------- Operators ----------

    public static object Unary(TokenType op, object value) => (op, value) switch
    {
        (TokenType.Bang, bool b) => !b,
        (TokenType.Tilde, BigInteger n) => ~n,
        (TokenType.Minus, BigInteger n) => -n,
        (TokenType.Minus, Rational r) => -r,
        (TokenType.Minus, double d) => -d,
        (TokenType.Minus, Complex c) => -c,
        (TokenType.Minus, Expression f) => -f,
        (TokenType.Minus, Matrix m) => -m,
        _ => throw new ArgumentException($"Unknown operator {op}")
    };

    public static object Binary(TokenType op, object a, object b)
    {
        switch (op, a, b)
        {
            case (TokenType.Plus, string x, string y): return x + y;
            case (TokenType.Plus, List<object?> x, List<object?> y): return new List<object?>([.. x, .. y]);
            case (TokenType.Plus, Distribution x, Distribution y): return x + y;
            case (TokenType.Ampersand, BitSet x, BitSet y): return x & y;
            case (TokenType.Pipe, BitSet x, BitSet y): return x | y;
            case (TokenType.Caret, BitSet x, BitSet y): return x ^ y;
            case (_, SortedSet<object?> x, SortedSet<object?> y): return Sets(op, x, y);
            case (TokenType.Plus, Matrix x, Matrix y): return x + y;
            case (TokenType.Minus, Matrix x, Matrix y): return x - y;
            case (TokenType.Star, Matrix x, Matrix y): return x * y;
            case (TokenType.StarStar, Matrix x, BigInteger n): return Matrix.Power(x, n);
            case (TokenType.Star, Matrix x, _): return Expression.From(b) * x;
            case (TokenType.Star, _, Matrix y): return Expression.From(a) * y;
            case (_, Expression, _) or (_, _, Expression): return Formulas(op, Expression.From(a), Expression.From(b));
            case (TokenType.StarStar, BigInteger or Rational, Rational): // 2 ** div(1, 2) is sqrt(2)
                return Formulas(op, Expression.From(a), Expression.From(b));
            case (TokenType.StarStar, _, BigInteger exponent): return Power(a, exponent);
            case (TokenType.Less, _, _): return Values.Compare(a, b) < 0;
            case (TokenType.LessEqual, _, _): return Values.Compare(a, b) <= 0;
            case (TokenType.Greater, _, _): return Values.Compare(a, b) > 0;
            case (TokenType.GreaterEqual, _, _): return Values.Compare(a, b) >= 0;
        }
        return Widen(a, b) switch
        {
            (BigInteger x, BigInteger y) => Integers(op, x, y),
            (Rational x, Rational y) => op switch
            {
                TokenType.Plus => x + y,
                TokenType.Minus => x - y,
                TokenType.Star => x * y,
                _ => throw new ArgumentException($"Unknown operator {op}")
            },
            (double x, double y) => op switch
            {
                TokenType.Plus => RequireFinite(x + y),
                TokenType.Minus => RequireFinite(x - y),
                TokenType.Star => RequireFinite(x * y),
                TokenType.StarStar => Power(x, y),
                _ => throw new ArgumentException($"Unknown operator {op}")
            },
            (Complex x, Complex y) => op switch
            {
                TokenType.Plus => RequireFinite(x + y),
                TokenType.Minus => RequireFinite(x - y),
                TokenType.Star => RequireFinite(x * y),
                TokenType.StarStar => RequireFinite(Complex.Pow(x, y)),
                _ => throw new ArgumentException($"Unknown operator {op}")
            },
            _ => throw new ArgumentException($"Unknown operator {op}")
        };
    }

    private static Expression Formulas(TokenType op, Expression a, Expression b) => op switch
    {
        TokenType.Plus => a + b,
        TokenType.Minus => a - b,
        TokenType.Star => a * b,
        TokenType.StarStar => Expression.Power(a, b),
        _ => throw new ArgumentException($"Unknown operator {op}")
    };

    private static SortedSet<object?> Sets(TokenType op, SortedSet<object?> a, SortedSet<object?> b)
    {
        var result = new SortedSet<object?>(a, Values.Order);
        switch (op)
        {
            case TokenType.Ampersand: result.IntersectWith(b); break;
            case TokenType.Pipe: result.UnionWith(b); break;
            case TokenType.Caret: result.SymmetricExceptWith(b); break;
            case TokenType.Minus: result.ExceptWith(b); break;
            default: throw new ArgumentException($"Unknown operator {op}");
        }
        return result;
    }

    private static BigInteger Integers(TokenType op, BigInteger a, BigInteger b) => op switch
    {
        TokenType.Plus => a + b,
        TokenType.Minus => a - b,
        TokenType.Star => a * b,
        TokenType.Percent => b.IsZero ? throw new RuntimeException(Messages.DivisionByZero) : a % b,
        TokenType.Ampersand => a & b,
        TokenType.Pipe => a | b,
        TokenType.Caret => a ^ b,
        TokenType.LessLess => ShiftLeft(a, b),
        TokenType.GreaterGreater => ShiftRight(a, b),
        _ => throw new ArgumentException($"Unknown operator {op}")
    };

    private static BigInteger ShiftLeft(BigInteger value, BigInteger count)
    {
        if (count.Sign < 0) throw new RuntimeException(Messages.NegativeShift);
        if (value.IsZero) return value;
        return count <= MaxBits ? value << (int)count : throw new RuntimeException(Messages.NumberTooLarge);
    }

    private static BigInteger ShiftRight(BigInteger value, BigInteger count)
    {
        if (count.Sign < 0) throw new RuntimeException(Messages.NegativeShift);
        if (count > int.MaxValue) return value.Sign < 0 ? BigInteger.MinusOne : BigInteger.Zero;
        return value >> (int)count;
    }

    private static object Power(object value, BigInteger exponent)
    {
        switch (value)
        {
            case BigInteger n:
                if (exponent.Sign < 0) throw new RuntimeException(Messages.NegativeExponent);
                if (exponent.IsZero) return BigInteger.One;
                if (BigInteger.Abs(n) <= 1) return exponent.IsEven ? n * n : n; // any exponent is fine for 0, 1 and -1
                return BigInteger.Pow(n, SmallExponent(n.GetBitLength(), exponent));

            case Rational r:
                if (r.Numerator.IsZero && exponent.Sign < 0) throw new RuntimeException(Messages.DivisionByZero);
                if (BigInteger.Abs(r.Numerator) <= 1 && r.Denominator.IsOne)
                {
                    return new Rational((BigInteger)Power(r.Numerator, BigInteger.Abs(exponent)), 1);
                }
                var bits = Math.Max(r.Numerator.GetBitLength(), r.Denominator.GetBitLength());
                return r.Power(SmallExponent(bits, exponent));

            case double d:
                return Power(d, ToDouble(exponent));

            default:
                return Power((Complex)value, exponent);
        }
    }

    private static int SmallExponent(long bits, BigInteger exponent) =>
        BigInteger.Abs(exponent) * bits <= MaxBits
            ? (int)exponent
            : throw new RuntimeException(Messages.NumberTooLarge);

    private static double Power(double value, double exponent)
    {
        if (value == 0 && exponent < 0) throw new RuntimeException(Messages.DivisionByZero);
        var result = Math.Pow(value, exponent);
        return double.IsNaN(result) ? throw new RuntimeException(Messages.NotRealPower) : RequireFinite(result);
    }

    // Repeated multiplication, so that the square of the imaginary unit is exactly -1
    private static Complex Power(Complex value, BigInteger exponent)
    {
        if (value == Complex.Zero && exponent.Sign < 0) throw new RuntimeException(Messages.DivisionByZero);
        var result = Complex.One;
        for (var rest = BigInteger.Abs(exponent); !rest.IsZero; rest >>= 1)
        {
            if (!rest.IsEven) result = RequireFinite(result * value);
            if (rest > 1) value = RequireFinite(value * value);
        }
        return exponent.Sign < 0 ? RequireFinite(Complex.One / result) : result;
    }

    // ---------- Division and square root ----------

    // Two ints give a rational. The rest keep the wider type.
    public static object Divide(object a, object b, Action<string>? step = null)
    {
        if (a is Expression || b is Expression) return Expression.Divide(Expression.From(a), Expression.From(b), step);
        var (left, right) = Widen(a, b);
        if (IsZero(right)) throw new RuntimeException(Messages.DivisionByZero);
        return (left, right) switch
        {
            (BigInteger x, BigInteger y) => new Rational(x, y),
            (Rational x, Rational y) => x / y,
            (double x, double y) => RequireFinite(x / y),
            (Complex x, Complex y) => RequireFinite(x / y),
            _ => throw new ArgumentException("Unknown numbers")
        };
    }

    public static BigInteger DivideIntegers(BigInteger a, BigInteger b) =>
        b.IsZero ? throw new RuntimeException(Messages.DivisionByZero) : BigInteger.Divide(a, b);

    private static bool IsZero(object number) => number switch
    {
        BigInteger n => n.IsZero,
        Rational r => r.Numerator.IsZero,
        double d => d == 0,
        _ => (Complex)number == Complex.Zero
    };

    public static object SquareRoot(object value, Action<string>? step = null) => value switch
    {
        double and < 0 => throw new RuntimeException(Messages.NegativeSquareRoot),
        double d => (object)Math.Sqrt(d), // without the cast, C# would turn it into a Complex
        Complex c => Complex.Sqrt(c),
        _ => Expression.SquareRoot(Expression.From(value), step)
    };

    // ---------- Functions ----------

    /// <summary>The distance from 0. For a formula with symbols it is sqrt(x ** 2).</summary>
    public static object Absolute(object value) => value switch
    {
        BigInteger n => BigInteger.Abs(n),
        Rational r => r.Numerator.Sign < 0 ? -r : r,
        double d => Math.Abs(d),
        Complex c => RequireFinite(Complex.Abs(c)),
        _ => ((Expression)value).Absolute()
    };

    /// <summary>floor goes down, ceil goes up, and round goes to the nearest integer, where a half goes away from 0.</summary>
    public static BigInteger ToInteger(string function, object value)
    {
        if (value is Expression formula) return formula.ToInteger(function);
        var number = ToRational(value);
        return function switch
        {
            "floor" => number.Floor(),
            "ceil" => -(-number).Floor(),
            _ => number.Round(0).Numerator
        };
    }

    /// <summary>The sum or the product of a list, where start is the result for an empty one.</summary>
    public static object Combine(TokenType op, List<object?> items, BigInteger start)
    {
        return items.Count == 0 ? start : Join(0, items.Count);

        // In halves, because it is faster to multiply large numbers of the same size
        object Join(int from, int to)
        {
            if (to - from == 1) return items[from]!;
            var middle = from + (to - from) / 2;
            return Binary(op, Join(from, middle), Join(middle, to));
        }
    }

    /// <summary>exp, ln, sin, cos, tan, arcsin, arccos or arctan. The result is exact unless the value is a double or complex.</summary>
    public static object Function(string name, object value) => value switch
    {
        double and <= 0 when name == "ln" => throw new RuntimeException(Messages.LogNeedsPositive(Values.Format(value))),
        double and (< -1 or > 1) when name is "arcsin" or "arccos" =>
            throw new RuntimeException(Messages.ArcOutside(name, Values.Format(value))),
        double d => RequireFinite(name switch
        {
            "exp" => Math.Exp(d),
            "ln" => Math.Log(d),
            "sin" => Math.Sin(d),
            "cos" => Math.Cos(d),
            "arcsin" => Math.Asin(d),
            "arccos" => Math.Acos(d),
            "arctan" => Math.Atan(d),
            _ => Math.Tan(d)
        }),
        Complex c when name == "ln" && c == Complex.Zero => throw new RuntimeException(Messages.LogNeedsPositive("0")),
        Complex c => RequireFinite(name switch
        {
            "exp" => Complex.Exp(c),
            "ln" => Complex.Log(c),
            "sin" => Complex.Sin(c),
            "cos" => Complex.Cos(c),
            "arcsin" => Complex.Asin(c),
            "arccos" => Complex.Acos(c),
            "arctan" => Complex.Atan(c),
            _ => Complex.Tan(c)
        }),
        _ => Expression.Function(name, Expression.From(value))
    };

    public static object Logarithm(object value, object @base, Action<string>? step = null)
    {
        if (value is Expression || @base is Expression || Rank(value) < 2 && Rank(@base) < 2)
        {
            var (inside, bottom) = (Expression.From(value), Expression.From(@base));
            var result = Expression.Logarithm(inside, bottom);
            if (inside.Formula.HasSymbols && Steps.SimplerLogarithm(inside.Formula, bottom.Formula, result.Formula) is { } text) step?.Invoke(text);
            return result;
        }
        var (left, right) = Widen(value, @base);
        var (top, divisor) = (Function("ln", left), Function("ln", right));
        if (IsZero(divisor)) throw new RuntimeException(Messages.LogBaseOne);
        return (left, right) switch
        {
            // These two are more precise than dividing: the logarithm of 1000 in base 10 is exactly 3
            (double x, 2.0) => Math.Log2(x),
            (double x, 10.0) => Math.Log10(x),
            _ => Divide(top, divisor)
        };
    }
}
