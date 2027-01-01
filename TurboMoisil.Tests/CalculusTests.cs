using TurboMoisil.Language;

namespace TurboMoisil.Tests;

public class CalculusTests
{
    private static string Eval(string expression) => Moi.Run($"symbol x; symbol y; print({expression});");

    [Theory]
    [InlineData("ln(1)", "0")]
    [InlineData("ln(e)", "1")]
    [InlineData("ln(e ** x)", "x")]
    [InlineData("ln(8)", "3 * ln(2)")]
    [InlineData("ln(div(1, 2))", "-ln(2)")]
    [InlineData("ln(12)", "ln(12)")]
    [InlineData("ln(sqrt(x))", "ln(x) / 2")]
    [InlineData("ln(x ** 2)", "ln(x ** 2)")]
    [InlineData("exp(2 * ln(x))", "x ** 2, for x > 0")]
    [InlineData("log(8, 2)", "3")]
    [InlineData("log(4, 8)", "2/3")]
    [InlineData("log(x, 10)", "lg(x)")]
    [InlineData("log(1000.0, 10)", "3.0")]
    [InlineData("ln(2.0)", "0.6931471805599453")]
    [InlineData("ln(complex(-1, 0))", "0+3.141592653589793i")]
    [InlineData("expandLog(ln(x * y))", "ln(x) + ln(y), for x > 0, y > 0")]
    [InlineData("expandLog(ln(div(x, y)))", "ln(x) - ln(y), for x > 0, y > 0")]
    [InlineData("expandLog(ln(x ** 2))", "2 * ln(x), for x > 0")]
    [InlineData("expandLog(ln(12))", "2 * ln(2) + ln(3)")]
    [InlineData("combineLog(ln(x) + ln(y))", "ln(x * y), for x > 0, y > 0")]
    [InlineData("combineLog(ln(2) + ln(3))", "ln(6)")]
    [InlineData("combineLog(2 * ln(x) + x)", "x + ln(x ** 2), for x > 0")]
    [InlineData("ln(x * y) == ln(x) + ln(y)", "true")]
    [InlineData("ln(x ** 2 - 1) == ln(x - 1) + ln(x + 1)", "true")]
    [InlineData("ln(x + y) == ln(x) + ln(y)", "false")]
    public void Logarithms(string expression, string expected) => Assert.Equal(expected, Eval(expression));

    [Theory]
    [InlineData("sin(div(pi, 6))", "1/2")]
    [InlineData("cos(pi)", "-1")]
    [InlineData("cos(div(pi, 4))", "sqrt(2) / 2")]
    [InlineData("tan(div(2 * pi, 3))", "-sqrt(3)")]
    [InlineData("sin(100 * pi)", "0")]
    [InlineData("sin(-x)", "-sin(x)")]
    [InlineData("cos(-x)", "cos(x)")]
    [InlineData("sin(x + pi)", "-sin(x)")]
    [InlineData("cos(x + div(pi, 2))", "-sin(x)")]
    [InlineData("sin(0.5)", "0.479425538604203")]
    [InlineData("double(tan(10 ** 20))", "-0.8446024630198843")]
    [InlineData("simplify(sin(x) ** 2 + cos(x) ** 2)", "1")]
    [InlineData("simplify(1 - cos(x) ** 2)", "sin(x) ** 2")]
    [InlineData("simplify(div(sin(x), cos(x)))", "tan(x)")]
    [InlineData("sin(2 * x) == 2 * sin(x) * cos(x)", "true")]
    [InlineData("cos(x + y) == cos(x) * cos(y) - sin(x) * sin(y)", "true")]
    [InlineData("cos(x + y) == cos(x) + cos(y)", "false")]
    [InlineData("sin(div(pi, 5)) == cos(div(3 * pi, 10))", "true")]
    [InlineData("cos((x + y) ** 2) == cos(expand((x + y) ** 2))", "true")]
    public void Trigonometry(string expression, string expected) => Assert.Equal(expected, Eval(expression));

