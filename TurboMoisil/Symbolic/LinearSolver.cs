using TurboMoisil.Algorithms;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Symbolic;

/// <summary>Determinants, inverses, linear systems and equations with matrices.</summary>
public static class LinearSolver
{
    // Each row more doubles the work for a determinant with symbols
    private const int MaxSizeWithSymbols = 12;

    // ---------- Determinants ----------

    public static Expression Determinant(Matrix matrix, Action<string>? step)
    {
        matrix.RequireSquare("determinant");
        return matrix.ToExpression(FindDeterminant(matrix, step));
    }

    private static Formula FindDeterminant(Matrix matrix, Action<string>? step)
    {
        if (matrix.HasSymbols)
        {
            var result = Expand(matrix, [.. Enumerable.Range(0, matrix.RowCount)], [.. Enumerable.Range(0, matrix.ColumnCount)]);
            step?.Invoke(Steps.ExpandDeterminant(result));
            return result;
        }
        if (matrix.RowCount == 2)
        {
            var (a, b, c, d) = (matrix[0, 0], matrix[0, 1], matrix[1, 0], matrix[1, 1]);
            var result = Matrix.Tidy(Algebra.Subtract(Algebra.Multiply(a, d), Algebra.Multiply(b, c)));
            step?.Invoke(Steps.SmallDeterminant(a, b, c, d, result));
            return result;
        }
        var reduction = new RowReduction(matrix, null, step, isTriangular: true);
        if (reduction.Pivots.Count < matrix.RowCount)
        {
            step?.Invoke(Steps.NoMorePivots);
            return Number.Zero;
        }
        step?.Invoke(Steps.DeterminantFromPivots(reduction.ProductOfPivots));
        return reduction.ProductOfPivots;
    }

    // Along the first row: a*(what remains) - b*(what remains) + ... Each group of columns is worked out only once.
    private static Formula Expand(Matrix matrix, int[] rows, int[] columns)
    {
        if (rows.Length > MaxSizeWithSymbols) throw new RuntimeException(Messages.MatrixTooLargeWithSymbols(MaxSizeWithSymbols));
        var known = new Dictionary<int, Formula>();
        return Matrix.Tidy(Find(0, (1 << columns.Length) - 1));

        Formula Find(int row, int free)
        {
            if (row == rows.Length) return Number.One;
            if (known.TryGetValue(free, out var value)) return value;
            var terms = new List<Formula>();
            var sign = Number.One;
            for (var j = 0; j < columns.Length; j++)
            {
                if ((free & 1 << j) == 0) continue;
                var element = matrix[rows[row], columns[j]];
                if (element is not Number { IsZero: true }) terms.Add(Algebra.Multiply(sign, element, Find(row + 1, free & ~(1 << j))));
                sign = (Number)Algebra.Negate(sign);
            }
            return known[free] = Simplifier.Expand(Algebra.Add([.. terms]));
        }
    }

    // ---------- Inverse and rank ----------

    public static Matrix Inverse(Matrix matrix, Action<string>? step)
    {
        matrix.RequireSquare("inverse");
        if (matrix.HasSymbols)
        {
            var determinant = FindDeterminant(matrix, step);
            if (IsZero(determinant)) throw new RuntimeException(Messages.NoInverse);
            return WithAdjugate(matrix, determinant);
        }
        var reduction = new RowReduction(matrix, Matrix.Identity(matrix.RowCount), step);
        if (reduction.Pivots.Count < matrix.RowCount) throw new RuntimeException(Messages.NoInverse);
        return reduction.Right(matrix.RowCount).With(matrix);
    }

    // The only condition is that the determinant is not 0. Pivots would ask for more.
    private static Matrix WithAdjugate(Matrix matrix, Formula determinant)
    {
        var all = Enumerable.Range(0, matrix.RowCount).ToArray();
        var rows = all.Select(i => all.Select(j =>
        {
            var minor = Expand(matrix, [.. all.Where(row => row != j)], [.. all.Where(column => column != i)]);
            return Matrix.Tidy(Algebra.Divide((i + j) % 2 == 0 ? minor : Algebra.Negate(minor), determinant));
        }).ToArray()).ToArray();
        return new Matrix(rows, matrix.Conditions, matrix.Added.Concat(Condition.NotZero(determinant)));
    }

    private static bool IsZero(Formula formula) => Simplifier.IsZero(formula) ?? throw new RuntimeException(Messages.CannotDecideZero(formula.ToString()));

    public static Matrix RowEchelon(Matrix matrix, Action<string>? step)
    {
        var reduction = new RowReduction(matrix, null, step);
        return new Matrix([.. Enumerable.Range(0, matrix.RowCount).Select(i => Enumerable.Range(0, matrix.ColumnCount).Select(j => reduction[i, j]).ToArray())],
            matrix.Conditions, matrix.Added.Concat(reduction.Conditions));
    }

    public static int Rank(Matrix matrix, Action<string>? step)
    {
        var reduction = new RowReduction(matrix, null, step);
        return reduction.Conditions.Count == 0
            ? reduction.Pivots.Count
            : throw new RuntimeException(Messages.RankDepends(reduction.Pivots.Count, string.Join(", ", reduction.Conditions.Distinct())));
    }

    // ---------- Equations ----------

    private enum Solutions { None, One, Many }

    /// <summary>Solves A*X = B. The result is an empty matrix when there are no solutions.</summary>
    public static Matrix Solve(Matrix a, Matrix b, Action<string>? step)
    {
        if (a.RowCount != b.RowCount) throw new RuntimeException(Messages.SizesDoNotFit("*X =", a.Size, b.Size));
        var (count, solution) = FindSolutions(a, b, step);
        return count == Solutions.Many ? throw new RuntimeException(Messages.ManyMatrices) : solution;
    }

