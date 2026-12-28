using TurboMoisil.Language;

namespace TurboMoisil.Tests;

public class LoopTests
{
    [Theory]
    // while tests before the body, and do ... while after it
    [InlineData("int k = 5; while (k < 3) { print(\"body\"); k += 1; } print(k);", "5")]
    [InlineData("int k = 5; do { print(\"body\"); k += 1; } while (k < 3); print(k);", "body\n6")]
    [InlineData("int k = 0; do { k += 1; } while (k < 3); print(k);", "3")]
    [InlineData("int k = 0; do { do { k += 1; } while (k % 3 != 0); print(k); } while (k < 9);", "3\n6\n9")]
    // continue goes to the test, and break leaves the loop
    [InlineData("int k = 0; do { k += 1; if (k == 2) { continue; } if (k == 5) { break; } print(k); } while (k < 10); print(\"end\", k);", "1\n3\n4\nend 5")]
    [InlineData("int k = 0; do { k += 1; continue; } while (k < 1); print(k);", "1")]
    [InlineData("do { break; } while (true); print(\"end\");", "end")]
    // The test can use the variables of the body
    [InlineData("int k = 0; do { int square = k * k; k += 1; } while (square < 10); print(k);", "5")]
    // The body always runs, so what it assigns has a value after the loop
    [InlineData("int k; do { k = 7; } while (k < 3); print(k);", "7")]
    public void Runs_loops(string statements, string expected) => Assert.Equal(expected, Moi.Run(statements));

    [Theory]
    [InlineData("do { int n = 1; } while (n > 1); print(n);", "Unknown variable n")]
    [InlineData("int k; while (random() < 0.5) { k = 7; } print(k);", "k is used before it has a value")]
    [InlineData("do { int n; if (random() < 0.5) { continue; } n = 1; } while (n > 1);", "n is used before it has a value")]
    [InlineData("int k = 0; do { k += 1; }", "do { ... } needs its test at the end: while (condition);")]
    [InlineData("int k = 0; do { k += 1; } while (k < 3) print(k);", "Expected ';', but found 'print'")]
    [InlineData("int k = 0; do k += 1; while (k < 3);", "Expected '{', but found 'k'")]
    [InlineData("do { print(1); } while (5);", "Expected bool, but this is int")]
    [InlineData("int? k = 5; if (k != null) { do { print(k + 1); k = null; } while (random() < 0.5); }", "k may be null: check it with != null, or use ??")]
    public void Explains_errors_in_loops(string statements, string expected) =>
        Assert.Equal(expected, Assert.Throws<LanguageException>(() => Moi.Run(statements)).Message);

    [Theory]
    [InlineData("int[] v = [1, 2]; insert(v, 1, 9); insert(v, 0, 7); insert(v, 4, 8); print(v);", "[7, 1, 9, 2, 8]")]
    [InlineData("double[] v = []; insert(v, 0, 2); print(v);", "[2.0]")]
    [InlineData("int[] v = [4, 5, 6]; print(removeAt(v, 1)); print(v);", "5\n[4, 6]")]
    [InlineData("int[] v = [5, 1, 5]; print(removeAll(v, 5)); print(v); print(removeAll(v, 5));", "2\n[1]\n0")]
    [InlineData("int[][] v = [[1], [2], [1]]; print(removeAll(v, [1])); print(v);", "2\n[[2]]")]
    public void Changes_lists(string statements, string expected) => Assert.Equal(expected, Moi.Run(statements));

    [Theory]
    [InlineData("int[] v = [1]; insert(v, 5, 1);", "Position 5 is not between 0 and 1")]
    [InlineData("int[] v = [1, 2]; removeAt(v, -1);", "Position -1 is not between 0 and 1")]
    [InlineData("int[] v = []; removeAt(v, 0);", "The list is empty")]
    [InlineData("int[] v = [1]; insert(v, 0, \"a\");", "Expected int, but this is string")]
    [InlineData("assert(1 < 2); assert(2 < 1);", "This assertion is false")]
    [InlineData("assert(2 < 1, \"wrong order\");", "This assertion is false: wrong order")]
    [InlineData("print(3 in 5);", "in works for a list, a set, a map, a trie or a string, not for int")]
    [InlineData("print(\"a\" in [1, 2]);", "Expected int, but this is string")]
    [InlineData("print(1 in [1] == true);", "Comparisons cannot be chained, use && between them or add parentheses")]
    public void Explains_errors(string statements, string expected) =>
        Assert.Equal(expected, Assert.Throws<LanguageException>(() => Moi.Run(statements)).Message);

