namespace TurboMoisil.Tests;

public class LogarithmStepsTests
{
    [Fact]
    public void Shows_where_each_step_comes_from() => Assert.Equal("""
        log: log(sqrt(x - 1), 4) = log(x - 1, 2) / 4
        solve: the equation needs x > 1
        solve: log(x - 1, 2) / 4 = 1, so log(x - 1, 2) = 4
        solve: log(x - 1, 2) = log(16, 2), so x - 1 = 16
        solve: x = 17
        solve: x = 17 respects x > 1
        """, Moi.Steps("symbol x; print(solve(log(sqrt(x - 1), 4), 1, x, R));"));

    [Fact]
    public void Compares_what_is_inside_two_logarithms() => Assert.Equal("""
        solve: log(x ** 2 + 2, 3) = log(x ** 2 + x + 3, 3), so x ** 2 + 2 = x ** 2 + x + 3
        solve: x = -1
        """, Moi.Steps("symbol x; print(solve(log(x ** 2 + 2, 3), log(x ** 2 + x + 3, 3), x, R));"));

    [Fact]
    public void Shows_how_a_number_goes_into_a_logarithm() => Assert.Equal("""
        solve: the equation needs x > -2
        solve: 1 = log(3, 3), so log(3 * x + 7, 3) + 1 = log(3 * (3 * x + 7), 3)
        solve: log(x + 2, 3) = log(9 * x + 21, 3), so x + 2 = 9 * x + 21
        solve: x = -19/8
        solve: x = -19/8 is not good, because the equation needs x > -2
        """, Moi.Steps("symbol x; print(solve(log(x + 2, 3) - log(3 * x + 7, 3), 1, x, R));"));

    [Fact]
    public void Shows_the_equation_before_its_discriminant() => Assert.Equal("""
        solve: the equation needs x > 2
        solve: lg((x - 2) * (x + 2)) = lg(3 * x), so (x - 2) * (x + 2) = 3 * x
        solve: move everything to the left: x ** 2 - 3 * x - 4 = 0
        solve: the discriminant is (-3) ** 2 - 4 * 1 * (-4) = 25
        solve: x = (3 - 5) / 2 = -1
        solve: x = (3 + 5) / 2 = 4
        solve: x = -1 is not good, because the equation needs x > 2
        solve: x = 4 respects x > 2
        """, Moi.Steps("symbol x; print(solve(lg(x + 2) + lg(x - 2), lg(3 * x), x, R));"));

    [Fact]
    public void Brings_other_bases_to_the_same_one() => Assert.Equal("""
        log: log(x, 4) = log(x, 2) / 2
        log: log(x, 16) = log(x, 2) / 4
        solve: the equation needs x > 0
        solve: 7 * log(x, 2) / 4 = 7, so log(x, 2) = 4
        solve: log(x, 2) = log(16, 2), so x = 16
        solve: x = 16
        solve: x = 16 respects x > 0
        """, Moi.Steps("symbol x; print(solve(log(x, 4) + log(x, 16) + log(x, 2), 7, x, R));"));

    [Theory]
    [InlineData("solve(ln(x) + ln(x - 3), ln(10), x, R)", "[5]")]
    [InlineData("solve(2 * ln(x), ln(x + 2), x, R)", "[2]")]
    [InlineData("solve(ln(x ** 2), ln(x + 2), x, R)", "[-1, 2]")]
    [InlineData("solve(ln(x - 5), ln(2 * x), x, R)", "[]")]
    [InlineData("solve(3 * ln(x) - 6 * ln(2), x, R)", "[4]")]
    [InlineData("solve(ln(x) - ln(x - 1), ln(3), x, R)", "[3/2]")]
    [InlineData("solve(ln(x) + 1, x, R)", "[1 / e]")]
    [InlineData("solve(log(x, 3), 2, x, R)", "[9]")]
    [InlineData("solve(log(x, 2), -3, x, R)", "[1/8]")]
    [InlineData("solve(3 - log(x, 2), x, R)", "[8]")]
    [InlineData("solve(2 * log(x, 5) + 3, x, R)", "[sqrt(5) / 25]")]
    [InlineData("solve(lg(x) + lg(x + 3), 1, x, R)", "[2]")]
    [InlineData("solve(lg(x) ** 2 - 3 * lg(x) + 2, x, R)", "[10, 100]")]
    [InlineData("solve(log(x, 2) + log(x, 4), 3, x, R)", "[4]")]
    [InlineData("solve(log(x, 2), log(x, 3), x, R)", "[1]")]
    public void Solves_equations_with_logarithms(string equation, string expected) => Assert.Equal(expected, Moi.Run($"symbol x; print({equation});"));

    [Fact]
    public void Tells_which_solutions_are_good()
    {
        var steps = Moi.Steps("symbol x; print(solve(ln(x) + ln(x - 3), ln(10), x, R));");
        Assert.Contains("the equation needs x > 3", steps);
        Assert.Contains("x = -2 is not good, because the equation needs x > 3", steps);
        Assert.Contains("x = 5 respects x > 3", steps);
    }

    // Nothing new for the equations that need no condition
    [Fact]
    public void Says_nothing_about_conditions_if_there_are_none() => Assert.True(!Moi.Steps("symbol x; print(solve(x ** 2 - 4, x, R));").Contains("needs"));

    // A logarithm is written as in the program, although only ln is used inside
    [Theory]
    [InlineData("log(x, 3)", "log(x, 3)")]
    [InlineData("log(x, 10)", "lg(x)")]
    [InlineData("lg(x)", "lg(x)")]
    [InlineData("2 * log(x, 3) + 1", "2 * log(x, 3) + 1")]
    [InlineData("log(x, 4)", "log(x, 2) / 2")]
    [InlineData("log(3, 2)", "log(3, 2)")]
    [InlineData("lg(1000)", "3")]
    [InlineData("lg(50)", "lg(50)")]
    [InlineData("lg(1000.0)", "3.0")]
    [InlineData("diff(log(x, 3), x)", "1 / (ln(3) * x), for x > 0")]
    [InlineData("solve(2 ** x - 3, x, R)", "[log(3, 2)]")]
    public void Keeps_the_base(string expression, string expected) => Assert.Equal(expected, Moi.Run($"symbol x; print({expression});"));
}
