using TurboMoisil.Algorithms;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Logic;

/// <summary>From the written lines of a proof to the formulas that can be checked.</summary>
public static class ProofReader
{
    public static NaturalDeduction.Line ToLine(ProofLineNode node, Func<string, bool> isSymbol) =>
        new([.. node.Premises.Select(premise => ToFormula(premise, isSymbol))], ToFormula(node.Conclusion, isSymbol), node.Rule, node.Uses);

    /// <summary>What had to be proved.</summary>
    public sealed record Task(IReadOnlyList<Proposition> Premises, Proposition Conclusion);

    /// <summary>Checks a proof written as texts, whose last line must be the task, if there is one. An unreadable line is only one more mistake, so that a program can check many proofs.</summary>
    public static bool Check(IEnumerable<string> texts, Task? task, Action<string>? step)
    {
        var lines = new List<NaturalDeduction.Line>();
        foreach (var text in texts)
        {
            try
            {
                if (Parser.ParseProofLine(text) is { } node) lines.Add(ToLine(node, _ => true));
            }
            catch (Exception error) when (error is LanguageException or RuntimeException)
            {
                step?.Invoke(Steps.ProofMistake(lines.Count + 1, error.Message));
                return false;
            }
        }
        if (lines.Count == 0)
        {
            step?.Invoke(Messages.EmptyProof);
            return false;
        }

        var isCorrect = true;
        for (var i = 0; i < lines.Count; i++)
        {
            if (NaturalDeduction.MistakeAt(lines, i) is not { } message) continue;
            isCorrect = false;
            step?.Invoke(Steps.ProofMistake(i + 1, message));
        }
        var last = lines[^1];
        if (task is not null && !NaturalDeduction.IsSequent(last, task.Premises, task.Conclusion))
        {
            step?.Invoke(Steps.OtherTask(last.Premises, last.Conclusion, task.Premises, task.Conclusion));
            return false;
        }
        if (isCorrect) step?.Invoke(Steps.CorrectProof(last.Premises, last.Conclusion));
        return isCorrect;
    }

    private static Proposition ToFormula(Expr expr, Func<string, bool> isSymbol)
    {
        Proposition.RequireStack();
        return expr switch
        {
            BoolExpr e => new Proposition.Constant(e.Value),
            NameExpr e when isSymbol(e.Name) => new Proposition.Letter(e.Name),
            UnaryExpr { Operator.Type: TokenType.Bang } e => new Proposition.Not(ToFormula(e.Operand, isSymbol)),
            BinaryExpr { Operator.Type: TokenType.AmpersandAmpersand } e => Join(Connective.And, e.Left, e.Right),
            BinaryExpr { Operator.Type: TokenType.PipePipe } e => Join(Connective.Or, e.Left, e.Right),
            CallExpr { Function: "implies", Arguments: [var left, var right] } => Join(Connective.Implies, left, right),
            CallExpr { Function: "iff", Arguments: [var left, var right] } => Join(Connective.Iff, left, right),
            _ => throw new LanguageException(Messages.NotInProof, expr.Line, expr.Column)
        };

        Proposition Join(Connective kind, Expr left, Expr right) => new Proposition.Pair(kind, ToFormula(left, isSymbol), ToFormula(right, isSymbol));
    }
}
