using TurboMoisil.Language;

namespace TurboMoisil.Tests;

/// <summary>How exact numbers are shown, and how they are rounded.</summary>
public class DecimalTests
{
    [Theory]
    [InlineData("div(7, 2)", "3.5")]
    [InlineData("div(-1, 8)", "-0.125")]
    [InlineData("div(4, 2)", "2")]
    [InlineData("div(26, 3)", "26/3")]
    [InlineData("div(1, 1024)", "0.0009765625")]
    [InlineData("div(1, 2048)", "1/2048")]
    [InlineData("[div(1, 2), div(1, 3)]", "[0.5, 1/3]")]
    [InlineData("point(div(1, 2), 3)", "(0.5, 3)")]
    [InlineData("concat(\"m = \", div(17, 2))", "m = 8.5")]
    [InlineData("div(1, 10) + div(2, 10) == div(3, 10)", "true")]
    public void Exact_decimals_are_shown(string expression, string expected) => Assert.Equal(expected, Moi.Eval(expression));

    [Theory]
    [InlineData("print(expr(div(7, 2)));", "7/2")]
    [InlineData("symbol x; print(x**2 * div(1, 2));", "x ** 2 / 2")]
    [InlineData("symbol x; print(solve(2*x, 1, x, R));", "[1/2]")]
    [InlineData("print(inverse(matrix([[2]])));", "[[1/2]]")]
    public void Formulas_keep_their_fractions(string statements, string expected) => Assert.Equal(expected, Moi.Run(statements));

    [Theory]
    [InlineData("div(26, 3)", 2, "8.67")]
    [InlineData("5", 2, "5.00")]
    [InlineData("div(1, 8)", 2, "0.13")]
    [InlineData("-div(1, 8)", 2, "-0.13")]
    [InlineData("div(5, 2)", 0, "3")]
    [InlineData("div(-1, 1000)", 2, "0.00")]
    [InlineData("2.675", 2, "2.68")]
    [InlineData("1e-7", 8, "0.00000010")]
    [InlineData("expr(div(1, 3))", 4, "0.3333")]
    [InlineData("sqrt(2)", 30, "1.414213562373095048801688724210")]
    [InlineData("pi", 50, "3.14159265358979323846264338327950288419716939937511")]
    [InlineData("pi*10**20", 3, "314159265358979323846.264")]
    public void Decimals_are_rounded(string number, int count, string expected) =>
        Assert.Equal(expected, Moi.Eval($"decimals({number}, {count})"));

    [Theory]
    [InlineData("print(decimals(pi, -1));")]
    [InlineData("print(decimals(pi, 5000));")]
    [InlineData("print(decimals(infinity, 2));")]
    [InlineData("print(decimals(1i, 2));")]
    [InlineData("symbol x; print(decimals(x, 2));")]
    [InlineData("print(decimals(\"a\", 2));")]
    public void Errors(string statements) => Assert.Throws<LanguageException>(() => Moi.Run(statements));
}
