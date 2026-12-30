using TurboMoisil.Algorithms;
using TurboMoisil.Language;
using TurboMoisil.Runtime;
using static TurboMoisil.Logic.NormalForms;

namespace TurboMoisil.Logic;

/// <summary>
/// Proves that a conclusion follows from some premises: together with the opposite of the conclusion, they must lead to the empty clause.
/// From two clauses, one with a letter and the other with its negation, the rule makes one with everything else from both.
/// </summary>
public sealed class Resolution
{
    private const int MaxClauses = 20_000;

    // Where a clause comes from: two others and the letter between them, or the formula it is a part of
    private sealed record Clause(int Number, HashSet<Literal> Literals, List<Literal> InOrder, string Source, Clause? Positive = null, Clause? Negative = null, string? Letter = null);

    private readonly List<Clause> _used = [];

    // The shortest first, because the empty clause is the goal
    private readonly PriorityQueue<Clause, (int Length, int Number)> _waiting = new();
    private int _count;

    public static bool Prove(IReadOnlyList<Proposition> premises, Proposition conclusion, Action<string>? step)
    {
        var resolution = new Resolution();
        foreach (var premise in premises) resolution.AddFormula(premise, Steps.Premise);
        resolution.AddFormula(new Proposition.Not(conclusion), Steps.OppositeOfConclusion);
        var empty = resolution.FindEmpty();
        if (step is not null)
        {
            foreach (var line in empty is not null ? Explain(empty) : ExplainFailure(premises, conclusion)) step(line);
        }
        return empty is not null;
    }

    private void AddFormula(Proposition formula, string source)
    {
        foreach (var clause in Groups(formula, Connective.And, null)) Add(clause, source);
    }

    private void Add(List<Literal> literals, string source, Clause? positive = null, Clause? negative = null, string? letter = null)
    {
        var set = literals.ToHashSet();
        if (IsKnown(set)) return;
        if (++_count > MaxClauses) throw new RuntimeException(Messages.TooManyClauses(MaxClauses));
        _waiting.Enqueue(new Clause(_count, set, literals, source, positive, negative, letter), (literals.Count, _count));
    }

    // {p} already says more than {p, q}
    private bool IsKnown(HashSet<Literal> literals) => _used.Exists(other => other.Literals.IsSubsetOf(literals));

    private Clause? FindEmpty()
    {
        while (_waiting.TryDequeue(out var clause, out _))
        {
            if (clause.InOrder.Count == 0) return clause;
            if (IsKnown(clause.Literals)) continue;
            _used.RemoveAll(other => clause.Literals.IsSubsetOf(other.Literals));
            foreach (var other in _used)
            {
                // With two such letters, the result would have both a letter and its negation, so it would be always true
                if (clause.InOrder.Where(literal => other.Literals.Contains(literal.Opposite)).Take(2).ToList() is not [var common]) continue;
                var (positive, negative) = common.IsNegated ? (other, clause) : (clause, other);
                List<Literal> rest = [.. positive.InOrder.Concat(negative.InOrder).Where(literal => literal.Name != common.Name).Distinct()];
                Add(rest, "", positive, negative, common.Name);
            }
            _used.Add(clause);
        }
        return null;
    }

    // Only the clauses that lead to the empty one, numbered as on paper
    private static List<string> Explain(Clause empty)
    {
        var numbers = new Dictionary<Clause, int>(ReferenceEqualityComparer.Instance);
        var needed = new HashSet<Clause>(ReferenceEqualityComparer.Instance);
        var waiting = new Stack<Clause>([empty]);
        while (waiting.TryPop(out var clause))
        {
            if (!needed.Add(clause) || clause.Letter is null) continue;
            waiting.Push(clause.Positive!);
            waiting.Push(clause.Negative!);
        }

        // What is given comes first. A new clause is always made after both of those it comes from.
        var lines = new List<string>();
        foreach (var clause in needed.OrderBy(clause => clause.Letter is not null).ThenBy(clause => clause.Number))
        {
            numbers[clause] = numbers.Count + 1;
            var source = clause.Letter is null ? clause.Source : Steps.Resolved(numbers[clause.Positive!], numbers[clause.Negative!], clause.Letter);
            lines.Add(Steps.Clause(numbers[clause], clause.InOrder, source));
        }
        lines.Add(Steps.EmptyClause);
        return lines;
    }

    private static List<string> ExplainFailure(IReadOnlyList<Proposition> premises, Proposition conclusion)
    {
        var lines = new List<string> { Steps.NoEmptyClause };
        PropositionalLogic.IsConsequence(premises, conclusion, lines.Add);
        return lines;
    }
}
