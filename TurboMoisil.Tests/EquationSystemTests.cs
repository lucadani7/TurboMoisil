using System.Globalization;
using TurboMoisil.Language;

namespace TurboMoisil.Tests;

public class EquationSystemTests
{
    private static string Eval(string expression) => Moi.Run($"symbol x; symbol y; symbol z; symbol s; symbol p; print({expression});");
    private static string Error(string expression) => Assert.Throws<LanguageException>(() => Eval(expression)).Message;

    [Theory]
    [InlineData("[x ** 2 + y ** 2, x + y], [25, 7]", "[[3, 4], [4, 3]]")]
    [InlineData("[x ** 2 + y ** 2, x * y], [25, 12]", "[[-4, -3], [-3, -4], [3, 4], [4, 3]]")]
    [InlineData("[x ** 2 + y ** 2, x ** 2 - y ** 2], [25, 7]", "[[-4, -3], [-4, 3], [4, -3], [4, 3]]")]
    [InlineData("[x ** 2 - y ** 2, x ** 2 + x * y + y ** 2], [0, 3]", "[[-sqrt(3), sqrt(3)], [-1, -1], [1, 1], [sqrt(3), -sqrt(3)]]")]
    [InlineData("[x ** 3 + y ** 3, x + y], [9, 3]", "[[1, 2], [2, 1]]")]
    [InlineData("[x ** 2 + y ** 2, x + y], [1, 5]", "[]")]
    [InlineData("[x + y, x - y], [3, 1]", "[[2, 1]]")]
    [InlineData("[div(1, x) + div(1, y), x + y], [div(5, 6), 5]", "[[2, 3], [3, 2]]")]
    [InlineData("[sqrt(x) + sqrt(y), x + y], [5, 13]", "[[4, 9], [9, 4]]")]
    [InlineData("[2 ** x * 3 ** y, x + y], [12, 3]", "[[2, 1]]")]
    [InlineData("[ln(x) + ln(y), x + y], [0, div(5, 2)]", "[[1/2, 2], [2, 1/2]]")]
    [InlineData("[x ** 2 + y ** 2, y], [s, 1]", "[[-sqrt(s - 1), 1], [sqrt(s - 1), 1]]")]
    public void Real_solutions(string equations, string expected) => Assert.Equal(expected, Eval($"solveSystem({equations}, [x, y], R)"));

    // One equation with a single real solution, or none, although it has many complex ones
    [Theory]
    [InlineData("x ** 2 + y ** 2, 0", "[[0, 0]]")]
    [InlineData("x ** 2 + y ** 2 - 2 * x - 4 * y, -5", "[[1, 2]]")]
    [InlineData("x ** 2 + y ** 2, -1", "[]")]
    public void Sums_of_squares(string equation, string expected)
    {
        var sides = equation.Split(", ");
        Assert.Equal(expected, Eval($"solveSystem([{sides[0]}], [{sides[1]}], [x, y], R)"));
    }

    [Theory]
    [InlineData("[x + y, x * y], [7, 12], [x, y], N", "[[3, 4], [4, 3]]")]
    [InlineData("[x + y, 2 * x * y], [3, 4], [x, y], Z", "[[1, 2], [2, 1]]")]
    [InlineData("[x + y, 2 * x * y], [3, 2], [x, y], Q", "[]")]
    [InlineData("[x ** 2 + y ** 2, x + y], [0, 2], [x, y], C", "[[1 - i, 1 + i], [1 + i, 1 - i]]")]
    [InlineData("[x * y, y * z, z * x], [2, 6, 3], [x, y, z], R", "[[-1, -2, -3], [1, 2, 3]]")]
    [InlineData("[x + y + z, x * y + y * z + z * x, x * y * z], [6, 11, 6], [x, y, z], R",
        "[[1, 2, 3], [1, 3, 2], [2, 1, 3], [2, 3, 1], [3, 1, 2], [3, 2, 1]]")]
    public void Other_sets_and_three_unknowns(string arguments, string expected) => Assert.Equal(expected, Eval($"solveSystem({arguments})"));

    [Fact]
    public void Approximate_solutions()
    {
        var x = double.Parse(Eval("double(solveSystem([x ** 3 + y, y ** 3 + x], [1.0, 2], [x, y], R)[0][0])"), CultureInfo.InvariantCulture);
        var y = 1 - x * x * x;
        Assert.True(Math.Abs(y * y * y + x - 2) < 1e-9);
    }

    [Theory]
    [InlineData("solveSystem([x * y], [1], [x, y], R)", "The system has infinitely many solutions")]
    [InlineData("solveSystem([x ** 2 + y ** 2], [25], [x, y], R)", "The system has infinitely many solutions")]
    [InlineData("solveSystem([x ** 2 + y ** 2], [25], [x, y], N)",
        "The system has infinitely many real solutions, and I do not know how to choose those in N")]
    [InlineData("solveSystem([x * y, x], [1, 2], [x, y])",
        "The equation x * y = 1 is not linear in these unknowns, so add a set of numbers: solveSystem(..., R)")]
    [InlineData("solveSystem([2 ** x + 3 ** y, x - y], [5, 0], [x, y], R)", "I do not know how to solve 2 ** x + 3 ** x - 5 = 0")]
    public void Reports_errors(string expression, string message) => Assert.Equal(message, Error(expression));

    [Theory]
    [InlineData("solve(2 ** x, 3 ** (x + 1), x, R)", "[ln(3) / (ln(2) - ln(3))]")]
    [InlineData("solve(2 ** x * 5 ** x, 100, x, R)", "[2]")]
    [InlineData("solve(2 ** x, -(3 ** x), x, R)", "[]")]
    public void Powers_with_different_bases(string expression, string expected) => Assert.Equal(expected, Eval(expression));

    [Fact]
    public void Substitution_is_explained() => Assert.Equal(
        """
        solveSystem: from x + y - 7 = 0 comes y = -x + 7, so put it in the other equations
        solveSystem: 2 * x ** 2 - 14 * x + 24 = 0 gives x = 3 or x = 4
        """, Moi.Steps("symbol x; symbol y; solveSystem([x ** 2 + y ** 2, x + y], [25, 7], [x, y], R);"), ignoreLineEndingDifferences: true);
}
