using System.Globalization;
using System.Numerics;
using TurboMoisil.Language;

namespace TurboMoisil.Runtime;

/// <summary>Writes rows of values with lines between the columns, each column as wide as it needs.</summary>
public static class Table
{
    // A double can have 17 decimals, and nobody needs so many zeros under it
    private const int MaxZeros = 10;

    public static List<string> Lines(List<object?>? titles, List<object?> rows)
    {
        var values = rows.Select(row => (List<object?>)row!).ToList();
        var columns = titles?.Count ?? values.FirstOrDefault()?.Count ?? 0;
        for (var i = 0; i < values.Count; i++)
        {
            if (values[i].Count != columns) throw new RuntimeException(Messages.TableRow(i, values[i].Count, columns));
        }
        if (columns == 0) return [];

        // Numbers are aligned to the right, so that their digits are one under the other
        var isNumber = Enumerable.Range(0, columns).Select(column => values.All(row => row[column] is null or BigInteger or Rational or double)).ToList();
        var cells = values.Select(row => row.Select(Cell).ToList()).ToList();
        for (var column = 0; column < columns; column++)
        {
            if (isNumber[column]) AddZeros(cells, column);
        }
        if (titles is not null) cells.Insert(0, [.. titles.Select(Cell)]);
        var widths = Enumerable.Range(0, columns).Select(column => cells.Max(row => Width(row[column]))).ToList();

        var lines = cells.Select(row => string.Join(" | ", row.Select((cell, column) =>
        {
            var spaces = new string(' ', widths[column] - Width(cell));
            return isNumber[column] ? spaces + cell : cell + spaces;
        })).TrimEnd()).ToList();
        if (titles is not null) lines.Insert(1, string.Join("-+-", widths.Select(width => new string('-', width))));
        return lines;
    }

    // 0.5 under 0.123 becomes 0.500, so that the points are one under the other
    private static void AddZeros(List<List<string>> cells, int column)
    {
        var numbers = cells.Where(row => row[column] != "null").ToList();
        // Not for fractions like 1/3, or for doubles like 1E+20
        if (numbers.Any(row => row[column].Any(c => !char.IsAsciiDigit(c) && c is not ('.' or '-')))) return;
        var decimals = numbers.Select(row => Decimals(row[column])).DefaultIfEmpty().Max();
        if (decimals is 0 or > MaxZeros) return;
        foreach (var row in numbers)
        {
            var point = row[column].Contains('.') ? "" : ".";
            row[column] += point + new string('0', decimals - Decimals(row[column]));
        }
    }

    private static int Decimals(string number) => number.Contains('.') ? number.Length - number.IndexOf('.') - 1 : 0;

    // A value stays on a single line
    private static string Cell(object? value) => Values.Format(value).ReplaceLineEndings(" ");

    // As many places as it takes on the screen: a letter with an accent can be made of two characters
    private static int Width(string text) => new StringInfo(text).LengthInTextElements;
}