    /// <summary>Solves A*X*B = C.</summary>
    public static Matrix Solve(Matrix a, Matrix b, Matrix c, Action<string>? step)
    {
        if (a.RowCount != c.RowCount || b.ColumnCount != c.ColumnCount) throw new RuntimeException(Messages.MatrixEquationSizes(a.Size, b.Size, c.Size));

        // First A*Y = C, and then X*B = Y, which is transpose(B)*transpose(X) = transpose(Y)
        step?.Invoke(Steps.FirstUnknownMatrix);
        var (countLeft, y) = FindSolutions(a, c, step);
        step?.Invoke(Steps.SecondUnknownMatrix);
        var (countRight, x) = FindSolutions(b.Transpose(), (countLeft == Solutions.One ? y : c).Transpose(), step);
        if (countLeft == Solutions.None || countRight == Solutions.None) return Matrix.Empty;
        return countLeft == Solutions.Many || countRight == Solutions.Many ? throw new RuntimeException(Messages.ManyMatrices) : x.Transpose();
    }

    /// <summary>The values of the unknowns, or an empty list when there are no solutions.</summary>
    public static List<Expression> SolveSystem(List<Expression> left, List<Expression> right, List<Expression> unknowns, Action<string>? step)
    {
        var symbols = RequireSystem(left, right, unknowns);
        var (rows, constants) = (new List<Formula[]>(), new List<Formula[]>());
        for (var i = 0; i < left.Count; i++)
        {
            var equation = left[i] - right[i];
            if (DifferentialEquation.SplitLinear(equation.Formula, symbols) is not var (coefficients, constant) || symbols.Exists(symbol => Univariate.Depends(constant, symbol)))
            {
                throw new RuntimeException(Messages.NotLinear($"{left[i]} = {right[i]}"));
            }
            rows.Add([.. coefficients]);
            constants.Add([constant]);
        }
        var conditions = left.Concat(right).SelectMany(side => side.AllConditions).Where(condition => !symbols.Exists(symbol => Univariate.Depends(condition.Formula, symbol)));
        var (count, solution) = FindSolutions(new Matrix([.. rows], conditions), new Matrix([.. constants]), step);
        return count switch
        {
            Solutions.None => [],
            Solutions.Many => throw new RuntimeException(Messages.ManySolutions),
            _ => [.. symbols.Select((_, i) => solution.ToExpression(solution[i, 0]))]
        };
    }

    /// <summary>All solutions in a set of numbers, for systems that can also be not linear. Each has a value for every unknown.</summary>
    public static List<List<Expression>> SolveSystem(List<Expression> left, List<Expression> right, List<Expression> unknowns, NumberSet set, Action<string>? step)
    {
        var symbols = RequireSystem(left, right, unknowns);
        var equations = left.Zip(right, (a, b) => a - b).ToList();
        var conditions = equations.SelectMany(equation => equation.AllConditions).Distinct().ToList();
        var others = conditions.Where(condition => !symbols.Exists(symbol => Univariate.Depends(condition.Formula, symbol))).ToList();
        return EquationSystem.Solve(equations.ConvertAll(equation => equation.Formula), conditions, symbols, set, step)
            .ConvertAll(solution => solution.ConvertAll(value => new Expression(value, others)));
    }

    private static List<Symbol> RequireSystem(List<Expression> left, List<Expression> right, List<Expression> unknowns)
    {
        if (left.Count != right.Count) throw new RuntimeException(Messages.SystemSides(left.Count, right.Count));
        if (left.Count == 0 || unknowns.Count == 0) throw new RuntimeException(Messages.EmptySystem);
        var symbols = unknowns.ConvertAll(unknown => (Symbol)unknown.Formula);
        return symbols.Distinct().Count() < symbols.Count ? throw new RuntimeException(Messages.SameUnknown) : symbols;
    }

    private static (Solutions Count, Matrix Solution) FindSolutions(Matrix a, Matrix b, Action<string>? step)
    {
        // With symbols, the determinant gives the only condition
        if (a is { HasSymbols: true, IsSquare: true, RowCount: <= MaxSizeWithSymbols })
        {
            var determinant = FindDeterminant(a, null);
            if (!IsZero(determinant))
            {
                step?.Invoke(Steps.WithDeterminant(determinant));
                return (Solutions.One, WithAdjugate(a, determinant) * b);
            }
        }

        var reduction = new RowReduction(a, b, step);
        var rank = reduction.Pivots.Count;
        for (var i = rank; i < a.RowCount; i++)
        {
            for (var j = 0; j < b.ColumnCount; j++)
            {
                // The row says 0 = something
                var rest = reduction[i, a.ColumnCount + j];
                if (reduction.IsZero(rest)) continue;
                if (rest.HasSymbols && Condition.NotZero(rest).Any()) throw new RuntimeException(Messages.SystemDepends(rest.ToString()));
                step?.Invoke(Steps.Contradiction);
                return (Solutions.None, Matrix.Empty);
            }
        }
        if (rank < a.ColumnCount)
        {
            step?.Invoke(Steps.FewPivots(rank, a.ColumnCount));
            return (Solutions.Many, Matrix.Empty);
        }
        var solution = reduction.Right(rank);
        return (Solutions.One, new Matrix([.. Enumerable.Range(0, rank).Select(i => Enumerable.Range(0, solution.ColumnCount).Select(j => solution[i, j]).ToArray())],
            a.Conditions.Concat(b.Conditions), a.Added.Concat(b.Added).Concat(reduction.Conditions)));
    }
}
