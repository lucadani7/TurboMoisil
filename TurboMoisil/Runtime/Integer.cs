using System.Numerics;

namespace TurboMoisil.Runtime;

/// <summary>
/// An integer of any size, for the calculations of a program. Almost all of them fit in 64 bits and need no object.
/// The others are kept as a BigInteger, and only they are, so that equal numbers always look the same.
/// </summary>
public readonly struct Integer
{
    private readonly long _small;
    private readonly object? _large; // a BigInteger that does not fit in 64 bits, or null

    private Integer(long small, object? large) => (_small, _large) = (small, large);

    public static implicit operator Integer(long value) => new(value, null);

    public static Integer From(BigInteger value) =>
        value >= long.MinValue && value <= long.MaxValue ? new Integer((long)value, null) : new Integer(0, value);

    /// <summary>From a value of the program, which is always a BigInteger.</summary>
    public static Integer From(object? value) => From((BigInteger)value!);

    public bool IsZero => _small == 0 && _large is null;

    private bool IsLarge => _large is not null;

    public BigInteger ToBigInteger() => _large is null ? _small : (BigInteger)_large;

    /// <summary>The value for the rest of the program.</summary>
    public object ToObject() => _large ?? Operations.Box(_small);

    /// <summary>Whether this is a position in something with so many elements.</summary>
    public bool IsIndex(int count, out int index)
    {
        index = (int)_small;
        return _large is null && (ulong)_small < (ulong)count;
    }

    public static Integer operator +(Integer a, Integer b)
    {
        var sum = unchecked(a._small + b._small);
        // The sum of two numbers with the same sign has another sign only if it does not fit
        return a.IsLarge || b.IsLarge || ((a._small ^ sum) & (b._small ^ sum)) < 0 ? From(a.ToBigInteger() + b.ToBigInteger()) : sum;
    }

    public static Integer operator -(Integer a, Integer b)
    {
        var difference = unchecked(a._small - b._small);
        return a.IsLarge || b.IsLarge || ((a._small ^ b._small) & (a._small ^ difference)) < 0 ? From(a.ToBigInteger() - b.ToBigInteger()) : difference;
    }

    public static Integer operator *(Integer a, Integer b)
    {
        // It fits if the upper half only repeats the sign of the lower one
        var upper = Math.BigMul(a._small, b._small, out var lower);
        return a.IsLarge || b.IsLarge || upper != lower >> 63 ? From(a.ToBigInteger() * b.ToBigInteger()) : lower;
    }

    // Division by -1 is left to BigInteger, because the opposite of the smallest number of 64 bits does not fit
    private static bool CanDivide(Integer a, Integer b) => !a.IsLarge && !b.IsLarge && b._small != -1;

    /// <summary>Drops the decimals. The divisor is not 0.</summary>
    public static Integer operator /(Integer a, Integer b) =>
        CanDivide(a, b) ? a._small / b._small : From(BigInteger.Divide(a.ToBigInteger(), b.ToBigInteger()));

    /// <summary>Keeps the sign of the first number. The divisor is not 0.</summary>
    public static Integer operator %(Integer a, Integer b) =>
        CanDivide(a, b) ? a._small % b._small : From(BigInteger.Remainder(a.ToBigInteger(), b.ToBigInteger()));

    public static Integer operator &(Integer a, Integer b) =>
        a.IsLarge || b.IsLarge ? From(a.ToBigInteger() & b.ToBigInteger()) : a._small & b._small;

    public static Integer operator |(Integer a, Integer b) =>
        a.IsLarge || b.IsLarge ? From(a.ToBigInteger() | b.ToBigInteger()) : a._small | b._small;

    public static Integer operator ^(Integer a, Integer b) =>
        a.IsLarge || b.IsLarge ? From(a.ToBigInteger() ^ b.ToBigInteger()) : a._small ^ b._small;

    public static Integer operator -(Integer a) => new Integer(0, null) - a;
    public static Integer operator ~(Integer a) => a.IsLarge ? From(~a.ToBigInteger()) : ~a._small;

    public static bool operator ==(Integer a, Integer b) =>
        a.IsLarge || b.IsLarge ? a.ToBigInteger() == b.ToBigInteger() : a._small == b._small;

    public static bool operator !=(Integer a, Integer b) => !(a == b);

    public static bool operator <(Integer a, Integer b) =>
        a.IsLarge || b.IsLarge ? a.ToBigInteger() < b.ToBigInteger() : a._small < b._small;

    public static bool operator >(Integer a, Integer b) => b < a;
    public static bool operator <=(Integer a, Integer b) => !(b < a);
    public static bool operator >=(Integer a, Integer b) => !(a < b);

    public override bool Equals(object? other) => other is Integer number && this == number;
    public override int GetHashCode() => ToBigInteger().GetHashCode();
    public override string ToString() => ToBigInteger().ToString();
}
