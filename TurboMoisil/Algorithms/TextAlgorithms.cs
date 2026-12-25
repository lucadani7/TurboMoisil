using System.Numerics;
using System.Text;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Algorithms;

public static class TextAlgorithms
{
    /// <summary>Knuth-Morris-Pratt: all positions where the pattern appears, even overlapping.</summary>
    public static List<int> Kmp(string text, string pattern, Action<string>? step)
    {
        if (pattern == "") throw new RuntimeException(Messages.EmptyPattern);

        // border[i]: length of the longest proper prefix of pattern[..i+1] that is also its suffix
        var border = new int[pattern.Length];
        for (int i = 1, matched = 0; i < pattern.Length; i++)
        {
            while (matched > 0 && pattern[i] != pattern[matched]) matched = border[matched - 1];
            if (pattern[i] == pattern[matched]) matched++;
            border[i] = matched;
        }
        step?.Invoke(Steps.Borders(pattern, border));

        var positions = new List<int>();
        for (int i = 0, matched = 0; i < text.Length; i++)
        {
            while (matched > 0 && text[i] != pattern[matched]) matched = border[matched - 1];
            if (text[i] == pattern[matched]) matched++;
            if (matched < pattern.Length) continue;
            positions.Add(i - pattern.Length + 1);
            step?.Invoke(Steps.Found(positions[^1]));
            matched = border[matched - 1];
        }
        return positions;
    }

    /// <summary>The fewest insertions, deletions and replacements that turn a into b.</summary>
    public static int Levenshtein(string a, string b, Action<string>? step)
    {
        var distance = Tables.Create<int>(a.Length + 1, b.Length + 1);
        for (var i = 0; i <= a.Length; i++) distance[i, 0] = i;
        for (var j = 0; j <= b.Length; j++) distance[0, j] = j;
        for (var i = 1; i <= a.Length; i++)
        {
            for (var j = 1; j <= b.Length; j++)
            {
                var replace = distance[i - 1, j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1);
                var insertOrDelete = Math.Min(distance[i - 1, j], distance[i, j - 1]) + 1;
                distance[i, j] = Math.Min(replace, insertOrDelete);
            }
            step?.Invoke(Steps.TextRow(distance, i, a[i - 1]));
        }
        return distance[a.Length, b.Length];
    }

    public static string LongestCommonSubsequence(string a, string b, Action<string>? step)
    {
        // length[i, j]: the answer for a[i..] and b[j..]
        var length = Tables.Create<int>(a.Length + 1, b.Length + 1);
        for (var i = a.Length - 1; i >= 0; i--)
        {
            for (var j = b.Length - 1; j >= 0; j--)
            {
                length[i, j] = a[i] == b[j] ? length[i + 1, j + 1] + 1 : Math.Max(length[i + 1, j], length[i, j + 1]);
            }
            step?.Invoke(Steps.TextRow(length, i, a[i]));
        }

        var result = new StringBuilder();
        for (int i = 0, j = 0; i < a.Length && j < b.Length;)
        {
            if (a[i] == b[j])
            {
                result.Append(a[i]);
                i++;
                j++;
            }
            else if (length[i + 1, j] >= length[i, j + 1]) i++;
            else j++;
        }
        return result.ToString();
    }

    public static bool IsPalindrome(string text, Action<string>? step)
    {
        for (int i = 0, j = text.Length - 1; i < j; i++, j--)
        {
            if (text[i] == text[j]) continue;
            step?.Invoke(Steps.DifferentLetters(i, text[i], j, text[j]));
            return false;
        }
        return true;
    }

    /// <summary>Manacher's algorithm: the longest part that reads the same backwards, or the first of them.</summary>
    public static string LongestPalindrome(string text, Action<string>? step)
    {
        // Center c is the letter c/2 when c is even, and the gap after it when c is odd.
        // length[c]: how many letters the longest palindrome around c has
        var length = new int[Math.Max(0, 2 * text.Length - 1)];
        var (bestStart, bestLength) = (0, 0);
        var (center, end) = (0, 0); // the known palindrome that ends last, without its end
        for (var c = 0; c < length.Length; c++)
        {
            var known = c % 2 == 0 ? 1 : 0;
            var mirror = 2 * center - c;
            if (c / 2 + 1 < end && mirror >= 0)
            {
                // Inside a palindrome, both halves look the same, at least up to its end
                known = Math.Max(known, Math.Min(length[mirror], 2 * end - c - 1));
            }
            var start = (c + 1 - known) / 2;
            var next = start + known;
            while (start > 0 && next < text.Length && text[start - 1] == text[next])
            {
                start--;
                next++;
            }

            length[c] = next - start;
            if (next > end) (center, end) = (c, next);
            if (length[c] <= bestLength) continue;
            (bestStart, bestLength) = (start, length[c]);
            step?.Invoke(Steps.LongerPalindrome(text[start..next], start));
        }
        return text.Substring(bestStart, bestLength);
    }

    /// <summary>True when both texts have the same characters, each as many times.</summary>
    public static bool IsAnagram(string a, string b, Action<string>? step)
    {
        var inA = a.CountBy(letter => letter).ToDictionary();
        var inB = b.CountBy(letter => letter).ToDictionary();
        foreach (var letter in inA.Keys.Union(inB.Keys))
        {
            var (countA, countB) = (inA.GetValueOrDefault(letter), inB.GetValueOrDefault(letter));
            if (countA == countB) continue;
            step?.Invoke(Steps.DifferentCounts(letter, countA, countB));
            return false;
        }
        return true;
    }

    /// <summary>The Caesar cipher: moves the letters from a to z, in a circle. The other characters stay the same.</summary>
    public static string Caesar(string text, BigInteger shift, Action<string>? step)
    {
        const string alphabet = "abcdefghijklmnopqrstuvwxyz";
        var places = (int)((shift % alphabet.Length + alphabet.Length) % alphabet.Length);
        step?.Invoke(Steps.Alphabet(alphabet, alphabet[places..] + alphabet[..places]));
        return string.Concat(text.Select(letter =>
        {
            if (!char.IsAsciiLetter(letter)) return letter;
            var first = char.IsUpper(letter) ? 'A' : 'a';
            return (char)(first + (letter - first + places) % alphabet.Length);
        }));
    }

    /// <summary>Writes each group of equal characters once, followed by its length: aaab becomes a3b1.</summary>
    public static string RunLength(string text, Action<string>? step)
    {
        var result = new StringBuilder();
        var characters = text.EnumerateRunes().ToList();
        for (int start = 0, end = 0; start < characters.Count; start = end)
        {
            while (end < characters.Count && characters[end] == characters[start]) end++;
            result.Append(characters[start]).Append(end - start);
            step?.Invoke(Steps.Run(characters[start].ToString(), end - start));
        }
        return result.ToString();
    }
}
