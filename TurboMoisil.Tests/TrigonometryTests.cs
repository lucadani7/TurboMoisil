using TurboMoisil.Language;

namespace TurboMoisil.Tests;

public class TrigonometryTests
{
    private static string Eval(string expression) => Moi.Run($"symbol x; symbol a; symbol k; print({expression});");

    // Shorter to read: [pi / 2 + 2 * k * pi] means [(pi / 2 + 2 * k * pi, for k in Z)]
    private static string Solve(string f) => Eval($"solve({f}, x, R)").Replace(", for k in Z)", "").Replace("(", "").Replace(")", "");

    [Theory]
    [InlineData("sin(x) - 1", "[pi / 2 + 2 * k * pi]")]
    [InlineData("sin(x)", "[k * pi]")]
    [InlineData("cos(x)", "[pi / 2 + k * pi]")]
    [InlineData("cos(x) + 1", "[pi + 2 * k * pi]")]
    [InlineData("tan(x) - 1", "[pi / 4 + k * pi]")]
    [InlineData("sin(x) - div(1, 2)", "[pi / 6 + 2 * k * pi, 5 * pi / 6 + 2 * k * pi]")]
    [InlineData("cos(x) - div(1, 2)", "[-pi / 3 + 2 * k * pi, pi / 3 + 2 * k * pi]")]
    [InlineData("sin(x) - 2", "[]")]
    [InlineData("sin(2 * x) - 1", "[pi / 4 + k * pi]")]
    [InlineData("sin(x) ** 2 - div(1, 4)", "[pi / 6 + k * pi, 5 * pi / 6 + k * pi]")]
    [InlineData("cos(x) ** 2 - 1", "[k * pi]")]
    [InlineData("2 * sin(x) ** 2 - 5 * sin(x) + 2", "[pi / 6 + 2 * k * pi, 5 * pi / 6 + 2 * k * pi]")]
    [InlineData("sin(x) + cos(x) - 1", "[2 * k * pi, pi / 2 + 2 * k * pi]")]
    [InlineData("sin(x) - cos(x)", "[pi / 4 + k * pi]")]
    [InlineData("sin(x) ** 2 - 3 * sin(x) * cos(x) + 2 * cos(x) ** 2", "[pi / 4 + k * pi, arctan2 + k * pi]")]
    [InlineData("sin(2 * x) - sin(x)", "[-pi / 3 + 2 * k * pi, k * pi, pi / 3 + 2 * k * pi]")]
    [InlineData("sin(x) * cos(x) - sin(x) - cos(x) + 1", "[2 * k * pi, pi / 2 + 2 * k * pi]")]
    [InlineData("div(sin(2 * x), cos(x))", "[k * pi]")]
    [InlineData("tan(3 * x) - tan(x)", "[k * pi]")]
    public void Finds_all_solutions(string f, string expected) => Assert.Equal(expected, Solve(f));

    [Theory]
    [InlineData("solve(div(sin(x), x), x, R)", "[(k * pi, for k in Z, k ≠ 0)]")]
    [InlineData("solve(sin(x), 1, x, 0, 4 * pi)", "[pi / 2, 5 * pi / 2]")]
    [InlineData("solve(sin(x), 0, x, 0, pi)", "[0, pi]")]
    [InlineData("solve(sin(2 * x), cos(x), x, 0, 2 * pi)", "[pi / 6, pi / 2, 5 * pi / 6, 3 * pi / 2]")]
    [InlineData("solve(div(sin(x), x), x, -4, 4)", "[-pi, pi]")]
    [InlineData("solve(x ** 2, 4, x, 0, 10)", "[2]")]
    [InlineData("solve(arcsin(x), div(pi, 6), x, R)", "[1/2]")]
    [InlineData("solve(arctan(x), 2, x, R)", "[]")]
    [InlineData("substitute(solve(sin(x), 1, x, R)[0], k, 1)", "5 * pi / 2")]
    public void Solves_in_intervals_and_with_conditions(string expression, string expected) => Assert.Equal(expected, Eval(expression));

    [Theory]
    [InlineData("arcsin(1)", "pi / 2")]
    [InlineData("arcsin(div(-1, 2))", "-pi / 6")]
    [InlineData("arccos(div(-1, 2))", "2 * pi / 3")]
    [InlineData("arctan(sqrt(3))", "pi / 3")]
    [InlineData("arctan(1.0)", "0.7853981633974483")]
    [InlineData("double(arcsin(div(1, 3)))", "0.3398369094541219")]
    [InlineData("sin(arcsin(x))", "x, for x ≥ -1, x ≤ 1")]
    [InlineData("cos(arctan(x))", "1 / sqrt(x ** 2 + 1)")]
    [InlineData("arcsin(x) + arccos(x) == div(pi, 2)", "true")]
    [InlineData("diff(arctan(x), x)", "1 / (x ** 2 + 1)")]
    [InlineData("diff(arcsin(x), x)", "1 / sqrt(-x ** 2 + 1), for x ≥ -1, x ≤ 1")]
    [InlineData("conditions(arccos(x))", "[\"x ≥ -1\", \"x ≤ 1\"]")]
    public void Inverse_functions(string expression, string expected) => Assert.Equal(expected, Eval(expression));

    [Theory]
    [InlineData("arcsin(2)", "arcsin works only for numbers between -1 and 1, not for 2")]
    [InlineData("solve(sin(x), 1, x, 2, 1)", "The interval starts at 2, so it cannot end at 1")]
    [InlineData("solve(sin(x), 1, x, 0, a)", "The ends of an interval must be real numbers, not a")]
    [InlineData("solve(sin(x), 0, x, 0, 10 ** 6)", "There are more than 10000 solutions in this interval")]
    [InlineData("substitute(solve(sin(x), 1, x, R)[0], k, div(1, 2))", "k cannot be 1/2: the expression needs k in Z")]
    public void Reports_errors(string expression, string message) =>
        Assert.Equal(message, Assert.Throws<LanguageException>(() => Eval(expression)).Message);

    // The last digit of a double can differ between operating systems
    [Fact]
    public void Doubles_give_approximate_angles()
    {
        var solutions = Eval("solve(sin(x), 0.3, x, 0, 3)").Trim('[', ']').Split(", ")
            .Select(text => double.Parse(text, System.Globalization.CultureInfo.InvariantCulture)).ToList();
        Assert.Equal(2, solutions.Count);
        Assert.True(Math.Abs(solutions[0] - 0.3046926540153975) < 1e-14);
        Assert.True(Math.Abs(solutions[1] - 2.8368999995743955) < 1e-14);
    }

    [Fact]
    public void The_auxiliary_angle_is_explained() => Assert.Contains(
        "divide by sqrt(2): sin(x + pi / 4) = sqrt(2) / 2", Moi.Steps("symbol x; solve(sin(x) + cos(x), 1, x, R);"));
}
