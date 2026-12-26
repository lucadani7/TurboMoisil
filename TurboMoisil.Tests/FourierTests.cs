using System.Numerics;
using TurboMoisil.Algorithms;
using TurboMoisil.Language;

namespace TurboMoisil.Tests;

public class FourierTests
{
    private static string Eval(string expression) => Moi.Run($"symbol x; symbol k; symbol a; print({expression});");
    private static string Error(string expression) => Assert.Throws<LanguageException>(() => Eval(expression)).Message;

    [Theory]
    [InlineData("x, x, 4", "2 * sin(x) - sin(2 * x) + 2 * sin(3 * x) / 3 - sin(4 * x) / 2")]
    [InlineData("x ** 2, x, 2", "-4 * cos(x) + cos(2 * x) + pi ** 2 / 3")]
    [InlineData("[-1, 1], x, [-pi, 0, pi], 5", "4 * sin(x) / pi + 4 * sin(3 * x) / (3 * pi) + 4 * sin(5 * x) / (5 * pi)")]
    [InlineData("[-x, x], x, [-pi, 0, pi], 3", "-4 * cos(x) / pi - 4 * cos(3 * x) / (9 * pi) + pi / 2")]
    [InlineData("x, x, 0, 1, 2", "-sin(2 * pi * x) / pi - sin(4 * pi * x) / (2 * pi) + 1/2")]
    [InlineData("sin(2 * x) + cos(x) ** 2, x, 4", "cos(2 * x) / 2 + sin(2 * x) + 1/2")]
    [InlineData("a * x, x, 2", "2 * a * sin(x) - a * sin(2 * x)")]
    [InlineData("5, x, 0", "5")]
    public void First_terms(string arguments, string expected) => Assert.Equal(expected, Eval($"fourierSeries({arguments})"));

    [Theory]
    [InlineData("x, x, k", "[0, 0, (-2 * (-1) ** k / k, for k in Z)]")]
    [InlineData("x ** 2, x, k", "[2 * pi ** 2 / 3, (4 * (-1) ** k / k ** 2, for k in Z), 0]")]
    [InlineData("[-1, 1], x, [-pi, 0, pi], k", "[0, 0, (-2 * ((-1) ** k - 1) / (pi * k), for k in Z)]")]
    [InlineData("x, x, 0, 2 * pi, k", "[2 * pi, 0, (-2 / k, for k in Z)]")]
    [InlineData("sin(2 * x), x, k", "[0, (0, for k ≠ 2), (0, for k ≠ 2)]")]
    [InlineData("[0, sin(x)], x, [-pi, 0, pi], k", "[2 / pi, (-((-1) ** k + 1) / (pi * (k ** 2 - 1)), for k in Z, k ≠ 1), (0, for k ≠ 1)]")]
    public void General_coefficients(string arguments, string expected) => Assert.Equal(expected, Eval($"fourierCoefficients({arguments})"));

    [Theory]
    [InlineData("substitute(fourierCoefficients(x, x, k)[2], k, 3)", "2/3")]
    [InlineData("substitute(fourierCoefficients(x ** 2, x, k)[1], k, 2)", "1")]
    public void The_general_formula_gives_each_coefficient(string expression, string expected) => Assert.Equal(expected, Eval(expression));

    [Fact]
    public void Exceptions_are_explained() => Assert.Equal(
        """
        fourierCoefficients: f(-x) = -f(x), so there are only sines
        fourierCoefficients: a0 = 0
        fourierCoefficients: ak = 0
        fourierCoefficients: bk = 0
        fourierCoefficients: the formulas are not good for k = 2, where a2 = 0 and b2 = 1
        """, Moi.Steps("symbol x; symbol k; fourierCoefficients(sin(2 * x), x, k);"), ignoreLineEndingDifferences: true);

    [Theory]
    [InlineData("fourierSeries([1, 2], x, [0, 1], 2)", "A function with 2 pieces needs 3 ends, but there are 2")]
    [InlineData("fourierSeries(x, x, 1, 0, 2)", "The ends must grow, but 0 comes after 1")]
    [InlineData("fourierCoefficients(x, x, x)", "The result needs another symbol, because x is already used in the function")]
    [InlineData("fourierSeries(x, x, 500)", "n must be between 0 and 100")]
    [InlineData("substitute(fourierCoefficients(sin(2 * x), x, k)[2], k, 2)", "k cannot be 2: the expression needs k ≠ 2")]
    [InlineData("fft([\"a\"])", "This function needs a list of numbers")]
    public void Reports_errors(string expression, string message) => Assert.Equal(message, Error(expression));

    // The multiples of a quarter turn are exact
    [Theory]
    [InlineData("fft([1, 2, 3, 4])", "[10+0i, -2+2i, -2+0i, -2-2i]")]
    [InlineData("inverseFft(fft([1, 2, 3, 4]))", "[1+0i, 2+0i, 3+0i, 4+0i]")]
    [InlineData("fft([1, i])", "[1+1i, 1-1i]")]
    [InlineData("fft([5])", "[5+0i]")]
    [InlineData("inverseFft([10+0i, -2+2i, -2+0i, -2-2i])", "[1+0i, 2+0i, 3+0i, 4+0i]")]
    public void Transforms_small_lists(string expression, string expected) => Assert.Equal(expected, Eval(expression));

    [Fact]
    public void The_fast_transform_is_the_same_as_the_definition()
    {
        var random = new Random(1);
        foreach (var n in new[] { 1, 2, 3, 5, 6, 7, 8, 12, 15, 16, 31, 60, 64 })
        {
            var values = Enumerable.Range(0, n).Select(_ => new Complex(random.NextDouble(), random.NextDouble())).ToList();
            var fast = FourierTransform.Transform(values, null);
            for (var k = 0; k < n; k++)
            {
                var expected = Complex.Zero;
                for (var j = 0; j < n; j++) expected += values[j] * Complex.FromPolarCoordinates(1, -2 * Math.PI * j * k / n);
                Assert.True(Complex.Abs(fast[k] - expected) < 1e-10);
            }
            var back = FourierTransform.Inverse(fast, null);
            Assert.True(values.Zip(back).All(pair => Complex.Abs(pair.First - pair.Second) < 1e-12));
        }
    }

    [Fact]
    public void The_fast_transform_is_explained() => Assert.Equal(
        """
        fft: split [1.0, 2.0, 3.0, 4.0] into the values at even places and at odd places
        fft: the transform of [1.0, 3.0] is [4.0, -2.0]
        fft: the transform of [2.0, 4.0] is [6.0, -2.0]
        fft: the transform of [1.0, 2.0, 3.0, 4.0] is [10.0, -2+2i, -2.0, -2-2i]
        """, Moi.Steps("fft([1, 2, 3, 4]);"), ignoreLineEndingDifferences: true);
}
