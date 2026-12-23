using System.Numerics;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Algorithms;

/// <summary>The classic problems for recursion and backtracking.</summary>
public static class Puzzles
{
    private const int MaxHanoiDisks = 20;
    private const int MaxQueens = 14;
    private const int MaxKnightBoard = 100;

    private static readonly (int Row, int Column)[] KnightMoves =
        [(-2, -1), (-2, 1), (-1, -2), (-1, 2), (1, -2), (1, 2), (2, -1), (2, 1)];

    /// <summary>The moves that bring a tower from peg 1 to peg 3, as pairs of pegs.</summary>
    public static List<(int From, int To)> Hanoi(BigInteger disks, Action<string>? step)
    {
        RequireBetween("disks", disks, 0, MaxHanoiDisks);
        var moves = new List<(int, int)>();
        Move((int)disks, 1, 3, 2);
        return moves;

        void Move(int count, int from, int to, int spare)
        {
            if (count == 0) return;
            Move(count - 1, from, spare, to);
            moves.Add((from, to));
            step?.Invoke(Steps.MoveDisk(count, from, to));
            Move(count - 1, spare, to, from);
        }
    }

    /// <summary>All ways to place n queens. Each one gives the column of the queen on every row.</summary>
    public static List<List<int>> Queens(BigInteger size, Action<string>? step)
    {
        RequireBetween("n", size, 1, MaxQueens);
        var n = (int)size;
        var results = new List<List<int>>();
        var columns = new List<int>();
        var columnUsed = new bool[n];
        var diagonalUsed = new bool[2 * n]; // row + column is the same along one direction
        var antidiagonalUsed = new bool[2 * n]; // and row - column along the other
        Place(0);
        return results;

        void Place(int row)
        {
            if (row == n)
            {
                step?.Invoke(Steps.QueensSolution(columns));
                results.Add([.. columns]);
                return;
            }
            for (var column = 0; column < n; column++)
            {
                if (columnUsed[column] || diagonalUsed[row + column] || antidiagonalUsed[row - column + n]) continue;
                step?.Invoke(Steps.PlaceQueen(row, column));
                Mark(row, column, true);
                columns.Add(column);
                Place(row + 1);
                columns.RemoveAt(row);
                Mark(row, column, false);
            }
            if (row > 0) step?.Invoke(Steps.QueensBack(row));
        }

        void Mark(int row, int column, bool used) =>
            columnUsed[column] = diagonalUsed[row + column] = antidiagonalUsed[row - column + n] = used;
    }

    /// <summary>
    /// The knight's tour from a corner: the board with the number of each move, or null if there is none.
    /// Warnsdorff's rule tries first the square with the fewest ways out.
    /// </summary>
    public static int[,]? KnightTour(BigInteger size, Action<string>? step)
    {
        RequireBetween("n", size, 1, MaxKnightBoard);
        var n = (int)size;
        if (n is 2 or 3 or 4) return null; // known to be impossible

        var board = new int[n, n];
        return Visit(0, 0, 1) ? board : null;

        bool Visit(int row, int column, int move)
        {
            board[row, column] = move;
            step?.Invoke(Steps.KnightMove(move, row, column));
            if (move == n * n) return true;

            // Among equals, prefer squares far from the center: they are harder to reach later
            var next = FreeFrom(row, column)
                .OrderBy(square => FreeFrom(square.Row, square.Column).Count())
                .ThenByDescending(square => DistanceFromCenter(square.Row, square.Column));
            if (next.ToList().Any(square => Visit(square.Row, square.Column, move + 1)))
            {
                return true;
            }
            step?.Invoke(Steps.KnightBack(move, row, column));
            board[row, column] = 0;
            return false;
        }

        IEnumerable<(int Row, int Column)> FreeFrom(int row, int column) => KnightMoves
            .Select(jump => (Row: row + jump.Row, Column: column + jump.Column))
            .Where(square => square.Row >= 0 && square.Row < n && square.Column >= 0 && square.Column < n)
            .Where(square => board[square.Row, square.Column] == 0);

        // Doubled, to stay with whole numbers
        int DistanceFromCenter(int row, int column)
        {
            var (y, x) = (2 * row - n + 1, 2 * column - n + 1);
            return y * y + x * x;
        }
    }

    private static void RequireBetween(string name, BigInteger value, int min, int max)
    {
        if (value < min || value > max) throw new RuntimeException(Messages.MustBeBetween(name, min, max));
    }
}
