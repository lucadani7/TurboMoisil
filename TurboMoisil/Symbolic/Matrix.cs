using System.Numerics;
using TurboMoisil.Algorithms;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Symbolic;

/// <summary>A matrix of formulas, which never changes. It also remembers what its elements need, like m ≠ 0.</summary>
public sealed class Matrix
{
    private const int MaxSize = 200;
    private const int MaxPower = 100_000;

    private readonly Formula[][] _rows;
    private readonly IReadOnlyList<Condition> _conditions;

    // Conditions from a division by a determinant, so they are always shown
    private readonly IReadOnlyList<Condition> _added;

    internal Matrix(Formula[][] rows, IEnumerable<Condition>? conditions = null, IEnumerable<Condition>? added = null)
    {
        _rows = rows;
        _added = [.. (added ?? []).Distinct()];
        _conditions = [.. (conditions ?? []).Concat(_added).Distinct()];
    }

    internal static readonly Matrix Empty = new([]);

    public int RowCount => _rows.Length;
    public int ColumnCount => _rows.Length == 0 ? 0 : _rows[0].Length;

    internal Formula this[int row, int column] => _rows[row][column];
    internal IReadOnlyList<Condition> Conditions => _conditions;
    internal IReadOnlyList<Condition> Added => _added;
    internal IEnumerable<Formula> Elements => _rows.SelectMany(row => row);
    internal bool HasSymbols => Elements.Any(element => element.HasSymbols);
    internal bool HasDecimals => Elements.Any(element => element.HasDecimals);
    internal bool IsSquare => RowCount == ColumnCount;

    /// <summary>From a list of rows with numbers or formulas.</summary>
    public static Matrix From(object value)
    {
        if (value is Matrix matrix) return matrix;
        var rows = ((List<object?>)value).ConvertAll(row => ((List<object?>)row!).ConvertAll(element => Expression.From(element!)));
        if (rows.Count == 0) return Empty;
        if (rows[0].Count == 0 || rows.Exists(row => row.Count != rows[0].Count)) throw new RuntimeException(Messages.MatrixRows);
        RequireSize(rows.Count, rows[0].Count);
        var elements = rows.SelectMany(row => row).ToList();
        if (elements.Exists(element => element.Formula.Contains(Constant.Infinity.Equals))) throw new RuntimeException(Messages.InfinityNotNumber);
        return new Matrix([.. rows.Select(row => row.Select(element => element.Formula).ToArray())], elements.SelectMany(element => element.AllConditions));
    }

    public static Matrix Identity(BigInteger size)
    {
        if (size.Sign <= 0 || size > MaxSize) throw new RuntimeException(Messages.MustBeBetween("n", 1, MaxSize));
        return Build((int)size, (int)size, (i, j) => i == j ? Number.One : Number.Zero);
    }

    private static void RequireSize(int rows, int columns)
    {
        if (rows > MaxSize || columns > MaxSize) throw new RuntimeException(Messages.MatrixTooLarge(MaxSize));
    }

    internal static Matrix Build(int rows, int columns, Func<int, int, Formula> element) =>
        new([.. Enumerable.Range(0, rows).Select(i => Enumerable.Range(0, columns).Select(j => element(i, j)).ToArray())]);

    /// <summary>The rows, as lists of expressions.</summary>
    public List<object?> ToLists() => [.. _rows.Select(row => (object?)row.Select(element => (object?)ToExpression(element)).ToList())];

    internal Expression ToExpression(Formula formula) => new(formula, _conditions, _added);

    // Keeps the conditions of all the matrices that were used
    internal Matrix With(params Matrix[] sources) => new(_rows,
        _conditions.Concat(sources.SelectMany(source => source._conditions)), _added.Concat(sources.SelectMany(source => source._added)));

    /// <summary>Works out a formula. Numbers need nothing, and approximate complex values become one number.</summary>
    internal static Formula Tidy(Formula formula)
    {
        if (formula is Number or Symbol) return formula;
        if (formula is { HasDecimals: true, HasSymbols: false })
        {
            var value = Evaluator.ToComplex(formula);
            return Math.Abs(value.Imaginary) <= 1e-14 * Math.Abs(value.Real)
                ? new Number(value.Real)
                : Algebra.Add(new Number(value.Real), Algebra.Multiply(new Number(value.Imaginary), Constant.I));
        }
        var expanded = Simplifier.Expand(formula);
        if (expanded is Number) return expanded;
        var simple = Simplifier.Simplify(expanded);
        return simple.PrintedLength <= expanded.PrintedLength ? simple : expanded;
    }

