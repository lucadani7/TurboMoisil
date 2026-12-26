using System.Globalization;
using TurboMoisil.Language;

namespace TurboMoisil.Tests;

public class LaplaceTests
{
    private static string Eval(string expression) => Moi.Run($"symbol t; symbol s; symbol a; symbol b; print({expression});");
    private static string Error(string expression) => Assert.Throws<LanguageException>(() => Eval(expression)).Message;

    [Theory]
    [InlineData("5", "5 / s, for s > 0")]
    [InlineData("t ** 2", "2 / s ** 3, for s > 0")]
    [InlineData("exp(2 * t)", "1 / (s - 2), for s > 2")]
    [InlineData("sin(3 * t)", "3 / (s ** 2 + 9), for s > 0")]
    [InlineData("exp(-t) * cos(2 * t)", "(s + 1) / ((s + 1) ** 2 + 4), for s > -1")]
    [InlineData("t * sin(t)", "2 * s / (s ** 2 + 1) ** 2, for s > 0")]
    [InlineData("2 ** t", "1 / (s - ln(2)), for s > ln(2)")]
    [InlineData("sqrt(t)", "sqrt(pi) / (2 * s ** (3/2)), for s > 0")]
    [InlineData("div(sin(t), t)", "-arctan(s) + pi / 2, for s > 0")]
    [InlineData("0", "0")]
    public void Transforms(string f, string expected) => Assert.Equal(expected, Eval($"laplace({f}, t, s)"));

    [Theory]
    [InlineData("div(1, s)", "1")]
    [InlineData("div(1, s * (s + 1))", "-e ** (-t) + 1")]
    [InlineData("div(1, (s - 1) ** 3)", "t ** 2 * e ** t / 2")]
    [InlineData("div(s + 1, s ** 2 + 2 * s + 5)", "e ** (-t) * cos(2 * t)")]
    [InlineData("div(1, (s ** 2 + 1) ** 2)", "-t * cos(t) / 2 + sin(t) / 2")]
    [InlineData("div(1, s ** 2 + a ** 2)", "sin(a * t) / a")]
    [InlineData("div(1, sqrt(s))", "1 / (sqrt(pi) * sqrt(t))")]
    [InlineData("arctan(div(1, s))", "sin(t) / t")]
    [InlineData("ln(div(s + 1, s))", "1 / t - e ** (-t) / t")]
    public void Inverse_transforms(string f, string expected) => Assert.Equal(expected, Eval($"inverseLaplace({f}, s, t)"));

    [Theory]
    [InlineData("a * sin(b * t) + t")]
    [InlineData("t ** 3 * exp(-2 * t)")]
    [InlineData("t * exp(t) * cos(3 * t)")]
    [InlineData("sin(t) ** 3")]
    [InlineData("div(sin(2 * t) * exp(-t), t) + sqrt(t)")]
    [InlineData("div(1 - cos(t), t)")]
    public void The_inverse_gives_back_the_function(string f) =>
        Assert.Equal("true", Eval($"inverseLaplace(laplace({f}, t, s), s, t) == {f}"));

    [Theory]
    [InlineData("laplace(div(1, t), t, s)", "1 / t has no Laplace transform, because it is too large near t = 0")]
    [InlineData("laplace(ln(t), t, s)", "I did not find the Laplace transform of ln(t)")]
    [InlineData("laplace(exp(t ** 2), t, s)", "I did not find the Laplace transform of e ** (t ** 2)")]
    [InlineData("laplace(t, t, t)", "The result needs another symbol, because t is already used in the function")]
    [InlineData("inverseLaplace(div(s, s + 1), s, t)",
        "No ordinary function has the Laplace transform s / (s + 1), because it does not go to 0 at infinity")]
    [InlineData("inverseLaplace(div(1, s ** 3 + s + 1), s, t)",
        "The poles of 1 / (s ** 3 + s + 1) cannot be written exactly: for approximate ones, write a number as a double, like 1.0")]
    public void Reports_errors(string expression, string message) => Assert.Equal(message, Error(expression));

    // The function starts from 0, because s * F(s) goes to 0 at infinity
    [Fact]
    public void Approximate_poles()
    {
        var value = Eval("double(substitute(inverseLaplace(div(1, s ** 3 + s + 1.0), s, t), t, 0))");
        Assert.True(Math.Abs(double.Parse(value, CultureInfo.InvariantCulture)) < 1e-12);
    }

    [Fact]
    public void The_rules_are_explained() => Assert.Equal(
        """
        laplace: the factor e ** (2 * t) changes s into s - 2 in 1 / (s ** 2 + 1)
        laplace: the transform of e ** (2 * t) * sin(t) is 1 / ((s - 2) ** 2 + 1)
        """, Moi.Steps("symbol t; symbol s; laplace(exp(2 * t) * sin(t), t, s);"), ignoreLineEndingDifferences: true);
}
