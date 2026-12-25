using System.Globalization;
using System.Text;

namespace TurboMoisil.Runtime;

/// <summary>
/// The order of texts, as in a dictionary: signs, then digits, then letters. The Romanian letters ă, â, î, ș, ț
/// come right after a, i, s, t. Case and other accents count only when nothing else differs.
/// Written by hand, because the order of the operating system is not the same everywhere.
/// </summary>
public static class TextOrder
{
    private const int FirstDigit = 0x10000;
    private const int FirstLetter = 0x20000;
    private const int FirstOtherLetter = 0x30000;
    private const int VariantsOfLetter = 3; // a, ă, â

    // Accented Latin letters end here, so their places are worked out only once
    private static readonly int[] KnownPlaces = [.. Enumerable.Range(0, 0x250).Select(code => FindPlace((char)code))];

    /// <summary>Returns -1, 0 or 1, and 0 only for identical texts.</summary>
    public static int Compare(string a, string b)
    {
        var shorter = Math.Min(a.Length, b.Length);
        var firstDifference = -1;
        for (var i = 0; i < shorter; i++)
        {
            if (a[i] == b[i]) continue;
            if (firstDifference < 0) firstDifference = i;
            var order = Place(a[i]).CompareTo(Place(b[i]));
            if (order != 0) return order;
        }
        if (a.Length != b.Length) return a.Length.CompareTo(b.Length);
        if (firstDifference < 0) return 0;

        // The same letters: small ones come before capitals
        var (x, y) = (a[firstDifference], b[firstDifference]);
        var byCase = char.IsUpper(x).CompareTo(char.IsUpper(y));
        return byCase != 0 ? byCase : x.CompareTo(y) < 0 ? -1 : 1;
    }

    private static int Place(char c) => c < KnownPlaces.Length ? KnownPlaces[c] : FindPlace(c);

    private static int FindPlace(char c)
    {
        if (char.IsAsciiDigit(c)) return FirstDigit + c;
        if (!char.IsLetter(c)) return c;

        var small = char.ToLowerInvariant(c);
        var (letter, variant) = small switch
        {
            'ă' => ('a', 1),
            'â' => ('a', 2),
            'î' => ('i', 1),
            'ș' or 'ş' => ('s', 1), // with a comma, or with the cedilla of old keyboards
            'ț' or 'ţ' => ('t', 1),
            _ => (WithoutAccent(small), 0)
        };
        return char.IsAsciiLetter(letter)
            ? FirstLetter + (letter - 'a') * VariantsOfLetter + variant
            : FirstOtherLetter + small;
    }

    private static char WithoutAccent(char letter)
    {
        var parts = letter.ToString().Normalize(NormalizationForm.FormD);
        return parts.Skip(1).All(part => CharUnicodeInfo.GetUnicodeCategory(part) == UnicodeCategory.NonSpacingMark)
            ? parts[0]
            : letter;
    }
}
