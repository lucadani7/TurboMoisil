using TurboMoisil.Language;

namespace TurboMoisil.Tests;

public class LexerTests
{
    private static string Types(string source) =>
        string.Join(" ", Lexer.Tokenize(source).Select(token => token.Type));

    [Theory]
    [InlineData("", "EndOfFile")]
    [InlineData("// only a comment", "EndOfFile")]
    [InlineData("var a = 5;", "Var Identifier Equal IntegerLiteral Semicolon EndOfFile")]
    [InlineData("a**b*c", "Identifier StarStar Identifier Star Identifier EndOfFile")]
    [InlineData("a<=b<<c<d", "Identifier LessEqual Identifier LessLess Identifier Less Identifier EndOfFile")]
    [InlineData("a&&b&c||d|e", "Identifier AmpersandAmpersand Identifier Ampersand Identifier PipePipe Identifier Pipe Identifier EndOfFile")]
    [InlineData("a??b?c:d", "Identifier QuestionQuestion Identifier Question Identifier Colon Identifier EndOfFile")]
    [InlineData("a+=1 -> -b", "Identifier PlusEqual IntegerLiteral Arrow Minus Identifier EndOfFile")]
    [InlineData("5 2.5 1e10 2.5e-3", "IntegerLiteral DoubleLiteral DoubleLiteral DoubleLiteral EndOfFile")]
    [InlineData("int integer graph graphs", "Int Identifier Graph Identifier EndOfFile")]
    public void Recognizes_tokens(string source, string expected) => Assert.Equal(expected, Types(source));

    [Fact]
    public void Resolves_escapes_in_strings() =>
        Assert.Equal("a\n\t\"\\", Lexer.Tokenize("\"a\\n\\t\\\"\\\\\"")[0].Text);

    [Fact]
    public void Knows_the_position_of_tokens()
    {
        var token = Lexer.Tokenize("a\r\n  bc")[1];
        Assert.Equal((2, 3), (token.Line, token.Column));
    }

    [Theory]
    [InlineData("10 / 3", Messages.UseDivisionFunctions)]
    [InlineData("a <> b", Messages.UseBangEqual)]
    [InlineData("/* a */", Messages.UseLineComments)]
    [InlineData("<summary>\nabc", Messages.UnterminatedSummary)]
    [InlineData("abc\n</summary>", Messages.SummaryNotStarted)]
    [InlineData("\"abc", Messages.UnterminatedString)]
    [InlineData("\"abc\n\"", Messages.UnterminatedString)]
    [InlineData("5.", Messages.DigitExpectedAfterPoint)]
    [InlineData("1e+", Messages.DigitExpectedInExponent)]
    [InlineData("2x", "'2x' is not a number, and names cannot start with a digit")]
    [InlineData("\"\\q\"", "Unknown escape sequence '\\q'")]
    [InlineData("#define N 10", Messages.NoMacros)]
    [InlineData("#  define MAX(a, b) a", Messages.NoMacros)]
    [InlineData("#include <iostream>", Messages.NothingToInclude)]
    [InlineData("#defined", "Unexpected character '#'")]
    [InlineData("a # b", "Unexpected character '#'")]
    public void Explains_errors(string source, string expected) =>
        Assert.Equal(expected, Assert.Throws<LanguageException>(() => Lexer.Tokenize(source)).Message);
}
