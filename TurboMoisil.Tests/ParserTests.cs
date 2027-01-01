using TurboMoisil.Language;

namespace TurboMoisil.Tests;

public class ParserTests
{
    /// <summary>Writes an expression with all its parentheses.</summary>
    private static string Group(Expr expr) => expr switch
    {
        IntegerExpr e => e.Value.ToString(),
        NameExpr e => e.Name,
        NullExpr => "null",
        CallExpr e => $"{e.Function}({string.Join(", ", e.Arguments.Select(Group))})",
        ListExpr e => $"[{string.Join(", ", e.Items.Select(Group))}]",
        IndexExpr e => $"{Group(e.Target)}[{Group(e.Index)}]",
        UnaryExpr e => $"({e.Operator.Text}{Group(e.Operand)})",
        BinaryExpr e => $"({Group(e.Left)} {e.Operator.Text} {Group(e.Right)})",
        ConditionalExpr e => $"({Group(e.Condition)} ? {Group(e.Then)} : {Group(e.Else)})",
        _ => throw new ArgumentException(expr.GetType().Name)
    };

    [Theory]
    [InlineData("a + b * 2", "(a + (b * 2))")]
    [InlineData("10 - 3 - 2", "((10 - 3) - 2)")]
    [InlineData("-3 ** 2", "(-(3 ** 2))")]
    [InlineData("2 ** 3 ** 2", "(2 ** (3 ** 2))")]
    [InlineData("2 ** -1", "(2 ** (-1))")]
    [InlineData("x & 1 == 0", "((x & 1) == 0)")]
    [InlineData("a | b ^ c & d << 1 + 2", "(a | (b ^ (c & (d << (1 + 2)))))")]
    [InlineData("a || b && !c == d", "(a || (b && ((!c) == d)))")]
    [InlineData("a ?? b ?? c", "(a ?? (b ?? c))")]
    [InlineData("a || b ? c : d ?? e", "((a || b) ? c : (d ?? e))")]
    [InlineData("a ? b : (c ? d : e)", "(a ? b : (c ? d : e))")]
    [InlineData("f(1, [2, x])[0][1]", "f(1, [2, x])[0][1]")]
    public void Groups_operators(string source, string expected)
    {
        var program = Parser.Parse(Moi.InMain($"x = {source};"));
        var statement = Assert.IsType<AssignStmt>(program.Functions[0].Body.Statements[0]);
        Assert.Equal(expected, Group(statement.Value));
    }

    [Theory]
    [InlineData("i++;", Messages.UsePlusEqual)]
    [InlineData("++i;", Messages.UsePlusEqual)]
    [InlineData("i--;", Messages.UseMinusEqual)]
    [InlineData("--i;", Messages.UseMinusEqual)]
    [InlineData("for (var i = 0; i < 3; i++) { }", Messages.UsePlusEqual)]
    [InlineData("for (;;) { }", Messages.ForNeedsAllParts)]
    [InlineData("for (var i = 0; i < 2; var j = 1) { }", Messages.ForStepDeclaresVariable)]
    [InlineData("if (a = 5) { }", Messages.UseEqualEqual)]
    [InlineData("if (a) return;", "Expected '{', but found 'return'")]
    [InlineData("x = 1 < a < 3;", Messages.ChainedComparison)]
    [InlineData("x = a ? b : c ? d : e;", Messages.NestedConditional)]
    [InlineData("a + 1;", Messages.ExpressionHasNoEffect)]
    [InlineData("swap(a, 5);", Messages.InvalidTarget)]
    [InlineData("f(1) = 2;", Messages.InvalidTarget)]
    [InlineData("break;", "break can only be used inside a loop")]
    [InlineData("switch (a) { }", Messages.EmptySwitch)]
    [InlineData("switch (a) { case 1 -> { } default -> { } case 2 -> { } }", Messages.DefaultMustBeLast)]
    [InlineData("switch (a) { case 1: { } }", Messages.UseArrowInCase)]
    [InlineData("switch (a) { case 1 -> a = 2; default: a = 3; }", Messages.UseArrowInCase)]
    [InlineData("switch (a) { case 1 -> a = 2; a = 3; }", Messages.CaseNeedsBraces)]
    [InlineData("switch (a) { case 1 -> int b = 2; }", Messages.DeclarationInCase)]
    [InlineData("void x;", Messages.VoidIsOnlyAResult)]
    [InlineData("bool[] x;", Messages.UseBitSet)]
    [InlineData("bool?[] x;", Messages.UseBitSet)]
    [InlineData("function f(): void { }", Messages.NestedFunction)]
    [InlineData("x = a and b;", "Use && instead of and")]
    [InlineData("x = 1", "Expected ';', but found '}'")]
    [InlineData("print(7 // 2);\n", Messages.CommentInsteadOfDivision)]
    [InlineData("x = 7 // 2;\n", Messages.CommentInsteadOfDivision)]
    [InlineData("if (x // 2 == 1) {\n }", Messages.CommentInsteadOfDivision)]
    [InlineData("x = [7 // 2, 1];\n", Messages.CommentInsteadOfDivision)]
    [InlineData("x = 1 // the value\n", "Missing ';' at the end of this line")]
    [InlineData("x = 1\n // y = 2;\n", "Missing ';' at the end of this line")]
    [InlineData("print(7 intdiv 2);", "intdiv is a function, not an operator: write intdiv(a, b)")]
    [InlineData("print(f(1)\n print(2);", "Missing ')' at the end of this line")]
    [InlineData("if (x > 1)\n print(2);", "Missing '{' at the end of this line")]
    [InlineData("var c;", "var needs a value: write var c = ..., or use a type, for example int c;")]
    public void Explains_errors_in_statements(string statements, string expected) =>
        Assert.Equal(expected, Assert.Throws<LanguageException>(() => Parser.Parse(Moi.InMain(statements))).Message);

