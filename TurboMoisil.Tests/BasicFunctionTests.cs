using TurboMoisil.Language;

namespace TurboMoisil.Tests;

public class BasicFunctionTests
{
    [Theory]
    [InlineData("abs(-3)", "3")]
    [InlineData("abs(div(-7, 2))", "3.5")]
    [InlineData("abs(-2.5)", "2.5")]
    [InlineData("abs(complex(3, 4))", "5.0")]
    [InlineData("abs(3 + 4i)", "5")]
    [InlineData("abs(1 - sqrt(2))", "-1 + sqrt(2)")]
    [InlineData("abs(-pi)", "pi")]
    public void Absolute_values(string expression, string expected) => Assert.Equal(expected, Moi.Eval(expression));

    [Theory]
    [InlineData("abs(-x)", "sqrt(x ** 2)")]
    [InlineData("abs(x + 2i)", "sqrt(x ** 2 + 4)")]
    [InlineData("substitute(abs(x), x, -3)", "3")]
    [InlineData("solve(abs(x - 1), 3, x, R)", "[-2, 4]")]
    [InlineData("limit(abs(x), x, -infinity)", "infinity")]
    public void Absolute_values_of_formulas(string expression, string expected) =>
        Assert.Equal(expected, Moi.Run($"symbol x; print({expression});"));

    [Theory]
    [InlineData("2.7", "2 3 3")]
    [InlineData("-2.7", "-3 -2 -3")]
    [InlineData("2.5", "2 3 3")]
    [InlineData("div(-5, 2)", "-3 -2 -3")]
    [InlineData("5", "5 5 5")]
    [InlineData("pi", "3 4 3")]
    [InlineData("-pi", "-4 -3 -3")]
    [InlineData("sqrt(10 ** 40 + 1)", "100000000000000000000 100000000000000000001 100000000000000000000")]
    [InlineData("(sqrt(2) + sqrt(3)) ** 2 - 2 * sqrt(6)", "5 5 5")]
    public void Rounding_to_integers(string number, string expected) =>
        Assert.Equal(expected, Moi.Eval($"floor({number}), ceil({number}), round({number})"));

    [Theory]
    [InlineData("round(div(26, 3), 2)", "8.67")]
    [InlineData("round(2.675, 2)", "2.68")]
    [InlineData("round(pi, 4)", "3.1416")]
    [InlineData("round(5, 2)", "5")]
    [InlineData("round(div(-1, 8), 2)", "-0.13")]
    public void Rounding_to_decimals(string expression, string expected) => Assert.Equal(expected, Moi.Eval(expression));

    [Theory]
    [InlineData("sum([1, 2, 3])", "6")]
    [InlineData("product([1, 2, 3, 4])", "24")]
    [InlineData("sum([1.5, 2])", "3.5")]
    [InlineData("sum([div(1, 2), div(1, 3)])", "5/6")]
    [InlineData("product([2, div(1, 4)])", "0.5")]
    [InlineData("sum([1i, 2])", "2 + i")]
    [InlineData("sum([])", "0")]
    [InlineData("product([])", "1")]
    [InlineData("sum(range(1, 1001))", "500500")]
    [InlineData("product(range(1, 21))", "2432902008176640000")]
    public void Sums_and_products(string expression, string expected) => Assert.Equal(expected, Moi.Eval(expression));

    [Theory]
    [InlineData("symbol x; print(sum([x, 2 * x, 1]), product([x, 2, x]));", "3 * x + 1 2 * x ** 2")]
    [InlineData("double[] v = []; print(sum(v), product(v));", "0.0 1.0")]
    [InlineData("double total = sum([1, 2]); print(total);", "3.0")]
    [InlineData("int k = sum([1, 2]) + abs(-1); print(k);", "4")]
    [InlineData("var sum = 0; sum += 5; print(sum);", "5")]
    public void Types(string statements, string expected) => Assert.Equal(expected, Moi.Run(statements));

    [Theory]
    [InlineData("print(sum([\"a\"]));")]
    [InlineData("print(sum(5));")]
    [InlineData("print(abs(\"a\"));")]
    [InlineData("print(abs(infinity));")]
    [InlineData("print(floor(complex(1, 2)));")]
    [InlineData("print(floor(1i));")]
    [InlineData("symbol x; print(floor(x));")]
    [InlineData("print(round(2.5, -1));")]
    public void Errors(string statements) => Assert.Throws<LanguageException>(() => Moi.Run(statements));
}
