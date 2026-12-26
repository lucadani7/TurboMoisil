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
        var example = Path.Combine(AppContext.BaseDirectory, "Examples", "texts.moi");
        switch (args)
        {
            case [] when File.Exists(example):
                return RunFile(example);
            case ["--check"]:
                using (var input = new StreamReader(Console.OpenStandardInput(), Encoding.UTF8))
                {
                    Console.WriteLine(EditorSupport.Check(input.ReadToEnd()));
                }
                return 0;
            case ["--functions"]:
                Console.WriteLine(EditorSupport.Functions());
                return 0;
            case [var path] when !path.StartsWith("--"):
                return RunFile(path);
            default:
                Console.Error.WriteLine(Messages.CommandLine);
                return 1;
        }
    }

    private static void ShowStep(string algorithm, string description) =>
        Console.WriteLine($"  {algorithm}: {description}");

    private static int RunFile(string path)
    {
        try
        {
            var program = Parser.Parse(File.ReadAllText(path));
            Interpreter.Run(TypeChecker.Check(program), Console.WriteLine, ShowStep);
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
