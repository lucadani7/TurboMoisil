using System.Runtime.CompilerServices;
using TurboMoisil.Language;
using TurboMoisil.Runtime;
using TurboMoisil.Symbolic;

namespace TurboMoisil.Logic;

/// <summary>A formula of propositional logic, like p &amp;&amp; !q. It is only written, and has no value until its letters have one.</summary>
public abstract record Proposition
{
    /// <summary>From a bool, a symbol, or something that is already a formula.</summary>
    public static Proposition From(object value) => value switch
    {
        Proposition proposition => proposition,
        bool known => new Constant(known),
        _ => new Letter(((Expression)value).ToString()!)
    };

    /// <summary>The value for some values of the letters. The implication is that of Lukasiewicz, which is the usual one without possible.</summary>
    public Lukamoi Evaluate(IReadOnlyDictionary<string, Lukamoi> values)
    {
        RequireStack();
        return this switch
        {
            Constant constant => LukamoiLogic.From(constant.Value),
            Letter letter => values[letter.Name],
            Not not => LukamoiLogic.Not(not.Operand.Evaluate(values)),
            Pair pair => LukamoiLogic.Combine(pair.Kind, pair.Left.Evaluate(values), pair.Right.Evaluate(values)),
            _ => throw new ArgumentException($"Unknown formula {GetType().Name}")
        };
    }

    /// <summary>The names of the letters, in alphabetical order.</summary>
    public static List<string> LettersOf(params IEnumerable<Proposition> formulas)
    {
        var names = new HashSet<string>();
        foreach (var formula in formulas) formula.Collect(names);
        return [.. names.Order(Comparer<string>.Create(TextOrder.Compare))];
    }

    private void Collect(HashSet<string> names)
    {
        RequireStack();
        switch (this)
        {
            case Letter letter: names.Add(letter.Name); break;
            case Not not: not.Operand.Collect(names); break;
            case Pair pair:
                pair.Left.Collect(names);
                pair.Right.Collect(names);
                break;
        }
    }

    /// <summary>The same formula, with another one in each place of a letter.</summary>
    public Proposition Substitute(string name, Proposition replacement)
    {
        RequireStack();
        return this switch
        {
            Letter letter when letter.Name == name => replacement,
            Not not => new Not(not.Operand.Substitute(name, replacement)),
            Pair pair => pair with { Left = pair.Left.Substitute(name, replacement), Right = pair.Right.Substitute(name, replacement) },
            _ => this
        };
    }

    /// <summary>Whether two formulas are written in the same way. Two different ones can still be equivalent.</summary>
    public bool IsWrittenLike(Proposition other)
    {
        RequireStack();
        return (this, other) switch
        {
            (Not a, Not b) => a.Operand.IsWrittenLike(b.Operand),
            (Pair a, Pair b) => a.Kind == b.Kind && a.Left.IsWrittenLike(b.Left) && a.Right.IsWrittenLike(b.Right),
            (Constant or Letter, _) => Equals(other),
            _ => false
        };
    }

    protected static void RequireStack()
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack()) throw new RuntimeException(Messages.FormulaTooDeep);
    }

    // With parentheses only where they are needed: && comes before ||
    private string Inside(Connective around, bool isRight)
    {
        var needs = this is Pair { Kind: Connective.And or Connective.Or } pair && (pair.Kind > around || pair.Kind == around && isRight);
        return needs ? $"({this})" : ToString()!;
    }

    public sealed record Constant(bool Value) : Proposition
    {
        public override string ToString() => Value ? "true" : "false";
    }

    public sealed record Letter(string Name) : Proposition
    {
        public override string ToString() => Name;
    }

    public sealed record Not(Proposition Operand) : Proposition
    {
        public override string ToString()
        {
            RequireStack();
            return Operand is Pair { Kind: Connective.And or Connective.Or } ? $"!({Operand})" : $"!{Operand}";
        }
    }

    public sealed record Pair(Connective Kind, Proposition Left, Proposition Right) : Proposition
    {
        public override string ToString()
        {
            RequireStack();
            return Kind switch
            {
                Connective.And => $"{Left.Inside(Kind, isRight: false)} && {Right.Inside(Kind, isRight: true)}",
                Connective.Or => $"{Left.Inside(Kind, isRight: false)} || {Right.Inside(Kind, isRight: true)}",
                Connective.Implies => $"implies({Left}, {Right})",
                _ => $"iff({Left}, {Right})"
            };
        }
    }
}

/// <summary>What joins two formulas, from the one that binds the tightest.</summary>
public enum Connective
{
    And,
    Or,
    Implies,
    Iff
}
