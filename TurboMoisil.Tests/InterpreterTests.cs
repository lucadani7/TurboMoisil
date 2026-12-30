using TurboMoisil.Language;

namespace TurboMoisil.Tests;

public class InterpreterTests
{
    [Theory]
    [InlineData("0.5 + div(1, 2)", "1.0")]
    [InlineData("1 + div(1, 2)", "1.5")]
    [InlineData("div(10, 2)", "5")]
    [InlineData("intdiv(-7, 2)", "-3")]
    [InlineData("-7 % 2", "-1")]
    [InlineData("7 % -2", "1")]
    [InlineData("-3 ** 2", "-9")]
    [InlineData("2 ** 100", "1267650600228229401496703205376")]
    [InlineData("div(1, 2) ** -2", "4")]
    [InlineData("2.0 ** -1", "0.5")]
    [InlineData("0 ** 0", "1")]
    [InlineData("(-1) ** 1000000000000", "1")]
    [InlineData("int(-2.7)", "-2")]
    [InlineData("int(div(-7, 2))", "-3")]
    [InlineData("rational(0.5)", "0.5")]
    [InlineData("sqrt(2.0)", "1.4142135623730951")]
    [InlineData("sqrt(complex(-1, 0))", "0+1i")]
    [InlineData("complex(0, 1) ** 2", "-1+0i")]
    [InlineData("complex(2, -3)", "2-3i")]
    [InlineData("1e20", "1e+20")]
    [InlineData("5 ^ 3", "6")]
    [InlineData("5 & 3", "1")]
    [InlineData("5 | 3", "7")]
    [InlineData("~5", "-6")]
    [InlineData("-1 >> 100", "-1")]
    [InlineData("1 == 1.0", "true")]
    [InlineData("div(1, 2) == 0.5", "true")]
    [InlineData("true ? 1 : 2.5", "1.0")]
    [InlineData("false && div(1, int(0.5)) == 1", "false")]
    [InlineData("\"a\" + \"b\"", "ab")]
    [InlineData("concat(\"x = \", 5, [1], null)", "x = 5[1]null")]
    [InlineData("[\"a\", \"b\"]", "[\"a\", \"b\"]")]
    [InlineData("len(\"abc\")", "3")]
    [InlineData("\"abc\"[1]", "b")]
    [InlineData("range(5, 0, -2)", "[5, 3, 1]")]
    [InlineData("[1] + [2, 3]", "[1, 2, 3]")]
    [InlineData("equals([1, [2][0]], [1, 2])", "true")]
    [InlineData("mismatch([1, 2], [1, 3])", "1")]
    [InlineData("mismatch([1], [1])", "null")]
    [InlineData("compare([1], [1, 2])", "-1")]
    [InlineData("copyOfRange([1, 2, 3], 1, 3)", "[2, 3]")]
    [InlineData("binarySearch([1, 4, 6], 6)", "2")]
    [InlineData("binarySearch([1, 4, 6], 5)", "null")]
    public void Evaluates_expressions(string expression, string expected) => Assert.Equal(expected, Moi.Eval(expression));

