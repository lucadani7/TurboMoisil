using TurboMoisil.Language;

namespace TurboMoisil.Tests;

public class ProbabilityTests
{
    [Theory]
    [InlineData("bayes([percent(1), percent(99)], [percent(99), percent(5)])", "[1/6, 5/6]")]
    [InlineData("bayes([0.01, 0.99], [0.99, 0.05])", "[1/6, 5/6]")]
    [InlineData("uniformDistribution(1, 3)", "{1: 1/3, 2: 1/3, 3: 1/3}")]
    [InlineData("uniformDistribution(1, 2) + uniformDistribution(1, 2)", "{2: 0.25, 3: 0.5, 4: 0.25}")]
    [InlineData("distribution([1, 2, 1], [0.5, 0.25, 0.25])", "{1: 0.75, 2: 0.25}")]
    [InlineData("distribution([1, 2], [1, 0])", "{1: 1}")]
    [InlineData("hypergeometricDistribution(5, 3, 4)", "{2: 0.6, 3: 0.4}")]
    [InlineData("binomialDistribution(2, percent(50))", "{0: 0.25, 1: 0.5, 2: 0.25}")]
    [InlineData("binomialDistribution(3, 1)", "{3: 1}")]
    [InlineData("binomialDistribution(3, 0)", "{0: 1}")]
    [InlineData("probability(binomialDistribution(10, percent(50)), 3)", "15/128")]
    [InlineData("probability(uniformDistribution(1, 6), 2, 4)", "1/2")]
    [InlineData("probability(uniformDistribution(1, 6), 2.5, infinity)", "2/3")]
    [InlineData("probability(uniformDistribution(1, 6), -infinity, 2)", "1/3")]
    [InlineData("probability(uniformDistribution(1, 6), 7)", "0")]
    [InlineData("probability(uniformDistribution(1, 6), 1, 6)", "1")]
    [InlineData("probability(hypergeometricDistribution(49, 6, 6), 6)", "1/13983816")]
    [InlineData("probability(geometricDistribution(div(1, 6)), 3)", "25/216")]
    [InlineData("probability(geometricDistribution(div(1, 6)), 4, infinity)", "125/216")]
    [InlineData("probability(geometricDistribution(div(1, 6)), 1.5, 3.5)", "55/216")]
    [InlineData("probability(geometricDistribution(div(1, 6)), 0)", "0")]
    [InlineData("probability(geometricDistribution(div(1, 6)), -infinity, infinity)", "1")]
    [InlineData("probability(geometricDistribution(1), 2, infinity)", "0")]
    [InlineData("mean(geometricDistribution(0.25))", "4")]
    [InlineData("variance(geometricDistribution(0.25))", "12")]
    [InlineData("mean(binomialDistribution(10, 0.3))", "3")]
    [InlineData("variance(binomialDistribution(10, 0.3))", "2.1")]
    [InlineData("variance(uniformDistribution(1, 6))", "35/12")]
    [InlineData("standardDeviation(binomialDistribution(16, 0.5))", "2")]
    [InlineData("mean(distribution([div(1, 2), div(1, 3)], [0.5, 0.5]))", "5/12")]
    [InlineData("uniformDistribution(1, 2) == binomialDistribution(1, 0.5)", "false")]
    [InlineData("uniformDistribution(0, 1) == binomialDistribution(1, 0.5)", "true")]
    [InlineData("probability(poissonDistribution(2), 3)", "4 / (3 * e ** 2)")]
    [InlineData("probability(poissonDistribution(2), 0, 3)", "19 / (3 * e ** 2)")]
    [InlineData("probability(poissonDistribution(2), 1, infinity)", "1 - 1 / e ** 2")]
    [InlineData("probability(poissonDistribution(2), 0, infinity)", "1")]
    [InlineData("probability(poissonDistribution(2), 1.5)", "0")]
    [InlineData("probability(poissonDistribution(2), -3, -1)", "0")]
    [InlineData("standardDeviation(poissonDistribution(2))", "sqrt(2)")]
    [InlineData("poissonDistribution(1) + poissonDistribution(0.5)", "poissonDistribution(1.5)")]
    [InlineData("probability(exponentialDistribution(0.5), 3, infinity)", "1 / e ** (3/2)")]
    [InlineData("probability(exponentialDistribution(2), -infinity, 1)", "1 - 1 / e ** 2")]
    [InlineData("probability(exponentialDistribution(2), 1)", "0")]
    [InlineData("mean(exponentialDistribution(4))", "0.25")]
    [InlineData("decimals(probability(normalDistribution(100, 15), 85, 115), 10)", "0.6826894921")]
    [InlineData("decimals(probability(normalDistribution(0, 1), -1.96, 1.96), 10)", "0.9500042097")]
    [InlineData("decimals(10 ** 24 * probability(normalDistribution(0, 1), 10, infinity), 6)", "7.619853")]
    [InlineData("decimals(10 ** 24 * probability(normalDistribution(0, 1), -infinity, -10), 6)", "7.619853")]
    [InlineData("probability(normalDistribution(5, 1), -infinity, 5)", "0.5")]
    [InlineData("probability(normalDistribution(5, 1), 5)", "0")]
    [InlineData("normalDistribution(1, 1) + normalDistribution(2, 1)", "normalDistribution(3, sqrt(2))")]
    public void Calculates(string expression, string expected) => Assert.Equal(expected, Moi.Eval(expression));

