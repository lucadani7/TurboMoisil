using TurboMoisil.Language;

namespace TurboMoisil.Tests;

public class LimitTests
{
    private static string Eval(string expression) => Moi.Run($"symbol x; symbol a; print({expression});");
    private static string Error(string expression) => Assert.Throws<LanguageException>(() => Eval(expression)).Message;

    [Theory]
    [InlineData("x ** 2 + 1, x, 3", "10")]
    [InlineData("div(x ** 2 - 1, x - 1), x, 1", "2")]
    [InlineData("div(3 * x ** 2 + x, 2 * x ** 2 - 5), x, infinity", "3/2")]
    [InlineData("div(1, x ** 2), x, 0", "infinity")]
    [InlineData("x ** 3, x, -infinity", "-infinity")]
    [InlineData("arctan(x), x, infinity", "pi / 2")]
    [InlineData("sqrt(x), x, 0", "0")]
    public void Simple_limits(string arguments, string expected) => Assert.Equal(expected, Eval($"limit({arguments})"));

    [Theory]
    [InlineData("div(sin(x), x), x, 0", "1")] // 0/0
    [InlineData("div(1 - cos(x), x ** 2), x, 0", "1/2")]
    [InlineData("div(sin(a * x), x), x, 0", "a")]
    [InlineData("div(exp(x), x ** 3), x, infinity", "infinity")] // infinity/infinity
    [InlineData("div(ln(x), x), x, infinity", "0")]
    [InlineData("div(2 ** x + 3 ** x, 2 ** x - 3 ** x), x, infinity", "-1")]
    [InlineData("x * ln(x), x, 0", "0")] // 0*infinity
    [InlineData("x * sin(div(1, x)), x, infinity", "1")]
    [InlineData("sqrt(x ** 2 + x) - x, x, infinity", "1/2")] // infinity - infinity
    [InlineData("div(1, ln(x)) - div(1, x - 1), x, 1", "1/2")]
    [InlineData("exp(x) - x ** 5, x, infinity", "infinity")]
    [InlineData("3 ** x - 2 ** x, x, infinity", "infinity")]
    [InlineData("(1 + div(1, x)) ** x, x, infinity", "e")] // 1**infinity
    [InlineData("(1 + div(a, x)) ** x, x, infinity", "e ** a")]
    [InlineData("cos(x) ** div(1, x ** 2), x, 0", "1 / sqrt(e)")]
    [InlineData("x ** x, x, 0", "1")] // 0**0
    [InlineData("x ** div(1, x), x, infinity", "1")] // infinity**0
    public void Indeterminate_forms(string arguments, string expected) => Assert.Equal(expected, Eval($"limit({arguments})"));

    // The ratio of the derivatives, (1 + cos(x)) / 1, does not have a limit, but the first ratio does
    [Theory]
    [InlineData("div(x + sin(x), x), x, infinity", "1")]
    [InlineData("div(sin(x), x), x, infinity", "0")]
    [InlineData("x ** 2 * sin(div(1, x)), x, 0", "0")]
    [InlineData("div(x, sqrt(x ** 2 + 1)), x, infinity", "1")]
    [InlineData("sin(x) ** 2 + cos(x) ** 2, x, infinity", "1")]
    public void Where_L_Hopital_does_not_help(string arguments, string expected) => Assert.Equal(expected, Eval($"limit({arguments})"));

    [Theory]
    [InlineData("limitLeft(div(1, x), x, 0)", "-infinity")]
    [InlineData("limitRight(div(1, x), x, 0)", "infinity")]
    [InlineData("limitLeft(exp(div(1, x)), x, 0)", "0")]
    [InlineData("limitLeft(tan(x), x, div(pi, 2))", "infinity")]
    public void One_sided_limits(string expression, string expected) => Assert.Equal(expected, Eval(expression));

    [Theory]
    [InlineData("limit(div(1, x), x, 0)", "The limit does not exist: from the left of x = 0 it is -infinity, and from the right it is infinity")]
    [InlineData("limit(sin(div(1, x)), x, 0)", "The limit does not exist: sin(1 / x) does not get close to any value")]
    [InlineData("limit(x * sin(x), x, infinity)", "The limit does not exist: x * sin(x) does not get close to any value")]
    [InlineData("limit(sqrt(x) * ln(x), x, -1)", "sqrt(x) * ln(x) is not defined near x = -1")]
    [InlineData("infinity - infinity", "infinity is not a number, so it cannot be used in calculations: use limit(f, x, infinity)")]
    [InlineData("substitute(x ** 2, x, infinity)", "x cannot be infinity, because infinity is not a number: use limit(x ** 2, x, infinity)")]
    [InlineData("taylor(ln(x), x, 0, 3)", "ln(x) has no Taylor series at x = 0, because it does not have all derivatives there")]
    public void Reports_errors(string expression, string message) => Assert.Equal(message, Error(expression));

    [Theory]
    [InlineData("exp(x), x, 0, 3", "x ** 3 / 6 + x ** 2 / 2 + x + 1")]
    [InlineData("sin(x), x, 0, 5", "x ** 5 / 120 - x ** 3 / 6 + x")]
    [InlineData("tan(x), x, 0, 5", "2 * x ** 5 / 15 + x ** 3 / 3 + x")]
    [InlineData("ln(x), x, 1, 2", "-(x - 1) ** 2 / 2 + x - 1")]
    [InlineData("div(1, 1 - x), x, 0, 3", "x ** 3 + x ** 2 + x + 1")]
    [InlineData("exp(a * x), x, 0, 2", "a ** 2 * x ** 2 / 2 + a * x + 1")]
    [InlineData("div(sin(x), x), x, 0, 2", "-x ** 2 / 6 + 1")]
    public void Taylor_polynomials(string arguments, string expected) => Assert.Equal(expected, Eval($"taylor({arguments})"));

    [Fact]
    public void L_Hopital_is_explained() => Assert.Equal(
        """
        limit: 0/0, so use L'Hopital: (-cos(x) + 1)' / (x ** 2)' = sin(x) / (2 * x)
        limit: 0/0, so use L'Hopital: (sin(x) / 2)' / (x)' = cos(x) / 2
        """, Moi.Steps("symbol x; limit(div(1 - cos(x), x ** 2), x, 0);"), ignoreLineEndingDifferences: true);

    [Fact]
    public void L_Hopital_is_not_used_when_the_derivatives_never_settle() => Assert.Equal(
        """
        limit: L'Hopital does not work with functions that go up and down forever
        limit: divide both parts by x: (1 + sin(x) / x) / (1)
        """, Moi.Steps("symbol x; limit(div(x + sin(x), x), x, infinity);"), ignoreLineEndingDifferences: true);
}