    [Theory]
    [InlineData("double x = 5; print(x); double[] v = [1, div(1, 2)]; append(v, 3); print(v);", "5.0\n[1.0, 0.5, 3.0]")]
    [InlineData("int? p = null; print(p ?? 2.5); p = 3; print(p ?? 2.5);", "2.5\n3.0")]
    [InlineData("var v = [1, 2, 3]; var w = v; w[0] = 9; print(v); w = copyOf(v); w[1] = 0; print(v, w);", "[9, 2, 3]\n[9, 2, 3] [9, 0, 3]")]
    [InlineData("var m = [[1, 2], [3, 4]]; swap(m[0][0], m[1][1]); m[1][0] += 5; print(m);", "[[4, 2], [8, 1]]")]
    [InlineData("for (i in range(0, 5)) { if (i == 1) { continue; } if (i == 4) { break; } print(i); }", "0\n2\n3")]
    [InlineData("for (var i = 0; i < 3; i += 1) { switch (i) { case 0, 2 -> { print(\"even\"); } default -> { continue; } } }", "even\neven")]
    [InlineData("var n = 3; while (true) { n -= 1; if (n == 0) { break; } } print(n);", "0")]
    [InlineData("var v = [1, 2]; for (x in v) { append(v, x); } print(v);", "[1, 2, 1, 2]")]
    [InlineData("int? d = null; switch (d) { case 1 -> { print(\"one\"); } case null -> { print(\"none\"); } }", "none")]
    [InlineData("var b = bitset(); b[5] = true; b[70] = true; print(b, b[5], b[1000], cardinality(b), nextSetBit(b, 6), nextClearBit(b, 5));", "{5, 70} true false 2 70 6")]
    [InlineData("var a = bitset(); a[1] = true; a[2] = true; var b = bitset(); b[2] = true; b[3] = true; print(a & b, a | b, a ^ b); flip(a, 0, 3); print(a);", "{2} {1, 2, 3} {1, 3}\n{0}")]
    public void Runs_statements(string statements, string expected) => Assert.Equal(expected, Moi.Run(statements));

