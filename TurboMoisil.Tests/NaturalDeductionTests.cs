using TurboMoisil.Language;
using TurboMoisil.Logic;
using static TurboMoisil.Logic.Proposition;

namespace TurboMoisil.Tests;

public class NaturalDeductionTests
{
    private static readonly Proposition P = new Letter("p");
    private static readonly Proposition Q = new Letter("q");
    private static readonly Proposition R = new Letter("r");
    private static readonly Proposition False = new Constant(false);

    private static Proposition Not(Proposition a) => new Not(a);
    private static Proposition And(Proposition a, Proposition b) => new Pair(Connective.And, a, b);
    private static Proposition Or(Proposition a, Proposition b) => new Pair(Connective.Or, a, b);
    private static Proposition Implies(Proposition a, Proposition b) => new Pair(Connective.Implies, a, b);

    private static NaturalDeduction.Line Line(Proposition[] premises, Proposition conclusion, string rule, params int[] uses) => new(premises, conclusion, rule, uses);

    private static string Check(params NaturalDeduction.Line[] lines) =>
        Enumerable.Range(0, lines.Length).Select(i => NaturalDeduction.MistakeAt(lines, i) is { } message ? $"{i + 1}: {message}" : null).FirstOrDefault(text => text is not null) ?? "correct";

    [Fact]
    public void Accepts_modus_ponens()
    {
        Proposition[] premises = [P, Implies(P, Q)];
        Assert.Equal("correct", Check(
            Line(premises, Implies(P, Q), "premise"),
            Line([Implies(P, Q), P], P, "premise"), // the order of the premises does not matter
            Line(premises, Q, "impliesE", 1, 2)));
    }

    // p && q |- q && p, and then without premises
    [Fact]
    public void Accepts_the_rules_for_and_and_implies()
    {
        var both = And(P, Q);
        Assert.Equal("correct", Check(
            Line([both], both, "premise"),
            Line([both], P, "andE1", 1),
            Line([both], Q, "andE2", 1),
            Line([both], And(Q, P), "andI", 3, 2),
            Line([], Implies(both, And(Q, P)), "impliesI", 4)));
    }

    [Fact]
    public void Accepts_a_proof_by_cases()
    {
        var either = Or(P, Q);
        Assert.Equal("correct", Check(
            Line([either], either, "premise"),
            Line([either, P], P, "premise"),
            Line([either, P], Or(Q, P), "orI2", 2),
            Line([either, Q], Q, "premise"),
            Line([either, Q], Or(Q, P), "orI1", 4),
            Line([either], Or(Q, P), "orE", 1, 3, 5)));
    }

    // The law of excluded middle, only from the first rules
    [Fact]
    public void Accepts_the_rules_for_not()
    {
        var law = Or(P, Not(P));
        Assert.Equal("correct", Check(
            Line([Not(law), P], P, "premise"),
            Line([Not(law), P], law, "orI1", 1),
            Line([Not(law), P], Not(law), "premise"),
            Line([Not(law), P], False, "notE", 2, 3),
            Line([Not(law)], Not(P), "notI", 4),
            Line([Not(law)], law, "orI2", 5),
            Line([Not(law)], Not(law), "premise"),
            Line([Not(law)], False, "notE", 6, 7),
            Line([], Not(Not(law)), "notI", 8),
            Line([], law, "notNotE", 9)));
    }

    [Fact]
    public void Accepts_the_other_rules() => Assert.Equal("correct", Check(
        Line([False], False, "premise"),
        Line([False], R, "falseE", 1),
        Line([False, P], R, "extend", 2),
        Line([], Or(Q, Not(Q)), "excludedMiddle"),
        Line([P], P, "premise"),
        Line([P], Not(Not(P)), "notNotI", 5),
        Line([Implies(P, Q), Not(Q)], Implies(P, Q), "premise"),
        Line([Implies(P, Q), Not(Q)], Not(Q), "premise"),
        Line([Implies(P, Q), Not(Q)], Not(P), "modusTollens", 7, 8),
        Line([P, Not(P)], P, "premise"),
        Line([P, Not(P)], Not(P), "premise"),
        Line([P, Not(P)], False, "notE", 10, 11),
        Line([P], P, "contradiction", 12)));

