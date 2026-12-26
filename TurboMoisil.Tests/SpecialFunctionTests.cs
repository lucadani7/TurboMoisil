using System.Globalization;
using TurboMoisil.Language;

namespace TurboMoisil.Tests;

public class SpecialFunctionTests
{
    private static string Eval(string expression) => Moi.Run($"symbol x; symbol a; print({expression});");

    // The last digits of a double can differ between operating systems
    private static void IsNear(double expected, string expression)
    {
        var value = double.Parse(Eval(expression), CultureInfo.InvariantCulture);
        Assert.True(Math.Abs(value - expected) <= 1e-12 * Math.Max(1, Math.Abs(expected)));
    }

    [Theory]
    [InlineData("gamma(5)", "24")]
    [InlineData("gamma(1)", "1")]
    [InlineData("gamma(div(1, 2))", "sqrt(pi)")]
    [InlineData("gamma(div(7, 2))", "15 * sqrt(pi) / 8")]
    [InlineData("gamma(div(-3, 2))", "4 * sqrt(pi) / 3")]
    [InlineData("gamma(21)", "2432902008176640000")]
    public void Exact_gamma(string expression, string expected) => Assert.Equal(expected, Eval(expression));

    [Theory]
    [InlineData("gamma(5.0)", 24)]
    [InlineData("gamma(0.5)", 1.7724538509055161)]
    [InlineData("gamma(-0.5)", -3.5449077018110322)]
    [InlineData("gamma(0.3333333333333333)", 2.6789385347077477)]
    [InlineData("gamma(-300.5)", 0)]
    public void Approximate_gamma(string expression, double expected) => IsNear(expected, expression);

    [Theory]
    [InlineData("legendre(0, x)", "1")]
    [InlineData("legendre(1, x)", "x")]
    [InlineData("legendre(4, x)", "35 * x ** 4 / 8 - 15 * x ** 2 / 4 + 3/8")]
    [InlineData("legendre(3, div(1, 2))", "-7/16")]
    [InlineData("legendre(20, 1)", "1")]
    [InlineData("integral(legendre(2, x) * legendre(3, x), x, -1, 1)", "0")]
    [InlineData("integral(legendre(3, x) ** 2, x, -1, 1)", "2/7")]
    public void Legendre_polynomials(string expression, string expected) => Assert.Equal(expected, Eval(expression));

    [Theory]
    [InlineData("besselJ(0, 1)", 0.76519768655796655)]
    [InlineData("besselJ(-2, 3)", 0.48609126058589108)]
    [InlineData("besselJ(3, -2)", -0.12894324947440205)]
    [InlineData("besselJ(0.5, 2)", 0.51301613656182775)]
    [InlineData("besselJ(1, 1000)", 0.0047283119070895240)]
    [InlineData("besselJ(0, 100000)", -0.0017192011162359722)]
    [InlineData("besselJ(0, 0)", 1)]
    [InlineData("besselY(0, 1)", 0.088256964215676958)]
    [InlineData("besselY(1, 1)", -0.78121282130028872)]
    [InlineData("besselY(0, 30)", -0.11729573168666403)]
    [InlineData("besselY(-1, 1)", 0.78121282130028872)]
    public void Bessel_functions(string expression, double expected) => IsNear(expected, expression);

    // J(n + 1) * Y(n) - J(n) * Y(n + 1) is 2 / (pi * x)
    [Theory]
    [InlineData(0, "0.3")]
    [InlineData(2, "7.5")]
    [InlineData(5, "24.9")]
    [InlineData(5, "25.1")]
    [InlineData(10, "12345.6")]
    public void J_and_Y_fit_together(int n, string x) => IsNear(1,
        $"(besselJ({n + 1}, {x}) * besselY({n}, {x}) - besselJ({n}, {x}) * besselY({n + 1}, {x})) * double(pi) * {x} * 0.5");

    [Theory]
    [InlineData("gamma(0)", "gamma(0) does not exist: gamma has no value for 0, -1, -2 and so on")]
    [InlineData("gamma(-2.0)", "gamma(-2.0) does not exist: gamma has no value for 0, -1, -2 and so on")]
    [InlineData("gamma(div(1, 3))",
        "gamma(1/3) cannot be written simply: gamma is exact for whole numbers and halves, and approximate for a double, like 1.0")]
    [InlineData("gamma(200.5)", "The result is too large for a double")]
    [InlineData("legendre(-1, x)", "n must be between 0 and 200")]
    [InlineData("besselJ(0.5, -1)", "This value of besselJ needs a positive x, not -1.0")]
    [InlineData("besselY(0, 0)", "This value of besselY needs a positive x, not 0.0")]
    [InlineData("besselJ(101, 1)", "the order must be between -100 and 100")]
    public void Reports_errors(string expression, string message) =>
        Assert.Equal(message, Assert.Throws<LanguageException>(() => Eval(expression)).Message);

    [Fact]
    public void Gamma_is_explained() => Assert.Equal(
        "gamma: gamma(x + 1) = x * gamma(x), so gamma(9/2) = (105/16) * gamma(1/2), and gamma(1/2) = sqrt(pi)", Moi.Steps("gamma(div(9, 2));"));
}
