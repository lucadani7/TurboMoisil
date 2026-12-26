using TurboMoisil.Language;

namespace TurboMoisil.Tests;

public class SearchTests
{
    private const string Functions =
        """
        open class Item { int x; Item? next; }
        function pick(int least): int { var x = choose(range(0, 10)); if (x < least) { failure; } return x; }
        function even(): int { search { var x = choose([1, 2, 3]); if (x % 2 == 0) { return x; } failure; } else { return 0; } }
        function outside(): void { failure; }
        function chooseOutside(): int { return choose([1]); }

        """;

    private static string Run(string statements, string data = "") => Moi.RunProgram(Functions + Moi.InMain(statements), data);

    [Theory]
    [InlineData("search { var x = choose([1, 2, 3]); if (x < 3) { failure; } print(x); } print(\"end\");", "3\nend")]
    [InlineData("search { failure; } else { print(\"none\"); }", "none")]
    [InlineData("search { failure; } print(\"end\");", "end")]
    [InlineData("int[] v = []; search { var x = choose(v); } else { print(\"none\"); }", "none")]
    [InlineData("search { while (true) { var x = choose([1, 2]); if (x == 2) { success; } failure; } } print(\"end\");", "end")]
    [InlineData("search { print(1 + pick(3) * pick(5)); }", "16")]
    [InlineData("print(even());", "2")]
    // What a failed branch prints is not shown
    [InlineData("search { var x = choose([1, 2]); print(\"try\", x); if (x == 1) { failure; } }", "try 2")]
    [InlineData("search { var x = choose([1, 2]); search { var y = choose([1, 2, 3]); if (y <= x) { failure; } print(x, y); } if (x == 1) { failure; } }", "2 3")]
    // After every way through the search, k has a value
    [InlineData("int k; search { k = 4; success; } else { k = 0; } print(k);", "4")]
    [InlineData("var search = 1; var success = 2; var failure = 3; var all = 4; search += 1; success = failure; print(search, success, all);", "2 3 4")]
    public void Finds_the_first_solution(string statements, string expected) => Assert.Equal(expected, Run(statements));

    [Theory]
    [InlineData("search all { var x = choose(\"ab\"); var y = choose(set([2, 1])); print(x, y); }", "a 1\na 2\nb 1\nb 2")]
    [InlineData("var count = 0; search all { var x = choose([1, 2, 3]); if (x == 2) { count += 10; failure; } count += 1; } print(count);", "2")]
    [InlineData("search all { failure; } else { print(\"none\"); }", "none")]
    // A solution must be better than the one before
    [InlineData("int best = 100; search all { var sum = 0; for (k in range(0, 3)) { sum += choose([5, 2, 4]); if (sum >= best) { failure; } } best = sum; } print(best);", "6")]
    public void Goes_through_all_solutions(string statements, string expected) => Assert.Equal(expected, Run(statements));

    [Theory]
    [InlineData("int[] v = [1]; var w = v; search { append(v, 2); failure; } append(w, 3); print(v, w);", "[1, 3] [1, 3]")]
    [InlineData("var a = Item(1, null); a.next = a; search { a.x = 2; a.next = null; failure; } print(a);", "Item(x: 1, next: Item(...))")]
    [InlineData("var s = stack([1, 2]); var q = queue([1, 2]); var p = priorityQueue([3, 1]); search { push(s, 5); enqueue(q, 5); dequeue(p); failure; } print(s, q, p);", "[1, 2] [1, 2] [1, 3]")]
    [InlineData("var s = set([1]); map<int, int> m = map(); m[1] = 1; var b = bitset(); search { add(s, 2); m[1] = 5; m[2] = 5; b[70] = true; failure; } print(s, m, b);", "{1} {1: 1} {}")]
    [InlineData("var t = trie([\"ab\"]); var g = graph(3); search { add(t, \"ac\"); remove(t, \"ab\"); addEdge(g, 0, 1); failure; } print(t, g);", "{\"ab\"} graph(3) {}")]
    [InlineData("var s = sumTree([1, 2, 3]); var f = fenwickTree([1, 2, 3]); search { update(s, 0, 9); update(f, 0, 9); failure; } print(s, query(s, 0, 3), f, query(f, 0, 3));", "[1, 2, 3] 6 [1, 2, 3] 6")]
    [InlineData("randomSeed(5); search { var x = random(1, 100); var y = choose([1, 2]); if (y == 1) { failure; } print(x); } var z = random(1, 100); randomSeed(5); print(random(1, 100)); print(z == random(1, 100));", "50\n50\ntrue")]
    public void A_failed_branch_leaves_no_trace(string statements, string expected) => Assert.Equal(expected, Run(statements));

    [Theory]
    [InlineData(1, 1)]
    [InlineData(3, 0)]
    [InlineData(4, 2)]
    [InlineData(5, 10)]
    [InlineData(6, 4)]
    public void Counts_queens(int size, int expected) => Assert.Equal($"{expected}", Run(
        $$"""
        var count = 0;
        search all {
            int[] board = [];
            for (row in range(0, {{size}})) {
                var column = choose(range(0, {{size}}));
                for (other in range(0, row)) {
                    if (board[other] == column || abs(board[other] - column) == row - other) { failure; }
                }
                append(board, column);
            }
            count += 1;
        }
        print(count);
        """));

    [Theory]
    [InlineData("print(choose([1]));", Messages.ChooseOutsideSearch)]
    [InlineData("failure;", Messages.FailureOutsideSearch)]
    [InlineData("success;", Messages.SuccessOutsideSearch)]
    [InlineData("search { failure; } else { failure; }", Messages.FailureOutsideSearch)]
    [InlineData("outside();", Messages.FailureOutsideSearch)]
    [InlineData("print(chooseOutside());", Messages.ChooseOutsideSearch)]
    [InlineData("search { var x = readInt(); }", Messages.NoReadingInSearch)]
    [InlineData("search all { return; }", Messages.ReturnInSearchAll)]
    [InlineData("for (k in [1, 2]) { search { break; } }", "break can only be used inside a loop")]
    [InlineData("int k; search { k = choose([1]); } print(k);", "k is used before it has a value")]
    [InlineData("int? k = 5; if (k != null) { search { k = null; } print(k + 1); }", "k may be null: check it with != null, or use ??")]
    [InlineData("int[] v = [1, 2]; search all { append(v, 1); var x = choose(v); }", Messages.ChoicesChanged)]
    [InlineData("search { print(intdiv(1, choose([0, 1]))); }", "Division by zero")]
    public void Explains_errors(string statements, string expected) =>
        Assert.Equal(expected, Assert.Throws<LanguageException>(() => Run(statements, "5")).Message);
}
