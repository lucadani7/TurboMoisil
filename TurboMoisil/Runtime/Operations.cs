using System.Numerics;
using TurboMoisil.Language;

namespace TurboMoisil.Runtime;

/// <summary>
/// The operators of a program. Integers and doubles are by far the most common, so they come first here,
/// and Arithmetic takes care of everything else.
/// </summary>
public static class Operations
{
    /// <summary>The place in the source is for errors.</summary>
    public delegate object Operation(object a, object b, Expr place);

    /// <summary>The answer of a comparison.</summary>
    public delegate bool Comparison(object? a, object? b, Expr place);

    private const int SmallestShared = -128;
    private const int LargestShared = 1023;

    // Small numbers appear all the time, so they are not created again
    private static readonly object[] SharedIntegers =
        [.. Enumerable.Range(SmallestShared, LargestShared - SmallestShared + 1).Select(object (number) => new BigInteger(number))];

    public static readonly object True = true;
    public static readonly object False = false;

    public static object Box(bool value) => value ? True : False;

    public static object Box(BigInteger value) =>
        value >= SmallestShared && value <= LargestShared ? SharedIntegers[(int)value - SmallestShared] : value;

    public static Operation For(TokenType op) => op switch
    {
        TokenType.Plus => (a, b, place) => (a, b) switch
        {
            (BigInteger x, BigInteger y) => Box(x + y),
            (double x, double y) when double.IsFinite(x + y) => x + y,
            _ => Other(TokenType.Plus, a, b, place)
        },
        TokenType.Minus => (a, b, place) => (a, b) switch
        {
            (BigInteger x, BigInteger y) => Box(x - y),
            (double x, double y) when double.IsFinite(x - y) => x - y,
            _ => Other(TokenType.Minus, a, b, place)
        },
        TokenType.Star => (a, b, place) => (a, b) switch
        {
            (BigInteger x, BigInteger y) => Box(x * y),
            (double x, double y) when double.IsFinite(x * y) => x * y,
            _ => Other(TokenType.Star, a, b, place)
        },
        TokenType.Percent => (a, b, place) =>
            a is BigInteger x && b is BigInteger { IsZero: false } y ? Box(BigInteger.Remainder(x, y)) : Other(TokenType.Percent, a, b, place),
        TokenType.Ampersand => (a, b, place) =>
            a is BigInteger x && b is BigInteger y ? Box(x & y) : Other(TokenType.Ampersand, a, b, place),
        TokenType.Pipe => (a, b, place) =>
            a is BigInteger x && b is BigInteger y ? Box(x | y) : Other(TokenType.Pipe, a, b, place),
        TokenType.Caret => (a, b, place) =>
            a is BigInteger x && b is BigInteger y ? Box(x ^ y) : Other(TokenType.Caret, a, b, place),
        _ => (a, b, place) => Other(op, a, b, place)
    };

    /// <summary>For the operators that compare, or null for the others.</summary>
    public static Comparison? ComparisonFor(TokenType op) => op switch
    {
        TokenType.EqualEqual => AreEqual,
        TokenType.BangEqual => (a, b, place) => !AreEqual(a, b, place),
        TokenType.Less => (a, b, place) => (a, b) switch
        {
            (BigInteger x, BigInteger y) => x < y,
            (double x, double y) => x < y,
            _ => (bool)Other(TokenType.Less, a!, b!, place)
        },
        TokenType.LessEqual => (a, b, place) => (a, b) switch
        {
            (BigInteger x, BigInteger y) => x <= y,
            (double x, double y) => x <= y,
            _ => (bool)Other(TokenType.LessEqual, a!, b!, place)
        },
        TokenType.Greater => (a, b, place) => (a, b) switch
        {
            (BigInteger x, BigInteger y) => x > y,
            (double x, double y) => x > y,
            _ => (bool)Other(TokenType.Greater, a!, b!, place)
        },
        TokenType.GreaterEqual => (a, b, place) => (a, b) switch
        {
            (BigInteger x, BigInteger y) => x >= y,
            (double x, double y) => x >= y,
            _ => (bool)Other(TokenType.GreaterEqual, a!, b!, place)
        },
        _ => null
    };

    private static bool AreEqual(object? a, object? b, Expr place) =>
        a is BigInteger x && b is BigInteger y ? x == y : At(place, () => Values.AreEqual(a, b));

    private static object Other(TokenType op, object a, object b, Expr place) => At(place, () => Arithmetic.Binary(op, a, b));

    /// <summary>Adds the place in the source to an error from an operation.</summary>
    public static T At<T>(Expr place, Func<T> operation)
    {
        try
        {
            return operation();
        }
        catch (RuntimeException error)
        {
            throw new LanguageException(error.Message, place.Line, place.Column);
        }
    }
}
