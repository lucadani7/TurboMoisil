using TurboMoisil.Language;
using TurboMoisil.Logic;
using static TurboMoisil.Logic.Proposition;

namespace TurboMoisil.Tests;

public class FormulaStructureTests
{
    private const string Symbols = "symbol p; symbol q; symbol r; ";

    [Theory]
    [InlineData("formulaHeight(p), formulaSize(p)", "1 1")]
    [InlineData("formulaHeight(!(p || q)), formulaSize(!(p || q))", "3 4")]
    [InlineData("formulaHeight(implies(p, iff(q, true))), formulaSize(implies(p, iff(q, true)))", "3 5")]
    [InlineData("subformulas(p)", "[p]")]
    [InlineData("subformulas(!(p || q))", "[!(p || q), p || q, p, q]")]
    [InlineData("subformulas(implies(p, p))", "[implies(p, p), p]")]
    [InlineData("complement(p)", "!p")]
    [InlineData("complement(!p)", "p")]
    [InlineData("complement(false)", "true")]
    [InlineData("complement(p && (q || !r))", "!p || !q && r")]
    [InlineData("complement((!p || q) && (r || !p) && (!p || !r))", "p && !q || !r && p || p && r")]
    public void Works_on_formulas(string expression, string expected) => Assert.Equal(expected, Moi.Run($"{Symbols}print({expression});"));

    [Fact]
    public void Draws_the_syntax_tree() => Assert.Equal("""
            _&&_
           /    \
          &&     r
         /  \
        p    !
             |
             q
        """, Moi.Run(Symbols + "syntaxTree(p && !q && r);"));

    [Fact]
    public void Draws_long_names() => Assert.Equal("""
           implies
          /       \
        rain       ||
                  /  \
                 p   true
        """, Moi.Run("symbol p; symbol rain; syntaxTree(implies(rain, p || true));"));

    [Fact]
    public void The_complement_needs_simple_formulas() => Assert.Equal(
        "The complement is only for formulas with !, && and ||. toCnf and toDnf write a formula without implies and iff", Assert.Throws<LanguageException>(() => Moi.Run(Symbols + "print(complement(implies(p, q)));")).Message);

    // The theorems of a course, on random formulas
    [Fact]
    public void The_complement_is_equivalent_to_the_negation()
    {
        var random = new Random(7);
        for (var i = 0; i < 300; i++)
        {
            var formula = Make(5);
            Assert.True(PropositionalLogic.AreEquivalent(FormulaStructure.Complement(formula), new Not(formula), null));
            Assert.True(FormulaStructure.Height(formula) <= FormulaStructure.Size(formula));

            // Each node is written once in the drawing
            var words = string.Join(" ", FormulaStructure.Draw(formula)).Split([' ', '_', '/', '\\'], StringSplitOptions.RemoveEmptyEntries).Count(word => word != "|");
            Assert.Equal(FormulaStructure.Size(formula), words);
        }

        Proposition Make(int depth) => depth == 0 || random.Next(5) == 0
            ? new Letter(((char)('p' + random.Next(4))).ToString())
            : random.Next(3) switch
            {
                0 => new Not(Make(depth - 1)),
                1 => new Pair(Connective.And, Make(depth - 1), Make(depth - 1)),
                _ => new Pair(Connective.Or, Make(depth - 1), Make(depth - 1))
            };
    }
}
