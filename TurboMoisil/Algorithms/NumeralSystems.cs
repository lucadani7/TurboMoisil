using System.Numerics;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Algorithms;

/// <summary>Numbers written in a base from 2 to 36. The digits that repeat forever are between parentheses: 1/3 is 0.(3).</summary>
public static class NumeralSystems
{
    private const string Digits = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";
    private const int MaxPlaces = 10_000;

    /// <summary>The digits of an integer: divide again and again, and read the remainders backwards.</summary>
    public static string ToBase(BigInteger number, BigInteger newBase, Action<string>? step)
    {
        RequireBase(newBase);
        var digits = new List<char>();
        var rest = BigInteger.Abs(number);
        do
        {
            var quotient = BigInteger.DivRem(rest, newBase, out var digit);
            step?.Invoke(Steps.BaseDivision(rest, newBase, quotient, digit));
            digits.Add(Digits[(int)digit]);
            rest = quotient;
        } while (!rest.IsZero);
        if (number.Sign < 0) digits.Add('-');
        digits.Reverse();
        return string.Concat(digits);
    }

    /// <summary>The digits of a fraction. After the point, multiply again and again, and keep the integer parts.</summary>
    public static string ToBase(Rational number, BigInteger newBase, Action<string>? step)
    {
        RequireBase(newBase);
        var bottom = number.Denominator;
        var whole = BigInteger.DivRem(BigInteger.Abs(number.Numerator), bottom, out var rest);
        var places = PlacesBeforePeriod(bottom, newBase);
        var text = (number.Numerator.Sign < 0 ? "-" : "") + ToBase(whole, newBase, step);
        if (rest.IsZero) return text;

        var digits = new List<char>();
        BigInteger? first = null; // what is left where the period starts
        while (!rest.IsZero)
        {
            if (digits.Count == places) first = rest;
            if (digits.Count == MaxPlaces) throw new RuntimeException(Messages.PeriodTooLong(MaxPlaces));
            var digit = BigInteger.DivRem(rest * newBase, bottom, out var next);
            step?.Invoke(Steps.BaseMultiplication(new Rational(rest, bottom), newBase, digit, new Rational(next, bottom)));
            digits.Add(Digits[(int)digit]);
            rest = next;
            if (rest != first) continue;

            step?.Invoke(Steps.PeriodFound(new Rational(rest, bottom)));
            digits.Insert(places, '(');
            digits.Add(')');
            break;
        }
        return $"{text}.{string.Concat(digits)}";
    }

    // The period starts after the factors of the denominator that are also in the base are used up
    private static int PlacesBeforePeriod(BigInteger denominator, BigInteger newBase)
    {
        var places = 0;
        while (BigInteger.GreatestCommonDivisor(denominator, newBase) is { IsOne: false } common)
        {
            denominator /= common;
            places++;
        }
        return places;
    }

    /// <summary>The integer with some digits in another base, by Horner's scheme.</summary>
    public static BigInteger FromBase(string text, BigInteger oldBase, Action<string>? step)
    {
        var number = FractionFromBase(text, oldBase, step);
        return number.Denominator.IsOne ? number.Numerator : throw new RuntimeException(Messages.UseFractionFromBase(text));
    }

    /// <summary>The number with some digits in another base, also with a point and a period: 0.0(0011) in base 2 is 1/10.</summary>
    public static Rational FractionFromBase(string text, BigInteger oldBase, Action<string>? step)
    {
        RequireBase(oldBase);
        var isNegative = text.StartsWith('-');
        var digits = isNegative ? text[1..] : text;
        var (start, period) = ("", "");
        if (digits.IndexOf('.') is var point and >= 0)
        {
            (digits, start) = (digits[..point], digits[(point + 1)..]);
            if (start.IndexOf('(') is var open and >= 0 && start.EndsWith(')'))
            {
                (start, period) = (start[..open], start[(open + 1)..^1]);
                if (period == "") throw NotInBase();
            }
            if (start + period == "") throw NotInBase();
        }

        var whole = Read(digits, step);
        if (start.Length + period.Length > MaxPlaces) throw new RuntimeException(Messages.PeriodTooLong(MaxPlaces));
        var result = new Rational(whole, 1);
        if (start + period != "")
        {
            // 0.0(0011) is (3 - 0)/(2**1 * (2**4 - 1)), as 0.0(0011) * 2**5 - 0.0(0011) * 2**1 has no period
            var all = Read("0" + start + period, null);
            var before = period == "" ? BigInteger.Zero : Read("0" + start, null);
            var bottom = BigInteger.Pow(oldBase, start.Length) * (period == "" ? 1 : BigInteger.Pow(oldBase, period.Length) - 1);
            var fraction = new Rational(all - before, bottom);
            step?.Invoke(period == ""
                ? Steps.BaseFraction(start, all, oldBase, fraction)
                : Steps.BasePeriod(start, period, all, before, oldBase, fraction));
            result += fraction;
        }
        return isNegative ? -result : result;

        BigInteger Read(string part, Action<string>? explain)
        {
            if (part == "") throw NotInBase();
            var number = BigInteger.Zero;
            foreach (var digit in part.Select(character => char.IsAscii(character) ? Digits.IndexOf(char.ToUpperInvariant(character)) : -1))
            {
                if (digit < 0 || digit >= oldBase) throw NotInBase();
                explain?.Invoke(Steps.BaseHorner(number, oldBase, digit));
                number = number * oldBase + digit;
            }
            return number;
        }

        RuntimeException NotInBase() => new(Messages.NotInBase(text, oldBase));
    }

    /// <summary>The digits of a number in one base, starting from those in another.</summary>
    public static string ConvertBase(string text, BigInteger oldBase, BigInteger newBase, Action<string>? step)
    {
        RequireBase(newBase); // before any step is shown
        return ToBase(FractionFromBase(text, oldBase, step), newBase, step);
    }

    private static void RequireBase(BigInteger value)
    {
        if (value < 2 || value > Digits.Length) throw new RuntimeException(Messages.InvalidBase(Digits.Length));
    }
}
