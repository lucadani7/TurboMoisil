using System.Reflection;
using System.Text;
using TurboMoisil.Language;
using TurboMoisil.Runtime;
using TurboMoisil.SecondLook;

namespace TurboMoisil;

class Program
{
    // Room for deep recursion in .moi programs
    private const int StackSize = 256 * 1024 * 1024;

    static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;

        var exitCode = 0;
        var thread = new Thread(() => exitCode = Run(args), StackSize);
        thread.Start();
        thread.Join();
        return exitCode;
    }

    private static int Run(string[] args)
    {
        // Without arguments, run the bundled example. The installed program has no examples.
        var example = Path.Combine(AppContext.BaseDirectory, "Examples", "constants.moi");
        var exampleData = Path.ChangeExtension(example, ".in");
        switch (args)
        {
            case [] when File.Exists(example):
                return RunFile(example, File.Exists(exampleData) ? exampleData : null);
            case ["--version"]:
                Console.WriteLine(Messages.Version(FindVersion()));
                return 0;
            case ["--help"]:
                Console.WriteLine(Messages.CommandLine);
                return 0;
            case ["--check"]:
                using (var input = new StreamReader(Console.OpenStandardInput(), Encoding.UTF8))
                {
                    Console.WriteLine(EditorSupport.Check(input.ReadToEnd()));
                }
                return 0;
            case ["--functions"]:
                Console.WriteLine(EditorSupport.Functions());
                return 0;
            case ["--docs"]:
                Console.Write(FunctionHelp.ToMarkdown());
                return 0;
            case ["--docs", "keywords"]:
                Console.Write(Words.ToMarkdown());
                return 0;
            case [var path] when !path.StartsWith("--"):
                return RunFile(path);
            case [var path, var data] when !path.StartsWith("--"):
                return RunFile(path, data);
            default:
                Console.Error.WriteLine(Messages.CommandLine);
                return 1;
        }
    }

    // Only a release has a number. Otherwise, the commit tells how new the program is: 0.0.0+4765a41...
    private static string FindVersion()
    {
        const int commitLetters = 7;
        var version = typeof(Program).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "";
        var (number, commit) = version.Split('+') is [var first, var second] ? (first, second) : (version, "");
        if (number != "0.0.0") return number;
        return commit.Length < commitLetters ? "(built from the source code)" : $"(built from the source code, commit {commit[..commitLetters]})";
    }

    // The program can read other files later, but only from its own folder
    private static TextReader OpenData(string? path)
    {
        const int bufferSize = 1 << 16;
        if (path is not null) return new StreamReader(path, Encoding.UTF8, true, bufferSize);
        if (Console.IsInputRedirected) return new StreamReader(Console.OpenStandardInput(), Encoding.UTF8, true, bufferSize);

        // Windows gives letters like ș from the keyboard only in this encoding
        if (OperatingSystem.IsWindows()) Console.InputEncoding = Encoding.Unicode;
        return Console.In;
    }

    private static void ShowStep(string algorithm, string description) =>
        Console.WriteLine($"  {algorithm}: {description}");

    // For somebody who looks at the screen, and only when there is something new
    private static void ShowOtherValues(string path, string source, CheckedProgram program, CallNotes notes)
    {
        var shown = ShownBefore.Default;
        if (shown.Contains(path, source)) return;
        var lines = OtherValues.Find(program, notes, TimeSpan.FromSeconds(1), StackSize);
        if (lines.Count == 0 || !shown.Add(path, source, lines)) return;
        Console.WriteLine($"\n{Messages.OtherValues}");
        foreach (var line in lines) Console.WriteLine($"  {line}");
    }

    private static int RunFile(string path, string? data = null)
    {
        var source = "";
        try
        {
            source = File.ReadAllText(path);
            var errors = TypeChecker.FindProblems(source).Where(problem => !problem.IsWarning).ToList();
            foreach (var error in errors) Console.Error.WriteLine(ErrorReport.Describe(new LanguageException(error.Message, error.Line, error.Column) { Earlier = error.Earlier }, source));
            if (errors.Count > 0) return 1;

            var program = TypeChecker.Check(Parser.Parse(source));
            using var reader = OpenData(data);
            var isKeyboard = data is null && !Console.IsInputRedirected;
            var typed = new TypedData(reader);
            var input = isKeyboard ? new InputReader(typed, Ask, Keyboard.ReadKey) : new InputReader(reader);
            using var files = new ProgramFiles(Path.GetDirectoryName(Path.GetFullPath(path)));
            var notes = new CallNotes { Typed = isKeyboard ? typed : null };
            Interpreter.Run(program, Console.WriteLine, ShowStep, input, clearScreen: Keyboard.ClearScreen, files: files, notes: notes);
            if (isKeyboard && !Console.IsOutputRedirected) ShowOtherValues(path, source, program, notes);
            return 0;

            void Ask(string question)
            {
                typed.Ask(question);
                Console.Write(question);
            }
        }
        catch (LanguageException error)
        {
            Console.Error.WriteLine(ErrorReport.Describe(error, source));
            return 1;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine(error.Message);
            return 1;
        }
    }
}
