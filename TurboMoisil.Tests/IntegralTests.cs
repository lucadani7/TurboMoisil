using System.Globalization;
using TurboMoisil.Language;

namespace TurboMoisil.Tests;

public class IntegralTests
{
    private static string Eval(string expression) => Moi.Run($"symbol x; symbol a; print({expression});");

    [Theory]
    [InlineData("5", "5 * x")]
    [InlineData("x ** 2", "x ** 3 / 3")]
    [InlineData("div(1, x)", "ln(x)")]
    [InlineData("(2 * x + 1) ** 5", "(2 * x + 1) ** 6 / 12")]
    [InlineData("sqrt(x)", "2 * x ** (3/2) / 3")]
    [InlineData("sin(3 * x)", "-cos(3 * x) / 3")]
    [InlineData("exp(-2 * x)", "-e ** (-2 * x) / 2")]
    [InlineData("2 ** x", "2 ** x / ln(2)")]
    [InlineData("ln(x)", "-x + x * ln(x)")]
    [InlineData("tan(x)", "-ln(cos(x))")]
    [InlineData("tan(x) ** 2", "-x + tan(x)")]
    [InlineData("div(1, cos(x) ** 2)", "tan(x)")]
    [InlineData("arctan(x)", "x * arctan(x) - ln(x ** 2 + 1) / 2")]
    [InlineData("exp(a * x)", "e ** (a * x) / a")]
    [InlineData("1.5 * x ** 2", "0.5 * x ** 3")]
    public void Simple_functions(string f, string expected) => Assert.Equal(expected, Eval($"integral({f}, x)"));

    [Theory]
    [InlineData("x * exp(x ** 2)", "e ** (x ** 2) / 2")]
    [InlineData("div(ln(x), x)", "ln(x) ** 2 / 2")]
    [InlineData("cos(x) * exp(sin(x))", "e ** sin(x)")]
    [InlineData("div(exp(x), 1 + exp(2 * x))", "arctan(e ** x)")]
    [InlineData("sin(x) ** 3", "cos(x) ** 3 / 3 - cos(x)")]
    [InlineData("exp(sqrt(x))", "2 * sqrt(x) * e ** (sqrt(x)) - 2 * e ** (sqrt(x))")]
    [InlineData("x * exp(x)", "x * e ** x - e ** x")]
    [InlineData("x ** 2 * sin(x)", "-x ** 2 * cos(x) + 2 * x * sin(x) + 2 * cos(x)")]
    [InlineData("x * ln(x)", "-x ** 2 / 4 + x ** 2 * ln(x) / 2")]
    [InlineData("exp(x) * sin(x)", "-(cos(x) - sin(x)) * e ** x / 2")]
    public void Substitution_and_parts(string f, string expected) => Assert.Equal(expected, Eval($"integral({f}, x)"));

    [Theory]
    [InlineData("div(1, x ** 2 + 1)", "arctan(x)")]
    [InlineData("div(1, x ** 2 + 4 * x + 5)", "arctan(x + 2)")]
    [InlineData("div(x, x ** 2 + 1)", "ln(x ** 2 + 1) / 2")]
    [InlineData("div(1, x ** 2 - 1)", "ln(x - 1) / 2 - ln(x + 1) / 2")]
    [InlineData("div(x ** 3, x ** 2 + 1)", "x ** 2 / 2 - ln(x ** 2 + 1) / 2")]
    [InlineData("div(1, (x ** 2 + 1) ** 2)", "arctan(x) / 2 + x / (2 * (x ** 2 + 1))")]
    [InlineData("div(1, 1 + sqrt(x))", "2 * sqrt(x) - 2 * ln(sqrt(x) + 1)")]
    [InlineData("div(1, sqrt(1 - x ** 2))", "arcsin(x)")]
    [InlineData("div(1, sqrt(x ** 2 + 1))", "ln(x + sqrt(x ** 2 + 1))")]
    [InlineData("sqrt(1 - x ** 2)", "x * sqrt(-x ** 2 + 1) / 2 + arcsin(x) / 2")]
    [InlineData("sin(x) ** 2", "x / 2 - sin(2 * x) / 4")]
    [InlineData("div(1, 2 + cos(x))", "2 * sqrt(3) * arctan(sqrt(3) * tan(x / 2) / 3) / 3")]
    public void Fractions_roots_and_trigonometry(string f, string expected) => Assert.Equal(expected, Eval($"integral({f}, x)"));

    [Theory]
    [InlineData("x ** 2, x, 0, 1", "1/3")]
    [InlineData("x ** 2, x, 1, 0", "-1/3")]
    [InlineData("x ** 2, x, 0, a", "a ** 3 / 3")]
    [InlineData("sin(x), x, 0, pi", "2")]
    [InlineData("div(1, x), x, 1, e", "1")]
    [InlineData("div(1, x), x, -2, -1", "-ln(2)")]
    [InlineData("div(1, sqrt(x)), x, 0, 1", "2")]
    [InlineData("div(1, sqrt(1 - x ** 2)), x, 0, 1", "pi / 2")]
    [InlineData("sqrt(1 - x ** 2), x, -1, 1", "pi / 2")]
    [InlineData("div(1, 2 + cos(x)), x, 0, pi", "sqrt(3) * pi / 3")]
    [InlineData("div(1, 2 + cos(x)), x, 0, 2 * pi", "2 * sqrt(3) * pi / 3")]
    [InlineData("exp(x), x, 0, 800", "-1 + e ** 800")]
    public void Definite_integrals(string arguments, string expected) => Assert.Equal(expected, Eval($"integral({arguments})"));

