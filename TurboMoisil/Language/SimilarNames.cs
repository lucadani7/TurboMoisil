namespace TurboMoisil.Language;

/// <summary>Finds what somebody wanted to write, after a mistake in a name.</summary>
public static class SimilarNames
{
    private const int MaxNames = 3;
    private const int LettersForMistake = 3;

    /// <summary>The names with the fewest mistakes, or none if all of them are too different.</summary>
    public static IReadOnlyList<string> Find(string name, IEnumerable<string> names)
    {
        var allowed = Math.Max(1, name.Length / LettersForMistake);
        return names.Distinct()
            .Select(candidate => (Name: candidate, Mistakes: CountMistakes(name.ToLowerInvariant(), candidate.ToLowerInvariant())))
            .Where(candidate => candidate.Mistakes <= allowed)
            .GroupBy(candidate => candidate.Mistakes, candidate => candidate.Name)
            .MinBy(group => group.Key)?
            .Order(StringComparer.Ordinal).Take(MaxNames).ToList() ?? [];
    }

    // The letters to add, remove, change, or swap with the next one
    private static int CountMistakes(string a, string b)
    {
        var table = new int[a.Length + 1, b.Length + 1];
        for (var i = 0; i <= a.Length; i++) table[i, 0] = i;
        for (var j = 0; j <= b.Length; j++) table[0, j] = j;
        for (var i = 1; i <= a.Length; i++)
        {
            for (var j = 1; j <= b.Length; j++)
            {
                var changed = table[i - 1, j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1);
                table[i, j] = Math.Min(changed, 1 + Math.Min(table[i - 1, j], table[i, j - 1]));
                if (i > 1 && j > 1 && a[i - 1] == b[j - 2] && a[i - 2] == b[j - 1])
                {
                    table[i, j] = Math.Min(table[i, j], table[i - 2, j - 2] + 1);
                }
            }
        }
        return table[a.Length, b.Length];
    }
}
