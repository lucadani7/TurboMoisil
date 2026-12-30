using TurboMoisil.Language;

namespace TurboMoisil.Tests;

public class StatisticsTests
{
    [Theory]
    [InlineData("mean([7, 9, 10, 4, 10])", "8")]
    [InlineData("mean([1, 2, 4])", "7/3")]
    [InlineData("mean([div(1, 2), 1])", "0.75")]
    [InlineData("mean([1.5, 2.5])", "2.0")]
    [InlineData("weightedMean([8, 10], [1, 3])", "9.5")]
    [InlineData("weightedMean([1, 2], [0.5, 0.5])", "1.5")]
    [InlineData("geometricMean([2, 8])", "4")]
    [InlineData("geometricMean([div(1, 2), 2])", "1")]
    [InlineData("harmonicMean([40, 60])", "48")]
    [InlineData("median([4, 1, 3, 2])", "2.5")]
    [InlineData("median([3, 1, 2])", "2")]
    [InlineData("quartiles([6, 1, 2, 5, 3, 4])", "[2.25, 3.5, 4.75]")]
    [InlineData("quartiles([4, 7, 9, 10, 10])", "[7, 9, 10]")]
    [InlineData("quartiles([5])", "[5, 5, 5]")]
    [InlineData("quartiles([1.0, 2.0])", "[1.25, 1.5, 1.75]")]
    [InlineData("quantile([1, 2, 3, 4, 5, 6], 0.9)", "5.5")]
    [InlineData("quantile([1, 2], div(1, 3))", "4/3")]
    [InlineData("quantile([3, 1, 2], 0)", "1")]
    [InlineData("quantile([3, 1, 2], 1)", "3")]
    [InlineData("quantile([-3, -1], div(1, 2))", "-2")]
    [InlineData("modes([3, 1, 2, 1, 3])", "[1, 3]")]
    [InlineData("modes([\"b\", \"a\", \"b\"])", "[\"b\"]")]
    [InlineData("frequencies([2, 1, 2])", "{1: 1, 2: 2}")]
    [InlineData("variance([1, 2, 3, 4, 5, 6])", "35/12")]
    [InlineData("variance([5])", "0")]
    [InlineData("variance([1.0, 3.0])", "1.0")]
    [InlineData("sampleVariance([7, 9, 10, 4, 10])", "6.5")]
    [InlineData("standardDeviation([2, 4, 4, 4, 5, 5, 7, 9])", "2")]
    [InlineData("standardDeviation([1, 2])", "1/2")]
    [InlineData("sampleStandardDeviation([1, 2])", "sqrt(2) / 2")]
    [InlineData("covariance([1, 2, 3], [6, 4, 2])", "-4/3")]
    [InlineData("correlation([1, 2, 3], [6, 4, 2])", "-1")]
    [InlineData("correlation([1, 2, 3], [2, 4, 5])", "3 * sqrt(21) / 14")]
    [InlineData("correlation([0.1, 0.2, 0.3], [1, 2, 3])", "1.0")]
    public void Calculates(string expression, string expected) => Assert.Equal(expected, Moi.Eval(expression));

    [Theory]
    [InlineData("symbol x; print(linearRegression([1, 2, 3], [2, 4, 5], x));", "3 * x / 2 + 2/3")]
    [InlineData("symbol x; print(linearRegression([1.0, 2.0], [3, 5], x));", "2.0 * x + 1.0")]
    [InlineData("rational r = mean([1, 2]); double d = mean([1.0]); expr f = standardDeviation([1, 2, 4]); print(r, d, f);", "1.5 1.0 sqrt(14) / 3")]
    // The list keeps its order
    [InlineData("var v = [3, 1, 2]; print(median(v), v);", "2 [3, 1, 2]")]
    public void Programs(string body, string expected) => Assert.Equal(expected, Moi.Run(body));

    // The line has the smallest sum of squares, so any other one near it has a larger sum
    [Fact]
    public void The_line_is_the_closest_one() => Assert.Equal("true", Moi.RunProgram("""
        function error(rational slope, rational constant, int[] xs, int[] ys): rational {
            rational sum = 0;
            for (var i = 0; i < len(xs); i += 1) {
                sum += (slope * xs[i] + constant - ys[i]) ** 2;
            }
            return sum;
        }

        function main(): void {
            symbol x;
            randomSeed(3);
            var isBest = true;
            for (var test = 0; test < 20; test += 1) {
                int[] xs = [random(-20, 20) for (i in range(0, 6))];
                int[] ys = [random(-20, 20) for (i in range(0, 6))];
                append(xs, 30);
                append(ys, test);
                var line = linearRegression(xs, ys, x);
                var constant = rational(substitute(line, x, 0));
                var slope = rational(substitute(line, x, 1)) - constant;
                var best = error(slope, constant, xs, ys);
                for (change in [div(1, 100), div(-1, 100)]) {
                    isBest = isBest && error(slope + change, constant, xs, ys) > best && error(slope, constant + change, xs, ys) > best;
                }
            }
            print(isBest);
        }
        """));

    [Theory]
    [InlineData("int[] v = []; print(mean(v));", "mean needs at least one element")]
    [InlineData("print(quantile([1, 2], 90));", "The part must be from 0 to 1, like 0.9 for 90%")]
    [InlineData("print(quartiles(range(0, 0)));", "quartiles needs at least one element")]
    [InlineData("print(sampleVariance([5]));", "sampleVariance needs at least two elements")]
    [InlineData("print(geometricMean([1, 0]));", "geometricMean needs positive numbers")]
    [InlineData("print(weightedMean([1, 2], [0, 0]));", "At least one weight must be different from 0")]
    [InlineData("print(weightedMean([1, 2], [-1, 3]));", "A weight cannot be negative")]
    [InlineData("print(covariance([1], [2, 3]));", "The two lists must have the same length, but one has 1 and the other has 2")]
    [InlineData("print(correlation([1, 1], [2, 3]));", "In correlation, each list needs at least two different values")]
    [InlineData("symbol x; print(linearRegression([1, 1], [2, 3], x));", "All the values of x are equal, so the line would be vertical")]
    [InlineData("print(mean([\"a\"]));", "mean needs a number, but this is string[]")]
    [InlineData("print(average([1]));", "Unknown function average. In Turbo Moisil, use mean")]
    [InlineData("print(stdev([1]));", "Unknown function stdev. In Turbo Moisil, use standardDeviation, or sampleStandardDeviation for a sample")]
    public void Mistakes_are_explained(string body, string message) =>
        Assert.Equal(message, Assert.Throws<LanguageException>(() => Moi.Run(body)).Message);

    // Everything that div takes
    [Theory]
    [InlineData("percent(25)", "0.25")]
    [InlineData("percent(-250)", "-2.5")]
    [InlineData("percent(div(1, 3))", "1/300")]
    [InlineData("percent(12.5)", "0.125")]
    [InlineData("percent(complex(1, 2))", "0.01+0.02i")]
    [InlineData("percent(sqrt(2))", "sqrt(2) / 100")]
    [InlineData("quantile([1, 2, 3, 4, 5, 6], percent(90))", "5.5")]
    public void Percent_is_div_by_100(string expression, string expected) => Assert.Equal(expected, Moi.Eval(expression));

    [Fact]
    public void Percent_of_a_symbol() => Assert.Equal("x / 100", Moi.Run("symbol x; expr f = percent(x); print(f);"));
}
