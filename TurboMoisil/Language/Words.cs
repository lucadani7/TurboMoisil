using System.Text;

namespace TurboMoisil.Language;

/// <summary>The words that mean something in the language, for the page docs/keywords.md.</summary>
public static class Words
{
    /// <summary>The third value of lukamoi.</summary>
    public const string Possible = "possible";

    /// <summary>Since is the first release with the word, or null if no release has it yet.</summary>
    public sealed record Word(string Name, string Meaning, string Example, string? Since = null);

    // Nothing in a program can have these names
    private static readonly (string Title, Word[] Words)[] ReservedByKind =
    [
        ("Variables, functions and classes",
        [
            new("var", "a variable whose type is known from its value", "var n = 5;", "0.1.0"),
            new("const", "a value that never changes", "const int MAX = 100;", "0.5.0"),
            new("function", "a function", "function f(int n): int { ... }", "0.1.0"),
            new("return", "ends a function and gives its result", "return n + 1;", "0.1.0"),
            new("void", "the result of a function that gives nothing", "function main(): void { ... }", "0.1.0"),
            new("class", "a class, always after `open` or `final`", "final class Account { ... }", "0.2.0"),
            new("swap", "exchanges two values", "swap(a, b);", "0.1.0")
        ]),
        ("Conditions and loops",
        [
            new("if", "runs a block only if a condition is true", "if (n > 0) { ... }", "0.1.0"),
            new("else", "the block for when it is false", "else { ... }", "0.1.0"),
            new("switch", "chooses by a value", "switch (n) { ... }", "0.1.0"),
            new("case", "one of the values of a `switch`", "case 1, 2 -> print(\"small\");", "0.1.0"),
            new("default", "what a `switch` does for the other values", "default -> print(\"large\");", "0.1.0"),
            new("for", "counts, or goes through some values", "for (x in v) { ... }", "0.1.0"),
            new("in", "between a variable and its values, or a question about them", "if (x in v) { ... }", "0.1.0"),
            new("while", "repeats as long as a condition is true", "while (n > 0) { ... }", "0.1.0"),
            new("do", "like `while`, but the block runs at least once", "do { ... } while (n > 0);", "0.2.0"),
            new("break", "leaves the loop", "break;", "0.1.0"),
            new("continue", "goes to the next step of the loop", "continue;", "0.1.0")
        ]),
        ("Types",
        [
            new("int", "an integer of any size", "int n = 5;", "0.1.0"),
            new("rational", "an exact fraction", "rational r = div(1, 3);", "0.1.0"),
            new("double", "an approximate number with decimals", "double d = 2.5;", "0.1.0"),
            new("complex", "an approximate complex number", "complex z = complex(1, 2);", "0.1.0"),
            new("expr", "an exact expression, like `sqrt(2)`", "expr f = x ** 2 + 1;", "0.1.0"),
            new("symbol", "an unknown, like in mathematics", "symbol x;", "0.1.0"),
            new("bool", "`true` or `false`", "bool found = false;", "0.1.0"),
            new("string", "a text", "string s = \"Ana\";", "0.1.0"),
            new("bitset", "many values that are only 0 or 1", "bitset b = bitset(100);", "0.1.0"),
            new("graph", "a graph", "graph g = graph(5);", "0.1.0"),
            new("point", "a point in the plane", "point p = point(3, 4);", "0.1.0")
        ]),
        ("Values",
        [
            new("true", "the condition holds", "bool found = true;", "0.1.0"),
            new("false", "the condition does not hold", "bool found = false;", "0.1.0"),
            new("null", "no value", "int? n = null;", "0.1.0")
        ])
    ];

