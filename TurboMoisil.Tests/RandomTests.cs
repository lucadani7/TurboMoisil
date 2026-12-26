using TurboMoisil.Language;

namespace TurboMoisil.Tests;

public class RandomTests
{
    [Fact]
    public void The_seed_0_gives_the_known_numbers_of_the_method() =>
        Assert.Equal("16294208416658607535 7960286522194355700",
            Moi.Run("randomSeed(0); print(random(0, 2 ** 64 - 1), random(0, 2 ** 64 - 1));"));

    [Theory]
    [InlineData("random(1, 6)")]
    [InlineData("random(-10 ** 30, 10 ** 30)")]
    [InlineData("random()")]
    public void The_same_seed_gives_the_same_numbers(string expression) =>
        Assert.Equal("true", Moi.Run($"randomSeed(7); var a = {expression}; randomSeed(7); print(a == {expression});"));

    [Fact]
    public void Without_a_seed_the_numbers_are_different() =>
        Assert.NotEqual(Moi.Eval("random(0, 10 ** 30)"), Moi.Eval("random(0, 10 ** 30)"));

    [Fact]
    public void Both_ends_can_be_chosen() =>
        Assert.Equal("{-1, 0, 1, 2}", Moi.Run("randomSeed(1); set<int> s = set(); for (var i = 0; i < 200; i += 1) { add(s, random(-1, 2)); } print(s);"));

    [Fact]
    public void One_number_leaves_no_choice() => Assert.Equal("3", Moi.Eval("random(3, 3)"));

    [Fact]
    public void Decimals_are_from_0_to_1() =>
        Assert.Equal("true true", Moi.Run(
            "randomSeed(1); var low = 1.0; var high = 0.0; for (var i = 0; i < 1000; i += 1) { var x = random(); low = min(low, x); high = max(high, x); } "
            + "print(low >= 0 && low < 0.01, high < 1 && high > 0.99);"));

    // Each of the 6 orders should come about 1000 times
    [Fact]
    public void Every_order_is_equally_likely() =>
        Assert.Equal("6 true", Moi.Run(
            "randomSeed(1); map<string, int> counts = map(); for (var i = 0; i < 6000; i += 1) { var v = [1, 2, 3]; shuffle(v); "
            + "var key = join(v, \"\"); counts[key] = (counts[key] ?? 0) + 1; } "
            + "print(len(counts), min(values(counts)) > 900 && max(values(counts)) < 1100);"));

    [Fact]
    public void Shuffle_keeps_the_elements() =>
        Assert.Equal("true", Moi.Run("var v = range(0, 100); shuffle(v); sort(v); print(equals(v, range(0, 100)));"));

    [Theory]
    [InlineData("print(random(6, 1));")]
    [InlineData("print(random(6));")]
    [InlineData("print(random(1, 2.5));")]
    [InlineData("int x = random();")]
    [InlineData("shuffle(\"abc\");")]
    public void Errors(string statements) => Assert.Throws<LanguageException>(() => Moi.Run(statements));
}
