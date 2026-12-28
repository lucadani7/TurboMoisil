using System.Text;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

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
            case [var path] when !path.StartsWith("--"):
                return RunFile(path);
            case [var path, var data] when !path.StartsWith("--"):
                return RunFile(path, data);
            default:
                Console.Error.WriteLine(Messages.CommandLine);
                return 1;
        }
    }

    // The program cannot choose files by itself: only the user gives one, in the command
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

    private static int RunFile(string path, string? data = null)
    {
        try
        {
            var program = TypeChecker.Check(Parser.Parse(File.ReadAllText(path)));
            using var reader = OpenData(data);
            var isKeyboard = data is null && !Console.IsInputRedirected;
            var input = isKeyboard ? new InputReader(reader, Console.Write, Keyboard.ReadKey) : new InputReader(reader);
            Interpreter.Run(program, Console.WriteLine, ShowStep, input, clearScreen: Keyboard.ClearScreen);
            return 0;
        }
        catch (LanguageException error)
        {
            Console.Error.WriteLine(Messages.AtPosition(error.Line, error.Column, error.Message));
            return 1;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine(error.Message);
            return 1;
        }
    }
}
