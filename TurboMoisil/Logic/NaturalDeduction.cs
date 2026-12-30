using TurboMoisil.Language;
using static TurboMoisil.Logic.Proposition;

namespace TurboMoisil.Logic;

/// <summary>
/// Checks proofs by natural deduction. A line of a proof is a sequent, "from these premises follows this conclusion",
/// with the rule that gives it and the earlier lines that the rule uses. The premises are a set, so their order does not matter.
/// </summary>
public static class NaturalDeduction
{
    /// <summary>The numbers of the lines start from 1, as on paper.</summary>
    public sealed record Line(IReadOnlyList<Proposition> Premises, Proposition Conclusion, string Rule, IReadOnlyList<int> Uses);

    // Whether a line follows from others. With isStrict = false, the premises are not compared.
    private delegate bool Fit(Line line, Line[] from, bool isStrict);

    /// <summary>The meaning is for messages: G stands for any premises, and "G, a" for these and a.</summary>
    private sealed record Rule(int Count, string Meaning, Fit Fits);

    private static readonly Dictionary<string, Rule> Rules = new()
    {
        ["premise"] = new(0, "it gives G |- a, if a is one of the premises", (line, _, _) => Contains(line.Premises, line.Conclusion)),
        ["extend"] = new(1, "from G |- a, it gives G, b |- a", (line, from, isStrict) =>
            Same(line.Conclusion, from[0].Conclusion) && (!isStrict || from[0].Premises.All(premise => Contains(line.Premises, premise)))),

        ["andI"] = new(2, "from G |- a and G |- b, it gives G |- a && b", (line, from, isStrict) =>
            line.Conclusion is Pair { Kind: Connective.And } and && Same(and.Left, from[0].Conclusion) && Same(and.Right, from[1].Conclusion) && Keeps(line, from, isStrict)),
        ["andE1"] = new(1, "from G |- a && b, it gives G |- a", (line, from, isStrict) =>
            from[0].Conclusion is Pair { Kind: Connective.And } and && Same(line.Conclusion, and.Left) && Keeps(line, from, isStrict)),
        ["andE2"] = new(1, "from G |- a && b, it gives G |- b", (line, from, isStrict) =>
            from[0].Conclusion is Pair { Kind: Connective.And } and && Same(line.Conclusion, and.Right) && Keeps(line, from, isStrict)),

        ["orI1"] = new(1, "from G |- a, it gives G |- a || b", (line, from, isStrict) =>
            line.Conclusion is Pair { Kind: Connective.Or } or && Same(or.Left, from[0].Conclusion) && Keeps(line, from, isStrict)),
        ["orI2"] = new(1, "from G |- b, it gives G |- a || b", (line, from, isStrict) =>
            line.Conclusion is Pair { Kind: Connective.Or } or && Same(or.Right, from[0].Conclusion) && Keeps(line, from, isStrict)),
        ["orE"] = new(3, "from G |- a || b, then G, a |- c, and then G, b |- c, it gives G |- c", (line, from, isStrict) =>
            from[0].Conclusion is Pair { Kind: Connective.Or } or && Same(line.Conclusion, from[1].Conclusion) && Same(line.Conclusion, from[2].Conclusion)
            && Keeps(line, [from[0]], isStrict) && Adds(line, or.Left, from[1], isStrict) && Adds(line, or.Right, from[2], isStrict)),

        ["impliesI"] = new(1, "from G, a |- b, it gives G |- implies(a, b)", (line, from, isStrict) =>
            line.Conclusion is Pair { Kind: Connective.Implies } implies && Same(implies.Right, from[0].Conclusion) && Adds(line, implies.Left, from[0], isStrict)),
        ["impliesE"] = new(2, "from G |- implies(a, b) and G |- a, it gives G |- b", (line, from, isStrict) =>
            from[0].Conclusion is Pair { Kind: Connective.Implies } implies && Same(implies.Left, from[1].Conclusion) && Same(implies.Right, line.Conclusion) && Keeps(line, from, isStrict)),

        ["notI"] = new(1, "from G, a |- false, it gives G |- !a", (line, from, isStrict) =>
            line.Conclusion is Not not && IsFalse(from[0].Conclusion) && Adds(line, not.Operand, from[0], isStrict)),
        ["notE"] = new(2, "from G |- a and G |- !a, it gives G |- false", (line, from, isStrict) =>
            IsFalse(line.Conclusion) && from[1].Conclusion is Not not && Same(not.Operand, from[0].Conclusion) && Keeps(line, from, isStrict)),
        ["falseE"] = new(1, "from G |- false, it gives G |- a, for any a", (line, from, isStrict) => IsFalse(from[0].Conclusion) && Keeps(line, from, isStrict)),
        ["notNotE"] = new(1, "from G |- !!a, it gives G |- a", (line, from, isStrict) =>
            from[0].Conclusion is Not { Operand: Not not } && Same(not.Operand, line.Conclusion) && Keeps(line, from, isStrict)),

        // These can be proved from the others
        ["notNotI"] = new(1, "from G |- a, it gives G |- !!a", (line, from, isStrict) =>
            line.Conclusion is Not { Operand: Not not } && Same(not.Operand, from[0].Conclusion) && Keeps(line, from, isStrict)),
        ["excludedMiddle"] = new(0, "it gives G |- a || !a, for any a", (line, _, _) =>
            line.Conclusion is Pair { Kind: Connective.Or, Right: Not not } or && Same(or.Left, not.Operand)),
        ["contradiction"] = new(1, "from G, !a |- false, it gives G |- a", (line, from, isStrict) =>
            IsFalse(from[0].Conclusion) && Adds(line, new Not(line.Conclusion), from[0], isStrict)),
        ["modusTollens"] = new(2, "from G |- implies(a, b) and G |- !b, it gives G |- !a", (line, from, isStrict) =>
            from[0].Conclusion is Pair { Kind: Connective.Implies } implies && from[1].Conclusion is Not notRight && line.Conclusion is Not notLeft
            && Same(implies.Right, notRight.Operand) && Same(implies.Left, notLeft.Operand) && Keeps(line, from, isStrict))
    };