    [Theory]
    [InlineData("diff(5, x)", "0")]
    [InlineData("diff(x ** 2 + 3 * x - 10, x)", "2 * x + 3")]
    [InlineData("diff(x * y ** 2, y)", "2 * x * y")]
    [InlineData("diff(x ** 5, x, 3)", "60 * x ** 2")]
    [InlineData("diff(x, x, 0)", "x")]
    [InlineData("diff(sqrt(x), x)", "1 / (2 * sqrt(x))")]
    [InlineData("diff(ln(x), x)", "1 / x, for x > 0")]
    [InlineData("diff(sin(x), x)", "cos(x)")]
    [InlineData("diff(cos(x), x)", "-sin(x)")]
    [InlineData("diff(tan(x), x)", "1 / cos(x) ** 2")]
    [InlineData("diff(exp(x), x)", "e ** x")]
    [InlineData("diff(2 ** x, x)", "ln(2) * 2 ** x")]
    [InlineData("diff(x ** x, x)", "(ln(x) + 1) * x ** x")]
    [InlineData("diff(x * sin(x), x)", "x * cos(x) + sin(x)")]
    [InlineData("diff(div(x + 1, x - 1), x)", "-2 / (x - 1) ** 2")]
    [InlineData("diff((x ** 2 + 1) ** 5, x)", "10 * x * (x ** 2 + 1) ** 4")]
    [InlineData("diff(ln(ln(x)), x)", "1 / (x * ln(x)), for x > 1")]
    public void Derivatives(string expression, string expected) => Assert.Equal(expected, Eval(expression));

    [Theory]
    [InlineData("conditions(ln(x))", "[\"x > 0\"]")]
    [InlineData("conditions(ln(5 - x) + ln(x) + div(1, x))", "[\"x < 5\", \"x > 0\"]")]
    [InlineData("conditions(ln(x ** 2))", "[\"x ≠ 0\"]")]
    [InlineData("conditions(div(1, ln(x)))", "[\"x > 0\", \"x ≠ 1\"]")]
    [InlineData("conditions(tan(x))", "[\"cos(x) ≠ 0\"]")]
    public void Domains(string expression, string expected) => Assert.Equal(expected, Eval(expression));

    [Theory]
    [InlineData("log(5)", "Write the base, like log(x, 2). For the base 10 there is also lg(x), and for the natural logarithm ln(x)")]
    [InlineData("log(5, 1)", "The base of a logarithm cannot be 1")]
    [InlineData("ln(0)", "Logarithms work only for positive numbers, not for 0: use complex(...) for the others")]
    [InlineData("ln(-2.0)", "Logarithms work only for positive numbers, not for -2.0: use complex(...) for the others")]
    [InlineData("tan(div(pi, 2))", "tan(pi / 2) is not defined, because cos(pi / 2) is 0")]
    [InlineData("substitute(diff(ln(x), x), x, -1)", "x cannot be -1: the expression needs x > 0")]
    [InlineData("substitute(tan(x), x, div(pi, 2))", "x cannot be pi / 2: the expression needs cos(x) ≠ 0")]
    [InlineData("diff(x, x, -1)", "times must be between 0 and 100")]
    public void Reports_errors(string expression, string message) =>
        Assert.Equal(message, Assert.Throws<LanguageException>(() => Eval(expression)).Message);

    [Fact]
    public void Diff_names_the_rules() => Assert.Equal(
        """
        diff: power rule: (x ** 2)' = 2 * x
        diff: chain rule: (sin(3 * x))' = 3 * cos(3 * x)
        diff: product rule: (x ** 2 * sin(3 * x))' = 3 * x ** 2 * cos(3 * x) + 2 * x * sin(3 * x)
        """, Moi.Steps("symbol x; diff(x ** 2 * sin(3 * x), x);"), ignoreLineEndingDifferences: true);

    [Fact]
    public void Logarithm_rules_are_explained() => Assert.Equal(
        "combineLog: ln(x) + 2 * ln(y) = ln(x * y ** 2)", Moi.Steps("symbol x; symbol y; combineLog(ln(x) + 2 * ln(y));"));

    [Theory]
    [InlineData("x ** 3 - 2 * x")]
    [InlineData("sin(3 * x) * exp(x)")]
    [InlineData("div(ln(x), x ** 2 + 1)")]
    [InlineData("tan(sqrt(x))")]
    [InlineData("(1 + x) ** x")]
    public void Derivatives_match_small_differences(string f)
    {
        var difference = Moi.Run($$"""
            symbol x;
            expr f = {{f}};
            var h = div(1, 10 ** 8);
            var a = div(6, 5);
            var slope = div(substitute(f, x, a + h) - substitute(f, x, a - h), 2 * h);
            print(double(slope - substitute(diff(f, x), x, a)));
            """);
        Assert.True(Math.Abs(double.Parse(difference, System.Globalization.CultureInfo.InvariantCulture)) < 1e-12);
    }
}
