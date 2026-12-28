using System.Numerics;
using TurboMoisil.Algorithms;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Symbolic;

/// <summary>Eigenvalues, eigenvectors, and what they are good for: diagonal matrices and e**A.</summary>
public static class Eigen
{
    /// <summary>The determinant of x*I - A.</summary>
    public static Expression CharacteristicPolynomial(Matrix matrix, Expression symbol, Action<string>? step)
    {
        matrix.RequireSquare("characteristicPolynomial");
        var x = (Symbol)symbol.Formula;
        if (matrix.Elements.Any(element => Univariate.Depends(element, x))) throw new RuntimeException(Messages.NeedsNewSymbol(x.Name));
        return matrix.ToExpression(FindPolynomial(matrix, x, step));
    }

    private static Formula FindPolynomial(Matrix matrix, Symbol x, Action<string>? step)
    {
        // The coefficients come from traces, without any determinant: M = A*(M + c*I), c = -trace(M)/k
        var n = matrix.RowCount;
        var coefficients = new Formula[n + 1];
        coefficients[n] = Number.One;
        var current = Matrix.Identity(n);
        for (var k = 1; k <= n; k++)
        {
            var product = matrix * current;
            var coefficient = Matrix.Tidy(Algebra.Divide(product.Trace().Formula, Number.Of(-k)));
            coefficients[n - k] = coefficient;
            current = Matrix.Build(n, n, (i, j) => i == j ? Matrix.Tidy(Algebra.Add(product[i, j], coefficient)) : product[i, j]);
        }
        var result = Univariate.ToFormula(coefficients, x);
        step?.Invoke(Steps.CharacteristicPolynomial(x, result));
        return result;
    }

    /// <summary>All eigenvalues, also the complex ones. A value appears as many times as it is a root.</summary>
    public static List<Expression> Values(Matrix matrix, Action<string>? step)
    {
        matrix.RequireSquare("eigenvalues");
        return [.. FindValues(matrix, step, findsCubics: true).SelectMany(item => Enumerable.Repeat(matrix.ToExpression(item.Value), item.Times))];
    }

    private static List<(Formula Value, int Times)> FindValues(Matrix matrix, Action<string>? step, bool findsCubics = false)
    {
        // t*A has the eigenvalues of A multiplied by t
        if (matrix.HasSymbols && CommonFactor(matrix) is { } factor)
        {
            var rest = Matrix.Build(matrix.RowCount, matrix.ColumnCount, (i, j) => Matrix.Tidy(Algebra.Divide(matrix[i, j], factor)));
            return FindValues(rest, step, findsCubics).ConvertAll(item => (Matrix.Tidy(Algebra.Multiply(factor, item.Value)), item.Times));
        }

        var used = matrix.Elements.SelectMany(Univariate.SymbolsIn).Select(symbol => symbol.Name).ToHashSet();
        var x = new Symbol(new[] { "x", "r", "z" }.FirstOrDefault(name => !used.Contains(name)) ?? "x'");
        var polynomial = FindPolynomial(matrix, x, step);
        List<Formula> roots;
        try
        {
            roots = Solver.Solve(polynomial, [], x, NumberSet.Complex, null, null, findsCubics).Solutions;
        }
        catch (RuntimeException)
        {
            throw new RuntimeException(Messages.RootsNotFound($"{polynomial} = 0"));
        }
        var result = roots.ConvertAll(root => (Value: root, Times: DifferentialEquation.CountRoot(polynomial, x, root)));
        return result.Sum(item => item.Times) == matrix.RowCount ? result : throw new RuntimeException(Messages.RootsNotFound($"{polynomial} = 0"));
    }

    // For t*[[1, 2], [3, 4]] it is t
    private static Formula? CommonFactor(Matrix matrix)
    {
        var first = matrix.Elements.FirstOrDefault(element => element.HasSymbols);
        if (first is null) return null;
        var symbols = Algebra.Multiply(Algebra.FactorsOf(first).Where(factor => factor.HasSymbols));
        return matrix.Elements.All(element => element is Number { IsZero: true } || !Matrix.Tidy(Algebra.Divide(element, symbols)).HasSymbols) ? symbols : null;
    }

    /// <summary>Independent solutions of A*v = value*v, or an empty list if the value is not an eigenvalue.</summary>
    public static List<List<Expression>> Vectors(Matrix matrix, Expression value, Action<string>? step)
    {
        matrix.RequireSquare("eigenvectors");
        return FindVectors(matrix, value.Formula, step).ConvertAll(vector => vector.ConvertAll(matrix.ToExpression));
    }

