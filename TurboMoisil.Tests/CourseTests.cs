using TurboMoisil.Language;

namespace TurboMoisil.Tests;

/// <summary>The problems from the algorithms course that were added last.</summary>
public class CourseTests
{
    [Theory]
    [InlineData("7*2/3+6-(2+1)", "23/3")]
    [InlineData("-2**2", "-4")]
    [InlineData("-2*3", "-6")]
    [InlineData("2**3**2", "512")]
    [InlineData("2**-1", "0.5")]
    [InlineData("8-3-2", "3")]
    [InlineData("8 / 4 / 2", "1")]
    [InlineData("-(1 + .5)*2", "-3")]
    public void Expressions_in_texts(string expression, string expected) =>
        Assert.Equal(expected, Moi.Eval($"evaluate(\"{expression}\")"));

    [Theory]
    [InlineData("2+", "The expression ended, but it still needs a number")]
    [InlineData("(2", "The expression ended, but it still needs )")]
    [InlineData("2)", "The expression has \")\" at position 2, but it needs an operator there")]
    [InlineData("2 3", "The expression has \"3\" at position 3, but it needs an operator there")]
    [InlineData("2+a", "The expression has \"a\" at position 3, but it needs a number there")]
    [InlineData("1/(2-2)", "Division by zero")]
    [InlineData("2**(1/2)", "Here a power needs an integer exponent, not 0.5")]
    public void Wrong_expressions(string expression, string message)
    {
        var error = Assert.Throws<LanguageException>(() => Moi.Eval($"evaluate(\"{expression}\")"));
        Assert.Equal(message, error.Message);
    }

    [Theory]
    [InlineData("postfix(\"2+3*2\")", "2 3 2 * +")]
    [InlineData("postfix(\"-2**2\")", "2 2 ** neg")]
    [InlineData("trianglePath([[4], [3, 5], [1, 4, 2], [7, 5, 6, 20], [1, 1, 7, 19, 9]])", "[4, 5, 2, 20, 19]")]
    [InlineData("trianglePath([])", "[]")]
    [InlineData("pickFromEnds([9, 100, 6, 8, 4, 7])", "115")]
    [InlineData("pickFromEnds([])", "0")]
    [InlineData("countParenthesizations(\"T | F & F\")", "1")]
    [InlineData("countParenthesizations(\"T ^ T\")", "0")]
    [InlineData("exactCover([[1, 1, 0], [0, 1, 1], [1, 0, 0]])", "[1, 2]")]
    [InlineData("exactCover([[1, 0]])", "null")]
    [InlineData("divisors(28)", "[1, 2, 4, 7, 14, 28]")]
    [InlineData("divisors(1)", "[1]")]
    [InlineData("divisorCount(2**100)", "101")]
    [InlineData("divisorSum(28)", "56")]
    public void Course_problems(string expression, string expected) => Assert.Equal(expected, Moi.Eval(expression));

    [Theory]
    [InlineData("min(3, 1, 2)", "1")]
    [InlineData("max([1, 5, 2])", "5")]
    [InlineData("min(1, div(1, 2))", "0.5")]
    [InlineData("min(1, 2.5)", "1.0")]
    [InlineData("max(\"a\", \"ș\", \"s\")", "ș")]
    [InlineData("unique([3, 1, 3, 2, 1])", "[3, 1, 2]")]
    [InlineData("indexOf([5, 7, 5], 5)", "0")]
    [InlineData("lastIndexOf([5, 7, 5], 5)", "2")]
    [InlineData("indexOf([5, 7, 5], 6)", "null")]
    [InlineData("count([5, 7, 5], 5)", "2")]
    [InlineData("lowerBound([2, 5, 5, 7], 5)", "1")]
    [InlineData("upperBound([2, 5, 5, 7], 5)", "3")]
    [InlineData("lowerBound([2, 5, 5, 7], 9)", "4")]
    public void Lists(string expression, string expected) => Assert.Equal(expected, Moi.Eval(expression));

