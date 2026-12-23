using System.Numerics;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Algorithms;

public static class Mazes
{
    private static readonly (int Row, int Column)[] Directions = [(-1, 0), (0, 1), (1, 0), (0, -1)];

    /// <summary>
    /// Lee's algorithm: a shortest way through a maze, or null if there is none.
    /// 0 is free and anything else is a wall. Moves go up, right, down and left.
    /// </summary>
    public static List<(int Row, int Column)>? Lee(
        List<List<BigInteger>> maze, (BigInteger Row, BigInteger Column) from, (BigInteger Row, BigInteger Column) to,
        Action<string>? step)
    {
        var rows = maze.Count;
        var columns = rows == 0 ? 0 : maze[0].Count;
        if (maze.Any(row => row.Count != columns)) throw new RuntimeException(Messages.MazeRowsDiffer);
        var start = Square(from);
        var end = Square(to);

        var previous = new Dictionary<(int, int), (int Row, int Column)?> { [start] = null };
        var wave = new List<(int Row, int Column)> { start };
        for (var distance = 0; wave.Count > 0 && !previous.ContainsKey(end); distance++)
        {
            step?.Invoke(Steps.Wave(distance, wave));
            var nextWave = new List<(int, int)>();
            foreach (var square in wave)
            {
                foreach (var direction in Directions)
                {
                    var next = (Row: square.Row + direction.Row, Column: square.Column + direction.Column);
                    if (next.Row < 0 || next.Row >= rows || next.Column < 0 || next.Column >= columns) continue;
                    if (!maze[next.Row][next.Column].IsZero || !previous.TryAdd(next, square)) continue;
                    nextWave.Add(next);
                }
            }
            wave = nextWave;
        }
        if (!previous.ContainsKey(end)) return null;

        var path = new List<(int, int)>();
        for ((int, int)? square = end; square is { } current; square = previous[current]) path.Add(current);
        path.Reverse();
        return path;

        (int, int) Square((BigInteger Row, BigInteger Column) position)
        {
            var (row, column) = position;
            if (row.Sign < 0 || row >= rows || column.Sign < 0 || column >= columns)
            {
                throw new RuntimeException(Messages.OutsideMaze(row, column));
            }
            if (!maze[(int)row][(int)column].IsZero) throw new RuntimeException(Messages.InsideWall(row, column));
            return ((int)row, (int)column);
        }
    }
}
