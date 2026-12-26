using System.Numerics;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Algorithms;

/// <summary>
/// Knuth's Algorithm X with Dancing Links: chooses rows of a table of 0 and 1 so that each column has exactly one 1.
/// A node taken out of a circular list still knows its neighbors, so it can be put back at once.
/// </summary>
public sealed class ExactCover
{
    private const int Root = 0;

    // The header of column c is the node c + 1
    private readonly List<int> _left = [], _right = [], _up = [], _down = [], _column = [], _row = [];
    private readonly int[] _count;
    private readonly List<int> _chosen = [];
    private readonly Action<string>? _step;

    private ExactCover(int columns, Action<string>? step)
    {
        _step = step;
        _count = new int[columns + 1];
        for (var node = 0; node <= columns; node++)
        {
            AddNode(node, -1);
            _left[node] = node == 0 ? columns : node - 1;
            _right[node] = node == columns ? 0 : node + 1;
        }
    }

    /// <summary>The numbers of the chosen rows, in increasing order, or null if it is impossible.</summary>
    public static List<int>? Solve(IReadOnlyList<List<BigInteger>> rows, Action<string>? step)
    {
        var columns = rows.Count == 0 ? 0 : rows[0].Count;
        if (rows.Any(row => row.Count != columns || row.Any(cell => cell is { IsZero: false, IsOne: false })))
        {
            throw new RuntimeException(Messages.CoverTable);
        }
        var cover = new ExactCover(columns, step);
        for (var row = 0; row < rows.Count; row++) cover.AddRow(row, rows[row]);
        if (!cover.Search()) return null;
        cover._chosen.Sort();
        return cover._chosen;
    }

    private int AddNode(int column, int row)
    {
        var node = _column.Count;
        _left.Add(node);
        _right.Add(node);
        _up.Add(node);
        _down.Add(node);
        _column.Add(column);
        _row.Add(row);
        return node;
    }

    private void AddRow(int row, List<BigInteger> cells)
    {
        var first = -1;
        for (var c = 0; c < cells.Count; c++)
        {
            if (cells[c].IsZero) continue;
            var header = c + 1;
            var node = AddNode(header, row);
            (_up[node], _down[node]) = (_up[header], header);
            _down[_up[header]] = node;
            _up[header] = node;
            _count[header]++;
            if (first < 0) first = node;
            (_left[node], _right[node]) = (_left[first], first);
            _right[_left[first]] = node;
            _left[first] = node;
        }
    }

    private bool Search()
    {
        if (_right[Root] == Root) return true;

        // The column with the fewest choices
        var column = _right[Root];
        for (var other = _right[column]; other != Root; other = _right[other])
        {
            if (_count[other] < _count[column]) column = other;
        }
        if (_count[column] == 0)
        {
            _step?.Invoke(Steps.NoRowFor(column - 1));
            return false;
        }

        Cover(column);
        for (var node = _down[column]; node != column; node = _down[node])
        {
            _chosen.Add(_row[node]);
            _step?.Invoke(Steps.ChooseRow(_row[node], column - 1));
            for (var other = _right[node]; other != node; other = _right[other]) Cover(_column[other]);
            if (Search()) return true;
            for (var other = _left[node]; other != node; other = _left[other]) Uncover(_column[other]);
            _step?.Invoke(Steps.GiveUpRow(_row[node]));
            _chosen.RemoveAt(_chosen.Count - 1);
        }
        Uncover(column);
        return false;
    }

    // Takes out a column and all the rows that use it
    private void Cover(int column)
    {
        _right[_left[column]] = _right[column];
        _left[_right[column]] = _left[column];
        for (var node = _down[column]; node != column; node = _down[node])
        {
            for (var other = _right[node]; other != node; other = _right[other])
            {
                _down[_up[other]] = _down[other];
                _up[_down[other]] = _up[other];
                _count[_column[other]]--;
            }
        }
    }

    // Exactly the opposite, in the opposite order
    private void Uncover(int column)
    {
        for (var node = _up[column]; node != column; node = _up[node])
        {
            for (var other = _left[node]; other != node; other = _left[other])
            {
                _count[_column[other]]++;
                _down[_up[other]] = other;
                _up[_down[other]] = other;
            }
        }
        _right[_left[column]] = column;
        _left[_right[column]] = column;
    }
}
