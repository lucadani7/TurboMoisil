using TurboMoisil.Language;

namespace TurboMoisil.Tests;

public class HelpTests
{
    public static IEnumerable<object[]> Functions => FunctionHelp.BuiltIn.Keys.Where(name => name is not ("help" or "readDocs")).Select(name => new object[] { name });

    [Fact]
    public void Explains_every_function() => Assert.Equal(
        string.Join("\n", TypeChecker.Signatures.Select(function => function.Name).Order(StringComparer.Ordinal)),
        string.Join("\n", FunctionHelp.BuiltIn.Keys.Order(StringComparer.Ordinal)));

    [Theory]
    [MemberData(nameof(Functions))]
    public void Shows_correct_examples(string name)
    {
        var entry = FunctionHelp.BuiltIn[name];
        var source = entry.Example.Contains("function main") ? entry.Example : Moi.InMain($"\n{entry.Example}\n");
        var output = new List<string>();
        using var folder = new TemporaryFolder();
        Runtime.Interpreter.Run(TypeChecker.Check(Parser.Parse(source)), output.Add,
            (algorithm, step) => output.Add($"  {algorithm}: {step}"), new Runtime.InputReader(new StringReader(entry.Data ?? "")), files: folder.Files);
        Assert.Equal(entry.Result.ReplaceLineEndings("\n"), string.Join("\n", output));
        Assert.Contains($"{name}(", entry.Example);
    }

    [Fact]
    public void Shows_a_function() => Assert.Equal(
        "gcd(int a, int b): int\nThe greatest common divisor of two integers, by Euclid's algorithm.\nExample:\n    print(gcd(48, 18));\nResult:\n    6",
        Moi.Run("help(gcd);"));

    [Fact]
    public void Shows_the_functions_and_classes_of_the_program() => Assert.Equal(
        "f(int[] v, string s): bool\nA function of this program.\nItem(int size): Item\nCreates an object of this final class.\nIf some values are wrong, like a negative balance, write a function check(): void in the class, and it will refuse them.",
        Moi.RunProgram("function f(int[] v, string s): bool { return true; } final class Item { int size; } function main(): void { help(f); help(Item); }"));

    [Fact]
    public void Can_explain_itself_and_the_types() =>
        Assert.StartsWith("help(function): void", Moi.Run("help(help); help(int); var help = 5; print(help);"));

    [Theory]
    [InlineData("help();", Messages.HelpNeedsName)]
    [InlineData("help(\"gcd\");", Messages.HelpNeedsName)]
    [InlineData("help(5);", Messages.HelpNeedsName)]
    [InlineData("help(gcd, lcm);", Messages.HelpNeedsName)]
    [InlineData("help(gcd(4, 6));", Messages.HelpNeedsName)]
    [InlineData("help(abracadabra);", "Unknown function abracadabra")]
    [InlineData("help(while);", "Unknown function while")]
    [InlineData("help(toBaze);", "Unknown function toBaze. Did you mean toBase?")]
    [InlineData("help(quicksort);", "Unknown function quicksort. Did you mean quickSort?")]
    [InlineData("help(strpos);", "Unknown function strpos. In Turbo Moisil, use indexOf")]
    [InlineData("print(strlen(\"abc\"));", "Unknown function strlen. In Turbo Moisil, use len")]
    [InlineData("print(pow(2, 3));", "Unknown function pow. In Turbo Moisil, use the operator **")]
    [InlineData("print(\"abc\".length());", "Unknown function length. In Turbo Moisil, use len")]
    [InlineData("int[] v = [1]; print(v.length);", "Unknown function length. In Turbo Moisil, use len")]
    [InlineData("int[] v = [1]; v.push(2);", "push does not work on a list. In Turbo Moisil, use append")]
    [InlineData("int[] v = [1]; push(v, 2);", "push does not work on a list. In Turbo Moisil, use append")]
    [InlineData("int[] v = [1]; print(pop(v));", "pop does not work on a list. In Turbo Moisil, use removeAt(v, len(v) - 1)")]
    [InlineData("int[] v = [1]; v.append(2);", "append is not part of the value: write append(...), with the value between parentheses")]
    [InlineData("help(gdc);", "Unknown function gdc. Did you mean gcd?")]
    [InlineData("print(help(gcd));", "help does not return a value")]
    // The same question for a call
    [InlineData("quikSort([2, 1]);", "Unknown function quikSort. Did you mean quickSort?")]
    [InlineData("print(isPrim(7));", "Unknown function isPrim. Did you mean isPrime?")]
    public void Explains_errors(string statements, string expected) =>
        Assert.Equal(expected, Assert.Throws<LanguageException>(() => Moi.Run(statements)).Message);

    [Theory]
    [InlineData("open class A { function help(): void { } }", "help cannot be in a class, neither open nor final: write it outside, for example in main")]
    [InlineData("final class A { function f(): void { help(gcd); } }", "help cannot be in a class, neither open nor final: write it outside, for example in main")]
    [InlineData("function help(): void { }", "help belongs to the language, so it cannot be declared again")]
    public void Cannot_be_in_a_class(string source, string expected) =>
        Assert.Equal(expected, Assert.Throws<LanguageException>(() => Moi.Check(source + " function main(): void { }")).Message);

    [Theory]
    [InlineData("averge", "average")]
    [InlineData("mni", "min")]
    [InlineData("xyz", "")]
    [InlineData("minn", "min, minA")]
    public void Finds_similar_names(string name, string expected) =>
        Assert.Equal(expected, string.Join(", ", SimilarNames.Find(name, ["average", "min", "minA", "matrix"])));

    // Nobody has to use the built-in functions: each can be written again, except the names of types and what belongs to the language
    [Fact]
    public void Built_in_functions_can_be_written_again()
    {
        string[] reserved = ["help", "readDocs", "int", "rational", "double", "complex", "expr", "bitset", "graph", "point"];
        foreach (var (name, _) in TypeChecker.Signatures.Where(function => !reserved.Contains(function.Name)))
        {
            Moi.Check($"function {name}(bool a, bool b): bool {{ return a && b; }} function main(): void {{ bool c = {name}(true, false); }}");
        }
    }

    [Fact]
    public void Names_from_other_languages_lead_to_existing_functions()
    {
        var functions = TypeChecker.Signatures.Select(function => function.Name).ToHashSet();
        var wrong = OtherNames.All.Where(name => functions.Contains(name) || !IsPossible(OtherNames.Find(name)!.Split(' ', '(', ',')[0]));
        Assert.Equal("", string.Join(" ", wrong));

        bool IsPossible(string firstWord) => firstWord is "the" or "a" or "+" || functions.Contains(firstWord);
    }

    [Theory]
    [InlineData("function finds(int n): int { return n; } function main(): void { print(find(1)); }", "Unknown function find. Did you mean finds?")]
    [InlineData("function strlen(string s): int { return 7; } function main(): void { assert(strlen(\"\") == 7); foo(); }", "Unknown function foo")]
    public void Functions_of_the_program_come_before_other_languages(string source, string expected) =>
        Assert.Equal(expected, Assert.Throws<LanguageException>(() => Moi.Check(source)).Message);

    [Fact]
    public void Knows_versions_only_of_functions_that_exist() =>
        Assert.Equal("", string.Join(" ", FunctionHelp.WithVersions.Except(TypeChecker.Signatures.Select(function => function.Name))));
}
