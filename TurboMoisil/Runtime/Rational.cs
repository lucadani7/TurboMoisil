using System.Globalization;
using System.Numerics;

namespace TurboMoisil.Runtime;

/// <summary>An exact fraction in lowest terms, with a positive denominator.</summary>
public readonly record struct Rational : IComparable<Rational>
{
    public BigInteger Numerator { get; }
    public BigInteger Denominator { get; }

    /// <summary>The denominator must not be 0.</summary>
    public Rational(BigInteger numerator, BigInteger denominator)
    {
        if (denominator.IsZero) throw new DivideByZeroException();
        var divisor = BigInteger.GreatestCommonDivisor(numerator, denominator) * denominator.Sign;
        Numerator = numerator / divisor;
        Denominator = denominator / divisor;
    }

    /// <summary>The exact value of a double: 0.5 is 1/2.</summary>
    public static Rational FromDouble(double value)
    {
        // A finite double is mantissa * 2^exponent
        var bits = BitConverter.DoubleToInt64Bits(value);
        var exponent = (int)((bits >> 52) & 0x7FF);
        var mantissa = bits & 0xFFFFFFFFFFFFF;
        if (exponent == 0) exponent = 1;
        else mantissa |= 1L << 52;
        exponent -= 1075;
        if (value < 0) mantissa = -mantissa;

        return exponent >= 0
            ? new Rational((BigInteger)mantissa << exponent, 1)
            : new Rational(mantissa, BigInteger.One << -exponent);
    }

    /// <summary>The fraction that a double shows when it is printed: 0.1 is 1/10.</summary>
    public static Rational FromDecimal(double value)
    {
        // 1.25E-07 is 125 * 10**(-9)
        var text = value.ToString("R", CultureInfo.InvariantCulture).Split('E');
        var digits = text[0].Split('.');
        var decimals = digits.Length > 1 ? digits[1].Length : 0;
        var exponent = (text.Length > 1 ? int.Parse(text[1], CultureInfo.InvariantCulture) : 0) - decimals;
        var number = BigInteger.Parse(string.Concat(digits), CultureInfo.InvariantCulture);
        return exponent >= 0
            ? new Rational(number * BigInteger.Pow(10, exponent), 1)
            : new Rational(number, BigInteger.Pow(10, -exponent));
    }

    /// <summary>The nearest double. Works even when both parts are too large for a double.</summary>
    public double ToDouble()
    {
        if (Numerator.IsZero) return 0;

        // Scale so that the quotient keeps 56 or 57 bits, more than the 53 of a double.
        // The last bit records whether something was cut off, so that rounding is correct.
        var shift = 56 - (int)(Numerator.GetBitLength() - Denominator.GetBitLength());
        var numerator = BigInteger.Abs(Numerator) << Math.Max(shift, 0);
        var denominator = Denominator << Math.Max(-shift, 0);
        var quotient = (ulong)BigInteger.DivRem(numerator, denominator, out var remainder);
        if (!remainder.IsZero) quotient |= 1;
        return Numerator.Sign * Math.ScaleB(quotient, -shift);
    }

    public Rational Power(int exponent) => exponent >= 0
        ? new Rational(BigInteger.Pow(Numerator, exponent), BigInteger.Pow(Denominator, exponent))
        : new Rational(BigInteger.Pow(Denominator, -exponent), BigInteger.Pow(Numerator, -exponent));

    public static Rational operator +(Rational a, Rational b) =>
        new(a.Numerator * b.Denominator + b.Numerator * a.Denominator, a.Denominator * b.Denominator);
    public static Rational operator -(Rational a, Rational b) => a + -b;
    public static Rational operator -(Rational a) => new(-a.Numerator, a.Denominator);
    public static Rational operator *(Rational a, Rational b) =>
        new(a.Numerator * b.Numerator, a.Denominator * b.Denominator);
    public static Rational operator /(Rational a, Rational b) =>
        new(a.Numerator * b.Denominator, a.Denominator * b.Numerator);

    public int CompareTo(Rational other) =>
        (Numerator * other.Denominator).CompareTo(other.Numerator * Denominator);

    // More decimals than this are harder to read than the fraction
    private const int MaxShortDecimals = 10;

    /// <summary>With decimals if they are exact and few, like 3.5, or else as a fraction, like 26/3.</summary>
    public string ToShortText()
    {
        // Only a denominator made of factors 2 and 5 gives decimals that end
        for (var count = 0; count <= MaxShortDecimals; count++)
        {
            if ((BigInteger.Pow(10, count) % Denominator).IsZero) return ToDecimals(count);
        }
        return ToString();
    }

    /// <summary>Rounded to a number of decimals. A half goes away from 0, as in school: 0.125 gives 0.13.</summary>
    public string ToDecimals(int count)
    {
        var scaled = BigInteger.Abs(Scale(count));
        var digits = scaled.ToString(CultureInfo.InvariantCulture).PadLeft(count + 1, '0');
        var sign = Numerator.Sign < 0 && !scaled.IsZero ? "-" : "";
        return count == 0 ? sign + digits : $"{sign}{digits[..^count]}.{digits[^count..]}";
    }

    /// <summary>Rounded to a number of decimals, as in ToDecimals, but still a number.</summary>
    public Rational Round(int count) => new(Scale(count), BigInteger.Pow(10, count));

    /// <summary>The largest integer that is not above the number: -2.5 gives -3.</summary>
    public BigInteger Floor()
    {
        var quotient = BigInteger.DivRem(Numerator, Denominator, out var remainder);
        return remainder.Sign < 0 ? quotient - 1 : quotient;
    }

    // The number * 10**count, rounded to an integer
    private BigInteger Scale(int count) =>
        Numerator.Sign * ((2 * BigInteger.Abs(Numerator) * BigInteger.Pow(10, count) + Denominator) / (2 * Denominator));

    /// <summary>As a fraction, or as an integer if the denominator is 1.</summary>
    public override string ToString() => Denominator.IsOne ? $"{Numerator}" : $"{Numerator}/{Denominator}";
}
