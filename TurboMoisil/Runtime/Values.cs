using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;
using TurboMoisil.Algorithms;
using TurboMoisil.Language;
using TurboMoisil.Logic;
using TurboMoisil.Symbolic;

namespace TurboMoisil.Runtime;

/// <summary>
/// Values are plain objects: BigInteger, Rational, double, Complex, bool, string,
/// List&lt;object?&gt;, BitSet, Graph, Point, Date, Expression, Matrix, NumberSet, MoiObject, or null. Other collections are those of .NET,
/// with the order given by Compare.
/// </summary>
public static class Values
{
    public static readonly IComparer<object?> Order = Comparer<object?>.Create(Compare);

    public static string Format(object? value) => value switch
    {
        null => "null",
        BigInteger n => n.ToString(CultureInfo.InvariantCulture),
        bool b => b ? "true" : "false",
        Lukamoi logic => LukamoiLogic.ToText(logic),
        double d => FormatDouble(d),
        Rational r => r.ToShortText(),
        Complex c => FormatComplex(c),
        SortedSet<object?> set => $"{{{string.Join(", ", set.Select(FormatElement))}}}",
        Trie trie => $"{{{string.Join(", ", trie.WordsWithPrefix("", null).Select(FormatElement))}}}",
        SortedDictionary<object, object?> map =>
            $"{{{string.Join(", ", map.Select(pair => $"{FormatElement(pair.Key)}: {FormatElement(pair.Value)}"))}}}",
        MoiObject item => item.ToText(FormatElement),
        _ when Items(value) is { } items => $"[{string.Join(", ", items.Select(FormatElement))}]",
        IFormattable number => number.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString()!
    };

    /// <summary>In formulas, fractions stay fractions: x**2/2 and not 0.5*x**2.</summary>
    public static string FormatInFormula(object number) => number is Rational fraction ? fraction.ToString() : Format(number);

    /// <summary>
    /// The elements of a collection, or null for other values. A stack goes from bottom to top,
    /// a queue starts with the next one out, and sets and priority queues are in order.
    /// </summary>
    public static List<object?>? Items(object? value) => value switch
    {
        List<object?> list => list,
        Stack<object?> stack => [.. stack.Reverse()],
        Queue<object?> queue => [.. queue],
        PriorityQueue<object?, object?> queue => [.. queue.UnorderedItems.Select(item => item.Element).Order(Order)],
        SortedSet<object?> set => [.. set],
        Trie trie => [.. trie.WordsWithPrefix("", null)],
        RangeTree tree => [.. tree.Items],
        _ => null
    };

    // Inside a list, quotes show where each text ends
    private static string FormatElement(object? value) => value switch
    {
        string s => $"\"{s}\"",
        Expression e => e.ToElement(),
        Matrix { HasShownConditions: true } matrix => $"({matrix})",
        _ => Format(value)
    };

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
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack()) throw new RuntimeException(Messages.TooManyCalls);
        switch (a, b)
        {
            case (null, _) or (_, null):
                return a is null && b is null;
            case (SortedDictionary<object, object?> x, SortedDictionary<object, object?> y):
                return AreEqual(x.Keys.ToList<object?>(), y.Keys.ToList<object?>()) && AreEqual(x.Values.ToList(), y.Values.ToList());
            case (SegmentTree x, SegmentTree y) when x.Kind != y.Kind:
                return false;
            case (MoiObject x, MoiObject y):
                return x.HasSameValues(y);
            case (Matrix x, Matrix y):
                return x.HasSameValues(y);
            case var _ when Items(a) is { } x && Items(b) is { } y:
                return FirstDifference(x, y) is null;
            case (BitSet x, BitSet y):
                return x.HasSameBits(y);
            case (Proposition, _) or (_, Proposition):
                return Proposition.From(a).IsWrittenLike(Proposition.From(b));
            case (Lukamoi, _) or (_, Lukamoi):
                return LukamoiLogic.From(a) == LukamoiLogic.From(b);
            case (bool or string or Point or Date or Graph or NumberSet or Distribution, _): // graphs are equal only to themselves
                return a.Equals(b);
            case (Expression, _) or (_, Expression):
                return Expression.From(a).HasSameValue(Expression.From(b));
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

    /// <summary>Compares real numbers, strings, bools, points, dates, or lists of them.</summary>
    public static int Compare(object? a, object? b)
    {
        if (a is string s && b is string t) return TextOrder.Compare(s, t);
        // Null comes first. SortedSet also compares with null when a set is empty.
        if (a is null || b is null) return (a is null ? 0 : 1) - (b is null ? 0 : 1);
        if (a is bool p && b is bool q) return p.CompareTo(q);
        if (a is Lukamoi first && b is Lukamoi second) return first.CompareTo(second);
        if (a is Point from && b is Point to) return from.CompareTo(to);
        if (a is Date day && b is Date other) return day.CompareTo(other);
        if (a is List<object?> x && b is List<object?> y)
        {
            // Like words in a dictionary: the first difference decides
            return FirstDifference(x, y) is { } i && i < x.Count && i < y.Count
                ? Compare(x[i], y[i])
                : x.Count.CompareTo(y.Count);
        }
        return Arithmetic.Widen(a, b) switch
        {
            (BigInteger left, BigInteger right) => left.CompareTo(right),
            (Rational left, Rational right) => left.CompareTo(right),
            (double left, double right) => left.CompareTo(right),
            _ => throw new ArgumentException("These values have no order")
        };
    }
}
