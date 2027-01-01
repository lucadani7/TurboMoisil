using System.Text;

namespace TurboMoisil.Language;

/// <summary>What help(gcd) shows: the signature of a function, what it does, and an example with its result.</summary>
public static partial class FunctionHelp
{
    /// <summary>Data is what the example reads, or null.</summary>
    public sealed record Entry(string Description, string Example, string Result, string? Data = null);

    public static IReadOnlyDictionary<string, Entry> BuiltIn => Entries;

    /// <summary>The checker has already made sure that the function exists. Those of the program come first.</summary>
    public static string For(string name, ProgramNode program)
    {
        if (program.Functions.FirstOrDefault(function => function.Name == name) is { } own)
        {
            return $"{name}({Describe(own.Parameters)}): {own.ResultType}\n{own.Summary ?? "A function of this program."}";
        }
        if (program.Classes.FirstOrDefault(type => type.Name == name) is { } made)
        {
            var rule = made.Check is not null
                ? "\nThen check() makes sure that its values are correct."
                : made.IsOpen ? "" : "\nIf some values are wrong, like a negative balance, write a function check(): void in the class, and it will refuse them.";
            var optional = made.Fields.Where(field => field.Default is not null).Select(field => field.Name).ToList();
            var defaults = optional.Count == 0 ? "" : $"\nThese can be missing, because the class gives them a value: {string.Join(", ", optional)}.";
            var summary = made.Summary is null ? "" : $"\n{made.Summary}";
            return $"{name}({Describe(made.Fields)}): {name}{summary}\nCreates an object of this {(made.IsOpen ? "open" : "final")} class.{defaults}{rule}";
        }

        var signature = TypeChecker.Signatures.First(function => function.Name == name).Signature;
        var entry = Entries[name];
        var data = entry.Data is null ? "" : $"\nData:\n{Indent(entry.Data)}";
        return $"{signature}\n{entry.Description}\nExample:\n{Indent(entry.Example)}{data}\nResult:\n{Indent(entry.Result)}";
    }

    /// <summary>The page docs/functions.md, with every built-in function.</summary>
    public static string ToMarkdown()
    {
        var signatures = TypeChecker.Signatures.ToDictionary(function => function.Name, function => function.Signature);
        var text = new StringBuilder("# The functions of Turbo Moisil\n\nThis page is written by `moisil --docs` from the texts of `help`, so do not change it by hand. The examples are checked by the tests.\n\nEach function has the first version where it is available. **Work in progress...** means that no release has it yet, so there is nothing to try. `moisil --version` tells which version you have, and the latest one is on the page of the [releases](https://github.com/lucadani7/TurboMoisil/releases).\n");
        foreach (var (title, functions) in Domains) text.Append($"\n- **{title}**: {string.Join(", ", functions.Select(name => $"[`{name}`](#{name.ToLowerInvariant()})"))}");
        text.Append('\n');
        foreach (var (title, functions) in Domains)
        {
            text.Append($"\n## {title}\n");
            foreach (var name in functions)
            {
                var entry = Entries[name];
                text.Append($"\n### {name}\n\n`{signatures[name]}`\n\n*{VersionOf(name)}*\n\n{entry.Description}\n\n{Block("moi", entry.Example)}");
                if (entry.Data is not null) text.Append($"\nWith the data:\n\n{Block("", entry.Data)}");
                text.Append($"\n{Block("", entry.Result)}");
            }
        }
        return text.ToString();
    }

    private static string Block(string language, string text) => $"```{language}\n{text.ReplaceLineEndings("\n")}\n```\n";

    private static string Describe(IEnumerable<ParameterNode> parameters) =>
        string.Join(", ", parameters.Select(parameter => $"{parameter.Type} {parameter.Name}"));

    private static string Indent(string text) => string.Join("\n", text.ReplaceLineEndings("\n").Split('\n').Select(line => line == "" ? "" : "    " + line));
}
