using TurboMoisil.Language;

namespace TurboMoisil.Tests;

public class ProblemTests
{
    private static string Find(string source) =>
        string.Join("\n", TypeChecker.FindProblems(source).Select(problem => $"{(problem.IsWarning ? "warning" : "error")} {problem.Line}: {problem.Message}"));

    [Fact]
    public void Finds_all_the_errors_but_not_their_consequences() => Assert.Equal(
        """
        error 1: Expected int, but this is string
        error 3: Unknown function foo
        error 5: Expected int, but this is string
        error 7: Unknown variable bar
        error 13: Expected int, but this is bool
        """,
        Find("""
            const int LIMIT = "x";
            function f(int n): int {
                var k = foo(n);
                print(k + 1, n);
                int a = "text";
                a += k;
                while (bar) {
                    a = 2;
                }
            }
            function main(): void {
                int result;
                result = f(true);
                print(result, LIMIT);
            }
            """), ignoreLineEndingDifferences: true);

    [Theory]
    [InlineData("int k = 5;", "warning 1: k is never used")]
    [InlineData("int k = 5; k = 6;", "warning 1: k is never used")]
    [InlineData("symbol t;", "warning 1: t is never used")]
    [InlineData("return; print(1); print(2);", "warning 1: The program never gets here")]
    [InlineData("while (true) { break; print(1); }", "warning 1: The program never gets here")]
    // These are all used
    [InlineData("int k = 5; print(k);", "")]
    [InlineData("int[] v = [1]; v[0] = 2;", "")]
    [InlineData("symbol t; symbol y(t); print(y(t));", "")]
    [InlineData("for (k in range(0, 3)) { print(\"again\"); }", "")]
    [InlineData("int n; do { n = readInt(); } while (n > 1);", "")]
    public void Warns_about_useless_code(string statements, string expected) => Assert.Equal(expected, Find(Moi.InMain(statements)));

    [Theory]
    [InlineData("function sort(int[] v): void { }", "warning 1: sort is also a built-in function, but this program uses yours. The built-in one is tested and faster, so writing it again is not recommended, except for learning")]
    [InlineData("function mySort(int[] v): void { }", "")]
    [InlineData("open class Box { int size; function sort(): void { } }", "")] // box.sort() cannot be confused with sort(v)
    public void Warns_about_the_name_of_a_built_in_function(string declaration, string expected) =>
        Assert.Equal(expected, Find($"{declaration} {Moi.InMain("")}"));

    [Fact]
    public void Warnings_do_not_stop_the_program() => Assert.Equal("1", Moi.Run("int k = 5; print(1); return; print(2);"));

    [Fact]
    public void Only_the_first_mistake_in_the_syntax_is_found() =>
        Assert.Equal("error 1: Expected a name, but found '='", Find("function main(): void { int = 5; var = 6; }"));

    [Fact]
    public void An_error_shows_its_line_and_the_calls()
    {
        const string source = """
            function f(int[] v, int i): int {
                return v[i];
            }
            function main(): void {
                print(f([1, 2], 5));
            }
            """;
        var error = Assert.Throws<LanguageException>(() => Moi.RunProgram(source));
        Assert.Equal(
            """
            Line 2, column 14: Index 5 does not exist: there are 2 elements, numbered from 0
              2 |     return v[i];
                |              ^
              called from main, line 5
            """, ErrorReport.Describe(error, source), ignoreLineEndingDifferences: true);
    }

    [Fact]
    public void Two_equal_cases_are_shown_one_under_the_other()
    {
        const string source = """
            switch (day) {
                case 2 -> print("Tuesday");
                case 2 -> print("Wednesday");
            }
            """;
        var error = new LanguageException("2 already has a case", 3, 10) { Earlier = (2, 10) };
        Assert.Equal(
            """
            Line 3, column 10: 2 already has a case
              2 |     case 2 -> print("Tuesday");
                |          ^
              3 |     case 2 -> print("Wednesday");
                |          ^
            """, ErrorReport.Describe(error, source), ignoreLineEndingDifferences: true);
    }

    [Fact]
    public void A_deep_recursion_shows_only_the_last_calls()
    {
        var error = Assert.Throws<LanguageException>(() => Moi.RunProgram(
            "function f(int n): int { if (n == 0) { return intdiv(1, n); } return f(n - 1); } function main(): void { print(f(20)); }"));
        Assert.Equal(5, error.Calls.Count);
        Assert.Equal(16, error.OtherCalls);
    }

    [Theory]
    [InlineData("int[] v = [1, 2, 3]; v[2] = removeAt(v, 0);", "Index 2 does not exist: there are 2 elements, numbered from 0")]
    public void Explains_a_list_that_became_shorter(string statements, string expected) =>
        Assert.Equal(expected, Assert.Throws<LanguageException>(() => Moi.Run(statements)).Message);

    // Each call has its own variables, although their places are found only once
    [Theory]
    [InlineData("function f(int n): int { var k = n; if (n > 0) { var inside = f(n - 1); return k * 10 + inside; } return k; }", "print(f(4));", "100")]
    [InlineData("function f(int n): int { var total = 0; for (var i = 0; i < n; i += 1) { total += 1 + f(i); } return total; }", "print(f(6));", "63")]
    [InlineData("function f(int n): int[] { return [x + len(f(x)) for (x in range(0, n))]; }", "print(f(4));", "[0, 2, 4, 6]")]
    [InlineData("function f(): void { for (var i = 0; i < 2; i += 1) { print(i); } for (i in [\"a\"]) { print(i); } }", "f();", "0\n1\na")]
    public void Calls_do_not_share_variables(string function, string statements, string expected) =>
        Assert.Equal(expected, Moi.RunProgram($"{function} {Moi.InMain(statements)}"));
}
