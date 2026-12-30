using TurboMoisil.Algorithms;
using TurboMoisil.Language;
using TurboMoisil.Runtime;
using static TurboMoisil.Logic.Proposition;

namespace TurboMoisil.Logic;

/// <summary>
/// The conjunctive normal form, like (p || q) &amp;&amp; !r, and the disjunctive one, like p &amp;&amp; q || !r. Both are made by the
/// steps from a course: without arrows, with the negations on letters, and then by distributing.
/// </summary>
public static class NormalForms
{
    private const int MaxGroups = 10_000;

    /// <summary>A letter or its negation.</summary>
    public readonly record struct Literal(string Name, bool IsNegated)
    {
        public Literal Opposite => this with { IsNegated = !IsNegated };
        public Proposition ToProposition() => IsNegated ? new Not(new Letter(Name)) : new Letter(Name);
        public override string ToString() => IsNegated ? $"!{Name}" : Name;
    }

    /// <summary>With outside = And it is the conjunctive form, and with Or the disjunctive one.</summary>
    public static Proposition Normalize(Proposition formula, Connective outside, Action<string>? step)
    {
        var groups = Groups(formula, outside, step);
        var inside = outside == Connective.And ? Connective.Or : Connective.And;
        return Join(groups.Select(group => Join(group.Select(literal => literal.ToProposition()), inside)), outside);
    }

    /// <summary>For the conjunctive form, the clauses. Each is a list of different literals, never with both p and !p.</summary>
    public static List<List<Literal>> Groups(Proposition formula, Connective outside, Action<string>? step)
    {
        var current = formula;
        Next(WithoutIff(current), Steps.WithoutIff);
        Next(WithoutImplies(current), Steps.WithoutImplies);
        Next(NegationsInside(current, isNegated: false), Steps.NegationsInside);
        var all = Distribute(current, outside);
        var inside = outside == Connective.And ? Connective.Or : Connective.And;
        Next(Join(all.Select(group => Join(group.Select(literal => literal.ToProposition()), inside)), outside), Steps.Distributed(outside));

        var groups = Simplify(all);
        Next(Join(groups.Select(group => Join(group.Select(literal => literal.ToProposition()), inside)), outside), Steps.WithoutRepetitions(outside));
        return groups;

        void Next(Proposition next, string description)
        {
            if (step is not null && !next.IsWrittenLike(current)) step(Steps.NormalForm(description, next));
            current = next;
        }
    }

    // Without parts, a conjunction is true and a disjunction is false
    private static Proposition Join(IEnumerable<Proposition> parts, Connective connective)
    {
        Proposition? result = null;
        foreach (var part in parts) result = result is null ? part : new Pair(connective, result, part);
        return result ?? new Constant(connective == Connective.And);
    }

    private static Proposition WithoutIff(Proposition formula)
    {
        RequireStack();
        switch (formula)
        {
            case Not not: return new Not(WithoutIff(not.Operand));
            case Pair pair:
                var (left, right) = (WithoutIff(pair.Left), WithoutIff(pair.Right));
                return pair.Kind == Connective.Iff
                    ? new Pair(Connective.And, new Pair(Connective.Implies, left, right), new Pair(Connective.Implies, right, left))
                    : new Pair(pair.Kind, left, right);
            default: return formula;
        }
    }

    private static Proposition WithoutImplies(Proposition formula)
    {
        RequireStack();
        return formula switch
        {
            Not not => new Not(WithoutImplies(not.Operand)),
            Pair { Kind: Connective.Implies } pair => new Pair(Connective.Or, new Not(WithoutImplies(pair.Left)), WithoutImplies(pair.Right)),
            Pair pair => new Pair(pair.Kind, WithoutImplies(pair.Left), WithoutImplies(pair.Right)),
            _ => formula
        };
    }

    // !(a && b) is !a || !b, !(a || b) is !a && !b, and !!a is a
    private static Proposition NegationsInside(Proposition formula, bool isNegated)
    {
        RequireStack();
        switch (formula)
        {
            case Constant constant: return new Constant(constant.Value != isNegated);
            case Not not: return NegationsInside(not.Operand, !isNegated);
            case Pair pair:
                var kind = !isNegated ? pair.Kind : pair.Kind == Connective.And ? Connective.Or : Connective.And;
                return new Pair(kind, NegationsInside(pair.Left, isNegated), NegationsInside(pair.Right, isNegated));
            default: return isNegated ? new Not(formula) : formula;
        }
    }

    // Each group is a clause for the conjunctive form. No groups at all, and one empty group, are the two constants.
    private static List<List<Literal>> Distribute(Proposition formula, Connective outside)
    {
        RequireStack();
        switch (formula)
        {
            case Constant constant: return constant.Value == (outside == Connective.And) ? [] : [[]];
            case Letter letter: return [[new Literal(letter.Name, false)]];
            case Not { Operand: Letter letter }: return [[new Literal(letter.Name, true)]];
        }
        var pair = (Pair)formula;
        var (left, right) = (Distribute(pair.Left, outside), Distribute(pair.Right, outside));
        var count = pair.Kind == outside ? left.Count + right.Count : (long)left.Count * right.Count;
        if (count > MaxGroups) throw new RuntimeException(Messages.NormalFormTooLong(MaxGroups));
        return pair.Kind == outside
            ? [.. left, .. right]
            : [.. left.SelectMany(first => right.Select(second => (List<Literal>)[.. first, .. second]))];
    }

    // p || p is p, a clause with p || !p is always true, and the same clause is needed only once
    private static List<List<Literal>> Simplify(List<List<Literal>> groups)
    {
        var known = new HashSet<string>();
        return [.. groups.Select(group => group.Distinct().ToList())
            .Where(group => !group.Exists(literal => group.Contains(literal.Opposite)))
            .Where(group => known.Add(string.Join(" ", group.Select(literal => literal.ToString()).Order(StringComparer.Ordinal))))];
    }
}
