namespace TurboMoisil.Tests;

public class TrigonometryStepsTests
{
    private static string Steps(string equation, string set = "R") => Moi.Steps($"symbol x; solve({equation}, x, {set});");

    [Fact]
    public void The_two_angles_are_explained() => Assert.Equal(
        """
        solve: sin(x) = 1/2
        solve: sin(pi / 6) = 1/2, sin(pi - pi / 6) has the same value, and sin repeats after 2 * pi
        solve: x = pi / 6 + 2 * k * pi or x = 5 * pi / 6 + 2 * k * pi
        """, Steps("sin(x) - div(1, 2)"), ignoreLineEndingDifferences: true);

    // Each line that changes the equation says why this is allowed
    [Theory]
    [InlineData("cos(x) + div(1, 2)", "cos(2 * pi / 3) = -1/2, cos(-2 * pi / 3) has the same value, and cos repeats after 2 * pi")]
    [InlineData("tan(x) - 1", "tan(pi / 4) = 1, and tan has this value again after every pi")]
    [InlineData("sin(2 * x) - sin(x)", "sin(2 * x) = 2 * cos(x) * sin(x)")]
    [InlineData("tan(x) - 2 * sin(x)", "tan(x) = sin(x) / cos(x)")]
    [InlineData("2 * sin(x) ** 2 + 3 * cos(x) - 3", "sin(x) ** 2 = 1 - cos(x) ** 2, so -2 * cos(x) ** 2 + 3 * cos(x) - 1 = 0")]
    [InlineData("sin(x) - cos(x)", "cos(x) = 0 is not a solution, because then sin(x) is 1 or -1, so we can divide by it")]
    [InlineData("sin(x) * cos(x) - div(1, 4)", "write 1 as sin(x) ** 2 + cos(x) ** 2, so that all terms have the same degree")]
    [InlineData("3 * sin(x) + 4 * cos(x) - 5", "where r = sqrt(3 ** 2 + 4 ** 2) = 5 and tan(d) = 4/3, so d = arctan(4/3)")]
    [InlineData("arcsin(x) - div(pi, 6)", "so x = sin(pi / 6)")]
    [InlineData("sin(x) ** 4 + cos(x) ** 4 - div(1, 2)", "together: x = pi / 4 + k * pi / 2")]
    public void Changes_are_explained(string equation, string step) => Assert.Contains(step, Steps(equation));

    [Theory]
    [InlineData("div(sin(2 * x), cos(x))", "from x = k * pi / 2, the equation needs cos(x) ≠ 0, so only x = k * pi remains")]
    [InlineData("tan(x) * cos(x)", "from x = pi / 2 + k * pi, the equation needs cos(x) ≠ 0, so nothing remains")]
    public void Lost_solutions_are_explained(string equation, string step) => Assert.Contains(step, Steps(equation));

    [Theory]
    [InlineData("sin(x) - div(1, 2)", "between 0 and 2 * pi there is x = pi / 6, x = 5 * pi / 6")]
    [InlineData("sin(x) + div(1, 2)", "between 0 and 2 * pi there is x = 7 * pi / 6, x = 11 * pi / 6")]
    public void Intervals_are_explained(string equation, string step) => Assert.Contains(step, Steps(equation, "0, 2 * pi"));

    [Theory]
    [InlineData("sin(x) + cos(x) - 2", "sin(x + pi / 4) is always between -1 and 1, but sqrt(2), about 1.414, is larger than 1, so there is no solution here")]
    [InlineData("cos(x) + 3", "cos(x) is always between -1 and 1, but -3 is smaller than -1, so there is no solution here")]
    public void Values_that_are_too_large_are_shown(string equation, string step) => Assert.Contains(step, Steps(equation));

    // The simple equations stay simple
    [Theory]
    [InlineData("x + div(pi, 3) - div(pi, 6)", "solve: x = -pi / 6")]
    [InlineData("x ** 2 - 2", "solve: x ** 2 = 2\nsolve: x = -sqrt(2)\nsolve: x = sqrt(2)")]
    public void Nothing_more_than_needed(string equation, string expected) => Assert.Equal(expected, Steps(equation).ReplaceLineEndings("\n").TrimEnd());

    [Fact]
    public void Denominators_are_numbers() => Assert.Contains("multiply by 6: 3 * x ** 2 - 2 * x - 6 = 0", Steps("div(x ** 2, 2) - div(x, 3) - 1"));
}
