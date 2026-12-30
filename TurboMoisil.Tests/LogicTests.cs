using TurboMoisil.Language;

namespace TurboMoisil.Tests;

public class LogicTests
{
    private const string Symbols = "symbol p; symbol q; symbol r; ";

    [Theory]
    [InlineData("!(p || q) && r", "!(p || q) && r")]
    [InlineData("(p && q) || r", "p && q || r")]
    [InlineData("(p || q) && r", "(p || q) && r")]
    [InlineData("p && (q && r)", "p && (q && r)")]
    [InlineData("!!p", "!!p")]
    [InlineData("!implies(p, q || r)", "!implies(p, q || r)")]
    [InlineData("p && 1 < 2", "p && true")]
    [InlineData("implies(true, false)", "false")]
    [InlineData("implies(possible, possible)", "true")]
    [InlineData("iff(false, false)", "true")]
    [InlineData("iff(possible, true)", "possible")]
    [InlineData("isTautology(p || !p)", "true")]
    [InlineData("isTautology(implies(p, q))", "false")]
    [InlineData("isTautology(implies(implies(implies(p, q), p), p))", "true")]
    [InlineData("isSatisfiable(p && !p)", "false")]
    [InlineData("isContradiction(iff(p, !p))", "true")]
    [InlineData("isContingent(p && q)", "true")]
    [InlineData("isContingent(true)", "false")]
    [InlineData("areEquivalent(implies(p, q), implies(!q, !p))", "true")]
    [InlineData("areEquivalent(implies(p, q), implies(q, p))", "false")]
    [InlineData("areEquivalent(p && (q || r), p && q || p && r)", "true")]
    [InlineData("isConsequence([p, implies(p, q)], q)", "true")]
    [InlineData("isConsequence([q, implies(p, q)], p)", "false")]
    [InlineData("isConsequence([], p || !p)", "true")]
    [InlineData("findModel(p && !q)", "{\"p\": true, \"q\": false}")]
    [InlineData("findModel(p && !p)", "null")]
    [InlineData("toCnf(p && q || r)", "(p || r) && (q || r)")]
    [InlineData("toCnf(implies(p, q))", "!p || q")]
    [InlineData("toCnf(p || p && q)", "p && (p || q)")]
    [InlineData("toCnf(p || !p)", "true")]
    [InlineData("toCnf(false || p && true)", "p")]
    [InlineData("toDnf((p || q) && !r)", "p && !r || q && !r")]
    [InlineData("toDnf(p && !p)", "false")]
    [InlineData("toDnf(true)", "true")]
    [InlineData("clauses(implies(p, q) && r)", "[[!p, q], [r]]")]
    [InlineData("clauses(true)", "[]")]
    [InlineData("clauses(false)", "[[]]")]
    [InlineData("resolution([p, implies(p, q)], q)", "true")]
    [InlineData("resolution([q, implies(p, q)], p)", "false")]
    [InlineData("resolution([p, !p], q)", "true")]
    [InlineData("resolution([], implies(implies(implies(p, q), p), p))", "true")]
    [InlineData("resolution([], p)", "false")]
    [InlineData("substitute(p && q, p, q || r)", "(q || r) && q")]
    [InlineData("substitute(p && q, q, true)", "p && true")]
    [InlineData("(p && q) == (q && p)", "false")]
    public void Evaluates(string expression, string expected) => Assert.Equal(expected, Moi.Run($"{Symbols}print({expression});"));

    [Theory]
    [InlineData("if (implies(3 > 2, 2 > 1)) { print(1); }", "1")]
    [InlineData("formula[] v = [p, true]; append(v, !q); print(v);", "[p, true, !q]")]
    [InlineData("formula all = p; for (s in [q, r]) { all = all && s; } print(all);", "p && q && r")]
    [InlineData("var formula = 3; print(formula);", "3")]
    [InlineData("truthTable(p && q);", "p     | q     | p && q\n------+-------+-------\nfalse | false | false\nfalse | true  | false\ntrue  | false | false\ntrue  | true  | true")]
    [InlineData("lukamoiTable(p || !p);", "p        | p || !p\n---------+---------\nfalse    | true\npossible | possible\ntrue     | true")]
    public void Programs(string body, string expected) => Assert.Equal(expected, Moi.Run(Symbols + body));