    // The same results come from the definitions
    [Fact]
    public void Binomial_and_hypergeometric_follow_their_formulas() => Assert.Equal("true", Moi.RunProgram("""
        function main(): void {
            var isRight = true;
            for (var n = 0; n <= 8; n += 1) {
                var trials = binomialDistribution(n, div(2, 7));
                for (var k = 0; k <= n; k += 1) {
                    isRight = isRight && rational(probability(trials, k)) == binomial(n, k) * div(2, 7) ** k * div(5, 7) ** (n - k);
                }
                for (var drawn = 0; drawn <= 8; drawn += 1) {
                    var items = hypergeometricDistribution(8, n, drawn);
                    for (var k = 0; k <= 8; k += 1) {
                        isRight = isRight && rational(probability(items, k)) == div(binomial(n, k) * binomial(8 - n, drawn - k), binomial(8, drawn));
                    }
                }
            }
            print(isRight);
        }
        """));

    [Theory]
    [InlineData("var d = uniformDistribution(1, 6); d += d; print(probability(d, 7));", "1/6")]
    [InlineData("distribution[] all = [uniformDistribution(1, 2)]; const distribution D = all[0]; print(mean(D));", "1.5")]
    // The name of the type can also be the name of a variable
    [InlineData("var distribution = 5; distribution += 1; print(distribution);", "6")]
    // Calculated doubles can miss 1 by very little
    [InlineData("double third = 1.0 * div(1, 3); print(mean(distribution([1, 2, 3], [third, third, third])));", "2")]
    public void Programs(string body, string expected) => Assert.Equal(expected, Moi.Run(body));

    [Theory]
    [InlineData("uniformDistribution(1, 6)", 3.5)]
    [InlineData("distribution([0, 10], [0.9, 0.1])", 1)]
    [InlineData("geometricDistribution(0.2)", 5)]
    [InlineData("poissonDistribution(3)", 3)]
    [InlineData("normalDistribution(10, 2)", 10)]
    [InlineData("exponentialDistribution(0.5)", 2)]
    public void Random_values_have_the_right_mean(string distribution, double mean)
    {
        var result = Moi.Run($"randomSeed(7); var d = {distribution}; print(double(mean([randomFrom(d) for (k in range(0, 20000))])));");
        Assert.True(Math.Abs(double.Parse(result, System.Globalization.CultureInfo.InvariantCulture) - mean) < 0.1);
    }

    [Theory]
    [InlineData("print(binomialDistribution(10, 50));", "A probability is from 0 to 1, not 50. For 50%, write percent(50)")]
    [InlineData("print(binomialDistribution(10, -1));", "A probability is from 0 to 1, not -1")]
    [InlineData("print(binomialDistribution(-1, 0.5));", "The number of trials cannot be negative")]
    [InlineData("print(distribution([1, 2], [0.5, 0.4]));", "The probabilities must add up to 1, but their sum is 0.9")]
    [InlineData("print(distribution([1, 2], [1]));", "The two lists must have the same length, but one has 2 and the other has 1")]
    [InlineData("print(geometricDistribution(0));", "With the probability 0, no trial ever succeeds")]
    [InlineData("print(poissonDistribution(0));", "The mean must be positive")]
    [InlineData("print(normalDistribution(1, 0));", "The standard deviation must be positive")]
    [InlineData("print(exponentialDistribution(-1));", "The rate must be positive")]
    [InlineData("var g = geometricDistribution(0.5); print(g + g);", "Only two distributions with a last value, two Poisson ones or two normal ones can be added")]
    [InlineData("print(probability(uniformDistribution(1, 6), 5, 2));", "There is nothing from 5 to 2: write the smaller one first")]
    [InlineData("print(hypergeometricDistribution(5, 6, 1));", "There are only 5 items, so there cannot be more good or drawn ones")]
    [InlineData("print(bayes([0.5, 0.5], [0, 0]));", "What was observed has the probability 0 for each cause, so it cannot happen")]
    [InlineData("print(uniformDistribution(1, 6) + 1);", "+ does not work between distribution and int")]
    public void Mistakes_are_explained(string body, string message) =>
        Assert.Equal(message, Assert.Throws<LanguageException>(() => Moi.Run(body)).Message);
}
