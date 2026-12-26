using TurboMoisil.Language;

namespace TurboMoisil.Tests;

public class StirlingTests
{
    [Theory]
    [InlineData(0, 0, "1 1")]
    [InlineData(5, 0, "0 0")]
    [InlineData(5, 1, "24 1")]
    [InlineData(5, 2, "-50 15")]
    [InlineData(5, 3, "35 25")]
    [InlineData(5, 4, "-10 10")]
    [InlineData(5, 5, "1 1")]
    [InlineData(3, 5, "0 0")]
    [InlineData(30, 10, "215760462268683520394805979744 173373343599189364594756")]
    public void Known_values(int n, int k, string expected) =>
        Assert.Equal(expected, Moi.Eval($"stirling1({n}, {k}), stirling2({n}, {k})"));

    // x*(x - 1)*(x - 2)*(x - 3)*(x - 4)
    [Fact]
    public void The_first_kind_gives_the_coefficients_of_a_product() =>
        Assert.Equal("true", Moi.Run(
            "symbol x; expr f = 0; for (var k = 0; k <= 5; k += 1) { f += stirling1(5, k) * x ** k; } "
            + "print(expand(product([x, x - 1, x - 2, x - 3, x - 4])) == expand(f));"));

    [Fact]
    public void The_second_kind_counts_the_partitions_of_a_set()
    {
        const string counted = "var v = [0, 0, 0, 0, 0, 0]; for (partition in setPartitions(range(0, 6))) { v[len(partition) - 1] += 1; } print(v);";
        const string calculated = "int[] v = []; for (var k = 1; k <= 6; k += 1) { append(v, stirling2(6, k)); } print(v);";
        Assert.Equal("[1, 31, 90, 65, 15, 1]", Moi.Run(counted));
        Assert.Equal("[1, 31, 90, 65, 15, 1]", Moi.Run(calculated));
    }

    [Fact]
    public void Steps() =>
        Assert.Equal("stirling2: n = 1, from k = 0: [0, 1]\nstirling2: n = 2, from k = 0: [0, 1, 1]\nstirling2: n = 3, from k = 0: [0, 1, 3]",
            Moi.Steps("stirling2(3, 2);"));

    [Theory]
    [InlineData("stirling1(-1, 0)")]
    [InlineData("stirling2(3, -1)")]
    [InlineData("stirling2(10 ** 6, 10 ** 5)")]
    public void Errors(string expression) => Assert.Throws<LanguageException>(() => Moi.Eval(expression));
}
