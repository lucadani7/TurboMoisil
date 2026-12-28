using TurboMoisil.Language;

namespace TurboMoisil.Tests;

public class EquationTests
{
    private static string Eval(string expression) =>
        Moi.Run($"symbol x; symbol y; symbol a; symbol b; symbol c; print({expression});");

    [Theory]
    [InlineData("x ** 2 + 3 * x - 10", "R", "[-5, 2]")]
    [InlineData("x ** 2 + 1", "R", "[]")]
    [InlineData("x ** 2 + 1", "C", "[-i, i]")]
    [InlineData("x ** 2 - 2 * x + 1", "R", "[1]")]
    [InlineData("x ** 2 - 5", "R", "[-sqrt(5), sqrt(5)]")]
    [InlineData("(2 * x - 1) * (x - 3) * (x ** 2 - 2)", "Z", "[3]")]
    [InlineData("(2 * x - 1) * (x - 3) * (x ** 2 - 2)", "Q", "[1/2, 3]")]
    [InlineData("(2 * x - 1) * (x - 3) * (x ** 2 - 2)", "R", "[-sqrt(2), 1/2, sqrt(2), 3]")]
    [InlineData("x ** 2 + x - 6", "N", "[2]")]
    [InlineData("x ** 2 - x", "N", "[0, 1]")]
    [InlineData("x ** 3 - 6 * x ** 2 + 11 * x - 6", "R", "[1, 2, 3]")]
    [InlineData("x ** 3 - 2", "R", "[2 ** (1/3)]")]
    [InlineData("x ** 3 - 8", "C", "[-1 - sqrt(3) * i, -1 + sqrt(3) * i, 2]")]
    [InlineData("x ** 4 + 4", "C", "[-1 - i, -1 + i, 1 - i, 1 + i]")]
    [InlineData("x ** 4 - 5 * x ** 2 + 4", "R", "[-2, -1, 1, 2]")]
    [InlineData("x ** 5 - x - 1", "Q", "[]")]
    // Degree 3 without rational solutions: three real ones from the angle of Viete, or a single one from Cardano's formula
    [InlineData("x ** 3 - 3 * x + 1", "R", "[-2 * cos(pi / 9), 2 * sin(pi / 18), 2 * cos(2 * pi / 9)]")]
    [InlineData("x ** 3 - 3 * x + 1", "Q", "[]")]
    [InlineData("x ** 3 + 3 * x ** 2 - 3", "R", "[-1 - 2 * cos(2 * pi / 9), -1 - 2 * sin(pi / 18), -1 + 2 * cos(pi / 9)]")]
    [InlineData("x ** 3 - 6 * x - 6", "R", "[2 ** (2/3) + 2 ** (1/3)]")]
    [InlineData("x ** 3 + 3 * x ** 2 + 3 * x + 3", "R", "[-1 - 2 ** (1/3)]")]
    [InlineData("2 * x ** 3 + 5 * x ** 2 - 7 * x + 3", "R", "[-5/6 - (602 - 9 * sqrt(761)) ** (1/3) / 6 - (602 + 9 * sqrt(761)) ** (1/3) / 6]")]
    [InlineData("(x ** 3 - 3 * x + 1) * (x - 1)", "R", "[-2 * cos(pi / 9), 2 * sin(pi / 18), 1, 2 * cos(2 * pi / 9)]")]
    [InlineData("x ** 6 - 3 * x ** 2 + 1", "R", "[-sqrt(2) * sqrt(cos(2 * pi / 9)), -sqrt(2) * sqrt(sin(pi / 18)), sqrt(2) * sqrt(sin(pi / 18)), sqrt(2) * sqrt(cos(2 * pi / 9))]")]
    [InlineData("x ** 4 + x + 1", "R", "[]")]
    public void Solves_polynomials(string f, string set, string expected) => Assert.Equal(expected, Eval($"solve({f}, x, {set})"));

