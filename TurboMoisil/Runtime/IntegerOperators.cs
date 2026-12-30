using System.Numerics;
using TurboMoisil.Language;

namespace TurboMoisil.Runtime;

/// <summary>An operator with two integers. As a type, and not as a function, it becomes a part of the code that uses it.</summary>
public interface IIntegerOperator
{
    /// <summary>The place in the source is for errors.</summary>
    static abstract Integer Apply(Integer a, Integer b, Expr place);
}

/// <summary>A comparison of two integers.</summary>
public interface IIntegerComparison
{
    static abstract bool Apply(Integer a, Integer b);
}

/// <summary>The operators and the comparisons of integers, and the functions that are as common as them.</summary>
public static class IntegerOperators
{
    public readonly struct Add : IIntegerOperator { public static Integer Apply(Integer a, Integer b, Expr place) => a + b; }
    public readonly struct Subtract : IIntegerOperator { public static Integer Apply(Integer a, Integer b, Expr place) => a - b; }
    public readonly struct Multiply : IIntegerOperator { public static Integer Apply(Integer a, Integer b, Expr place) => a * b; }
    public readonly struct And : IIntegerOperator { public static Integer Apply(Integer a, Integer b, Expr place) => a & b; }
    public readonly struct Or : IIntegerOperator { public static Integer Apply(Integer a, Integer b, Expr place) => a | b; }
    public readonly struct Xor : IIntegerOperator { public static Integer Apply(Integer a, Integer b, Expr place) => a ^ b; }

    public readonly struct Remainder : IIntegerOperator
    {
        public static Integer Apply(Integer a, Integer b, Expr place) => b.IsZero ? throw DivisionByZero(place) : a % b;
    }

    public readonly struct Quotient : IIntegerOperator
    {
        public static Integer Apply(Integer a, Integer b, Expr place) => b.IsZero ? throw DivisionByZero(place) : a / b;
    }

    /// <summary>The remainder from mathematics, which is never negative.</summary>
    public readonly struct Modulo : IIntegerOperator
    {
        public static Integer Apply(Integer a, Integer b, Expr place) => a >= 0 && b > 0
            ? a % b
            : Integer.From(Operations.At(place, () => Builtins.Call("mod", [a.ToObject(), b.ToObject()], null)));
    }

    public readonly struct Smallest : IIntegerOperator { public static Integer Apply(Integer a, Integer b, Expr place) => a <= b ? a : b; }
    public readonly struct Largest : IIntegerOperator { public static Integer Apply(Integer a, Integer b, Expr place) => a >= b ? a : b; }

    public readonly struct IsEqual : IIntegerComparison { public static bool Apply(Integer a, Integer b) => a == b; }
    public readonly struct IsDifferent : IIntegerComparison { public static bool Apply(Integer a, Integer b) => a != b; }
    public readonly struct IsLess : IIntegerComparison { public static bool Apply(Integer a, Integer b) => a < b; }
    public readonly struct IsLessOrEqual : IIntegerComparison { public static bool Apply(Integer a, Integer b) => a <= b; }
    public readonly struct IsGreater : IIntegerComparison { public static bool Apply(Integer a, Integer b) => a > b; }
    public readonly struct IsGreaterOrEqual : IIntegerComparison { public static bool Apply(Integer a, Integer b) => a >= b; }

    private static LanguageException DivisionByZero(Expr place) => new(Messages.DivisionByZero, place.Line, place.Column);
}
