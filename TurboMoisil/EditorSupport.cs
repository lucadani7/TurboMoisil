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

    private sealed record FunctionInfo(string Name, string Signature, string Description, string Example, string Result);

    /// <summary>The errors and warnings that can be found without running the program.</summary>
    public static string Check(string source) => JsonSerializer.Serialize(TypeChecker.FindProblems(source), Options);

    /// <summary>The built-in functions, in alphabetical order, with the texts of help.</summary>
    public static string Functions() => JsonSerializer.Serialize(
        TypeChecker.Signatures
            .Select(pair => (pair.Name, pair.Signature, Help: FunctionHelp.BuiltIn[pair.Name]))
            .Select(pair => new FunctionInfo(pair.Name, pair.Signature, pair.Help.Description, pair.Help.Example, pair.Help.Result))
            .OrderBy(function => function.Name, StringComparer.Ordinal), Options);
}
