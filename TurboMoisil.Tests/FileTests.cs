using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Tests;

public class FileTests
{
    // Runs statements in a folder with these files
    private static string Run(TemporaryFolder folder, string statements, string data = "")
    {
        var output = new List<string>();
        using var files = new ProgramFiles(folder.Path);
        Interpreter.Run(TypeChecker.Check(Parser.Parse(Moi.InMain(statements))), output.Add, (_, _) => { }, new InputReader(new StringReader(data)), files: files);
        return string.Join("\n", output);
    }

    private static TemporaryFolder FolderWith(string name, string text)
    {
        var folder = new TemporaryFolder();
        Directory.CreateDirectory(folder.Path);
        File.WriteAllText(Path.Combine(folder.Path, name), text);
        return folder;
    }

    private static string Fail(TemporaryFolder folder, string statements) =>
        Assert.Throws<LanguageException>(() => Run(folder, statements)).Message.Replace(folder.Path, "FOLDER");

    [Fact]
    public void Reads_and_writes()
    {
        using var folder = FolderWith("bac.txt", "3\n10 20\n30\n");
        Assert.Equal("", Run(folder, "readFrom(\"bac.txt\"); int n = readInt(\"n = \"); printTo(\"bac.out\", \"sum\", sum(readInts(n))); printTo(\"bac.out\");"));
        Assert.Equal("sum 60\n\n", File.ReadAllText(Path.Combine(folder.Path, "bac.out")));
    }

    [Fact]
    public void Starts_the_file_again_each_time_the_program_runs()
    {
        using var folder = FolderWith("n.txt", "1");
        const string program = "readFrom(\"n.txt\"); printTo(\"n.out\", readInt()); printTo(\"n.out\", \"end\");";
        Run(folder, program);
        File.WriteAllText(Path.Combine(folder.Path, "n.txt"), "2");
        Run(folder, program);
        Assert.Equal("2\nend\n", File.ReadAllText(Path.Combine(folder.Path, "n.out")));
    }

    [Theory]
    [InlineData("readFrom(\"a.txt\"); print(readInt()); readFrom(); print(readInt());", "5\n7")]
    [InlineData("readFrom(\"a.txt\"); print(readInt()); readFrom(\"a.txt\"); print(readInt());", "5\n5")]
    [InlineData("print(readLines(\"a.txt\"));", "[\"5\", \"\", \"6 ș\"]")]
    [InlineData("print(fileExists(\"a.txt\"), fileExists(\"b.txt\"));", "true false")]
    // A file can be read while it is written, and then it goes on
    [InlineData("printTo(\"b.txt\", 1); print(readLines(\"b.txt\")); printTo(\"b.txt\", 2); print(readLines(\"b.txt\"));", "[\"1\"]\n[\"1\", \"2\"]")]
    // What was already read does not change
    [InlineData("readFrom(\"a.txt\"); int n = readInt(); printTo(\"a.txt\", n + 1); print(readInt()); print(readLines(\"a.txt\"));", null)]
    [InlineData("printTo(\"x/y/c.txt\", 1); print(readLines(\"x\\\\y\\\\c.txt\"));", "[\"1\"]")]
    public void Uses_files(string statements, string? expected)
    {
        using var folder = FolderWith("a.txt", expected is null ? "5\n8\n" : "5\r\n\r\n6 ș");
        Assert.Equal(expected ?? "8\n[\"6\"]", Run(folder, statements, "7"));
    }

    [Fact]
    public void Writes_what_was_printed_before_an_error()
    {
        using var folder = FolderWith("a.txt", "");
        Fail(folder, "printTo(\"b.txt\", 1); int[] v = []; print(v[0]);");
        Assert.Equal("1\n", File.ReadAllText(Path.Combine(folder.Path, "b.txt")));
    }

