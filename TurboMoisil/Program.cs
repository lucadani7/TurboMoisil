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
        // Without arguments, run the bundled example
        var path = args.Length > 0 ? args[0] : Path.Combine(AppContext.BaseDirectory, "Examples", "trigonometry.moi");
        Console.OutputEncoding = Encoding.UTF8;

        var exitCode = 0;
        var thread = new Thread(() => exitCode = RunFile(path), StackSize);
        thread.Start();
        thread.Join();
        return exitCode;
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
