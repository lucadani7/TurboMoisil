using System.Text.Encodings.Web;
using System.Text.Json;
using TurboMoisil.Language;

namespace TurboMoisil;

/// <summary>What an editor needs to know about a program, written as JSON.</summary>
public static class EditorSupport
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping // keep ș and < readable
    };

    private sealed record Problem(int Line, int Column, string Message);

    private sealed record FunctionInfo(string Name, string Signature);

    /// <summary>The errors that can be found without running the program: none or one, because checking stops at the first.</summary>
    public static string Check(string source)
    {
        var problems = new List<Problem>();
        try
        {
            TypeChecker.Check(Parser.Parse(source));
        }
        catch (LanguageException error)
        {
            problems.Add(new Problem(error.Line, error.Column, error.Message));
        }
        return JsonSerializer.Serialize(problems, Options);
    }

    /// <summary>The built-in functions, in alphabetical order.</summary>
    public static string Functions() => JsonSerializer.Serialize(
        TypeChecker.Signatures
            .Select(pair => new FunctionInfo(pair.Name, pair.Signature))
            .OrderBy(function => function.Name, StringComparer.Ordinal), Options);
}
