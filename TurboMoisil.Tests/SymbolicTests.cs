using TurboMoisil.Language;

namespace TurboMoisil.Tests;

public class SymbolicTests
{
    private static string Eval(string expression) => Moi.Run($"symbol x; symbol y; symbol z; print({expression});");

    [Theory]
    [InlineData("sqrt(8)", "2 * sqrt(2)")]
    [InlineData("sqrt(4)", "2")]
    [InlineData("sqrt(-1)", "i")]
    [InlineData("sqrt(-12)", "2 * sqrt(3) * i")]
    [InlineData("sqrt(div(1, 2))", "sqrt(2) / 2")]
    [InlineData("sqrt(2) * sqrt(3)", "sqrt(6)")]
    [InlineData("sqrt(2) * sqrt(2)", "2")]
    [InlineData("sqrt(10 ** 41)", "100000000000000000000 * sqrt(10)")]
    [InlineData("2 ** div(1, 2)", "sqrt(2)")]
    [InlineData("4 ** div(1, 2)", "2")]
    [InlineData("8 ** div(-2, 3)", "1/4")]
    [InlineData("12 ** div(2, 3)", "2 * 18 ** (1/3)")]
    [InlineData("i ** 3", "-i")]
    [InlineData("2i ** 2", "-4")]
    [InlineData("(1 + 2i) * (3 - 1i)", "5 + 5 * i")]
    [InlineData("0.5i", "0.5 * i")]
    [InlineData("complex(-2+2i)", "-2+2i")]
    [InlineData("(2 + 3 * i) * (1 - i)", "5 + i")]
    [InlineData("div(1, 2 + i)", "2/5 - i / 5")]
    [InlineData("div(1, 1 + sqrt(2))", "-1 + sqrt(2)")]
    [InlineData("(1 + sqrt(2)) ** 3", "7 + 5 * sqrt(2)")]
    [InlineData("sqrt(1 - sqrt(2))", "i * sqrt(-1 + sqrt(2))")]
    [InlineData("2 * pi + pi", "3 * pi")]
    [InlineData("0.5 + sqrt(2)", "1.9142135623730951")]
    [InlineData("2.0 * sqrt(2)", "2.8284271247461903")]
    [InlineData("expr(complex(1, 2))", "1.0 + 2.0 * i")]
    [InlineData("distance(point(0, 0), point(1, 1))", "sqrt(2)")]
    public void Exact_numbers(string expression, string expected) => Assert.Equal(expected, Eval(expression));

    [Theory]
    [InlineData("1 + x", "x + 1")]
    [InlineData("x + x", "2 * x")]
    [InlineData("y * x * 3", "3 * x * y")]
    [InlineData("x - (x + 1)", "-1")]
    [InlineData("2 * (x + 1)", "2 * x + 2")]
    [InlineData("x ** 3 * div(1, 3)", "x ** 3 / 3")]
    [InlineData("div(x + 1, 2 * x)", "(x + 1) / (2 * x)")]
    [InlineData("div(1, 1 - x)", "-1 / (x - 1)")]
    [InlineData("e ** x * e ** -x", "1")]
    [InlineData("2 ** x * 2", "2 * 2 ** x")]
    [InlineData("sqrt(x) ** 2", "x")]
    [InlineData("sqrt(x ** 2)", "abs(x)")]
    [InlineData("sqrt(x ** 4)", "x ** 2")]
    [InlineData("sqrt(4 * x)", "2 * sqrt(x)")]
    [InlineData("x ** 0.5", "x ** 0.5")]
    [InlineData("[x, 1, div(1, 2)]", "[x, 1, 1/2]")]
    [InlineData("expand((x + 1) * (x - 1))", "x ** 2 - 1")]
    [InlineData("simplify((x + 1) ** 2 - x ** 2 - 2 * x)", "1")]
    [InlineData("simplify((x + 1) ** 5)", "(x + 1) ** 5")]
    [InlineData("substitute(x * y, x, div(1, 3))", "y / 3")]
    [InlineData("substitute(x ** 2 + 3 * x - 10, x, sqrt(2))", "-8 + 3 * sqrt(2)")]
    public void Formulas_are_simplified(string expression, string expected) => Assert.Equal(expected, Eval(expression));

    [Theory]
    [InlineData("div(x ** 2 - 1, x - 1)", "x + 1, for x ≠ 1")]
    [InlineData("div(x, x)", "1, for x ≠ 0")]
    [InlineData("div(1, x) - div(1, x)", "0, for x ≠ 0")]
    [InlineData("div(x ** 2 + 2 * x + 1, x ** 2 - 1)", "(x + 1) / (x - 1), for x ≠ -1")]
    [InlineData("div(2 * x ** 3, x ** 4 - 4 * x ** 2)", "2 * x / (x ** 2 - 4), for x ≠ 0")]
    [InlineData("div(x ** 2 - y ** 2, x - y)", "x + y, for x ≠ y")]
    [InlineData("div(2 * x - 1, 2 * x - 1)", "1, for x ≠ 1/2")]
    [InlineData("div(x ** 2 + 1, x ** 2 + 1)", "1")]
    [InlineData("div(1, x)", "1 / x")]
    [InlineData("conditions(div(1, x * (x - 2)))", "[\"x ≠ 0\", \"x ≠ 2\"]")]
    [InlineData("substitute(div(x ** 2 - 1, x - 1), x, 3)", "4")]
    public void Lost_conditions_are_shown(string expression, string expected) => Assert.Equal(expected, Eval(expression));