    [Theory]
    [InlineData("readFrom(\"b.txt\");", "There is no file b.txt in the folder FOLDER. Did you mean a.txt?")]
    [InlineData("readFrom(\"a\");", "There is no file a in the folder FOLDER. Did you mean a.txt?")]
    [InlineData("readLines(\"missing.csv\");", "There is no file missing.csv in the folder FOLDER")]
    [InlineData("readFrom(\"a.txt\"); print(readInt());", "a.txt has \"five\" at line 1, column 1, but the program needs an integer")]
    [InlineData("readFrom(\"a.txt\"); print(readWord(), readWord());", "a.txt ended, but the program needs a word")]
    [InlineData("readFrom(\"\");", Messages.EmptyFileName)]
    [InlineData("search { readFrom(\"a.txt\"); success; }", Messages.NoReadingInSearch)]
    public void Explains_errors(string statements, string expected)
    {
        using var folder = FolderWith("a.txt", "five");
        Assert.Equal(expected, Fail(folder, statements));
    }

    [Fact]
    public void Writes_in_a_file_with_two_names()
    {
        using var folder = FolderWith("a.txt", "");
        Run(folder, "printTo(\"x/b.txt\", 1); printTo(\"x\\\\b.txt\", 2); print(readLines(\"x/b.txt\")); printTo(\"x\\\\b.txt\", 3);");
        Assert.Equal("1\n2\n3\n", File.ReadAllText(Path.Combine(folder.Path, "x", "b.txt")));
    }

    [Fact]
    public void Saves_while_the_program_still_runs()
    {
        using var folder = FolderWith("a.txt", "");
        using var files = new ProgramFiles(folder.Path);
        files.Write("b.txt", "1");
        var path = Path.Combine(folder.Path, "b.txt");
        for (var i = 0; i < 100 && Length() == 0; i++) Thread.Sleep(100);
        Assert.Equal(2, Length());

        long Length() => new FileInfo(path).Length;
    }

    [Theory]
    [InlineData("../a.txt")]
    [InlineData("x/../../a.txt")]
    [InlineData("/etc/passwd")]
    [InlineData("C:/a.txt")]
    [InlineData("..\\\\a.txt")]
    public void Stays_in_the_folder_of_the_program(string name)
    {
        using var folder = FolderWith("a.txt", "1");
        var written = name.Replace("\\\\", "\\");
        foreach (var use in new[] { "readFrom(\"{0}\");", "readLines(\"{0}\");", "print(fileExists(\"{0}\"));", "printTo(\"{0}\", 1);" })
        {
            Assert.Equal(Messages.OutsideFolder(written), Fail(folder, use.Replace("{0}", name)));
        }
    }

    [Theory]
    [InlineData("program.moi")]
    [InlineData("run.sh")]
    [InlineData("run.bat")]
    [InlineData("package.json")]
    [InlineData("name")]
    public void Writes_only_data(string name)
    {
        using var folder = FolderWith("a.txt", "1");
        Assert.StartsWith($"printTo writes only data, and not {name}.", Fail(folder, $"printTo(\"{name}\", 1);"));
        Assert.Equal(Messages.HiddenFile(".vscode/tasks.txt"), Fail(folder, "printTo(\".vscode/tasks.txt\", 1);"));
    }

    [Fact]
    public void Reads_only_texts()
    {
        using var folder = FolderWith("a.txt", "1");
        File.WriteAllBytes(Path.Combine(folder.Path, "b.png"), [137, 80, 78, 71, 0, 1]);
        File.WriteAllBytes(Path.Combine(folder.Path, "c.txt"), [65, 0, 66]);
        Assert.Equal(Messages.NotTextFile("b.png"), Fail(folder, "readFrom(\"b.png\");"));
        Assert.Equal(Messages.NotTextFile("c.txt"), Fail(folder, "readFrom(\"c.txt\");"));
    }

    [Fact]
    public void A_program_without_a_folder_has_no_files() => Assert.Equal(Messages.NoProgramFolder, Assert.Throws<LanguageException>(
        () => Interpreter.Run(TypeChecker.Check(Parser.Parse(Moi.InMain("readFrom(\"a.txt\");"))), _ => { }, (_, _) => { })).Message);
}
