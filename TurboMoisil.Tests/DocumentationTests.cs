using System.Text.RegularExpressions;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Tests;

public partial class DocumentationTests
{
    private static readonly string Folder = FindFolder();

    // The tests run from a folder inside the repository
    private static string FindFolder()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            var docs = Path.Combine(folder.FullName, "docs");
            if (File.Exists(Path.Combine(docs, "functions.md"))) return docs;
        }
        throw new DirectoryNotFoundException("The folder docs was not found");
    }

    private static string Read(string page) => File.ReadAllText(Path.Combine(Folder, page)).ReplaceLineEndings("\n");

    [Fact]
    public void The_page_of_the_functions_is_up_to_date() => Assert.Equal(FunctionHelp.ToMarkdown(), Read("functions.md"));

    [Fact]
    public void Every_function_belongs_to_one_domain() => Assert.Equal(
        string.Join("\n", FunctionHelp.BuiltIn.Keys.Order(StringComparer.Ordinal)),
        string.Join("\n", FunctionHelp.Domains.SelectMany(domain => domain.Functions).Order(StringComparer.Ordinal)));

    [Fact]
    public void The_main_page_lists_every_function()
    {
        var page = Read(Path.Combine("..", "README.md"));
        foreach (var (title, functions) in FunctionHelp.Domains)
        {
            Assert.Contains($"| [{title}](docs/functions.md#", page);
            Assert.Contains($") | {string.Join(", ", functions.Select(name => $"`{name}`"))} |", page);
        }
    }

    [Fact]
    public void The_programs_of_the_guide_print_what_it_says()
    {
        var programs = ProgramWithResult().Matches(Read("README.md"));
        Assert.True(programs.Count >= 14);
        foreach (Match match in programs) Assert.Equal(match.Groups[2].Value, Run(match.Groups[1].Value));
    }

    [GeneratedRegex("```moi\n([^`]*)```\n\n```\n([^`]*)\n```")]
    private static partial Regex ProgramWithResult();

    private static string Run(string source, Func<string>? openDocumentation = null)
    {
        var output = new List<string>();
        Interpreter.Run(TypeChecker.Check(Parser.Parse(source)), output.Add,
            (algorithm, step) => output.Add($"  {algorithm}: {step}"), null, openDocumentation);
        return string.Join("\n", output);
    }

    // The tests never open a browser
    [Fact]
    public void ReadDocs_opens_the_documentation()
    {
        var times = 0;
        Assert.Equal("opened\nend", Run(Moi.InMain("readDocs(); print(\"end\");"), () => $"opened{new string('!', times++)}"));
        Assert.Equal(1, times);
    }

    [Fact]
    public void ReadDocs_explains_a_missing_connection() => Assert.Equal("no connection", Assert.Throws<LanguageException>(
        () => Run(Moi.InMain("readDocs();"), () => throw new RuntimeException("no connection"))).Message);

    [Theory]
    [InlineData("function main(): void { readDocs(5); }", Messages.ReadDocsAlone)]
    [InlineData("function main(): void { readDocs(gcd); }", Messages.ReadDocsAlone)]
    [InlineData("function main(): void { print(readDocs()); }", "readDocs does not return a value")]
    [InlineData("function main(): void { readDoc(); }", "Unknown function readDoc. Did you mean readDocs?")]
    [InlineData("open class A { function readDocs(): void { } }", "readDocs cannot be in a class, neither open nor final: write it outside, for example in main")]
    [InlineData("final class A { function f(): void { readDocs(); } }", "readDocs cannot be in a class, neither open nor final: write it outside, for example in main")]
    [InlineData("function readDocs(): void { }", "readDocs belongs to the language, so it cannot be declared again")]
    public void Explains_errors(string source, string expected) =>
        Assert.Equal(expected, Assert.Throws<LanguageException>(() => Moi.Check(source)).Message);
}