    [Theory]
    [InlineData("var a = 0; print(div(1, a));", "Division by zero")]
    [InlineData("var a = 0; print(5 % a);", "Division by zero")]
    [InlineData("var a = 0.0; print(div(1, a));", "Division by zero")]
    [InlineData("var v = [1]; print(v[1]);", "Index 1 does not exist: there are 1 elements, numbered from 0")]
    [InlineData("var v = [1]; print(v[-1]);", "Index -1 does not exist: there are 1 elements, numbered from 0")]
    [InlineData("var b = bitset(); b[-1] = true;", "-1 cannot be an index in a bitset")]
    [InlineData("print(2 ** -1);", "An int cannot be raised to a negative power, use a rational: div(1, 2) ** 3")]
    [InlineData("print(9 ** 999999999999);", "The result is too large")]
    [InlineData("print(1e308 * 10);", "The result is too large for a double")]
    [InlineData("print((-8.0) ** 0.5);", "This power is not a real number, use complex(...)")]
    [InlineData("print(sqrt(-1.0));", "The square root of a negative double is not real, use sqrt(complex(x, 0))")]
    [InlineData("print(double(10 ** 400));", "The result is too large for a double")]
    [InlineData("print(1 << -1);", "Bits cannot be shifted by a negative number")]
    [InlineData("var s = 0; range(0, 5, s);", "The step of a range cannot be 0")]
    [InlineData("var v = [1]; copyOfRange(v, 0, 5);", "The range from 0 to 5 does not fit in a list with 1 elements")]
    [InlineData("var g = digraph(2); addEdge(g, 0, 1, -5); dijkstra(g, 0);", "Dijkstra needs costs that are not negative, use bellmanFord or floydWarshall")]
    [InlineData("var g = digraph(2); addEdge(g, 0, 1, -5); addEdge(g, 1, 0, 2); bellmanFord(g, 0);", "The graph has a cycle with negative cost, so there is no shortest path")]
    [InlineData("var g = digraph(2); addEdge(g, 0, 1, -5); addEdge(g, 1, 0, 2); floydWarshall(g);", "The graph has a cycle with negative cost, so there is no shortest path")]
    [InlineData("var g = digraph(2); addEdge(g, 0, 1); addEdge(g, 1, 0); topologicalSort(g);", "The graph has a cycle, so it has no topological order")]
    [InlineData("kruskal(digraph(2));", "kruskal needs an undirected graph: graph(n)")]
    [InlineData("kruskal(graph(2));", "The graph is not connected, so it has no spanning tree")]
    [InlineData("prim(graph(2));", "The graph is not connected, so it has no spanning tree")]
    [InlineData("topologicalSort(graph(2));", "topologicalSort needs a directed graph: digraph(n)")]
    [InlineData("bfs(graph(2), 2);", "Node 2 does not exist: the graph has 2 nodes, numbered from 0")]
    [InlineData("factorize(0);", "n must be positive")]
    [InlineData("fibonacci(-1);", "n cannot be negative")]
    [InlineData("powMod(2, -1, 5);", "exponent cannot be negative")]
    [InlineData("powMod(2, 1, 0);", "modulus must be positive")]
    [InlineData("kmp(\"a\", \"\");", "The pattern cannot be empty")]
    [InlineData("knapsack([1], [1, 2], 3);", "Each item needs a weight and a value, but there are 1 weights and 2 values")]
    [InlineData("permutations(range(0, 20));", "There are too many results to list: at least 27907200")]
    [InlineData("subsets(range(0, 70));", "There are too many results to list: at least 18446744073709551616")]
    [InlineData("setPartitions(range(0, 30));", "There are too many results to list: at least 322581")]
    [InlineData("queens(20);", "n must be between 1 and 14")]
    [InlineData("hanoi(64);", "disks must be between 0 and 20")]
    [InlineData("countingSort([1, 10 ** 12]);", "The values are too far apart for countingSort, use radixSort or quickSort")]
    [InlineData("modInverse(2, 0);", "modulus must be positive")]
    [InlineData("gauss([[1, 2], [1]], [1, 2]);", "All rows must have the same number of coefficients")]
    [InlineData("gauss([[1]], [1, 2]);", "Each equation needs a constant, but there are 1 equations and 2 constants")]
    [InlineData("activitySelection([5], [1]);", "Activity 0 ends before it starts")]
    [InlineData("int[] v = []; maxSubarray(v);", "The list cannot be empty")]
    [InlineData("matrixChain([5]);", "matrixChain needs at least two sizes: the rows and columns of a matrix")]
    [InlineData("components(digraph(2));", "components needs an undirected graph, use strongComponents for a directed one")]
    [InlineData("strongComponents(graph(2));", "strongComponents needs a directed graph: digraph(n)")]
    [InlineData("criticalNodes(digraph(2));", "criticalNodes needs an undirected graph: graph(n)")]
    [InlineData("criticalEdges(digraph(2));", "criticalEdges needs an undirected graph: graph(n)")]
    [InlineData("hamiltonianCycle(graph(19));", "This is only possible for graphs with at most 18 nodes")]
    [InlineData("maxFlow(graph(2), 1, 1);", "The source and the sink must be different nodes")]
    [InlineData("var g = graph(2); addEdge(g, 0, 1, -1); maxFlow(g, 0, 1);", "capacity cannot be negative")]
    [InlineData("minCostMaxFlow(graph(2), [], 0, 1);", "minCostMaxFlow needs a directed graph: digraph(n)")]
    [InlineData("minCostMaxFlow(digraph(2), [1], 0, 1);", "Each edge needs a capacity, but there are 0 edges and 1 capacities")]
    [InlineData("var g = digraph(3); addEdge(g, 0, 1, -2); addEdge(g, 1, 0, 1); minCostMaxFlow(g, [1, 1], 0, 2);", "The graph has a cycle with negative cost, so there is no shortest path")]
    [InlineData("var g = graph(3); addEdge(g, 0, 1); addEdge(g, 1, 2); addEdge(g, 2, 0); maxMatching(g);", "maxMatching needs a bipartite graph")]
    [InlineData("lee([[0], [0, 0]], 0, 0, 0, 0);", "All rows of the maze must have the same length")]
    [InlineData("lee([[0]], 0, 0, 0, 1);", "Row 0, column 1 is outside the maze")]
    [InlineData("lee([[0, 1]], 0, 0, 0, 1);", "Row 0, column 1 is a wall")]
    [InlineData("slope(point(1, 1), point(1, 1));", "A line needs two different points, but both are (1, 1)")]
    [InlineData("lineIntersection(point(0, 0), point(1, 1), point(2, 2), point(2, 2));", "A line needs two different points, but both are (2, 2)")]
    public void Explains_errors_at_run_time(string statements, string expected)
    {
        Moi.Check(Moi.InMain(statements)); // the type checker has nothing against these
        Assert.Equal(expected, Assert.Throws<LanguageException>(() => Moi.Run(statements)).Message);
    }