    public static IEnumerable<string> RuleNames => Rules.Keys;

    /// <summary>Whether a line says exactly this. The order of the premises does not matter.</summary>
    public static bool IsSequent(Line line, IReadOnlyList<Proposition> premises, Proposition conclusion) => Same(line.Conclusion, conclusion) && SameSet(line.Premises, premises);

    /// <summary>Whether the rule of a line gives it from some other lines.</summary>
    public static bool Follows(Line line, Line[] from) => Rules.TryGetValue(line.Rule, out var rule) && rule.Count == from.Length && rule.Fits(line, from, true);

    /// <summary>Why a line does not follow from those before it, or null if it does. The lines are counted from 1 only in what the user sees.</summary>
    public static string? MistakeAt(IReadOnlyList<Line> lines, int place)
    {
        var line = lines[place];
        if (!Rules.TryGetValue(line.Rule, out var rule)) return Messages.UnknownRule(line.Rule, SimilarNames.Find(line.Rule, [.. Rules.Keys]));
        foreach (var number in line.Uses)
        {
            if (number < 1 || number > place) return Messages.LineNotBefore(number, place + 1);
        }
        if (line.Uses.Count != rule.Count) return Messages.RuleNeedsLines(line.Rule, rule.Count, rule.Meaning);

        Line[] from = [.. line.Uses.Select(number => lines[number - 1])];
        return Follows(line, from) ? null : Messages.RuleDoesNotFit(line.Rule, rule.Meaning, Advice(line, rule, from));
    }

    // What is probably wrong, from the smallest mistake to the largest
    private static string Advice(Line line, Rule rule, Line[] from)
    {
        var orders = Orders(line.Uses.Count).ToList();
        foreach (var order in orders.Skip(1))
        {
            if (rule.Fits(line, Take(from, order), true)) return Messages.RuleInOtherOrder(Write(line.Rule, line, order));
        }
        if (rule.Fits(line, from, false)) return Messages.RuleOtherPremises;

        foreach (var (name, other) in Rules)
        {
            if (other.Count != from.Length) continue;
            if (orders.Find(order => other.Fits(line, Take(from, order), true)) is { } order) return Messages.OtherRuleFits(Write(name, line, order));
        }

        var counterexample = PropositionalLogic.Counterexample(line.Premises, line.Conclusion);
        return counterexample is null ? Messages.LineIsTrueAnyway : Messages.LineIsFalse(Algorithms.Steps.Assignment(counterexample));
    }

    private static Line[] Take(Line[] from, int[] order) => [.. order.Select(index => from[index])];

    private static string Write(string rule, Line line, int[] order) =>
        order.Length == 0 ? rule : $"{rule}({string.Join(", ", order.Select(index => line.Uses[index]))})";

    // The first one is the order that was written
    private static IEnumerable<int[]> Orders(int count) => count switch
    {
        0 => [[]],
        1 => [[0]],
        2 => [[0, 1], [1, 0]],
        _ => [[0, 1, 2], [0, 2, 1], [1, 0, 2], [1, 2, 0], [2, 0, 1], [2, 1, 0]]
    };

    // ---------- Comparing ----------

    private static bool Same(Proposition a, Proposition b) => a.IsWrittenLike(b);
    private static bool IsFalse(Proposition formula) => formula is Constant { Value: false };
    private static bool Contains(IReadOnlyList<Proposition> premises, Proposition formula) => premises.Any(premise => Same(premise, formula));

    private static bool SameSet(IReadOnlyList<Proposition> a, IReadOnlyList<Proposition> b) =>
        a.All(formula => Contains(b, formula)) && b.All(formula => Contains(a, formula));

    // All the lines have the same premises
    private static bool Keeps(Line line, Line[] from, bool isStrict) => !isStrict || from.All(other => SameSet(line.Premises, other.Premises));

    // The other line had one more premise, which this one no longer needs
    private static bool Adds(Line line, Proposition extra, Line other, bool isStrict) => !isStrict || SameSet([.. line.Premises, extra], other.Premises);
}
