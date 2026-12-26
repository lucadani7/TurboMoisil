using TurboMoisil.Language;

namespace TurboMoisil.Tests;

public class GeneticTests
{
    private const string Symbols = "symbol x; symbol y; symbol z; randomSeed(3); ";

    [Theory]
    [InlineData("geneticSearch((x - 3) ** 2 + (y + 4) ** 2, [x, y], -10, 10)", "[3, -4]")]
    [InlineData("geneticSearch((x - 123456) ** 2 + (y + 98765) ** 2, [x, y], -10 ** 6, 10 ** 6)", "[123456, -98765]")]
    [InlineData("geneticSearch(x * sin(x), [x], 0, 20)", "[17]")]
    [InlineData("geneticSearch(ln(x), [x], -5, 5)", "[1]")]
    [InlineData("geneticSearch(x ** -1, [x], 0, 100)", "[100]")]
    [InlineData("geneticSearch(-sqrt(x), [x], -9, 9)", "[9]")]
    [InlineData("geneticSearch(x, [x], 5, 5)", "[5]")]
    public void Finds_small_values(string expression, string expected) =>
        Assert.Equal(expected, Moi.Run($"{Symbols}print({expression});"));

    [Fact]
    public void Solves_a_system() =>
        Assert.Equal("7 25", Moi.Run(
            $"{Symbols}var v = geneticSearch((x ** 2 + y ** 2 - 25) ** 2 + (x + y - 7) ** 2, [x, y], 0, 10); print(v[0] + v[1], v[0] ** 2 + v[1] ** 2);"));

    [Fact]
    public void The_same_seed_gives_the_same_result()
    {
        const string search = "geneticSearch((x ** 2 + y ** 2 - z ** 2) ** 2 + (x + y + z - 1000) ** 2, [x, y, z], 1, 500)";
        Assert.Equal("true", Moi.Run($"{Symbols}var a = {search}; randomSeed(3); print(equals(a, {search}));"));
    }

    [Fact]
    public void Steps() =>
        Assert.Equal("geneticSearch: generation 0: the best is [2], with the value 4\ngeneticSearch: nothing better after generation 0, so stop",
            Moi.Steps("symbol x; geneticSearch(x ** 2, [x], 2, 3);"));

    [Theory]
    [InlineData("geneticSearch(sqrt(x), [x], -5, -1)", "sqrt(x) has no real value for the numbers that were tried")]
    [InlineData("geneticSearch(x + y, [x], 0, 1)", "y is in the formula, but it is not one of the unknowns")]
    [InlineData("geneticSearch(x, [x, x], 0, 1)", "Write at least one unknown, and each of them only once")]
    [InlineData("geneticSearch(x, [x], 3, 1)", "There are no numbers from 3 to 1: write the smaller one first")]
    public void Errors(string expression, string message)
    {
        var error = Assert.Throws<LanguageException>(() => Moi.Run($"{Symbols}print({expression});"));
        Assert.Equal(message, error.Message);
    }
}