    [Theory]
    [InlineData("int[] v = [1, 2, 3]; print(3 in v, 5 in v, !(5 in v), 1 in v && 2 in v, 1 + 1 in v);", "true false true true true")]
    [InlineData("print(\"an\" in \"banana\", 2 in set([1, 2]), \"ab\" in trie([\"ab\"]));", "true true true")]
    [InlineData("map<string, int> m = map(); m[\"x\"] = 2; print(\"x\" in m, \"y\" in m); for (key in m) { print(key); }", "true false\nx")]
    [InlineData("int? k = parseInt(\"4\"); assert(k != null); print(k + 1);", "5")]
    public void Checks_values(string statements, string expected) => Assert.Equal(expected, Moi.Run(statements));

    [Theory]
    [InlineData("int[] v = makeList(3, 0); append(v, 1); print(v, len(v));", "[0, 0, 0, 1] 4")]
    [InlineData("int[][] g = makeList(2, 3, 0); g[0][1] = 7; print(g);", "[[0, 7, 0], [0, 0, 0]]")]
    [InlineData("var g = makeList(2, 1, 2, \"a\"); g[1][0][0] = \"b\"; print(g);", "[[[\"a\", \"a\"]], [[\"b\", \"a\"]]]")]
    [InlineData("double[] v = makeList(2, 1); int?[] w = makeList(2, null); print(v, w);", "[1.0, 1.0] [null, null]")]
    // Each element is another list
    [InlineData("int[][] v = makeList(2, []); append(v[0], 5); print(v, makeList(0, 1));", "[[5], []] []")]
    public void Makes_lists_with_a_size(string statements, string expected) => Assert.Equal(expected, Moi.Run(statements));

    [Theory]
    [InlineData("int[] v = new int[5];", Messages.SizeOfList)]
    [InlineData("int[5] v;", Messages.SizeOfList)]
    [InlineData("int v[5];", Messages.SizeOfList)]
    [InlineData("var v = makeList(3, null);", "The type of this list is not clear, write it: int[] v = ...")]
    [InlineData("var v = makeList(3);", "Usage: makeList(int size, T value): T[], or makeList(int rows, int columns, T value): T[][], and so on")]
    [InlineData("var v = makeList(-1, 0);", "size cannot be negative")]
    [InlineData("var v = makeList(100000, 100000, 0);", "The result is too large")]
    [InlineData("var v = makeList(2, graph(3));", "All the elements would be the same graph, so a change in one would be seen in all. Create one for each: [... for (i in range(0, n))]")]
    public void Explains_errors_in_sizes(string statements, string expected) =>
        Assert.Equal(expected, Assert.Throws<LanguageException>(() => Moi.Run(statements)).Message);

    [Theory]
    [InlineData("for (int x in [1, 2]) { print(x); }")]
    [InlineData("for (var x in [1, 2]) { print(x); }")]
    [InlineData("for (int[] x in [[1], [2]]) { print(x); }")]
    [InlineData("for (int x : [1, 2]) { print(x); }")]
    [InlineData("for (x : [1, 2]) { print(x); }")]
    [InlineData("print([x + 1 for (int x in [1, 2])]);")]
    public void Explains_that_for_creates_its_variable(string statements) =>
        Assert.Equal(Messages.LoopVariable("x"), Assert.Throws<LanguageException>(() => Moi.Run(statements)).Message);

    [Theory]
    [InlineData("foreach (int x in [1, 2]) { print(x); }")]
    [InlineData("foreach (x in [1, 2]) { print(x); }")]
    public void Explains_that_there_is_no_foreach(string statements) =>
        Assert.Equal(Messages.NoForeach, Assert.Throws<LanguageException>(() => Moi.Run(statements)).Message);

    [Fact]
    public void Runs_cases_without_braces() => Assert.Equal("5 one 9 other", Moi.Run("""
        int[] found = [0, 0];
        string[] names = [];
        for (x in [5, 1, 9, 7, 2]) {
            switch (x) {
                case 5 -> found[0] = x;
                case 1 -> append(names, "one");
                case 9 -> if (len(names) == 1) {
                    found[1] = x;
                }
                case 2 -> break;
                default -> {
                    append(names, "other");
                }
            }
        }
        print(found[0], names[0], found[1], names[1]);
        """));
}
