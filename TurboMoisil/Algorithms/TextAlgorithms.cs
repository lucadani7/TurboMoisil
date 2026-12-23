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
                length[i, j] = a[i] == b[j]
                    ? length[i + 1, j + 1] + 1
                    : Math.Max(length[i + 1, j], length[i, j + 1]);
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
}
