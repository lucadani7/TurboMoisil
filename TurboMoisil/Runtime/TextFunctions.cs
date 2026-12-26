using System.Globalization;
using System.Numerics;
using System.Text;
using TurboMoisil.Language;

namespace TurboMoisil.Runtime;

/// <summary>The simple functions for texts. Texts never change: each function returns a new one.</summary>
public static class TextFunctions
{
    private const int MaxLength = 100_000_000;

    /// <summary>The characters from one position up to another, which is not included.</summary>
    public static string Substring(string text, BigInteger from, BigInteger to)
    {
        if (from < 0 || to > text.Length || from > to) throw new RuntimeException(Messages.InvalidTextRange(from, to, text.Length));
        return text[(int)from..(int)to];
    }

    public static string[] Split(string text, string separator) =>
        separator == "" ? throw new RuntimeException(Messages.EmptySeparator) : text.Split(separator);

    public static int? IndexOf(string text, string pattern) => ToPosition(text.IndexOf(pattern, StringComparison.Ordinal));

    public static int? LastIndexOf(string text, string pattern) => ToPosition(text.LastIndexOf(pattern, StringComparison.Ordinal));

    /// <summary>How many times a pattern appears without overlapping, as replace would find it.</summary>
    public static int Count(string text, string pattern)
    {
        if (pattern == "") throw new RuntimeException(Messages.EmptyPattern);
        var count = 0;
        for (var i = 0; (i = text.IndexOf(pattern, i, StringComparison.Ordinal)) >= 0; i += pattern.Length) count++;
        return count;
    }

    public static string Replace(string text, string pattern, string replacement)
    {
        var length = text.Length + (long)Count(text, pattern) * (replacement.Length - pattern.Length);
        RequireLength(length);
        return text.Replace(pattern, replacement);
    }

    /// <summary>Keeps together the parts of an emoji or of a letter with separate accents.</summary>
    public static string Reverse(string text)
    {
        var result = new StringBuilder(text.Length);
        var starts = StringInfo.ParseCombiningCharacters(text);
        for (var i = starts.Length - 1; i >= 0; i--)
        {
            var end = i + 1 < starts.Length ? starts[i + 1] : text.Length;
            result.Append(text, starts[i], end - starts[i]);
        }
        return result.ToString();
    }

    public static string Repeat(string text, BigInteger times)
    {
        if (times < 0) throw new RuntimeException(Messages.CannotBeNegative("The number of times"));
        RequireLength(text.Length * times);
        return text == "" ? "" : new StringBuilder().Insert(0, text, (int)times).ToString();
    }

    /// <summary>Puts spaces before a text, up to a width. A longer text stays as it is.</summary>
    public static string PadLeft(string text, BigInteger width) => text.PadLeft(Width(width));

    /// <summary>Puts spaces after a text, up to a width. A longer text stays as it is.</summary>
    public static string PadRight(string text, BigInteger width) => text.PadRight(Width(width));

    private static int Width(BigInteger width)
    {
        if (width < 0) throw new RuntimeException(Messages.CannotBeNegative("The width"));
        RequireLength(width);
        return (int)width;
    }

    public static bool IsLetter(string character) => Rune.TryGetRuneAt(OneCharacter("isLetter", character), 0, out var rune) && Rune.IsLetter(rune);

    /// <summary>Only the digits from 0 to 9, those that parseInt understands.</summary>
    public static bool IsDigit(string character) => char.IsAsciiDigit(OneCharacter("isDigit", character)[0]);

    public static bool IsSpace(string character) => char.IsWhiteSpace(OneCharacter("isSpace", character)[0]);

    public static int Code(string character) =>
        Rune.TryGetRuneAt(OneCharacter("code", character), 0, out var rune) ? rune.Value : character[0];

    public static string Char(BigInteger code) =>
        code >= 0 && code <= 0x10FFFF && Rune.TryCreate((int)code, out var rune)
            ? rune.ToString()
            : throw new RuntimeException(Messages.NoSuchCharacter(code));

    public static BigInteger? ParseInt(string text) =>
        BigInteger.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) ? number : null;

    public static double? ParseDouble(string text)
    {
        const NumberStyles style = NumberStyles.Integer | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent;
        return double.TryParse(text, style, CultureInfo.InvariantCulture, out var number) && double.IsFinite(number) ? number : null;
    }

    // An emoji is one character for the user, but takes two places in the text
    private static string OneCharacter(string function, string text)
    {
        var isOne = text.Length == 1 || text.Length == 2 && char.IsSurrogatePair(text, 0);
        return isOne ? text : throw new RuntimeException(Messages.NeedsOneCharacter(function, text));
    }

    private static int? ToPosition(int index) => index < 0 ? null : index;

    private static void RequireLength(BigInteger length)
    {
        if (length > MaxLength) throw new RuntimeException(Messages.TextTooLong(MaxLength));
    }
}
