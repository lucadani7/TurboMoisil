using TurboMoisil.Language;

namespace TurboMoisil.Tests;

public class DifferentialEquationTests
{
    private const string Symbols = "symbol t; symbol a; symbol b; symbol y(t); symbol z(t);";

    private static string Eval(string expression) => Moi.Run($"{Symbols} print({expression});");
    private static string Error(string expression) => Assert.Throws<LanguageException>(() => Eval(expression)).Message;

    [Theory]
    [InlineData("y", "y(t)")]
    [InlineData("y + 2 * diff(y, t) + diff(y, t, 2)", "y''(t) + 2 * y'(t) + y(t)")]
    [InlineData("diff(y, t, 4)", "diff(y(t), t, 4)")]
    [InlineData("diff(t * y ** 2, t)", "2 * t * y'(t) * y(t) + y(t) ** 2")]
    [InlineData("diff(sin(y), t)", "y'(t) * cos(y(t))")]
    [InlineData("substitute(y, t, 0)", "y(0)")]
    [InlineData("simplify(div(y ** 2 - 1, y - 1))", "y(t) + 1, for y(t) ≠ 1")]
    [InlineData("diff(y, t) == y", "false")]
    public void Unknown_functions(string expression, string expected) => Assert.Equal(expected, Eval(expression));

    [Theory]
    [InlineData("diff(y, t) - y, 0", "C * e ** t")]
    [InlineData("diff(y, t, 2) + y, 1", "C1 * cos(t) + C2 * sin(t) + 1")]
    [InlineData("diff(y, t, 2) - 3 * diff(y, t) + 2 * y, exp(t)", "C1 * e ** t + C2 * e ** (2 * t) - t * e ** t")]
    [InlineData("diff(y, t, 2) + 2 * diff(y, t) + 5 * y, 0", "C1 * e ** (-t) * cos(2 * t) + C2 * e ** (-t) * sin(2 * t)")]
    [InlineData("diff(y, t, 2), sin(t)", "C2 * t + C1 - sin(t)")]
    [InlineData("diff(y, t, 2) + y, div(1, cos(t))", "C1 * cos(t) + C2 * sin(t) + t * sin(t) + cos(t) * ln(cos(t))")]
    [InlineData("diff(y, t) + div(y, t), t", "t ** 2 / 3 + C / t")]
    [InlineData("t ** 2 * diff(y, t, 2) - 2 * y, 0", "C2 * t ** 2 + C1 / t")]
    [InlineData("diff(y, t), y ** 2", "1 / (C - t)")]
    [InlineData("diff(y, t), 1 + y ** 2", "tan(C + t)")]
    [InlineData("diff(y, t), sqrt(1 - y ** 2)", "sin(C + t)")]
    public void All_solutions(string equation, string expected) => Assert.Equal(expected, Eval($"solveOde({equation}, y, t)"));

    [Theory]
    [InlineData("diff(y, t, 2) + y, 1, y, t, [0, 0]", "-cos(t) + 1")]
    [InlineData("diff(y, t), a * y, y, t, [b]", "b * e ** (a * t)")]
    [InlineData("diff(y, t, 2) + a ** 2 * y, 0, y, t, [1, 0]", "cos(a * t)")]
    [InlineData("diff(y, t, 2) + y, sin(t), y, t, [0, 1]", "-t * cos(t) / 2 + 3 * sin(t) / 2")]
    [InlineData("t * diff(y, t) - 2 * y, t ** 3, y, t, 1, [4]", "t ** 3 + 3 * t ** 2")]
    [InlineData("diff(y, t) + div(y, t), div(1, t ** 2), y, t, -1, [2]", "(ln(-t) - 2) / t")]
    [InlineData("diff(y, t), y * (1 - y), y, t, [div(1, 2)]", "1 / (e ** (-t) + 1)")]
    [InlineData("diff(y, t), y ** 2, y, t, [0]", "0")]
    [InlineData("y * diff(y, t), t, y, t, [2]", "sqrt(t ** 2 + 4)")]
    [InlineData("y * diff(y, t), t, y, t, [-2]", "-sqrt(t ** 2 + 4)")]
    [InlineData("diff(y, t), y ** 2 - 1, y, t, [0]", "-(e ** (2 * t) - 1) / (e ** (2 * t) + 1)")]
    public void With_values_at_a_point(string arguments, string expected) => Assert.Equal(expected, Eval($"solveOde({arguments})"));

    [Theory]
    [InlineData("solveOde(diff(y, t, 2) + sin(y), 0, y, t)", "I do not know how to solve the differential equation y''(t) + sin(y(t)) = 0")]
    [InlineData("solveOde(y * diff(y, t), t, y, t)", "There are several solutions, so give the value of y at a point")]
    [InlineData("solveOde(diff(y, t) + z, 0, y, t)", "The equation can have only one unknown function, but it has y(t) and z(t)")]
    [InlineData("solveOde(y, 0, y, t)", "The equation has no derivative of y(t), so it is not a differential equation")]
    [InlineData("solveOde(diff(y, t), a, a, t)", "a is not an unknown function of t. Declare it like this: symbol y(t);")]
    [InlineData("solveOde(diff(y, t, 2) + y, 0, y, t, [1])",
        "An equation of order 2 needs 2 values at the start: the function and its derivative, but there is 1")]
    [InlineData("solveOde(diff(y, t) + div(y, t), 0, y, t, [1])", "The values at t = 0 do not give one solution, so use another point")]
    [InlineData("integral(y, t)", "y(t) is an unknown function: find it first with solveOde or solveRecurrence")]
    [InlineData("diff(t, y)", "Expected symbol, but this is expr")]
    public void Reports_errors(string expression, string message) => Assert.Equal(message, Error(expression));

    [Fact]
    public void The_argument_must_be_a_symbol() => Assert.Equal(
        "x is not a symbol. For an unknown function write: symbol t; symbol y(t);",
        Assert.Throws<LanguageException>(() => Moi.Run("int x = 5; symbol y(x);")).Message);

    [Fact]
    public void Laplace_is_explained() => Assert.Equal(
        """
        solveOde: with Y as the Laplace transform of the solution, the equation is (s ** 2 + 1) * Y(s) = 1 / s
        solveOde: the poles s = i and s = -i give -cos(t)
        solveOde: the pole s = 0 gives 1
        """, Moi.Steps($"{Symbols} solveOde(diff(y, t, 2) + y, 1, y, t, [0, 0]);"), ignoreLineEndingDifferences: true);
}
