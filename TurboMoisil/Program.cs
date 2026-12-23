using TurboMoisil.Language;

namespace TurboMoisil;

class Program
{
    static int Main(string[] args)
    {
        // Without arguments, run the bundled example
        var path = args.Length > 0 ? args[0] : Path.Combine(AppContext.BaseDirectory, "Examples", "expressions.moi");

        try
        {
            var source = File.ReadAllText(path);

            // Temporary: show the syntax trees until the interpreter exists
            foreach (var expression in Parser.Parse(source))
            {
                Console.WriteLine(TreePrinter.Print(expression));
            }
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