    [Fact]
    public void Explains_why_a_conclusion_does_not_follow() => Assert.Equal(
        "isConsequence: all the premises are true, but the conclusion is false, for p = false, q = true",
        Moi.Steps(Symbols + "print(isConsequence([q, implies(p, q)], p));"));

    [Fact]
    public void Shows_a_proof_by_resolution() => Assert.Equal("""
        resolution: 1. {p}  premise
        resolution: 2. {!p, q}  premise
        resolution: 3. {!q}  from the opposite of the conclusion
        resolution: 4. {q}  resolution of 1 and 2, for p
        resolution: 5. {}  resolution of 4 and 3, for q
        resolution: the empty clause {} is always false, so the conclusion follows
        """, Moi.Steps(Symbols + "print(resolution([p, implies(p, q)], q));"));

    [Fact]
    public void Shows_how_a_normal_form_is_made() => Assert.Equal("""
        toCnf: iff(a, b) is implies(a, b) && implies(b, a): implies(p, q) && implies(q, p)
        toCnf: implies(a, b) is !a || b: (!p || q) && (!q || p)
        """, Moi.Steps(Symbols + "print(toCnf(iff(p, q)));"));

    // The search and the whole table must agree, for formulas made at random
    [Fact]
    public void The_search_finds_what_the_table_shows() => Assert.Equal("true", Moi.RunProgram("""
        function make(int depth): formula {
            symbol p;
            symbol q;
            symbol r;
            symbol s;
            symbol[] letters = [p, q, r, s];
            if (depth == 0) {
                return letters[random(0, 3)];
            }
            switch (random(0, 4)) {
                case 0 -> return !make(depth - 1);
                case 1 -> return make(depth - 1) && make(depth - 1);
                case 2 -> return make(depth - 1) || make(depth - 1);
                case 3 -> return implies(make(depth - 1), make(depth - 1));
                default -> return iff(make(depth - 1), make(depth - 1));
            }
        }

        function main(): void {
            randomSeed(11);
            symbol p;
            symbol q;
            symbol r;
            symbol s;
            var agree = true;
            for (i in range(0, 300)) {
                var f = make(3);
                var trues = 0;
                for (a in [0, 1]) {
                    for (b in [0, 1]) {
                        for (c in [0, 1]) {
                            for (d in [0, 1]) {
                                // Without symbols, a formula has a single value
                                var known = substitute(substitute(substitute(substitute(f, p, a == 1), q, b == 1), r, c == 1), s, d == 1);
                                if (isTautology(known)) {
                                    trues += 1;
                                }
                            }
                        }
                    }
                }
                agree = agree && areEquivalent(f, toCnf(f)) && areEquivalent(f, toDnf(f)) && resolution([f], false) == (trues == 0) && resolution([], f) == (trues == 16);
                agree = agree && isSatisfiable(f) == (trues > 0) && isTautology(f) == (trues == 16) && isContingent(f) == (trues > 0 && trues < 16);
            }
            print(agree);
        }
        """));

    [Theory]
    [InlineData("if (p && q) { print(1); }", "This is a formula, so it is not true or false until its symbols have values. To ask something about it, write isTautology(...) or isSatisfiable(...)")]
    [InlineData("formula f = possible;", "A formula contains only symbols, true and false. To see what happens when a symbol is possible, use lukamoiTable")]
    [InlineData("print(p && q == r);", "== asks only if two formulas are written in the same way, and it comes before && and ||. In a formula, write iff(p, q)")]
    [InlineData("int? n = null; print(n != null && (p || n > 2));", "n may be null: check it with != null, or use ??")]
    [InlineData("print(implies(p, 3));", "Expected formula, but this is int")]
    public void Mistakes_are_explained(string body, string message) =>
        Assert.Equal(message, Assert.Throws<LanguageException>(() => Moi.Check(Moi.InMain(Symbols + body))).Message);

    [Fact]
    public void A_table_cannot_be_endless()
    {
        var names = Enumerable.Range(0, 14).Select(i => $"p{i}").ToList();
        var program = $"{string.Concat(names.Select(name => $"symbol {name}; "))}formula f = {string.Join(" || ", names)}; print(isSatisfiable(f)); truthTable(f);";
        Assert.Equal("A table for 14 symbols has more than 10000 rows. isTautology and the other questions do not need a table",
            Assert.Throws<LanguageException>(() => Moi.Run(program)).Message);
    }
}