    private static List<List<Formula>> FindVectors(Matrix matrix, Formula value, Action<string>? step)
    {
        var n = matrix.RowCount;
        var shifted = Matrix.Build(n, n, (i, j) => i == j ? Matrix.Tidy(Algebra.Subtract(matrix[i, j], value)) : matrix[i, j]);
        step?.Invoke(Steps.EigenvectorSystem(value, shifted.PrintRows()));
        var reduction = new RowReduction(shifted, null, step);

        // Each column without a pivot gives a vector with 1 at that place
        var vectors = new List<List<Formula>>();
        foreach (var free in Enumerable.Range(0, n).Except(reduction.Pivots))
        {
            var vector = Enumerable.Repeat((Formula)Number.Zero, n).ToList();
            vector[free] = Number.One;
            for (var i = 0; i < reduction.Pivots.Count; i++) vector[reduction.Pivots[i]] = Algebra.Negate(reduction[i, free]);
            vectors.Add(WithoutFractions(vector));
        }
        return vectors;
    }

    // [1/2, 1] and [1, 2] show the same direction
    private static List<Formula> WithoutFractions(List<Formula> vector)
    {
        if (!vector.TrueForAll(element => element is Number { Fraction: not null })) return vector;
        var multiple = vector.Aggregate(BigInteger.One, (lcm, element) =>
        {
            var denominator = ((Number)element).Fraction!.Value.Denominator;
            return lcm / BigInteger.GreatestCommonDivisor(lcm, denominator) * denominator;
        });
        return vector.ConvertAll(element => Algebra.Multiply(Number.Of(multiple), element));
    }

    /// <summary>P and D, where D has only the eigenvalues on its diagonal and A = P*D*P**-1.</summary>
    public static (Matrix P, Matrix D) Diagonalize(Matrix matrix, Action<string>? step)
    {
        matrix.RequireSquare("diagonalize");
        var n = matrix.RowCount;
        var columns = FindValues(matrix, step).SelectMany(item => FindVectors(matrix, item.Value, step).Select(vector => (item.Value, Vector: vector))).ToList();
        if (columns.Count < n) throw new RuntimeException(Messages.NotDiagonalizable(columns.Count, n));
        return (Matrix.Build(n, n, (i, j) => columns[j].Vector[i]).With(matrix), Matrix.Build(n, n, (i, j) => i == j ? columns[i].Value : Number.Zero).With(matrix));
    }

    /// <summary>
    /// I + A + A**2/2! + ... It is a polynomial in A that is equal to e**x for all eigenvalues, written in Newton's form:
    /// d1*I + d2*(A - r1*I) + d3*(A - r1*I)*(A - r2*I) + ...
    /// </summary>
    public static Matrix Exponential(Matrix matrix, Action<string>? step)
    {
        matrix.RequireSquare("exp");
        var n = matrix.RowCount;
        var found = FindValues(matrix, null);
        step?.Invoke(Steps.EigenvaluesFor(found.Select(item => item.Value)));
        var values = found.SelectMany(item => Enumerable.Repeat(item.Value, item.Times)).ToList();

        // Divided differences. For equal eigenvalues, a derivative divided by a factorial takes their place.
        var table = values.ConvertAll(value => Algebra.Raise(Constant.E, value));
        var differences = new List<Formula> { table[0] };
        var factorial = Number.One as Formula;
        for (var size = 1; size < n; size++)
        {
            factorial = Algebra.Multiply(factorial, Number.Of(size));
            for (var i = 0; i + size < n; i++)
            {
                var distance = Algebra.Subtract(values[i + size], values[i]);
                table[i] = distance is Number { IsZero: true }
                    ? Algebra.Divide(Algebra.Raise(Constant.E, values[i]), factorial)
                    : Algebra.Divide(Algebra.Subtract(table[i + 1], table[i]), distance);
            }
            differences.Add(table[0]);
        }

        var isReal = !matrix.Elements.Any(element => element.HasImaginaryUnit);
        var product = Matrix.Identity(n);
        var terms = new List<Matrix>();
        for (var k = 0; k < n; k++)
        {
            terms.Add(product);
            if (k == n - 1) break;
            var value = values[k];
            product *= Matrix.Build(n, n, (i, j) => i == j ? Matrix.Tidy(Algebra.Subtract(matrix[i, j], value)) : matrix[i, j]);
        }
        return Matrix.Build(n, n, (i, j) =>
        {
            var element = Algebra.Add([.. terms.Select((term, k) => Algebra.Multiply(differences[k], term[i, j]))]);

            // e**(t*i) and e**(-t*i) together give cos(t) and sin(t)
            if (isReal && element.HasImaginaryUnit && !element.HasDecimals && Complexes.Split(Complexes.TakeOut(element)) is var (real, _)) element = real;
            else if (isReal && element is { HasDecimals: true, HasSymbols: false }) element = new Number(Evaluator.ToComplex(element).Real);
            return Matrix.Tidy(element);
        }).With(matrix);
    }
}