    [Fact]
    public void Explains_mistakes()
    {
        Proposition[] premises = [P, Implies(P, Q)];
        var implication = Line(premises, Implies(P, Q), "premise");
        var p = Line(premises, P, "premise");
        const string impliesE = "impliesE does not fit here: from G |- implies(a, b) and G |- a, it gives G |- b. ";

        Assert.Equal($"3: {impliesE}With the lines in another order it does: impliesE(2, 1)", Check(p, implication, Line(premises, Q, "impliesE", 1, 2)));
        Assert.Equal($"3: {impliesE}The formulas are right, but the premises before |- are not those that the rule needs. New premises can be added with extend",
            Check(Line([P], P, "premise"), implication, Line(premises, Q, "impliesE", 2, 1)));
        Assert.Equal($"3: {impliesE}The line is true, but it needs another rule, or more steps", Check(implication, p, Line(premises, And(P, Q), "impliesE", 1, 2)));
        Assert.Equal($"3: {impliesE}The line cannot be proved at all: for p = true, q = true, r = false, the premises are true and the conclusion is false",
            Check(implication, p, Line(premises, R, "impliesE", 1, 2)));
        Assert.Equal("2: andE1 does not fit here: from G |- a && b, it gives G |- a. Another rule gives this line: andE2(1)",
            Check(Line([And(P, Q)], And(P, Q), "premise"), Line([And(P, Q)], Q, "andE1", 1)));
        Assert.Equal("1: premise does not fit here: it gives G |- a, if a is one of the premises. The line cannot be proved at all: for p = true, q = false, the premises are true and the conclusion is false",
            Check(Line([P], Q, "premise")));
        Assert.Equal("2: Line 2 of the proof can use only the lines before it, and 2 is not one of them", Check(p, Line(premises, Q, "impliesE", 1, 2)));
        Assert.Equal("2: andE1 needs 1 line: from G |- a && b, it gives G |- a", Check(p, Line(premises, P, "andE1")));
        Assert.Equal("1: There is no rule impliesF. Did you mean impliesE or impliesI?", Check(Line(premises, Q, "impliesF")));
    }

    // Whatever a rule accepts must also be true
    [Fact]
    public void No_rule_proves_something_false()
    {
        var random = new Random(5);
        Proposition[] small = [P, Q, Not(P), Not(Q), False, And(P, Q), Or(P, Q), Implies(P, Q), Not(Not(P)), Or(P, Not(P)), Implies(Q, P)];
        var accepted = new HashSet<string>();
        for (var i = 0; i < 100_000; i++)
        {
            // Lines that are true, whatever their own rules are, with almost the same premises as in a real proof
            Proposition[] premises = [.. Enumerable.Range(0, random.Next(2)).Select(_ => Any())];
            var line = Line(premises, Any(), "");
            var from = Enumerable.Range(0, 3).Select(_ => Line(random.Next(2) == 0 ? premises : [.. premises, Any()], random.Next(2) == 0 ? line.Conclusion : Any(), "")).ToArray();
            if (from.Any(other => PropositionalLogic.Counterexample(other.Premises, other.Conclusion) is not null)) continue;
            foreach (var rule in NaturalDeduction.RuleNames)
            {
                for (var count = 0; count <= 3; count++)
                {
                    if (!NaturalDeduction.Follows(line with { Rule = rule }, from[..count])) continue;
                    accepted.Add(rule);
                    Assert.True(PropositionalLogic.Counterexample(line.Premises, line.Conclusion) is null);
                }
            }
        }
        Assert.Equal("", string.Join(", ", NaturalDeduction.RuleNames.Except(accepted))); // each rule was tried

        Proposition Any() => small[random.Next(small.Length)];
    }

    // ---------- proof { ... } ----------

    private const string Cases = """
        [p || q] |- p || q by premise;
        [p || q, p] |- p by premise;
        [p || q, p] |- q || p by orI2(2);
        [p || q, q] |- q by premise;
        [p || q, q] |- q || p by orI1(4);
        [p || q] |- q || p by orE(1, 3, 5);
        """;

    private static string Problems(string proof) => string.Join("\n", TypeChecker
        .FindProblems($"function main(): void {{\nsymbol p; symbol q; formula f = p; int n = 1; print(f, n, q);\nproof {{\n{proof}\n}}\n}}")
        .Select(problem => $"{problem.Line}:{problem.Column} {problem.Message}"));

    [Fact]
    public void A_correct_proof_lets_the_program_run() => Assert.Equal("done", Moi.Run($"symbol p; symbol q; proof {{ {Cases} }} print(\"done\");"));

    [Fact]
    public void Proof_and_by_can_be_names() => Assert.Equal("7 -1", Moi.Run("int proof = 3; int by = 4; print(proof + by, proof |-1);"));