    // The last digits of a double can differ between operating systems
    [Theory]
    [InlineData("exp(-x ** 2), x, 0.0, 1.0", 0.746824132812427)]
    [InlineData("div(sin(x), x), x, 0.0, 1.0", 0.946083070367183)]
    [InlineData("ln(x), x, 0.0, 1.0", -1)]
    [InlineData("div(1, sqrt(1 - x ** 2)), x, 0.0, 1.0", Math.PI / 2)]
    [InlineData("sin(100 * x) ** 2, x, 0.0, 1.0", 0.502183243243035)]
    [InlineData("exp(-x ** 2), x, 0.0, infinity", 0.886226925452758)]
    public void Approximate_integrals(string arguments, double expected) =>
        Assert.True(Math.Abs(double.Parse(Eval($"integral({arguments})"), CultureInfo.InvariantCulture) - expected) < 1e-12);

    [Theory]
    [InlineData("exp(-x), x, 0, infinity", "1")]
    [InlineData("div(1, x ** 2 + 1), x, -infinity, infinity", "pi")]
    [InlineData("div(1, x ** 2), x, 1, infinity", "1")]
    [InlineData("div(1, x ** 2), x, infinity, 1", "-1")]
    [InlineData("exp(-x) * sin(x), x, 0, infinity", "1/2")]
    [InlineData("ln(x), x, 0, 1", "-1")]
    [InlineData("div(1, sqrt(x)), x, 0, 1", "2")]
    [InlineData("div(1, x * ln(x) ** 2), x, 2, infinity", "1 / ln(2)")]
    [InlineData("div(1, sqrt(x) * (x + 1)), x, 0, infinity", "pi")]
    public void Improper_integrals(string arguments, string expected) => Assert.Equal(expected, Eval($"integral({arguments})"));

    [Theory]
    [InlineData("integral(div(1, x), x, 1, infinity)", "The integral of 1 / x does not have a finite value here")]
    [InlineData("integral(sin(x), x, 0, infinity)", "-cos(x) has no limit at one of the ends in x, so this integral does not have a value")]
    [InlineData("integral(div(1, x ** 2 - 1), x, 0, infinity)", "1 / (x ** 2 - 1) is not defined for x = 1, which is between the ends of the integral")]
    [InlineData("integral(exp(-a * x), x, 0, infinity)", "The integral of e ** (-a * x) up to infinity can be found only without other symbols")]
    [InlineData("integral(div(1, x), x, -1, 1)", "1 / x is not defined for x = 0, which is between the ends of the integral")]
    [InlineData("integral(tan(x), x, 0, pi)", "tan(x) is not defined for x = pi / 2, which is between the ends of the integral")]
    [InlineData("integral(div(1, x), x, 0, 1)", "The integral of 1 / x does not have a finite value here")]
    [InlineData("integral(div(1, x), x, 0.0, 1.0)", "The integral of 1 / x does not have a finite value here")]
    [InlineData("integral(div(1, x), x, 1, a)", "Give numbers as the ends of the integral, because 1 / x is not defined everywhere")]
    [InlineData("integral(exp(-x ** 2), x)",
        "I did not find a function whose derivative is e ** (-x ** 2). For an approximate integral, write a number as a double, like 1.0")]
    [InlineData("integral(x, x, 1)", "Usage: integral(expr f, symbol x, expr from, expr to): expr, where from and to are optional together")]
    public void Reports_errors(string expression, string message) =>
        Assert.Equal(message, Assert.Throws<LanguageException>(() => Eval(expression)).Message);

    [Fact]
    public void Integration_by_parts_is_explained() => Assert.Equal(
        """
        integral: by parts, with u = x and v = e ** x: u * v minus the integral of e ** x dx
        integral: exponential: the integral of e ** x dx is e ** x
        """, Moi.Steps("symbol x; integral(x * exp(x), x);"), ignoreLineEndingDifferences: true);

    [Fact]
    public void The_derivative_of_the_integral_is_the_function()
    {
        var random = new Random(1);
        string Polynomial() => $"(({random.Next(-4, 5)}) * x ** 2 + ({random.Next(-4, 5)}) * x + {random.Next(1, 9)})";
        for (var i = 0; i < 20; i++)
        {
            foreach (var f in new[]
            {
                $"{Polynomial()} * exp({random.Next(1, 4)} * x)", $"{Polynomial()} * cos({random.Next(1, 4)} * x)",
                $"div({Polynomial()}, (x ** 2 + {random.Next(1, 6)}) * (x - {random.Next(1, 6)}))", $"{Polynomial()} * sqrt(x + {random.Next(1, 6)})"
            })
            {
                Assert.Equal("true", Eval($"diff(integral({f}, x), x) == {f}"));
            }
        }
    }
}