    [Theory]
    [InlineData("", Messages.MissingMain)]
    [InlineData("print(1);", Messages.OnlyDeclarationsAllowed)]
    [InlineData("function main(): int { }", Messages.InvalidMain)]
    [InlineData("function main(int a): void { }", Messages.InvalidMain)]
    [InlineData("function main() { }", "Write the result type of main after the parameters, for example : int or : void")]
    [InlineData("function f(x): int { }", "Expected a type, but found 'x'")]
    [InlineData("function main(): void {", "Expected '}', but found the end of the file")]
    public void Explains_errors_in_programs(string source, string expected) =>
        Assert.Equal(expected, Assert.Throws<LanguageException>(() => Parser.Parse(source)).Message);

    [Fact]
    public void Prints_the_tree()
    {
        var tree = TreePrinter.Print(Parser.Parse(Moi.InMain("int x = 1 + 2;")));
        Assert.Equal(
            """
            function main(): void
            +-- int x =
                +-- +
                    +-- 1
                    +-- 2
            """, tree.Trim(), ignoreLineEndingDifferences: true);
    }

    [Fact]
    public void A_forgotten_semicolon_is_found_where_it_is_missing()
    {
        var error = Assert.Throws<LanguageException>(() => Parser.Parse("function main(): void {\n    var x = 1 // one\n\n    print(x);\n}"));
        Assert.Equal((2, 14), (error.Line, error.Column));
    }

    // For somebody who comes from C++
    [Theory]
    [InlineData("inline function f(): int { return 1; } function main(): void { }", Messages.NoInline)]
    [InlineData("inline int f() { return 1; } function main(): void { }", Messages.NoInline)]
    [InlineData("open class A { inline function f(): int { return 1; } } function main(): void { }", Messages.NoInline)]
    [InlineData("constexpr int N = 10; function main(): void { }", Messages.UseConst)]
    [InlineData("function main(): void { constexpr int N = 10; }", Messages.UseConst)]
    [InlineData("function main(): void { constexpr auto n = 10; }", Messages.UseConst)]
    public void Words_of_cpp_are_explained(string source, string expected) =>
        Assert.Equal(expected, Assert.Throws<LanguageException>(() => Parser.Parse(source)).Message);

    [Fact]
    public void Words_of_cpp_can_be_names() => Assert.Equal("7 2", Moi.RunProgram(
        "function inline(int x): int { return x + 1; } function main(): void { var constexpr = 1; constexpr += 1; print(inline(6), constexpr); }"));
}
