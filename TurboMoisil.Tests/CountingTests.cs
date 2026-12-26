using TurboMoisil.Language;

namespace TurboMoisil.Tests;

public class CountingTests
{
    [Theory]
    [InlineData(0, "1 1 1")]
    [InlineData(1, "1 1 1")]
    [InlineData(5, "120 52 42")]
    [InlineData(10, "3628800 115975 16796")]
    [InlineData(20, "2432902008176640000 51724158235372 6564120420")]
    public void Factorials_and_the_numbers_of_Bell_and_Catalan(int n, string expected) =>
        Assert.Equal(expected, Moi.Eval($"factorial({n}), bell({n}), catalan({n})"));

    [Fact]
    public void Bell_adds_the_numbers_of_Stirling() =>
        Assert.Equal("true", Moi.Run("int[] row = []; for (var k = 0; k <= 12; k += 1) { append(row, stirling2(12, k)); } print(sum(row) == bell(12));"));

    [Theory]
    [InlineData("binomialTerms(x, 2, 4)", "[x ** 4, 8 * x ** 3, 24 * x ** 2, 32 * x, 16]")]
    [InlineData("binomialTerms(2 * x, -3, 5)[3]", "-1080 * x ** 2")]
    [InlineData("binomialTerms(x, 1, 0)", "[1]")]
    [InlineData("binomialTerms(0, x, 2)", "[0, 0, x ** 2]")]
    [InlineData("binomialTerms(sqrt(2), 1, 3)", "[2 * sqrt(2), 6, 3 * sqrt(2), 1]")]
    [InlineData("binomialTerms(x ** 2, x ** -1, 9)[6]", "84, for x ≠ 0")]
    [InlineData("expand(sum(binomialTerms(x, 3, 40)) - (x + 3) ** 40)", "0")]
    public void Terms_of_a_binomial(string expression, string expected) =>
        Assert.Equal(expected, Moi.Run($"symbol x; print({expression});"));

    [Theory]
    [InlineData("factorial(5);", "factorial: 5! = 1 * 2 * 3 * 4 * 5 = 120")]
    [InlineData("factorial(0);", "factorial: 0! = 1")]
    [InlineData("factorial(12);", "factorial: 12! = 1 * 2 * 3 * ... * 12 = 479001600")]
    [InlineData("catalan(5);", "catalan: binomial(10, 5) / 6 = 252 / 6 = 42")]
    [InlineData("bell(3);", "bell: row 1 of the triangle: [1, 2]\nbell: row 2 of the triangle: [2, 3, 5]\nbell: row 3 of the triangle: [5, 7, 10, 15]")]
    [InlineData("symbol x; binomialTerms(x, 3, 1);",
        "binomialTerms: term 1: binomial(1, 0) * x ** 1 * 3 ** 0 = x\nbinomialTerms: term 2: binomial(1, 1) * x ** 0 * 3 ** 1 = 3")]
    public void Steps(string statements, string expected) => Assert.Equal(expected, Moi.Steps(statements));

    [Theory]
    [InlineData("factorial(-1)")]
    [InlineData("factorial(10 ** 7)")]
    [InlineData("bell(-1)")]
    [InlineData("catalan(-1)")]
    [InlineData("binomialTerms(2, 1, -2)")]
    public void Errors(string expression) => Assert.Throws<LanguageException>(() => Moi.Eval(expression));
}
