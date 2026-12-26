using System.Numerics;
using TurboMoisil.Algorithms;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Symbolic;

/// <summary>
/// Changes the rows of a matrix until each pivot is 1 and alone in its column. More columns can stand
/// at the right, after a line, like the constants of a system. For a determinant, only zeros under the pivots are needed.
/// </summary>
internal sealed class RowReduction
{
    private const double SmallestPivot = 1e-9;

    private readonly Formula[][] _rows;
    private readonly int _columns;
    private readonly bool _hasDecimals;
    private readonly bool _isTriangular;
    private readonly double _scale = 1;
    private readonly Action<string>? _step;

    /// <summary>The columns that have a pivot, one for each of the first rows.</summary>
    public List<int> Pivots { get; } = [];

    /// <summary>The pivots before they became 1. The signs from swapped rows are included.</summary>
    public Formula ProductOfPivots { get; private set; } = Number.One;

    /// <summary>What the pivots need, for example m ≠ 0.</summary>
    public List<Condition> Conditions { get; } = [];

    public RowReduction(Matrix left, Matrix? right, Action<string>? step, bool isTriangular = false)
    {
        _isTriangular = isTriangular;
        _columns = left.ColumnCount;
        _hasDecimals = left.HasDecimals || right is { HasDecimals: true };
        _step = step;
        _rows = [.. Enumerable.Range(0, left.RowCount).Select(i => Enumerable.Range(0, _columns).Select(j => left[i, j])
            .Concat(right is null ? [] : Enumerable.Range(0, right.ColumnCount).Select(j => right[i, j])).ToArray())];
        if (_hasDecimals && !left.HasSymbols) _scale = Math.Max(left.Elements.Max(Size), 1e-300);
        Run();
    }

    public Formula this[int row, int column] => _rows[row][column];

    public Matrix ToMatrix() => new([.. _rows]);

    /// <summary>The columns after the line.</summary>
    public Matrix Right(int rows) => new([.. _rows.Take(rows).Select(row => row[_columns..])]);

    private static double Size(Formula formula) => formula.HasSymbols ? 1 : Complex.Abs(Evaluator.ToComplex(formula));

    /// <summary>Approximate numbers are 0 when they are very small compared to the others.</summary>
    public bool IsZero(Formula formula)
    {
        if (formula is Number { Fraction: not null } number) return number.IsZero;
        if (_hasDecimals && !formula.HasSymbols) return Size(formula) <= SmallestPivot * _scale;
        return Simplifier.IsZero(formula) ?? throw new RuntimeException(Messages.CannotDecideZero(formula.ToString()));
    }

    private void Run()
    {
        for (var column = 0; column < _columns && Pivots.Count < _rows.Length; column++)
        {
            var row = Pivots.Count;
            if (FindPivot(row, column) is not { } found) continue;
            if (found != row)
            {
                (_rows[row], _rows[found]) = (_rows[found], _rows[row]);
                ProductOfPivots = Algebra.Negate(ProductOfPivots);
                _step?.Invoke(Steps.SwapRows(row, found, Print()));
            }

            var pivot = _rows[row][column];
            Conditions.AddRange(Condition.NotZero(pivot));
            ProductOfPivots = Matrix.Tidy(Algebra.Multiply(ProductOfPivots, pivot));
            if (!_isTriangular && pivot is not Number { IsOne: true })
            {
                for (var j = 0; j < _rows[row].Length; j++) _rows[row][j] = j == column ? Number.One : Matrix.Tidy(Algebra.Divide(_rows[row][j], pivot));
                _step?.Invoke(Steps.DivideRow(row, pivot, Print()));
            }
            for (var i = _isTriangular ? row + 1 : 0; i < _rows.Length; i++)
            {
                if (i == row || _rows[i][column] is Number { IsZero: true }) continue;
                var times = _isTriangular ? Matrix.Tidy(Algebra.Divide(_rows[i][column], pivot)) : _rows[i][column];
                for (var j = 0; j < _rows[i].Length; j++)
                {
                    _rows[i][j] = j == column ? Number.Zero : Matrix.Tidy(Algebra.Subtract(_rows[i][j], Algebra.Multiply(times, _rows[row][j])));
                }
                _step?.Invoke(Steps.SubtractRow(i, times, row, Print()));
            }
            Pivots.Add(column);
        }
    }

    // Numbers are better than formulas with symbols, because they need no conditions. For doubles, the largest is the most precise.
    private int? FindPivot(int from, int column)
    {
        var candidates = Enumerable.Range(from, _rows.Length - from).Where(i => !IsZero(_rows[i][column])).ToList();
        if (candidates.Count == 0) return null;
        if (_hasDecimals) return candidates.OrderBy(i => _rows[i][column].HasSymbols).ThenByDescending(i => Size(_rows[i][column])).First();
        return candidates.OrderBy(i => _rows[i][column].HasSymbols).ThenBy(i => _rows[i][column] is not Number)
            .ThenBy(i => _rows[i][column] is not Number { IsOne: true }).ThenBy(i => _rows[i][column].PrintedLength).First();
    }

    private string Print() => $"[{string.Join(", ", _rows.Select(row =>
    {
        var left = string.Join(", ", row.Take(_columns).Select(element => $"{element}"));
        return row.Length == _columns ? $"[{left}]" : $"[{left} | {string.Join(", ", row.Skip(_columns).Select(element => $"{element}"))}]";
    }))}]";
}