    [Theory]
    [InlineData("(x + 1) ** 2 == x ** 2 + 2 * x + 1", "true")]
    [InlineData("x == y", "false")]
    [InlineData("sqrt(6) == sqrt(2) * sqrt(3)", "true")]
    [InlineData("sqrt(2) == div(14142, 10000)", "false")]
    [InlineData("pi == div(3141592653589793238462643383279502884197, 10 ** 39)", "false")]
    [InlineData("sqrt(4) == 2", "true")]
    [InlineData("pi != e", "true")]
    [InlineData("contains([x, 2 * x], x + x)", "true")]
    public void Equality_compares_values(string expression, string expected) => Assert.Equal(expected, Eval(expression));

    [Theory]
    [InlineData("double(pi)", "3.141592653589793")]
    [InlineData("double(sqrt(10 ** 20 + 1) - 10 ** 10)", "5e-11")]
    [InlineData("int(100 * pi)", "314")]
    [InlineData("rational(sqrt(4))", "2")]
    [InlineData("complex(1 + sqrt(2) * i)", "1+1.4142135623730951i")]
    public void Converts_to_numbers(string expression, string expected) => Assert.Equal(expected, Eval(expression));

    [Theory]
    [InlineData("sqrt(3 + 2 * sqrt(2)) == 1 + sqrt(2)", "It is not clear whether sqrt(3 + 2 * sqrt(2)) and 1 + sqrt(2) are equal")]
    [InlineData("substitute(div(x ** 2 - 1, x - 1), x, 1)", "x cannot be 1: the expression needs x ≠ 1")]
    [InlineData("substitute(div(1, x), x, 0)", "x cannot be 0: the expression needs x ≠ 0")]
    [InlineData("div(1, x - x)", "Division by zero")]
    [InlineData("div(x, (x + 1) ** 2 - x ** 2 - 2 * x - 1)", "Division by zero")]
    [InlineData("double(x + 1)", "x + 1 contains symbols, so it cannot be converted to double: give them values with substitute()")]
    [InlineData("rational(pi)", "pi is not a fraction, use double(...) for an approximate value")]
    [InlineData("double(2 + i)", "2 + i is not a real number, use complex(...)")]
    [InlineData("(-8) ** div(1, 3)", "This power is not a real number, use complex(...)")]
    [InlineData("expand((x + 1) ** 100000)", "The result has too many terms")]
    public void Reports_errors(string expression, string message) =>
        Assert.Equal(message, Assert.Throws<LanguageException>(() => Eval(expression)).Message);

    [Theory]
    [InlineData("sqrt(72);", "sqrt: 72 = 6 ** 2 * 2, so the root is 6 * sqrt(2)")]
    [InlineData("simplify(div(1, x - 1) - div(1, x + 1));", "simplify: over a common denominator: 2 / (x ** 2 - 1)")]
    [InlineData("div(x ** 2 - 1, x - 1);", "div: divide both parts by x - 1, and x + 1 remains")]
    public void Steps_are_explained(string call, string steps) => Assert.Equal(steps, Moi.Steps("symbol x; " + call));

    [Fact]
    public void Symbols_can_be_parameters() => Assert.Equal("5 * y", Moi.RunProgram(
        """
        function at(expr f, symbol x, int value): expr { return substitute(f, x, value); }
        function main(): void { symbol x; symbol y; print(at(x * y, x, 5)); }
        """));

    [Fact]
    public void Canceling_a_random_factor_gives_the_same_value()
    {
        var random = new Random(1);
        for (var i = 0; i < 100; i++)
        {
            int Coefficient() => random.Next(-5, 6);
            var a = $"(x ** 2 + ({Coefficient()}) * x + ({Coefficient()}) * y)";
            var b = $"(x + ({Coefficient()}) * y + 1)";
            var c = $"(x * y + ({Coefficient()}) * x + 7)";
            Assert.Equal("true true", Eval($"div(expand({a} * {c}), expand({b} * {c})) == div({a}, {b}), expand({a} * {c}) == {a} * {c}"));
        }
    }

    // A variable called i hides the imaginary unit, but 1i is always the same
    [Fact]
    public void Loop_counters_have_priority() => Assert.Equal("0 i\n1 1 + i\ni", Moi.Run("for (int i = 0; i < 2; i += 1) { print(i, i + 1i); } print(i);"));

    [Theory]
    [InlineData("print(2 + 3 * I);", "The imaginary unit is i, and numbers can be written like 2i")]
    [InlineData("complex z = 2 + 3i;", "Expected complex, but this is expr: write complex(...) to convert it")]
    [InlineData("print(2in);", "'2in' is not a number, and names cannot start with a digit")]
    public void Imaginary_numbers_report_errors(string code, string message) =>
        Assert.Equal(message, Assert.Throws<LanguageException>(() => Moi.Run(code)).Message);
}
