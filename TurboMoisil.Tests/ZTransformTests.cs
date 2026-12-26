using TurboMoisil.Language;

namespace TurboMoisil.Tests;

public class ZTransformTests
{
    private const string Symbols = "symbol n; symbol z; symbol a; symbol f(n); symbol g(n);";

    private static string Eval(string expression) => Moi.Run($"{Symbols} print({expression});");
    private static string Error(string expression) => Assert.Throws<LanguageException>(() => Eval(expression)).Message;

    [Theory]
    [InlineData("1", "z / (z - 1), for |z| > 1")]
    [InlineData("2 ** n", "z / (z - 2), for |z| > 2")]
    [InlineData("n", "z / (z - 1) ** 2, for |z| > 1")]
    [InlineData("n ** 2 * 3 ** n", "3 * z * (z + 3) / (z - 3) ** 3, for |z| > 3")]
    [InlineData("a ** n", "-z / (a - z), for |z| > |a|")]
    [InlineData("(-1) ** n + 2 ** (n + 1)", "2 * z / (z - 2) + z / (z + 1), for |z| > 2")]
    [InlineData("cos(div(pi, 3) * n)", "z * (2 * z - 1) / (2 * (z ** 2 - z + 1)), for |z| > 1")]
    [InlineData("sin(a * n)", "z * sin(a) / (z ** 2 - 2 * z * cos(a) + 1), for |z| > 1")]
    [InlineData("i ** n", "z / (z - i), for |z| > 1")]
    public void Transforms(string sequence, string expected) => Assert.Equal(expected, Eval($"zTransform({sequence}, n, z)"));

    [Theory]
    [InlineData("div(z, z - 2)", "2 ** n")]
    [InlineData("div(z, (z - 1) ** 2)", "n")]
    [InlineData("div(z ** 2, z ** 2 + 1)", "cos(pi * n / 2)")]
    [InlineData("div(z, z ** 2 - 2 * z + 2)", "2 ** (n / 2) * sin(pi * n / 4)")]
    [InlineData("div(1, z - 2)", "2 ** n / 2, for n ≠ 0")]
    [InlineData("div(1, z ** 2)", "0, for n ≠ 2")]
    public void Inverse_transforms(string f, string expected) => Assert.Equal(expected, Eval($"inverseZTransform({f}, z, n)"));

    [Theory]
    [InlineData("2 ** n + sin(n)")]
    [InlineData("n * sin(pi * n / 5)")]
    [InlineData("n * cos(2 * n) + 3 ** n")]
    public void The_inverse_gives_back_the_sequence(string sequence)
    {
        var source = sequence.Replace("pi * n / 5", "div(pi, 5) * n");
        Assert.Equal(sequence, Eval($"inverseZTransform(zTransform({source}, n, z), z, n)"));
    }

    [Theory]
    [InlineData("f(n + 2), f(n + 1) + f(n), f, n, [0, 1]", "-sqrt(5) * (1/2 - sqrt(5) / 2) ** n / 5 + sqrt(5) * (1/2 + sqrt(5) / 2) ** n / 5")]
    [InlineData("f(n), 2 * f(n - 1) + 1, f, n, 1, [1]", "2 ** n - 1")]
    [InlineData("f(n + 1), f(n) + n, f, n, [0]", "n ** 2 / 2 - n / 2")]
    [InlineData("f(n + 1), a * f(n), f, n, [5]", "5 * a ** n")]
    [InlineData("f(n + 2) + f(n), 0, f, n, [1, 0]", "cos(pi * n / 2)")]
    [InlineData("f(n + 2) + f(n), 0, f, n", "C1 * cos(pi * n / 2) + C2 * sin(pi * n / 2)")]
    [InlineData("f(n + 2) - 4 * f(n + 1) + 4 * f(n), 2 ** n, f, n", "C1 * n * 2 ** n + n ** 2 * 2 ** n / 8 + C2 * 2 ** n")]
    public void Recurrences(string arguments, string expected) => Assert.Equal(expected, Eval($"solveRecurrence({arguments})"));

    [Fact]
    public void The_formula_of_Fibonacci_gives_whole_numbers() => Assert.Equal("832040",
        Eval("expand(substitute(solveRecurrence(f(n + 2), f(n + 1) + f(n), f, n, [0, 1]), n, 30))"));

    [Theory]
    [InlineData("f(n + 2)", "f(n + 2)")]
    [InlineData("f(0) + g(2 * n)", "f(0) + g(2 * n)")]
    [InlineData("substitute(f(n + 1), n, 3)", "f(4)")]
    public void Unknown_functions_can_be_called(string expression, string expected) => Assert.Equal(expected, Eval(expression));

    [Theory]
    [InlineData("zTransform(div(1, n), n, z)", "I did not find the Z transform of 1 / n")]
    [InlineData("inverseZTransform(z, z, n)", "No sequence that starts at n = 0 has the Z transform z, because it grows without end when z does")]
    [InlineData("substitute(zTransform(2 ** n, n, z), z, 1)", "z cannot be 1: the expression needs |z| > 2")]
    [InlineData("solveRecurrence(f(n + 1), n * f(n), f, n)", "I do not know how to solve the recurrence -n * f(n) + f(n + 1) = 0")]
    [InlineData("solveRecurrence(f(2 * n), f(n), f, n)", "A recurrence can have only values like f(n + 1) or f(n - 2), not f(2 * n)")]
    [InlineData("solveRecurrence(f(n + 2), f(n), f, n, [1])", "This recurrence needs 2 first values, but there is 1")]
    [InlineData("solveRecurrence(f(n + 1), g(n), f, n)", "The equation can have only one unknown function, but it has f(n) and g(n)")]
    public void Reports_errors(string expression, string message) => Assert.Equal(message, Error(expression));

    [Fact]
    public void A_recurrence_is_explained() => Assert.Equal(
        """
        solveRecurrence: with F as the Z transform of the solution, the recurrence is (z - 3) * F(z) = z / (z - 2)
        solveRecurrence: the pole z = 2 gives -2 ** n
        solveRecurrence: the pole z = 3 gives 3 ** n
        """, Moi.Steps($"{Symbols} solveRecurrence(f(n + 1), 3 * f(n) + 2 ** n, f, n, [0]);"), ignoreLineEndingDifferences: true);
}
