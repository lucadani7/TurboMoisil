using TurboMoisil.Language;
using static TurboMoisil.Tests.Moi;

namespace TurboMoisil.Tests;

public class SummaryTests
{
    private static string Error(string source) => Assert.Throws<LanguageException>(() => RunProgram(source)).Message;

    [Fact]
    public void Help_shows_it() => Assert.Equal(
        """
        total(int a, int b): int
        The sum of two numbers.

          For 2 and 3, it is "5". // not a comment
        """.ReplaceLineEndings("\n"), RunProgram(
        """
        <summary>
            The sum of two numbers.

              For 2 and 3, it is "5". // not a comment
        </summary>
        // this one is
        function total(int a, int b): int {
            return a + b;
        }

        function main(): void {
            help(total);
        }
        """));

    [Fact]
    public void Works_for_classes_and_on_one_line() => Assert.Equal(
        """
        Pair(int a): Pair
        Two things.
        Creates an object of this open class.
        """.ReplaceLineEndings("\n"), RunProgram(
        """
        <summary>Two things.</summary>
        open class Pair {
            int a;
            <summary>Nothing special.</summary>
            function size(): int { return 2; }
        }
        function main(): void { help(Pair); }
        """));

    [Fact]
    public void An_empty_one_says_nothing() => Assert.Equal(
        "main(): void\nA function of this program.", RunProgram("<summary>\n</summary>\nfunction main(): void { help(main); }"));

    // summary is not a reserved word, so a class or a variable can have this name
    [Theory]
    [InlineData("3", "open class summary { int n; } function main(): void { stack<summary> s = stack(); push(s, summary(3)); print(pop(s).n); }")]
    [InlineData("true", "function main(): void { int summary = 4; print(1 <summary); }")]
    public void Is_still_a_name(string expected, string source) => Assert.Equal(expected, RunProgram(source));

    [Theory]
    [InlineData("function main(): void { <summary>a</summary> print(1); }")]
    [InlineData("<summary>a</summary> const int A = 1; function main(): void { }")]
    [InlineData("<summary>a</summary> <summary>b</summary> function main(): void { }")]
    [InlineData("open class A { <summary>a</summary> int n; } function main(): void { }")]
    [InlineData("function main(): void { } <summary>a</summary>")]
    public void Only_above_a_function_or_a_class(string source) => Assert.Equal(Messages.SummaryPlace, Error(source));

    [Theory]
    [InlineData("<summary> function main(): void { }", Messages.UnterminatedSummary)]
    [InlineData("</summary> function main(): void { }", Messages.SummaryNotStarted)]
    public void Both_tags_are_needed(string source, string message) => Assert.Equal(message, Error(source));
}
