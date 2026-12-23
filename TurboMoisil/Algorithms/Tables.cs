using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Algorithms;

/// <summary>Creates tables for dynamic programming, with a limit on their size.</summary>
internal static class Tables
{
    private const long MaxCells = 100_000_000;

    public static T[,] Create<T>(long rows, long columns) =>
        rows * columns <= MaxCells
            ? new T[rows, columns]
            : throw new RuntimeException(Messages.TableTooLarge(rows, columns));
}