    [Theory]
    [InlineData("div(x ** 2 - 1, x - 1)", "[-1]")]
    [InlineData("div(x ** 2 - x, x - 1)", "[0]")]
    [InlineData("div(1, x) + div(1, x + 1) - div(3, 2)", "[-2/3, 1]")]
    [InlineData("exp(2 * x) - 3 * exp(x) + 2", "[0, ln(2)]")]
    [InlineData("4 ** x - 3 * 2 ** x + 2", "[0, 1]")]
    [InlineData("exp(x) + 1", "[]")]
    [InlineData("x * exp(x) - 3 * exp(x)", "[3]")]
    [InlineData("ln(x) - 2", "[e ** 2]")]
    [InlineData("ln(x) + ln(x + 3) - ln(10)", "[2]")]
    [InlineData("ln(x) ** 2 - 3 * ln(x) + 2", "[e, e ** 2]")]
    [InlineData("sqrt(x + 1) - x + 1", "[3]")]
    [InlineData("x + sqrt(x) - 6", "[4]")]
    [InlineData("sqrt(x + 7) - sqrt(x) - 1", "[9]")]
    [InlineData("sqrt(x) + 1", "[]")]
    [InlineData("sin(x) - 2", "[]")]
    public void Solves_other_equations(string f, string expected) => Assert.Equal(expected, Eval($"solve({f}, x, R)"));

    [Theory]
    [InlineData("solve(x ** 2 + 3 * x, 10, x, R)", "[-5, 2]")]
    [InlineData("solve(2 ** x, 8, x, N)", "[3]")]
    [InlineData("solve(a * x + b, x, R)", "[-b / a]")]
    [InlineData("solve(a * x, x, R)", "[(0, for a ≠ 0)]")]
    [InlineData("solve(x ** 2 - a, x, R)", "[(-sqrt(a), for a ≥ 0), (sqrt(a), for a ≥ 0)]")]
    [InlineData("solve(x ** 2 - (a + b) * x + a * b, x, R)", "[b, a]")]
    [InlineData("solve(div(x - a, x - b), x, R)", "[(a, for a ≠ b)]")]
    [InlineData("solve(a * x ** 2 + b * x + c, x, C)", "[(-b - sqrt(-4 * a * c + b ** 2)) / (2 * a), (-b + sqrt(-4 * a * c + b ** 2)) / (2 * a)]")]
    [InlineData("solve(x ** 5 - x - 1.0, x, R)", "[1.1673039782614187]")]
    [InlineData("solve(x ** 2 - 0.2 * x + 0.01, x, R)", "[0.1]")]
    public void Solves_with_parameters_and_doubles(string expression, string expected) => Assert.Equal(expected, Eval(expression));

    [Theory]
    [InlineData("factor(x ** 2 - 1)", "(x - 1) * (x + 1)")]
    [InlineData("factor(x ** 4 + 4)", "(x ** 2 - 2 * x + 2) * (x ** 2 + 2 * x + 2)")]
    [InlineData("factor(x ** 2 + 1)", "x ** 2 + 1")]
    [InlineData("factor(expand((2 * x - 3) ** 3))", "(2 * x - 3) ** 3")]
    [InlineData("factor(6 * x ** 2 * y + 3 * x * y)", "3 * x * y * (2 * x + 1)")]
    [InlineData("factor(x ** 3 - y ** 3)", "(x - y) * (x ** 2 + x * y + y ** 2)")]
    [InlineData("horner(x ** 3 - 6 * x ** 2 + 11 * x - 6, x, 1)", "[1, -5, 6, 0]")]
    [InlineData("horner(2 * x ** 2 - 1, x, div(1, 2))", "[2, 1, -1/2]")]
    [InlineData("horner(x ** 2, x, a)", "[1, a, a ** 2]")]
    [InlineData("degree(x ** 5 + x, x)", "5")]
    [InlineData("coefficients(a * x ** 2 + 3, x)", "[a, 0, 3]")]
    [InlineData("quotient(x ** 3 - 1, x - 1, x)", "x ** 2 + x + 1")]
    [InlineData("remainder(x ** 3, x ** 2 + 1, x)", "-x")]
    [InlineData("commonFactor(x ** 2 - 1, x ** 2 + 2 * x + 1)", "x + 1")]
    [InlineData("conditions(div(1, x ** 2 + 3 * x))", "[\"x ≠ -3\", \"x ≠ 0\"]")]
    [InlineData("div(x ** 3 - x, x ** 3 - x)", "1, for x ≠ -1, x ≠ 0, x ≠ 1")]
    public void Works_with_polynomials(string expression, string expected) => Assert.Equal(expected, Eval(expression));

