using System.Numerics;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Algorithms;

public static class LinearAlgebra
{
    /// <summary>
    /// Solves a system of linear equations exactly, by Gauss-Jordan elimination.
    /// Returns null unless there is exactly one solution.
    /// </summary>
    public static List<Rational>? Gauss(List<List<Rational>> coefficients, List<Rational> constants, Action<string>? step)
    {
        if (coefficients.Count != constants.Count)
        {
            throw new RuntimeException(Messages.SystemSizes(coefficients.Count, constants.Count));
        }
        var unknowns = coefficients.Count == 0 ? 0 : coefficients[0].Count;
        if (coefficients.Any(row => row.Count != unknowns)) throw new RuntimeException(Messages.RowsDiffer);

        // Work on a copy, with the constants as the last column
        var rows = coefficients.Select((row, i) => row.Append(constants[i]).ToArray()).ToArray();
        for (var column = 0; column < unknowns; column++)
        {
            // The rows before this one are already solved
            var pivot = Array.FindIndex(rows, column, Math.Max(rows.Length - column, 0), row => !row[column].Numerator.IsZero);
            if (pivot < 0)
            {
                step?.Invoke(Steps.NoPivot(column));
                return null;
            }
            (rows[column], rows[pivot]) = (rows[pivot], rows[column]);

            var divisor = rows[column][column];
            for (var j = column; j <= unknowns; j++) rows[column][j] /= divisor;
            for (var i = 0; i < rows.Length; i++)
            {
                var factor = rows[i][column];
                if (i == column || factor.Numerator.IsZero) continue;
                for (var j = column; j <= unknowns; j++) rows[i][j] -= factor * rows[column][j];
            }
            step?.Invoke(Steps.Eliminated(column, rows));
        }

        // Rows without unknowns say 0 = constant
        if (rows.Skip(unknowns).Any(row => !row[unknowns].Numerator.IsZero))
        {
            step?.Invoke(Steps.Contradiction);
            return null;
        }
        return [.. rows.Take(unknowns).Select(row => row[unknowns])];
    }
}
