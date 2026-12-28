using System.Numerics;

namespace TurboMoisil.Runtime;

/// <summary>The functions that appear in almost every loop, for their usual arguments. Builtins does the rest.</summary>
public static class QuickFunctions
{
    public delegate object? QuickFunction(object?[] arguments);

    /// <summary>What a function returns when it leaves these arguments to Builtins.</summary>
    public static readonly object NotHandled = new();

    public static QuickFunction? Find(string name) => name switch
    {
        "len" => arguments => arguments[0] switch
        {
            List<object?> list => Operations.Box(new BigInteger(list.Count)),
            string text => Operations.Box(new BigInteger(text.Length)),
            _ => NotHandled
        },
        "append" => arguments =>
        {
            ((List<object?>)arguments[0]!).Add(arguments[1]);
            return null;
        },
        "min" => arguments => arguments is [BigInteger a, BigInteger b] ? arguments[a <= b ? 0 : 1] : NotHandled,
        "max" => arguments => arguments is [BigInteger a, BigInteger b] ? arguments[a >= b ? 0 : 1] : NotHandled,
        "abs" => arguments => arguments[0] is BigInteger { Sign: >= 0 } ? arguments[0] : NotHandled,
        "mod" => arguments => arguments is [BigInteger { Sign: >= 0 } a, BigInteger { Sign: > 0 } b] ? Operations.Box(BigInteger.Remainder(a, b)) : NotHandled,
        "intdiv" => arguments => arguments is [BigInteger a, BigInteger { IsZero: false } b] ? Operations.Box(BigInteger.Divide(a, b)) : NotHandled,
        _ => null
    };
}