    // These mean something only in some places, so a variable can also have their name
    private static readonly (string Title, Word[] Words)[] SpecialByKind =
    [
        ("Classes and the program",
        [
            new("open", "a class whose fields can be used by everyone", "open class Point3 { ... }", "0.2.0"),
            new("final", "a class whose fields can be used only by its functions", "final class Account { ... }", "0.2.0"),
            new("check", "a function of a class, which runs when an object is created", "function check(): void { ... }", "0.5.0"),
            new("toString", "a function of a class, which `print` uses", "function toString(): string { ... }", "0.5.0"),
            new("main", "the function where the program starts", "function main(): void { ... }", "0.1.0")
        ]),
        ("Nondeterministic algorithms",
        [
            new("search", "tries choices until one succeeds", "search { ... }", "0.2.0"),
            new("all", "after `search`, finds all the ways to succeed", "search all { ... }", "0.2.0"),
            new("success", "the choices are good", "success;", "0.2.0"),
            new("failure", "the choices are bad, so others are tried", "failure;", "0.2.0")
        ]),
        ("Proofs",
        [
            new("proof", "a proof by natural deduction, checked before the program runs", "proof { ... }", "0.8.0"),
            new("by", "in a line of a proof, before its rule", "[p] |- p by premise;", "0.8.0")
        ]),
        ("Types of collections, and others",
        [
            new("stack", "the last value added comes out first", "stack<int> s = stack();", "0.1.0"),
            new("queue", "the first value added comes out first", "queue<int> q = queue();", "0.1.0"),
            new("priorityQueue", "the smallest value comes out first", "priorityQueue<int> q = priorityQueue();", "0.1.0"),
            new("set", "different values, in order", "set<int> s = set();", "0.1.0"),
            new("map", "values found by a key", "map<string, int> m = map();", "0.1.0"),
            new("segmentTree", "answers about parts of a list that changes", "segmentTree<int> t = sumTree([1, 2, 3]);", "0.1.0"),
            new("fenwickTree", "sums of parts of a list that changes", "fenwickTree<int> t = fenwickTree([1, 2, 3]);", "0.1.0"),
            new("trie", "words, found by how they start", "trie t = trie([\"car\", \"card\"]);", "0.1.0"),
            new("matrix", "a matrix", "matrix m = matrix([[1, 2], [3, 4]]);", "0.1.0"),
            new("date", "a day", "date d = date(2024, 2, 29);", "0.4.0"),
            new("distribution", "a random variable: uniform, binomial, geometric, hypergeometric, Poisson, normal, exponential, or from a table", "distribution die = uniformDistribution(1, 6);", "0.7.0"),
            new("lukamoi", "like `bool`, but it can also be `possible`", "lukamoi rain = possible;", "0.7.0"),
            new("formula", "a formula of logic, whose symbols have no values yet", "formula f = p || !p;", "0.8.0")
        ]),
        ("Mathematics and logic",
        [
            new(Possible, "the third value of `lukamoi`, between `false` and `true`", "print(possible || true);", "0.7.0"),
            new("pi", "the number pi, exactly", "print(sin(pi));", "0.1.0"),
            new("e", "the base of the natural logarithm, exactly", "print(ln(e));", "0.1.0"),
            new("i", "the imaginary unit, also written `1i`", "print(i ** 2);", "0.1.0"),
            new("infinity", "for limits and integrals", "print(limit(x ** -1, x, infinity));", "0.1.0"),
            new("N", "the natural numbers", "solve(x ** 2 - 4, x, N)", "0.1.0"),
            new("Z", "the integers", "solve(x ** 2 - 4, x, Z)", "0.1.0"),
            new("Q", "the rational numbers", "solve(x ** 2 - 4, x, Q)", "0.1.0"),
            new("R", "the real numbers", "solve(x ** 2 - 4, x, R)", "0.1.0"),
            new("C", "the complex numbers", "solve(x ** 2 + 4, x, C)", "0.1.0")
        ])
    ];

    public static IEnumerable<Word> Reserved => ReservedByKind.SelectMany(kind => kind.Words);
    public static IEnumerable<Word> Special => SpecialByKind.SelectMany(kind => kind.Words);

    /// <summary>The page docs/keywords.md.</summary>
    public static string ToMarkdown()
    {
        var text = new StringBuilder("# The words of Turbo Moisil\n\n" +
            "This page is written by `moisil --docs keywords`, so do not change it by hand. The names of the functions are on [another page](functions.md).\n\n" +
            $"Each word has the first version where it is available. **{FunctionHelp.InProgress}** means that no release has it yet, so there is nothing to try. " +
            "`moisil --version` tells which version you have, and the latest one is on the page of the [releases](https://github.com/lucadani7/TurboMoisil/releases).\n\n" +
            "## Reserved words\n\nNothing in a program can have one of these names: not a variable, not a function, and not a class.\n");
        Write(text, ReservedByKind);
        text.Append("\n## Words that are special only in some places\n\n" +
            "A variable can also have one of these names, and then it comes first: after `int e = 3;`, `e` is 3 in that place. It is better to choose another name, so that nobody is confused.\n");
        Write(text, SpecialByKind);
        return text.ToString();
    }

    private static void Write(StringBuilder text, (string Title, Word[] Words)[] kinds)
    {
        foreach (var (title, words) in kinds)
        {
            text.Append($"\n### {title}\n\n| Word | What it is | Example | Since |\n|---|---|---|---|\n");
            foreach (var word in words) text.Append($"| `{word.Name}` | {word.Meaning} | `{word.Example.Replace("|", "\\|")}` | {word.Since ?? $"*{FunctionHelp.InProgress}*"} |\n");
        }
    }
}
