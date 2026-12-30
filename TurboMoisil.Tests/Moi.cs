using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Tests;

/// <summary>Shortcuts for running .moi code in tests.</summary>
internal static class Moi
{
    /// <summary>Puts statements inside main.</summary>
    public static string InMain(string statements) => $"function main(): void {{ {statements} }}";

    /// <summary>Runs statements and returns everything printed, one line per print.</summary>
    public static string Run(string statements, string data = "") => RunProgram(InMain(statements), data);

    public static string RunProgram(string source, string data = "")
    {
        var output = new List<string>();
        var program = TypeChecker.Check(Parser.Parse(source));
        using var folder = new TemporaryFolder();
        Interpreter.Run(program, output.Add, (_, _) => { }, new InputReader(new StringReader(data)), files: folder.Files);
        return string.Join("\n", output);
    }

    /// <summary>Runs statements and returns only the steps of the algorithms.</summary>
    public static string Steps(string statements)
    {
        var steps = new List<string>();
        var program = TypeChecker.Check(Parser.Parse(InMain("showSteps(); " + statements)));
        Interpreter.Run(program, _ => { }, (algorithm, description) => steps.Add($"{algorithm}: {description}"));
        return string.Join("\n", steps);
    }

    /// <summary>The value of one expression, as printed.</summary>
    public static string Eval(string expression) => Run($"print({expression});");

    public static void Check(string source) => TypeChecker.Check(Parser.Parse(source));

    /// <summary>A list as written in .moi code.</summary>
    public static string List<T>(IEnumerable<T> items) => $"[{string.Join(", ", items)}]";
}
