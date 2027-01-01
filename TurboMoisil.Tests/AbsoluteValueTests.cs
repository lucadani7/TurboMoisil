using static TurboMoisil.Tests.Moi;

namespace TurboMoisil.Tests;

public class AbsoluteValueTests
{
    private static string Eval(string expression) => Run($"symbol x; symbol y; print({expression});").Trim();

    [Theory]
    [InlineData("abs(x)", "abs(x)")]
    [InlineData("abs(x * y)", "abs(x * y)")]
    [InlineData("abs(x) ** 2", "x ** 2")]
    [InlineData("abs(x) ** 3", "abs(x) ** 3")]
    [InlineData("div(1, abs(x ** 3))", "1 / abs(x) ** 3")]
    [InlineData("e ** abs(x)", "e ** abs(x)")]
    [InlineData("sqrt(x ** 2 + 1)", "sqrt(x ** 2 + 1)")]
    [InlineData("sqrt(x ** 2 * y)", "sqrt(x ** 2 * y)")]
    [InlineData("sqrt(-x ** 2)", "sqrt(-x ** 2)")]
    [InlineData("abs(sqrt(2) * x)", "sqrt(2) * abs(x)")]
    public void Is_written_as_a_function(string expression, string expected) => Assert.Equal(expected, Eval(expression));

    [Theory]
    [InlineData("diff(abs(x), x)", "x / abs(x)")]
    [InlineData("conditions(diff(abs(x), x))", "[\"x ≠ 0\"]")]
    [InlineData("diff(x * abs(x), x)", "2 * abs(x)")]
    [InlineData("conditions(diff(x * abs(x), x))", "[]")]
    [InlineData("diff((x - 2) * abs(x - 2), x)", "2 * abs(x - 2)")]
    [InlineData("diff(abs(x) ** 3, x)", "3 * x * abs(x)")]
    [InlineData("conditions(simplify(div(x ** 2, abs(x))))", "[\"x ≠ 0\"]")]
    public void Derivatives(string expression, string expected) => Assert.Equal(expected, Eval(expression));

    [Fact]
    public void The_derivative_tells_about_the_corner() => Assert.Equal(
        """
        diff: abs(x) is x where this is positive, and -x where it is negative, so (abs(x))' = x / abs(x)
        diff: abs(x) has a corner at x = 0, so there is no derivative there
        """, Steps("symbol x; diff(abs(x), x);"));

    [Fact]
    public void The_corner_can_disappear() => Assert.Contains(
        "abs(x) has a corner at x = 0, but x * abs(x) does not: its derivative there is 0", Steps("symbol x; diff(x * abs(x), x);"));

    // The function has no value at 0, so it has no derivative there either
    [Fact]
    public void Nothing_is_said_where_there_is_no_value() => Assert.True(!Steps("symbol x; diff(div(abs(x), x), x);").Contains("corner"));

    [Fact]
    public void The_limit_looks_at_both_sides() => Assert.Equal(
        """
        limit: to the left of x = 0, abs(x) is -x
        limit: so x ** 2 / abs(x) is -x there
        limit: -x has a value at x = 0, and this is the limit: 0
        limit: to the right of x = 0, abs(x) is x
        limit: so x ** 2 / abs(x) is x there
        limit: x has a value at x = 0, and this is the limit: 0
        """, Steps("symbol x; limit(div(x ** 2, abs(x)), x, 0);"));

    [Theory]
    [InlineData("limitLeft(div(abs(x), x), x, 0)", "-1", "to the left of x = 0, abs(x) is -x")]
    [InlineData("limitRight(div(abs(x), x), x, 0)", "1", "so abs(x) / x is always 1 there")]
    [InlineData("limit(div(abs(x), x), x, -infinity)", "-1", "when x goes to -infinity, abs(x) is -x")]
    public void One_sided_limits(string expression, string expected, string step)
    {
        Assert.Equal(expected, Eval(expression));
        Assert.Contains(step, Steps($"symbol x; {expression};"));
    }

    // abs(x) has no derivative at 0
    [Fact]
    public void L_Hopital_is_not_used_at_a_corner() => Assert.True(!Steps("symbol x; limit(div(sin(abs(x)), abs(x)), x, 0); limit(div(abs(x) ** 3, x), x, 0);").Contains("Hopital"));
}