    /// <summary>Changes each element.</summary>
    public Matrix Map(Func<Expression, Expression> change)
    {
        var changed = _rows.Select(row => row.Select(element => change(new Expression(element, _conditions, _added))).ToArray()).ToArray();
        return new Matrix([.. changed.Select(row => row.Select(element => element.Formula).ToArray())],
            changed.SelectMany(row => row).SelectMany(element => element.AllConditions));
    }

    // ---------- Operations ----------

    public static Matrix operator -(Matrix a) => Build(a.RowCount, a.ColumnCount, (i, j) => Algebra.Negate(a[i, j])).With(a);
    public static Matrix operator +(Matrix a, Matrix b) => Combine(a, b, "+", (x, y) => Algebra.Add(x, y));
    public static Matrix operator -(Matrix a, Matrix b) => Combine(a, b, "-", (x, y) => Algebra.Subtract(x, y));

    private static Matrix Combine(Matrix a, Matrix b, string operation, Func<Formula, Formula, Formula> combine)
    {
        if (a.RowCount != b.RowCount || a.ColumnCount != b.ColumnCount) throw new RuntimeException(Messages.SizesDoNotFit(operation, a.Size, b.Size));
        return Build(a.RowCount, a.ColumnCount, (i, j) => Tidy(combine(a[i, j], b[i, j]))).With(a, b);
    }

    public static Matrix operator *(Matrix a, Matrix b)
    {
        if (a.ColumnCount != b.RowCount) throw new RuntimeException(Messages.SizesDoNotFit("*", a.Size, b.Size));
        return Build(a.RowCount, b.ColumnCount, (i, j) =>
            Tidy(Algebra.Add([.. Enumerable.Range(0, a.ColumnCount).Select(k => Algebra.Multiply(a[i, k], b[k, j]))]))).With(a, b);
    }

    public static Matrix operator *(Expression scalar, Matrix a)
    {
        if (scalar.Formula.Contains(Constant.Infinity.Equals)) throw new RuntimeException(Messages.InfinityNotNumber);
        return new Matrix([.. a._rows.Select(row => row.Select(element => Tidy(Algebra.Multiply(scalar.Formula, element))).ToArray())],
            a._conditions.Concat(scalar.AllConditions), a._added);
    }

    public static Matrix Power(Matrix a, BigInteger exponent)
    {
        a.RequireSquare("**");
        if (BigInteger.Abs(exponent) > MaxPower) throw new RuntimeException(Messages.MustBeBetween("the exponent", -MaxPower, MaxPower));
        if (exponent.Sign < 0) (a, exponent) = (LinearSolver.Inverse(a, null), -exponent);
        var result = Identity(a.RowCount).With(a);
        for (; !exponent.IsZero; exponent >>= 1)
        {
            if (!exponent.IsEven) result *= a;
            if (exponent > 1) a *= a;
        }
        return result;
    }

    public Matrix Transpose() => Build(ColumnCount, RowCount, (i, j) => this[j, i]).With(this);

    public Expression Trace()
    {
        RequireSquare("trace");
        return ToExpression(Tidy(Algebra.Add([.. Enumerable.Range(0, RowCount).Select(i => this[i, i])])));
    }

    public bool HasSameValues(Matrix other)
    {
        if (RowCount != other.RowCount || ColumnCount != other.ColumnCount) return false;
        var pairs = Elements.Zip(other.Elements).Select(pair => (Left: new Expression(pair.First), Right: new Expression(pair.Second)));
        return pairs.All(pair => pair.Left.HasSameValue(pair.Right));
    }

    internal string Size => $"{RowCount}x{ColumnCount}";

    internal void RequireSquare(string operation)
    {
        if (!IsSquare || RowCount == 0) throw new RuntimeException(Messages.NeedsSquare(operation, Size));
    }

    // ---------- Printing ----------

    internal string PrintRows() => $"[{string.Join(", ", _rows.Select(row => $"[{string.Join(", ", row.Select(element => $"{element}"))}]"))}]";

    public override string ToString()
    {
        var shown = ShownConditions();
        return shown.Count == 0 ? PrintRows() : $"{PrintRows()}, for {string.Join(", ", shown)}";
    }

    internal bool HasShownConditions => ShownConditions().Count > 0;

    // Those that can be seen in the elements are not repeated
    private List<Condition> ShownConditions()
    {
        var visible = Elements.SelectMany(Condition.Of).ToList();
        return [.. _conditions.Where(condition => (_added.Contains(condition) || !visible.Contains(condition)) && !condition.FollowsFrom(_conditions))];
    }
}