    [Theory]
    [InlineData("var v = [1, 2, 3, 4]; rotate(v, 1); print(v);", "[2, 3, 4, 1]")]
    [InlineData("var v = [1, 2, 3, 4]; rotate(v, -5); print(v);", "[4, 1, 2, 3]")]
    [InlineData("var v = [1, 2, 3]; reverse(v); print(v);", "[3, 2, 1]")]
    [InlineData("int[] v = []; rotate(v, 2); reverse(v); print(v, nextPermutation(v));", "[] false")]
    [InlineData("var v = [2, 2, 1]; print(nextPermutation(v), v);", "false [1, 2, 2]")]
    [InlineData("var v = [1, 2, 2]; print(previousPermutation(v), v);", "false [2, 2, 1]")]
    public void Lists_that_change(string statements, string expected) => Assert.Equal(expected, Moi.Run(statements));

    [Fact]
    public void Next_permutation_goes_through_all_of_them() =>
        Assert.Equal("24", Moi.Run("var v = [1, 2, 3, 4]; var total = 1; while (nextPermutation(v)) { total += 1; } print(total);"));

    [Fact]
    public void Dial_gives_the_same_distances_as_dijkstra()
    {
        var random = new Random(3);
        for (var round = 0; round < 50; round++)
        {
            var edges = string.Concat(Enumerable.Range(0, 15)
                .Select(_ => $"addEdge(g, {random.Next(8)}, {random.Next(8)}, {random.Next(7)}); "));
            Assert.Equal("true", Moi.Run($"var g = digraph(8); {edges}print(equals(dial(g, 0), dijkstra(g, 0)));"));
        }
    }

    [Theory]
    [InlineData("graph(3)", "0-1 1-2", "true null")]
    [InlineData("graph(3)", "0-1 1-2 2-0", "false [0, 1, 2, 0]")]
    [InlineData("graph(2)", "0-1 0-1", "false [0, 1, 0]")]
    [InlineData("graph(1)", "0-0", "false [0, 0]")]
    [InlineData("digraph(3)", "0-1 0-2 1-2", "true null")]
    [InlineData("digraph(2)", "0-1 1-0", "false [0, 1, 0]")]
    public void Cycles(string graph, string edges, string expected) =>
        Assert.Equal(expected, Moi.Run($"var g = {graph}; {AddEdges(edges)} print(isAcyclic(g), findCycle(g));"));

    [Fact]
    public void The_longest_path_of_a_tree_uses_the_costs() =>
        Assert.Equal("[2, 0, 1] [2, 1, 2, 1]", Moi.Run(
            "var g = graph(4); addEdge(g, 0, 1, 5); addEdge(g, 0, 2, 9); addEdge(g, 2, 3, 0); print(treeDiameter(g), degrees(g));"));

    [Theory]
    [InlineData("print(max([]));")]
    [InlineData("print(divisors(0));")]
    [InlineData("print(trianglePath([[1], [2]]));")]
    [InlineData("print(countParenthesizations(\"T F\"));")]
    [InlineData("print(exactCover([[1, 2]]));")]
    [InlineData("var g = graph(2); print(treeDiameter(g));")]
    [InlineData("var g = graph(2); addEdge(g, 0, 1, -1); print(dial(g, 0));")]
    [InlineData("print(min(1, \"a\"));")]
    [InlineData("print(indexOf([1, 2], \"a\"));")]
    public void Errors(string statements) => Assert.Throws<LanguageException>(() => Moi.Run(statements));

    [Theory]
    [InlineData("evaluate(\"2*(3+4)\");",
        "evaluate: the postfix form is 2 3 4 + *\nevaluate: 3 + 4 = 7\nevaluate: 2 * 7 = 14")]
    [InlineData("divisorCount(12);", "divisorCount: 12 = (2 ** 2) * 3\ndivisorCount: (2 + 1) * (1 + 1) = 6")]
    [InlineData("pickFromEnds([1, 5, 2]);",
        "pickFromEnds: player 1 takes 1\npickFromEnds: player 2 takes 5\npickFromEnds: player 1 takes 2")]
    public void Steps(string statements, string expected) => Assert.Equal(expected, Moi.Steps(statements));

    // "0-1 1-2" becomes two calls of addEdge
    private static string AddEdges(string edges) =>
        string.Join(" ", edges.Split(' ').Select(edge => $"addEdge(g, {edge.Replace("-", ", ")});"));
}
