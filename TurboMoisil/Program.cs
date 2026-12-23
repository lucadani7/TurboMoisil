using TurboMoisil.Language;

namespace TurboMoisil;

class Program
{
    static int Main(string[] args)
    {
        // Without arguments, run the bundled example
        var path = args.Length > 0 ? args[0] : Path.Combine(AppContext.BaseDirectory, "Examples", "quicksort.moi");

        try
        {
            var source = File.ReadAllText(path);

            // Temporary: show the tokens until the parser exists
            foreach (var token in Lexer.Tokenize(source))
            {
                Console.WriteLine($"{token.Line,4}:{token.Column,-4} {token.Type,-20} {token.Text}");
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
