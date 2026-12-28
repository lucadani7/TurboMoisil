using System.Globalization;
using TurboMoisil.Language;

namespace TurboMoisil.Tests;

public class MatrixTests
{
    private const string Values = "symbol m; symbol t; symbol x; symbol y; matrix A = [[1, 2], [3, 4]]; matrix B = [[m, 1], [0, 2]];";

    private static string Eval(string expression) => Moi.Run($"{Values} print({expression});");
    private static string Error(string code) => Assert.Throws<LanguageException>(() => Moi.Run($"{Values} {code}")).Message;

    [Theory]
    [InlineData("A * B", "[[m, 5], [3 * m, 11]]")]
    [InlineData("A + B", "[[m + 1, 3], [3, 6]]")]
    [InlineData("A - A", "[[0, 0], [0, 0]]")]
    [InlineData("-A", "[[-1, -2], [-3, -4]]")]
    [InlineData("div(1, 2) * A", "[[1/2, 1], [3/2, 2]]")]
    [InlineData("A * [[1, 0], [0, 1]]", "[[1, 2], [3, 4]]")]
    [InlineData("A ** 3", "[[37, 54], [81, 118]]")]
    [InlineData("A ** -1", "[[-2, 1], [3/2, -1/2]]")]
    [InlineData("A ** 0 == identity(2)", "true")]
    [InlineData("A == B", "false")]
    [InlineData("transpose([[1, 2, 3], [4, 5, 6]])", "[[1, 4], [2, 5], [3, 6]]")]
    [InlineData("trace(B)", "m + 2")]
    [InlineData("A[1][0]", "3")]
    [InlineData("rows([[1, 2, 3]]) + 10 * columns([[1, 2, 3]])", "31")]
    [InlineData("substitute(B, m, 3)", "[[3, 1], [0, 2]]")]
    [InlineData("diff([[t ** 2, sin(t)]], t)", "[[2 * t, cos(t)]]")]
    public void Operations(string expression, string expected) => Assert.Equal(expected, Eval(expression));

    [Theory]
    [InlineData("determinant(A)", "-2")]
    [InlineData("determinant([[2, 1, 3], [0, 1, 4], [5, 6, 0]])", "-43")]
    [InlineData("determinant([[0, 1, 2], [1, 0, 3], [4, -3, 8]])", "-2")]
    [InlineData("determinant([[m, 1], [1, m]])", "m ** 2 - 1")]
    [InlineData("rank([[1, 2], [2, 4]])", "1")]
    [InlineData("rowEchelon([[1, 2, 3], [4, 5, 6]])", "[[1, 0, -1], [0, 1, 2]]")]
    [InlineData("inverse(B)", "[[1 / m, -1 / (2 * m)], [0, 1/2]], for m ≠ 0")]
    [InlineData("inverse([[sqrt(2), 1], [1, sqrt(2)]])", "[[sqrt(2), -1], [-1, sqrt(2)]]")]
    public void Determinant_rank_and_inverse(string expression, string expected) => Assert.Equal(expected, Eval(expression));

    [Theory]
    [InlineData("solveSystem([x + y, x - y], [3, 1], [x, y])", "[2, 1]")]
    [InlineData("solveSystem([x + y, x - y, x + 2 * y], [3, 1, 4], [x, y])", "[2, 1]")]
    [InlineData("solveSystem([x + y, 2 * x + 2 * y], [3, 1], [x, y])", "[]")]
    [InlineData("solveSystem([m * x + y, x + m * y], [1, 1], [x, y])", "[(1 / (m + 1), for m ≠ -1, m ≠ 1), (1 / (m + 1), for m ≠ -1, m ≠ 1)]")]
    [InlineData("solveMatrix(A, [[5], [6]])", "[[-4], [9/2]]")]
    [InlineData("solveMatrix([[1, 2], [2, 4]], [[1], [3]])", "[]")]
    [InlineData("solveMatrix(identity(2), A, [[1, 2], [3, 5]])", "[[1, 0], [3/2, 1/2]]")]
    [InlineData("solveMatrix(A, [[2, 1], [1, 1]], A * [[1, 2], [0, 5]] * [[2, 1], [1, 1]])", "[[1, 2], [0, 5]]")]
    public void Systems_and_equations(string expression, string expected) => Assert.Equal(expected, Eval(expression));