    [Fact]
    public void Functions_can_call_each_other_before_their_declaration() =>
        Assert.Equal("true", Moi.RunProgram(
            """
            function main(): void { print(isEven(10)); }
            function isEven(int n): bool { return n == 0 ? true : isOdd(n - 1); }
            function isOdd(int n): bool { return n == 0 ? false : isEven(n - 1); }
            """));

    [Fact]
    public void Functions_of_the_program_replace_built_in_ones() =>
        Assert.Equal("42", Moi.RunProgram("function gcd(int a, int b): int { return 42; }" + Moi.InMain("print(gcd(4, 6));")));

    [Fact]
    public void Lists_are_shared_with_functions() =>
        Assert.Equal("[9]", Moi.RunProgram("function change(int[] v): void { v[0] = 9; }" + Moi.InMain("var v = [1]; change(v); print(v);")));

    [Fact]
    public void Endless_recursion_ends_with_an_error()
    {
        const string source = "function f(int a): int { return 1 + f(a + 1); } function main(): void { print(f(0)); }";
        Assert.Equal(Messages.TooManyCalls, Assert.Throws<LanguageException>(() => Moi.RunProgram(source)).Message);
    }

    [Theory]
    [InlineData("var start = timeInSeconds(); var time = timeInSeconds() - start; print(time >= 0, time < 10);", "true true")]
    // At most 6 decimals, and later than 2024
    [InlineData("var now = timeInSeconds() * 1000000; print(now == int(now), timeInSeconds() > 1704067200);", "true true")]
    [InlineData("var last = timeInSeconds(); bool back = false; for (i in range(0, 2000)) { var now = timeInSeconds(); if (now < last) { back = true; } last = now; } print(back);", "false")]
    public void Measures_time(string statements, string expected) => Assert.Equal(expected, Moi.Run(statements));

    [Theory]
    [InlineData("printTable([\"n\", \"square\"], [[9, 81], [10, 100]]);", " n | square\n---+-------\n 9 |     81\n10 |    100")]
    [InlineData("printTable([[1, 20], [300, 4]]);", "  1 | 20\n300 |  4")]
    // Texts are aligned to the left, and nothing is left after the last one
    [InlineData("printTable([\"name\", \"city\"], [[\"Ștefan\", \"Cluj\"], [\"Ana\", \"Iași\"]]);", "name   | city\n-------+-----\nȘtefan | Cluj\nAna    | Iași")]
    [InlineData("printTable([\"n\", \"part\"], [[1, div(1, 4)], [20, div(1, 3)]]);", " n | part\n---+-----\n 1 | 0.25\n20 |  1/3")]
    // As many decimals in the whole column, but not with fractions
    [InlineData("rational[][] v = [[1000, div(23852, 100000)], [20, div(543935, 1000000)], [3, 2]]; printTable([\"n\", \"time\"], v);", "   n |     time\n-----+---------\n1000 | 0.238520\n  20 | 0.543935\n   3 | 2.000000")]
    [InlineData("printTable([[-0.5], [12.25]]);", "-0.50\n12.25")]
    [InlineData("rational?[][] v = [[div(1, 2)], [null], [div(1, 4)]]; printTable(v);", "0.50\nnull\n0.25")]
    [InlineData("printTable([[0.1 + 0.2], [0.5]]);", "0.30000000000000004\n                0.5")]
    [InlineData("int?[][] v = [[1, null], [22, 3]]; printTable(v);", " 1 | null\n22 |    3")]
    [InlineData("int[][] v = []; printTable([\"a\", \"b\"], v); printTable(v);", "a | b\n--+--")]
    public void Prints_tables(string statements, string expected) => Assert.Equal(expected, Moi.Run(statements));

    [Theory]
    [InlineData("printTable([\"a\", \"b\"], [[1, 2], [3]]);", "Row 1 of the table has length 1, but it needs 2")]
    [InlineData("printTable([1, 2]);", Messages.TableNeedsRows)]
    public void Explains_errors_in_tables(string statements, string expected) =>
        Assert.Equal(expected, Assert.Throws<LanguageException>(() => Moi.Run(statements)).Message);
}
