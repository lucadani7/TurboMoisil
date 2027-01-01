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
    [InlineData("div(sin(x), x), x, 0, 2", "1 - x ** 2 / 6")]
    public void Taylor_polynomials(string arguments, string expected) => Assert.Equal(expected, Eval($"taylor({arguments})"));

    [Fact]
    public void L_Hopital_is_explained() => Assert.Equal(
        """
        limit: === Without L'Hopital ===
        limit: 0/0 says nothing yet
        limit: (1 - cos(x)) / x ** 2 goes to 1/2, because x goes to 0
        limit: nothing else remains, so the limit is 1/2
        limit: === With L'Hopital, which is only for 0/0 and infinity/infinity ===
        limit: 0/0, so use L'Hopital: (1 - cos(x))' / (x ** 2)' = sin(x) / (2 * x)
        limit: 0/0, so use L'Hopital: (sin(x) / 2)' / (x)' = cos(x) / 2
        limit: so the limit is 1/2
        """, Moi.Steps("symbol x; limit(div(1 - cos(x), x ** 2), x, 0);"), ignoreLineEndingDifferences: true);

    [Fact]
    public void L_Hopital_is_not_used_when_the_derivatives_never_settle() => Assert.Equal(
        """
        limit: L'Hopital does not work with functions that go up and down forever
        limit: divide both parts by x: 1 + sin(x) / x, which goes to 1
        limit: sin(x) stays between -1 and 1, and 1 / x goes to 0, so their product goes to 0
        """, Moi.Steps("symbol x; limit(div(x + sin(x), x), x, infinity);"), ignoreLineEndingDifferences: true);

    // L'Hopital is learned later than limits, so the other way comes first
    [Fact]
    public void Shows_two_ways_for_a_fraction() => Assert.Equal(
        """
        limit: === Without L'Hopital ===
        limit: look only at the exponent, x / (2 * x + 1)
        limit: infinity/infinity says nothing yet
        limit: divide both parts by x: 1 / (2 + 1 / x), which goes to 1/2
        limit: so (1/3) ** (x / (2 * x + 1)) goes to (1/3) ** (1/2) = sqrt(3) / 3
        limit: === With L'Hopital, which is only for 0/0 and infinity/infinity ===
        limit: look only at the exponent, x / (2 * x + 1)
        limit: infinity/infinity, so use L'Hopital: (x)' / (2 * x + 1)' = 1/2
        limit: so (1/3) ** (x / (2 * x + 1)) goes to (1/3) ** (1/2) = sqrt(3) / 3
        """, Moi.Steps("symbol x; limit(div(1, 3) ** div(x, 2 * x + 1), x, infinity);"), ignoreLineEndingDifferences: true);

    [Fact]
    public void Shows_one_way_if_the_other_is_too_long()
    {
        var steps = Moi.Steps("symbol x; limit(div(x ** 6 + x ** 5 + x ** 4 + x ** 3 + 1, x ** 6 + 2 * x ** 5 + 3 * x ** 4 + 5 * x ** 3 + x ** 2 + x), x, infinity);");
        Assert.Contains("divide both parts by x ** 6", steps);
        Assert.True(!steps.Contains("Hopital"));
    }

    [Theory]
    [InlineData("div(3 * x ** 2 + 1, 2 * x ** 2 - x)", "3/2")]
    [InlineData("div(x ** 3, x + 1)", "infinity")]
    [InlineData("div(-x ** 3, x + 1)", "-infinity")]
    [InlineData("div(x, x ** 2 + 1)", "0")]
    [InlineData("div(x ** 9 + x, x ** 9 + 2)", "1")]
    public void Fractions_at_infinity(string formula, string expected) => Assert.Equal(expected, Eval($"limit({formula}, x, infinity)"));

    [Fact]
    public void Tells_what_remains_and_from_what_side() => Assert.Equal(
        """
        div: divide both parts by x ** 2 - 1, and 1 / x remains
        limit: arcsin(x) / x exists only to the left of x = 1, so look only there
        limit: arcsin(x) / x has a value at x = 1, and this is the limit: pi / 2
        """, Moi.Steps("symbol x; limit(div(x ** 2 - 1, x ** 3 - x) * arcsin(x), x, 1);"), ignoreLineEndingDifferences: true);

    [Fact]
    public void Limits_learned_by_heart_come_before_derivatives() => Assert.Equal(
        """
        limit: === Without L'Hopital ===
        limit: 0/0 says nothing yet
        limit: (2 ** x - 1) / x goes to ln(2), because x goes to 0
        limit: sin(3 * x) / (3 * x) goes to 1, because 3 * x goes to 0
        limit: what remains is 1/3, so the limit is (1/3) * ln(2) = ln(2) / 3
        limit: === With L'Hopital, which is only for 0/0 and infinity/infinity ===
        limit: 0/0, so use L'Hopital: (2 ** x - 1)' / (sin(3 * x))' = ln(2) * 2 ** x / (3 * cos(3 * x))
        limit: so the limit is ln(2) / 3
        """, Moi.Steps("symbol x; limit(div(2 ** x - 1, sin(3 * x)), x, 0);"), ignoreLineEndingDifferences: true);

    // The two ways are compared, so a wrong rule would not be shown
    [Theory]
    [InlineData("div(sin(3 * x), x)", 0, "3")]
    [InlineData("div(tan(2 * x), sin(5 * x))", 0, "2/5")]
    [InlineData("div(arcsin(2 * x), arctan(x))", 0, "2")]
    [InlineData("div(ln(1 + 2 * x), x)", 0, "2")]
    [InlineData("div(sqrt(1 + x) - 1, x)", 0, "1/2")]
    [InlineData("div(3 - 3 * cos(2 * x), x * arctan(x))", 0, "6")]
    [InlineData("div(sin(x - 1), x ** 2 - 1)", 1, "1/2")]
    [InlineData("div(sin(x) ** 2, x * (exp(x) - 1))", 0, "1")]
    public void Known_limits(string formula, int point, string expected)
    {
        Assert.Equal(expected, Eval($"limit({formula}, x, {point})"));
        var steps = Moi.Steps($"symbol x; limit({formula}, x, {point});");
        Assert.Contains("Without L'Hopital", steps);
    }

    // sin(x) does not go to 0 like x when x goes to pi
    [Fact]
    public void Known_limits_are_only_for_something_that_goes_to_0() => Assert.Contains(
        "let t = x - pi, which goes to 0: the formula becomes -sin(t) / t", Moi.Steps("symbol x; limit(div(sin(x), x - pi), x, pi);"));

    [Fact]
    public void One_to_infinity_is_explained_to_the_end() => Assert.Equal(
        """
        limit: === Without L'Hopital ===
        limit: 1 ** infinity says nothing yet, but (1 + u) ** v goes to e ** (the limit of u * v) when u goes to 0
        limit: here u = 2 * sin(x) ** 2 and v = 3 / x ** 2, so u * v = 6 * sin(x) ** 2 / x ** 2
        limit: 0/0 says nothing yet
        limit: sin(x) / x goes to 1, because x goes to 0
        limit: what remains is 6, so the limit is 6
        limit: so the whole limit is e ** 6
        limit: === With L'Hopital, which is only for 0/0 and infinity/infinity ===
        limit: 1 ** infinity says nothing yet, but (1 + u) ** v goes to e ** (the limit of u * v) when u goes to 0
        limit: here u = 2 * sin(x) ** 2 and v = 3 / x ** 2, so u * v = 6 * sin(x) ** 2 / x ** 2
        limit: 0/0, so use L'Hopital: (6 * sin(x) ** 2)' / (x ** 2)' = 6 * cos(x) * sin(x) / x
        limit: 0/0, so use L'Hopital: (6 * cos(x) * sin(x))' / (x)' = 12 * cos(x) ** 2 - 6
        limit: so the whole limit is e ** 6
        """, Moi.Steps("symbol x; limit((1 + 2 * sin(x) ** 2) ** div(3, x ** 2), x, 0);"), ignoreLineEndingDifferences: true);

    // As a number 0 ** 0 is 1, but this is not the reason of the limit
    [Fact]
    public void Zero_to_zero_is_not_a_value()
    {
        var steps = Moi.Steps("symbol x; limitRight(x ** x, x, 0);");
        Assert.Contains("0 ** 0 says nothing yet", steps);
        Assert.True(!steps.Contains("has a value"));
        Assert.Equal("1", Eval("limitRight(x ** x, x, 0)"));
    }

    [Fact]
    public void Infinity_to_zero_is_explained_in_two_ways() => Assert.Equal(
        """
        limit: === Without L'Hopital ===
        limit: infinity ** 0 says nothing yet, so write x ** (1 / x) as e ** (ln(x) / x)
        limit: infinity/infinity says nothing yet
        limit: logarithms grow slower than powers of x, so ln(x) / x goes to 0
        limit: so the whole limit is e ** 0 = 1
        limit: === With L'Hopital, which is only for 0/0 and infinity/infinity ===
        limit: infinity ** 0 says nothing yet, so write x ** (1 / x) as e ** (ln(x) / x)
        limit: infinity/infinity, so use L'Hopital: (ln(x))' / (x)' = 1 / x
        limit: so the whole limit is e ** 0 = 1
        """, Moi.Steps("symbol x; limit(x ** div(1, x), x, infinity);"));

    [Theory]
    [InlineData("div(ln(x), x), x, infinity", "0", "logarithms grow slower than powers of x, so ln(x) / x goes to 0")]
    [InlineData("div(x, ln(x)), x, infinity", "infinity", "logarithms grow slower than powers of x, so x / ln(x) goes to infinity")]
    [InlineData("div(ln(x), e ** x), x, infinity", "0", "logarithms grow slower than exponentials, so ln(x) / e ** x goes to 0")]
    [InlineData("div(x ** 2, e ** x), x, infinity", "0", "powers of x grow slower than exponentials, so x ** 2 / e ** x goes to 0")]
    [InlineData("div(e ** x, -x ** 3), x, infinity", "-infinity", "powers of x grow slower than exponentials")]
    [InlineData("div(x + ln(x), x), x, infinity", "1", "logarithms grow slower than powers of x")]
    [InlineData("x * ln(x), x, 0", "0", "powers of x go to 0 faster than ln(x) goes to -infinity, so x * ln(x) goes to 0")]
    [InlineData("x ** x, x, 0", "1", "powers of x go to 0 faster than ln(x) goes to -infinity")]
    public void Compares_how_fast_functions_grow(string arguments, string expected, string step)
    {
        Assert.Equal(expected, Eval($"limit({arguments})"));
        Assert.Contains(step, Moi.Steps($"symbol x; limit({arguments});"));
    }

    [Fact]
    public void Does_not_go_around_in_circles() => Assert.True(Moi.Steps("symbol x; limit(div(x ** 2, ln(x)) - x, x, infinity);").Split('\n').Length < 15);

    [Fact]
    public void Zero_to_zero_without_derivatives() => Assert.StartsWith(
        """
        limit: === Without L'Hopital ===
        limit: 0 ** 0 says nothing yet, so write (1 - cos(x)) ** x as e ** (x * ln(1 - cos(x)))
        limit: 0 * infinity says nothing yet
        limit: (1 - cos(x)) / x ** 2 goes to 1/2, because x goes to 0
        limit: so write ln(1 - cos(x)) as ln((1 - cos(x)) / x ** 2) + ln(x ** 2)
        limit: ln((1 - cos(x)) / x ** 2) goes to the number ln(1/2), so x * ln((1 - cos(x)) / x ** 2) goes to 0
        limit: powers of x go to 0 faster than ln(x ** 2) goes to -infinity, so x * ln(x ** 2) goes to 0
        limit: so the whole limit is e ** 0 = 1
        limit: === With L'Hopital
        """, Moi.Steps("symbol x; limit((1 - cos(x)) ** x, x, 0);"));

    [Theory]
    [InlineData("sin(x) ** x, x, 0", "1", true)]
    [InlineData("(-sin(x)) ** x, x, 0", "1", true)]
    [InlineData("(e ** x - 1) ** x, x, 0", "1", true)]
    [InlineData("x * ln(x ** 2), x, 0", "0", true)]
    [InlineData("x ** 2 * ln(3 * x), x, 0", "0", true)]
    [InlineData("x * ln(1 - cos(2 * x)), x, 0", "0", true)]
    [InlineData("x * ln(x ** 2 + x), x, 0", "0", false)]
    public void Logarithms_that_go_to_minus_infinity(string arguments, string expected, bool hasTwoWays)
    {
        Assert.Equal(expected, Eval($"limit({arguments})"));
        Assert.Equal(hasTwoWays, Moi.Steps($"symbol x; limit({arguments});").Contains("Without"));
    }

    // Every way from school: what must be seen in the steps, without derivatives
    [Theory]
    [InlineData("div(sqrt(x + 4) - 2, x), x, 0", "1/4", "multiply both parts by sqrt(x + 4) + 2, and 1 / (sqrt(x + 4) + 2) remains")]
    [InlineData("div(x - 4, sqrt(x) - 2), x, 4", "4", "multiply both parts by sqrt(x) + 2, and sqrt(x) + 2 remains")]
    [InlineData("div(tan(x) - sin(x), x ** 3), x, 0", "1/2", "tan is sin / cos, so write it as")]
    [InlineData("div(cos(x) - cos(3 * x), x ** 2), x, 0", "4", "add the limits: (-1/2) + 9/2 = 4")]
    [InlineData("div(3 ** x - 2 ** x, x), x, 0", "ln(3) - ln(2)", "split the fraction: (1 - 2 ** x) / x + (3 ** x - 1) / x")]
    [InlineData("div(cos(x), x - div(pi, 2)), x, div(pi, 2)", "-1", "let t = x - pi / 2, which goes to 0")]
    [InlineData("sqrt(x ** 2 + x) + x, x, -infinity", "-1/2", "let t = -x, which goes to infinity")]
    [InlineData("ln(x + 1) - ln(x), x, infinity", "0", "so ln((x + 1) / x) goes to ln(1) = 0")]
    [InlineData("x * (ln(x + 1) - ln(x)), x, infinity", "1", "ln(x) - ln(x + 1) = ln(x / (x + 1))")]
    [InlineData("div(ln(x ** 2 + x + 1), ln(x ** 4 + 1)), x, infinity", "1/2", "ln(x ** 4 + 1) = 4 * ln(x) + ln(1 + 1 / x ** 4)")]
    [InlineData("div(ln(e ** x + 1), x), x, infinity", "1", "ln(e ** x + 1) = x + ln(e ** (-x) + 1)")]
    [InlineData("div(sin(x), x), x, infinity", "0", "sin(x) stays between -1 and 1, and 1 / x goes to 0, so their product goes to 0")]
    [InlineData("arctan(x), x, infinity", "pi / 2", "arctan(x) goes to pi / 2 when its argument goes to infinity")]
    [InlineData("x * sin(div(1, x)), x, infinity", "1", "sin(1 / x) / (1 / x) goes to 1, because 1 / x goes to 0")]
    [InlineData("sin(x) ** tan(x), x, div(pi, 2)", "1", "let t = x - pi / 2, which goes to 0")]
    public void Ways_from_school(string arguments, string expected, string step)
    {
        Assert.Equal(expected, Eval($"limit({arguments})"));
        Assert.Contains(step, Moi.Steps($"symbol x; limit({arguments});").Split("=== With L'Hopital")[0]);
    }

    [Theory]
    [InlineData("div(1, x - 1), x, 1", "-infinity", "infinity")]
    [InlineData("e ** div(1, x), x, 0", "0", "infinity")]
    public void Sides_that_differ_are_both_explained(string arguments, string left, string right)
    {
        Assert.Contains($"from the left of x = {arguments[^1]} it is {left}, and from the right it is {right}", Error($"limit({arguments})"));
    }

    [Theory]
    [InlineData("1 - cos(x)", "1 - cos(x)")]
    [InlineData("2 - x", "2 - x")]
    [InlineData("-x ** 2 + 3 * x + 1", "-x ** 2 + 3 * x + 1")]
    [InlineData("-x - 1", "-x - 1")]
    [InlineData("solve(x ** 2 + 2 * x - 1, x, R)", "[-1 - sqrt(2), -1 + sqrt(2)]")]
    public void Sums_do_not_start_with_minus_without_reason(string formula, string expected) => Assert.Equal(expected, Eval(formula));

    // With derivatives, only what is inside the power is differentiated
    [Fact]
    public void Tangents_are_explained_in_two_simple_ways() => Assert.Equal(
        """
        limit: === Without L'Hopital ===
        limit: let t = x - pi / 2, which goes to 0: the formula becomes tan(t) / tan(3 * t)
        limit: 0/0 says nothing yet
        limit: tan(t) / t goes to 1, because t goes to 0
        limit: tan(3 * t) / (3 * t) goes to 1, because 3 * t goes to 0
        limit: what remains is 1/3, so the limit is 1/3
        limit: === With L'Hopital, which is only for 0/0 and infinity/infinity ===
        limit: infinity/infinity, so use L'Hopital: (tan(3 * x))' / (tan(x))' = 3 * cos(x) ** 2 / cos(3 * x) ** 2
        limit: 3 * cos(x) ** 2 / cos(3 * x) ** 2 is 3 * (cos(x) / cos(3 * x)) ** 2, so look only at cos(x) / cos(3 * x)
        limit: 0/0, so use L'Hopital: (cos(x))' / (cos(3 * x))' = sin(x) / (3 * sin(3 * x))
        limit: cos(x) / cos(3 * x) goes to -1/3, so the limit is 3 * (-1/3) ** 2 = 1/3
        """, Moi.Steps("symbol x; limit(div(tan(3 * x), tan(x)), x, div(pi, 2));"), ignoreLineEndingDifferences: true);

    [Fact]
    public void Tangents_far_from_zero() => Assert.Contains("the formula becomes 2 * tan(t) / (t - t * tan(t))",
        Moi.Steps("symbol x; limit(div(tan(x) - 1, x - div(pi, 4)), x, div(pi, 4));"));
}