    [Theory]
    [InlineData("eigenvalues([[2, 1], [1, 2]])", "[1, 3]")]
    [InlineData("eigenvalues([[0, 1], [-1, 0]])", "[-i, i]")]
    [InlineData("eigenvalues([[2, 0], [0, 2]])", "[2, 2]")]
    [InlineData("eigenvalues([[0, 1, 0], [0, 0, 1], [-1, 3, 0]])", "[-2 * cos(pi / 9), 2 * sin(pi / 18), 2 * cos(2 * pi / 9)]")]
    [InlineData("eigenvectors([[2, 1], [1, 2]], 3)", "[[1, 1]]")]
    [InlineData("eigenvectors([[2, 1], [1, 2]], 5)", "[]")]
    [InlineData("characteristicPolynomial(A, x)", "x ** 2 - 5 * x - 2")]
    [InlineData("diagonalize([[2, 1], [1, 2]])", "[[[-1, 1], [1, 1]], [[1, 0], [0, 3]]]")]
    [InlineData("exp([[0, t], [-t, 0]])", "[[cos(t), sin(t)], [-sin(t), cos(t)]]")]
    [InlineData("exp([[1, 1], [0, 1]])", "[[e, e], [0, e]]")]
    [InlineData("exp([[1, 2, 0], [0, 1, 3], [0, 0, 2]])", "[[e, 2 * e, 6 * e ** 2 - 12 * e], [0, e, 3 * e ** 2 - 3 * e], [0, 0, e ** 2]]")]
    public void Eigenvalues(string expression, string expected) => Assert.Equal(expected, Eval(expression));

    [Fact]
    public void Approximate_matrices()
    {
        var value = double.Parse(Eval("double(exp([[1.0, 2], [3, 4]])[0][0])"), CultureInfo.InvariantCulture);
        Assert.True(Math.Abs(value - 51.968956198705) < 1e-9);
        Assert.Equal("1", Eval("rank([[0.1, 0.2], [0.3, 0.6]])"));
    }

    [Fact]
    public void A_matrix_is_a_copy_of_the_list() => Assert.Equal("[[1, 2], [3, 4]]",
        Moi.Run("int[][] v = [[1, 2], [3, 4]]; matrix M = v; v[0][0] = 9; print(M);"));

    [Fact]
    public void Functions_can_use_matrices() => Assert.Equal("[[7, 10], [15, 22]]",
        Moi.RunProgram("function square(matrix A): matrix { return A * A; } function main(): void { print(square([[1, 2], [3, 4]])); }"));

    [Theory]
    [InlineData("print(solveSystem([x + y, 2 * x + 2 * y], [3, 6], [x, y]));", "The system has infinitely many solutions")]
    [InlineData("print(solveMatrix([[1, 2], [2, 4]], [[1], [2]]));", "The equation has infinitely many solutions")]
    [InlineData("print(solveSystem([x + y, 2 * x + 2 * y], [m, 6], [x, y]));", "It depends on the symbols: there are solutions only if -2 * m + 6 is 0")]
    [InlineData("print(solveSystem([x * y, x], [3, 6], [x, y]));", "The equation x * y = 3 is not linear in these unknowns, so add a set of numbers: solveSystem(..., R)")]
    [InlineData("print(inverse([[1, 2], [2, 4]]));", "This matrix has no inverse, because its determinant is 0")]
    [InlineData("print(substitute(inverse(B), m, 0));", "m cannot be 0: the expression needs m ≠ 0")]
    [InlineData("print(A * [[1, 2, 3]]);", "The sizes do not fit: 2x2 * 1x3")]
    [InlineData("print(A + 1);", "+ does not work between matrix and int")]
    [InlineData("print(determinant([[1, 2, 3]]));", "determinant needs a square matrix, but this one is 1x3")]
    [InlineData("print(matrix([[1, 2], [3]]));", "A matrix needs rows of the same length, with at least one element")]
    [InlineData("A[0][0] = 5;", "The elements of a matrix cannot be changed: make a new matrix from a list")]
    [InlineData("print(diagonalize([[1, 1], [0, 1]]));", "This matrix is not diagonalizable: it has only 1 independent eigenvector, and it needs 2")]
    [InlineData("print(rank([[m, 1], [1, m]]));",
        "The rank depends on the symbols: it is 2 for m ≠ -1, m ≠ 1, so give them values with substitute")]
    public void Reports_errors(string code, string message) => Assert.Equal(message, Error(code));

    [Fact]
    public void Systems_are_explained() => Assert.Equal(
        """
        solveSystem: row 2 minus 3 * row 1: [[1, 2 | 5], [0, -2 | -9]]
        solveSystem: divide row 2 by -2: [[1, 2 | 5], [0, 1 | 9/2]]
        solveSystem: row 1 minus 2 * row 2: [[1, 0 | -4], [0, 1 | 9/2]]
        """, Moi.Steps("symbol x; symbol y; solveSystem([x + 2 * y, 3 * x + 4 * y], [5, 6], [x, y]);"), ignoreLineEndingDifferences: true);

    [Fact]
    public void Determinants_are_explained() => Assert.Equal(
        """
        determinant: swap row 1 and row 2: [[1, 0, 3], [0, 1, 2], [4, -3, 8]]
        determinant: row 3 minus 4 * row 1: [[1, 0, 3], [0, 1, 2], [0, -3, -4]]
        determinant: row 3 plus 3 * row 2: [[1, 0, 3], [0, 1, 2], [0, 0, 2]]
        determinant: the determinant is the product on the diagonal, with a changed sign for each swap: -2
        """, Moi.Steps("determinant([[0, 1, 2], [1, 0, 3], [4, -3, 8]]);"), ignoreLineEndingDifferences: true);
}
