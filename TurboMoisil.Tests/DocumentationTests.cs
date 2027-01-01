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
    public void The_page_about_logic_has_every_rule()
    {
        var page = Read("logic.md");
        Assert.Equal("", string.Join(", ", Logic.NaturalDeduction.RuleNames.Where(rule => !page.Contains($"| `{rule}` |"))));
    }

    [Fact]
    public void The_page_of_the_functions_is_up_to_date() => Assert.Equal(FunctionHelp.ToMarkdown(), Read("functions.md"));

    [Fact]
    public void The_page_of_the_words_is_up_to_date() => Assert.Equal(Words.ToMarkdown(), Read("keywords.md"));

    [Fact]
    public void The_page_of_the_words_has_all_the_reserved_ones() => Assert.Equal(
        string.Join("\n", Lexer.ReservedWords.Order(StringComparer.Ordinal)),
        string.Join("\n", Words.Reserved.Select(word => word.Name).Order(StringComparer.Ordinal)));

    [Fact]
    public void Only_the_reserved_words_cannot_be_names()
    {
        foreach (var word in Words.Special) Assert.Equal("3", Moi.Run($"int {word.Name} = 3; print({word.Name});"));
        foreach (var word in Words.Reserved)
        {
            Assert.Equal($"Expected a name, but found '{word.Name}'", Assert.Throws<LanguageException>(() => Moi.Run($"int {word.Name} = 3;")).Message);
        }
    }

    [Fact]
    public void Every_function_belongs_to_one_domain() => Assert.Equal(
        string.Join("\n", FunctionHelp.BuiltIn.Keys.Order(StringComparer.Ordinal)),
        string.Join("\n", FunctionHelp.Domains.SelectMany(domain => domain.Functions).Order(StringComparer.Ordinal)));

    [Fact]
    public void The_main_page_lists_every_domain()
    {
        var page = Read(Path.Combine("..", "README.md"));
        foreach (var (title, _) in FunctionHelp.Domains) Assert.Contains($"[{title}](docs/functions.md#", page);
    }

    [Theory]
    [InlineData("README.md", 14)]
    [InlineData("comparisons.md", 1)]
    [InlineData("lukamoi.md", 4)]
    [InlineData("logic.md", 14)]
    [InlineData("steps.md", 13)]
    [InlineData("../README.md", 4)]
    public void The_programs_of_the_documentation_print_what_it_says(string page, int least)
    {
        var programs = ProgramWithResult().Matches(Read(page));
        Assert.True(programs.Count >= least);
        foreach (Match match in programs) Assert.Equal(match.Groups[2].Value, Run(match.Groups[1].Value));
    }

    // A link inside the documentation leads to a page and to a title that exist
    [Theory]
    [InlineData("README.md")]
    [InlineData("comparisons.md")]
    [InlineData("installing.md")]
    [InlineData("history.md")]
    [InlineData("lukamoi.md")]
    [InlineData("logic.md")]
    [InlineData("steps.md")]
    [InlineData("../CONTRIBUTING.md")]
    [InlineData("../README.md")]
    public void Links_lead_somewhere(string page)
    {
        var folder = Path.GetDirectoryName(Path.Combine(Folder, page))!;
        var wrong = Link().Matches(Read(page)).Select(match => match.Groups[1].Value)
            .Where(link => !link.StartsWith("http") && !Exists(folder, page, link));
        Assert.Equal("", string.Join(" ", wrong));
    }

    private static bool Exists(string folder, string page, string link)
    {
        var parts = link.Split('#');
        var target = parts[0] == "" ? Path.Combine(Folder, page) : Path.Combine(folder, parts[0]);
        if (parts.Length == 1) return File.Exists(target) || Directory.Exists(target);
        return File.Exists(target) && Title().Matches(File.ReadAllText(target).ReplaceLineEndings("\n")).Any(title => AnchorOf(title.Groups[1].Value) == parts[1]);
    }

    // The way GitHub makes a link from a title
    private static string AnchorOf(string title) =>
        string.Concat(title.ToLowerInvariant().Where(letter => char.IsLetterOrDigit(letter) || letter is ' ' or '-' or '_').Select(letter => letter == ' ' ? '-' : letter));

    [GeneratedRegex(@"\]\(([^)\s]+)\)")]
    private static partial Regex Link();

    [GeneratedRegex("^#+ (.+)$", RegexOptions.Multiline)]
    private static partial Regex Title();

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