    [Fact]
    public void Shows_all_the_wrong_lines() => Assert.Equal("""
        4:13 premise does not fit here: it gives G |- a, if a is one of the premises. The line cannot be proved at all: for p = true, q = false, the premises are true and the conclusion is false
        6:18 orI2 does not fit here: from G |- b, it gives G |- a || b. Another rule gives this line: orI1(2)
        7:13 There is no rule premis. Did you mean premise?
        """, Problems("[p] |- q by premise;\n[p] |- p by premise;\n[p] |- p || q by orI2(2);\n[p] |- p by premis;"));

    [Theory]
    [InlineData("", "3:1 A proof needs at least one line, like [p] |- p by premise")]
    [InlineData("[f] |- p by premise;", "4:2 The formulas of a proof are written only with symbols, true, false, !, &&, ||, implies and iff")]
    [InlineData("[p] |- p == p by premise;", "4:10 The formulas of a proof are written only with symbols, true, false, !, &&, ||, implies and iff")]
    [InlineData("[n] |- p by premise;", "4:2 Expected formula, but this is int")]
    [InlineData("[z] |- p by premise;", "4:2 Unknown variable z")]
    [InlineData("p |- p by premise;", "4:1 A line of a proof looks like [p, q] |- p && q by andI(1, 2), so 'p' does not fit here")]
    [InlineData("[p] |- p premise;", "4:10 A line of a proof looks like [p, q] |- p && q by andI(1, 2), so 'premise' does not fit here")]
    [InlineData("[p] |- p by premise", "4:20 Missing ';' at the end of this line")]
    public void Explains_a_line_written_wrong(string proof, string expected) => Assert.Equal(expected, Problems(proof));

    // ---------- checkProof ----------

    // The same lines are correct in a text too, with or without ;
    [Fact]
    public void Checks_a_proof_from_texts()
    {
        Assert.Equal("true", Moi.Run($"print(checkProof(splitLines));".Replace("splitLines", Texts(Cases))));
        Assert.Equal("true", Moi.Run($"print(checkProof(splitLines));".Replace("splitLines", Texts("// by cases\n\n" + Cases.Replace(";", "")))));

        static string Texts(string lines) => $"[{string.Join(", ", lines.ReplaceLineEndings("\n").Split('\n').Select(line => $"\"{line}\""))}]";
    }

    [Theory]
    [InlineData("\"[p] |- p by premise\"", "every line follows from those before it, so the proof of [p] |- p is correct")]
    [InlineData("\"[p] |- p\"", "line 1: A line of a proof looks like [p, q] |- p && q by andI(1, 2), so the end of the line does not fit here")]
    [InlineData("\"[p] |- p by premise\", \"[p] |- p + 1 by premise\"", "line 2: The formulas of a proof are written only with symbols, true, false, !, &&, ||, implies and iff")]
    [InlineData("\"[p] |- p by premise; [p]\"", "line 1: A line of a proof looks like [p, q] |- p && q by andI(1, 2), so '[' does not fit here")]
    [InlineData("\"\"", "A proof needs at least one line, like [p] |- p by premise")]
    public void Explains_a_proof_from_texts(string lines, string expected) => Assert.Equal($"checkProof: {expected}", Moi.Steps($"print(checkProof([{lines}]));"));

    // A correct proof of something else is not an answer
    [Theory]
    [InlineData("[p, q], p", "true")]
    [InlineData("[q, p], p", "true")] // the order of the premises does not matter
    [InlineData("[p], p", "false")]
    [InlineData("[p, q], q", "false")]
    [InlineData("[p, q], p && q", "false")]
    public void Compares_the_last_line_with_the_task(string task, string expected) =>
        Assert.Equal(expected, Moi.Run($"symbol p; symbol q; print(checkProof([\"[p, q] |- p by premise\"], {task}));"));

    [Fact]
    public void Explains_a_proof_of_something_else()
    {
        Assert.Equal("checkProof: the last line is [p] |- p, but it had to be [p || q] |- q || p",
            Moi.Steps("symbol p; symbol q; print(checkProof([\"[p] |- p by premise\"], [p || q], q || p));"));
        Assert.Contains("Usage: checkProof(", string.Join("", TypeChecker
            .FindProblems("function main(): void { symbol p; print(checkProof([\"\"], [p])); }").Select(problem => problem.Message)));
    }

    // A program that checks the proofs of others must not stop because of one of them
    [Fact]
    public void A_text_that_is_too_deep_is_only_wrong() =>
        Assert.Equal("false", Moi.Run("var many = \"!!!!\"; for (int i = 0; i < 20; i += 1) { many = many + many; } print(checkProof([\"[\" + many + \"p] |- p by premise\"]));"));
}
