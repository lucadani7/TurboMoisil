using System.Globalization;
using System.Numerics;
using TurboMoisil.Algorithms;

namespace TurboMoisil.Runtime;

/// <summary>
/// Values are plain objects: BigInteger, Rational, double, Complex, bool, string,
/// List&lt;object?&gt;, BitSet, Graph, Point, or null.
/// </summary>
public static class Values
{
    public static string Format(object? value) => value switch
    {
        null => "null",
        bool b => b ? "true" : "false",
        double d => FormatDouble(d),
        Complex c => FormatComplex(c),
        List<object?> list => $"[{string.Join(", ", list.Select(FormatElement))}]",
        IFormattable number => number.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString()!
    };

    // Inside a list, quotes show where each text ends
    private static string FormatElement(object? value) => value is string s ? $"\"{s}\"" : Format(value);

    // 5.0 and not 5, so that a double can be told from an int
    private static string FormatDouble(double value)
    {
        var text = ShortDouble(value);
        return text.Contains('.') || text.Contains('e') ? text : text + ".0";
    }

    private static string ShortDouble(double value) =>
        value.ToString("R", CultureInfo.InvariantCulture).Replace('E', 'e');

    private static string FormatComplex(Complex value)
    {
        var sign = value.Imaginary < 0 ? "-" : "+";
        return $"{ShortDouble(value.Real)}{sign}{ShortDouble(Math.Abs(value.Imaginary))}i";
    }

    public static bool AreEqual(object? a, object? b)
    {
        switch (a, b)
        {
            case (null, _) or (_, null):
                return a is null && b is null;
            case (List<object?> x, List<object?> y):
                return x.Count == y.Count && FirstDifference(x, y) is null;
            case (BitSet x, BitSet y):
                return x.HasSameBits(y);
            case (bool or string or Point or Graph, _): // graphs are equal only to themselves
                return a.Equals(b);
            default:
                var (left, right) = Arithmetic.Widen(a, b);
                return left.Equals(right);
        }
    }

    /// <summary>The first index where two lists differ, or null if they are equal.</summary>
    public static int? FirstDifference(List<object?> a, List<object?> b)
    {
        var shorter = Math.Min(a.Count, b.Count);
        for (var i = 0; i < shorter; i++)
        {
            if (!AreEqual(a[i], b[i])) return i;
        }
        return a.Count == b.Count ? null : shorter;
    }

    /// <summary>Compares real numbers, strings, or lists of them.</summary>
    public static int Compare(object? a, object? b)
    {
        if (a is string s && b is string t) return Math.Sign(string.CompareOrdinal(s, t));
        if (a is List<object?> x && b is List<object?> y)
        {
            // Like words in a dictionary: the first difference decides
            return FirstDifference(x, y) is { } i && i < x.Count && i < y.Count
                ? Compare(x[i], y[i])
                : x.Count.CompareTo(y.Count);
        }
        return Arithmetic.Widen(a!, b!) switch
        {
            (BigInteger left, BigInteger right) => left.CompareTo(right),
            (Rational left, Rational right) => left.CompareTo(right),
            (double left, double right) => left.CompareTo(right),
            _ => throw new ArgumentException("These values have no order")
        };
    }
}
