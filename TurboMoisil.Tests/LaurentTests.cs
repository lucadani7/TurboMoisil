using TurboMoisil.Language;

namespace TurboMoisil.Tests;

public class LaurentTests
{
    private static string Eval(string expression) => Moi.Run($"symbol x; symbol a; symbol b; print({expression});");
    private static string Error(string expression) => Assert.Throws<LanguageException>(() => Eval(expression)).Message;

    [Theory]
    [InlineData("div(1, x * (x - 1)), x, 0, 2", "-x ** 2 - x - 1 - 1 / x")]
    [InlineData("div(1, sin(x)), x, 0, 3", "7 * x ** 3 / 360 + x / 6 + 1 / x")]
    [InlineData("div(1, x ** 2 + 1), x, i, 1", "i * (x - i) / 8 + 1/4 - i / (2 * (x - i))")]
    [InlineData("exp(x), x, 0, 2", "x ** 2 / 2 + x + 1")]
    [InlineData("exp(div(1, x)), x, 0, 3", "1 + 1 / x + 1 / (2 * x ** 2) + 1 / (6 * x ** 3)")]
    [InlineData("x ** 2 * sin(div(1, x)), x, 0, 3", "x - 1 / (6 * x) + 1 / (120 * x ** 3)")]
    [InlineData("cos(div(1, x - 2)), x, 2, 4", "1 - 1 / (2 * (x - 2) ** 2) + 1 / (24 * (x - 2) ** 4)")]
    public void Laurent_series(string arguments, string expected) => Assert.Equal(expected, Eval($"laurent({arguments})"));

    [Theory]
    [InlineData("div(exp(x), (x - 1) ** 2), x, 1", "e")]
    [InlineData("div(1, x ** 2 + 1), x, i", "-i / 2")]
    [InlineData("div(1, (x ** 2 + 1) ** 3), x, i", "-3 * i / 16")]
    [InlineData("div(1, exp(x) + 1), x, pi * i", "-1")]
    [InlineData("tan(x), x, div(pi, 2)", "-1")]
    [InlineData("div(sin(x), x), x, 0", "0")]
    [InlineData("x ** 2 * exp(div(1, x)), x, 0", "1/6")]
    [InlineData("div(1, x), x, infinity", "-1")]
    [InlineData("exp(x), x, infinity", "0")]
    [InlineData("div(1, (x - a) * (x - b)), x, a", "1 / (a - b)")]
    [InlineData("div(1, x), x, a", "0, for a ≠ 0")]
    public void Residues(string arguments, string expected) => Assert.Equal(expected, Eval($"residue({arguments})"));

    [Fact]
    public void The_sum_of_all_residues_is_0() => Assert.Equal("0",
        Eval("simplify(residue(div(x, x ** 2 + 4), x, 2 * i) + residue(div(x, x ** 2 + 4), x, -2 * i) + residue(div(x, x ** 2 + 4), x, infinity))"));

    [Theory]
    [InlineData("exp(pi * i)", "-1")]
    [InlineData("exp(x + div(pi, 2) * i)", "i * e ** x")]
    [InlineData("exp(div(pi, 3) * i)", "1/2 + sqrt(3) * i / 2")]
    public void Euler(string expression, string expected) => Assert.Equal(expected, Eval(expression));

    [Theory]
    [InlineData("sin(2 * i) == 0", "false")]
    [InlineData("sin(i) ** 2 + cos(i) ** 2 == 1", "true")]
    public void Complex_values_can_be_compared(string expression, string expected) => Assert.Equal(expected, Eval(expression));

    [Theory]
    [InlineData("ln(x)")]
    [InlineData("sqrt(x)")]
    [InlineData("tan(div(1, x))")]
    [InlineData("sqrt(x ** 2)")]
    public void Some_functions_have_no_series(string f) => Assert.StartsWith("I did not find a Laurent series of", Error($"laurent({f}, x, 0, 2)"));

    // sqrt(x ** 2) is x only on the right side
    [Theory]
    [InlineData("sqrt(x ** 2)", "sqrt(x ** 2)")]
    [InlineData("arctan(div(1, x))", "arctan(1 / x)")]
    public void Taylor_looks_at_both_sides(string f, string shown) => Assert.Equal(
        $"{shown} has no Taylor series at x = 0, because it does not have all derivatives there", Error($"taylor({f}, x, 0, 3)"));

    [Fact]
    public void A_residue_is_explained() => Assert.Equal(
        """
        residue: x = 1 is a pole of order 2
        residue: the residue is the limit of ((x - 1) ** 2 * f(x))', which is e
        """, Moi.Steps("symbol x; residue(div(exp(x), (x - 1) ** 2), x, 1);"), ignoreLineEndingDifferences: true);
}