    [Theory]
    [InlineData("solve(x, x)", "Write the set of numbers, solve(f, x, R), where the set is N, Z, Q, R or C, or the ends of an interval: solve(f, x, 0, 10)")]
    [InlineData("solve(x, 1, x)", "Write the set of numbers, solve(f, x, R), where the set is N, Z, Q, R or C, or the ends of an interval: solve(f, x, 0, 10)")]
    [InlineData("solve(x - x, x, R)", "Every x is a solution")]
    [InlineData("solve(x + sin(x), x, R)", "I do not know how to solve x + sin(x) = 0")]
    [InlineData("solve(x ** 5 - x - 1, x, R)", "The solutions of x ** 5 - x - 1 = 0 cannot be written simply: for approximate ones, write a number as a double, like 1.0")]
    [InlineData("solve(1.5 * x - 1, x, Z)", "With double numbers the solutions are approximate, so use R or C, not Z")]
    [InlineData("solve(exp(x), 1, x, C)", "Only equations with polynomials and fractions can be solved in C")]
    [InlineData("degree(sin(x), x)", "sin(x) is not a polynomial in x")]
    public void Reports_errors(string expression, string message) =>
        Assert.Equal(message, Assert.Throws<LanguageException>(() => Eval(expression)).Message);

    [Fact]
    public void Variables_come_before_sets() => Assert.Equal("101 R", Moi.Run("var N = 100; print(N + 1, R);"));

    [Fact]
    public void The_quadratic_formula_is_explained() => Assert.Equal(
        """
        solve: move everything to the left: x ** 2 + 3 * x - 10 = 0
        solve: the discriminant is 3 ** 2 - 4 * 1 * (-10) = 49
        solve: x = (-3 - 7) / 2 = -5
        solve: x = (-3 + 7) / 2 = 2
        """, Moi.Steps("symbol x; solve(x ** 2 + 3 * x, 10, x, R);"), ignoreLineEndingDifferences: true);

    [Fact]
    public void Horner_shows_the_table() => Assert.Equal(
        """
        horner:   |   1  -6  11  -6
        horner: 1 |   1  -5   6   0
        """, Moi.Steps("symbol x; horner(x ** 3 - 6 * x ** 2 + 11 * x - 6, x, 1);"), ignoreLineEndingDifferences: true);

    [Fact]
    public void Finds_the_roots_used_to_build_a_polynomial()
    {
        var random = new Random(1);
        for (var i = 0; i < 100; i++)
        {
            var roots = Enumerable.Range(0, random.Next(1, 6)).Select(_ => random.Next(-9, 10)).ToList();
            var f = string.Join(" * ", roots.Select(root => $"(x - ({root}))"));
            Assert.Equal(Moi.List(roots.Distinct().Order()), Eval($"solve(expand({f}), x, R)"));
        }
    }

    [Fact]
    public void Cubics_have_the_same_solutions_as_with_decimals()
    {
        var random = new Random(3);
        for (var i = 0; i < 60; i++)
        {
            var size = i % 2 == 0 ? 5 : 60;
            int[] f = [.. Enumerable.Range(0, 4).Select(_ => random.Next(-size, size + 1))];
            if (f[3] == 0) continue;
            var output = Moi.Run($$"""
                symbol x;
                var f = {{f[3]}} * x ** 3 + {{f[2]}} * x ** 2 + {{f[1]}} * x + {{f[0]}};
                var exact = solve(f, 0, x, R);
                var near = solve(1.0 * f, 0, x, R);
                assert(len(exact) == len(near));
                for (var i = 0; i < len(near); i += 1) {
                    assert(abs(double(exact[i]) - double(near[i])) < 0.000001);
                }
                print("good");
                """);
            Assert.Equal("good", output);
        }
    }

    [Fact]
    public void Shows_how_a_cubic_is_solved()
    {
        Assert.Equal(
            """
            solve: let x = t - 1, so that the square disappears: t ** 3 - 3 * t - 1 = 0
            solve: with p = -3 and q = -1, (q/2) ** 2 + (p/3) ** 3 = -3/4
            solve: it is negative, so there are three real roots: t = 2 * cos(angle), where cos(3 * angle) = 1/2
            solve: x = -1 + 2 * cos(pi / 9)
            solve: x = -1 - 2 * sin(pi / 18)
            solve: x = -1 - 2 * cos(2 * pi / 9)
            """, Moi.Steps("symbol x; solve(x ** 3 + 3 * x ** 2 - 3, 0, x, R);"), ignoreLineEndingDifferences: true);
        Assert.Contains("one real root, from Cardano's formula", Moi.Steps("symbol x; solve(x ** 3 + x + 1, 0, x, R);"));
    }
}
