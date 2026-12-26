using System.Numerics;
using TurboMoisil.Runtime;

namespace TurboMoisil.Symbolic;

/// <summary>
/// An exact mathematical formula, which never changes. Algebra builds the formulas and simplifies them
/// at the same time, so 1 + x and x + 1 are the same formula and have the same key.
/// </summary>
public abstract class Formula : IEquatable<Formula>
{
    private string? _key;

    /// <summary>A short text that is the same only for equal formulas.</summary>
    public string Key => _key ??= BuildKey();

    protected abstract string BuildKey();

    /// <summary>The formulas directly inside this one.</summary>
    public abstract IEnumerable<Formula> Parts { get; }

    public bool Contains(Func<Formula, bool> condition) => condition(this) || Parts.Any(part => part.Contains(condition));

    public bool HasSymbols => Contains(formula => formula is Symbol or UnknownFunction);
    public bool HasDecimals => Contains(formula => formula is Number { Value: double });
    public bool HasImaginaryUnit => Contains(formula => formula.Equals(Constant.I));

    public bool Equals(Formula? other) => other is not null && Key == other.Key;
    public override bool Equals(object? other) => Equals(other as Formula);
    public override int GetHashCode() => Key.GetHashCode();
    public override string ToString() => FormulaPrinter.Print(this);

    /// <summary>How long the formula looks, without the spaces around * / **.</summary>
    public int PrintedLength => FormulaPrinter.LengthOf(this);
}

/// <param name="value">A Rational, or a double when the program asked for one.</param>
public sealed class Number(object value) : Formula
{
    public static readonly Number Zero = Of(0);
    public static readonly Number One = Of(1);
    public static readonly Number MinusOne = Of(-1);
    public static readonly Number Half = new(new Rational(1, 2));

    public object Value { get; } = value;

    public static Number Of(BigInteger value) => new(new Rational(value, 1));

    public Rational? Fraction => Value as Rational?;
    public BigInteger? Integer => Value is Rational { Denominator.IsOne: true } r ? r.Numerator : null;
    public int Sign => Value is Rational r ? r.Numerator.Sign : Math.Sign((double)Value);
    public bool IsZero => Sign == 0;
    public bool IsOne => Value is Rational { Numerator.IsOne: true, Denominator.IsOne: true };

    public override IEnumerable<Formula> Parts => [];
    protected override string BuildKey() => Values.FormatInFormula(Value);
}

/// <summary>A name without a value. Symbols stand for real numbers, except k from pi/2 + 2*k*pi, which is a whole number.</summary>
public sealed class Symbol(string name, bool isInteger = false) : Formula
{
    public string Name { get; } = name;
    public bool IsInteger { get; } = isInteger;

    public override IEnumerable<Formula> Parts => [];
    protected override string BuildKey() => IsInteger ? $"${Name}:Z" : $"${Name}";
}

public sealed class Constant : Formula
{
    public static readonly Constant Pi = new("pi");
    public static readonly Constant E = new("e");
    public static readonly Constant I = new("i");

    /// <summary>Only for limits and the ends of integrals. It is not a number, so it cannot be used in calculations.</summary>
    public static readonly Constant Infinity = new("infinity");

    private Constant(string name) => Name = name;

    public string Name { get; }

    public static Constant Named(string name) => name switch
    {
        "pi" => Pi,
        "e" => E,
        "i" => I,
        "infinity" => Infinity,
        _ => throw new ArgumentException($"Unknown constant {name}")
    };

    public override IEnumerable<Formula> Parts => [];
    protected override string BuildKey() => Name;
}

/// <summary>A power. Square roots are powers too, with the exponent 1/2. Use Algebra.Raise to build one.</summary>
public sealed class Power(Formula @base, Formula exponent) : Formula
{
    public Formula Base { get; } = @base;
    public Formula Exponent { get; } = exponent;

    public override IEnumerable<Formula> Parts => [Base, Exponent];
    protected override string BuildKey() => $"(^ {Base.Key} {Exponent.Key})";
}

/// <summary>ln, sin, cos, tan, arcsin, arccos or arctan. Use Functions.Apply to build one. The function exp(x) is the power e**x.</summary>
public sealed class FunctionCall(string name, Formula argument) : Formula
{
    public string Name { get; } = name;
    public Formula Argument { get; } = argument;

    public override IEnumerable<Formula> Parts => [Argument];
    protected override string BuildKey() => $"({Name} {Argument.Key})";
}

/// <summary>
/// The unknown of a differential equation: y(t), or a derivative of it, like y''(t) with the order 2.
/// </summary>
public sealed class UnknownFunction(string name, Formula argument, int order) : Formula
{
    public string Name { get; } = name;
    public Formula Argument { get; } = argument;
    public int Order { get; } = order;

    public UnknownFunction At(Formula argument) => new(Name, argument, Order);
    public UnknownFunction Derivative(int times) => new(Name, Argument, Order + times);

    public override IEnumerable<Formula> Parts => [Argument];
    protected override string BuildKey() => $"(?{Name} {Order} {Argument.Key})";
}

/// <summary>A number multiplied by other factors, like 2*x*y. Use Algebra.Multiply to build one.</summary>
public sealed class Product(Number coefficient, IReadOnlyList<Formula> factors) : Formula
{
    public Number Coefficient { get; } = coefficient;

    /// <summary>In order, without any number.</summary>
    public IReadOnlyList<Formula> Factors { get; } = factors;

    public override IEnumerable<Formula> Parts => [Coefficient, .. Factors];
    protected override string BuildKey() => $"(* {Coefficient.Key} {string.Join(' ', Factors.Select(factor => factor.Key))})";
}

/// <summary>At least two terms, in the order in which they are printed. Use Algebra.Add to build one.</summary>
public sealed class Sum(IReadOnlyList<Formula> terms) : Formula
{
    public IReadOnlyList<Formula> Terms { get; } = terms;

    public override IEnumerable<Formula> Parts => Terms;
    protected override string BuildKey() => $"(+ {string.Join(' ', Terms.Select(term => term.Key))})";
}
