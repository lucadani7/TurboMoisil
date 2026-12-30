using TurboMoisil.Algorithms;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Logic;

/// <summary>The questions of a course of logic: is a formula always true, does it follow from others, and for what values.</summary>
public static class PropositionalLogic
{
    private const int MaxRows = 10_000;

    public static bool IsSatisfiable(Proposition formula, Action<string>? step)
    {
        var model = TruthSearch.FindModel(formula);
        step?.Invoke(model is null ? Steps.NeverTrue : Steps.TrueFor(model));
        return model is not null;
    }

    /// <summary>A formula is always true if its opposite never is.</summary>
    public static bool IsTautology(Proposition formula, Action<string>? step)
    {
        var counterexample = TruthSearch.FindModel(new Proposition.Not(formula));
        step?.Invoke(counterexample is null ? Steps.NeverFalse : Steps.FalseFor(counterexample));
        return counterexample is null;
    }

    public static bool IsContingent(Proposition formula, Action<string>? step) => IsSatisfiable(formula, step) && !IsTautology(formula, step);

    public static bool AreEquivalent(Proposition a, Proposition b, Action<string>? step)
    {
        var difference = TruthSearch.FindModel(new Proposition.Not(new Proposition.Pair(Connective.Iff, a, b)));
        step?.Invoke(difference is null ? Steps.AlwaysTheSame : Steps.DifferentFor(difference));
        return difference is null;
    }

    /// <summary>Whether a formula is true each time when all the others are.</summary>
    public static bool IsConsequence(IReadOnlyList<Proposition> premises, Proposition conclusion, Action<string>? step)
    {
        var counterexample = Counterexample(premises, conclusion);
        step?.Invoke(counterexample is null ? Steps.Follows : Steps.DoesNotFollow(counterexample));
        return counterexample is null;
    }

    /// <summary>Values for which all the premises are true and the conclusion is false, or null if there are none.</summary>
    public static SortedDictionary<object, object?>? Counterexample(IReadOnlyList<Proposition> premises, Proposition conclusion) =>
        TruthSearch.FindModel(premises.Append(new Proposition.Not(conclusion)).Aggregate((a, b) => new Proposition.Pair(Connective.And, a, b)));

    /// <summary>The values of some formulas for all the values of their letters. With possible, there are three for each letter.</summary>
    public static List<string> Table(IReadOnlyList<Proposition> formulas, bool hasPossible)
    {
        var letters = Proposition.LettersOf(formulas);
        Lukamoi[] choices = hasPossible ? [Lukamoi.False, Lukamoi.Possible, Lukamoi.True] : [Lukamoi.False, Lukamoi.True];
        var count = Math.Pow(choices.Length, letters.Count);
        if (count > MaxRows) throw new RuntimeException(Messages.TableTooLong(letters.Count, MaxRows));

        var rows = new List<object?>();
        for (var number = 0; number < count; number++)
        {
            // The digits of the number choose the values, so the last letter changes the fastest
            var values = new Dictionary<string, Lukamoi>();
            var rest = number;
            foreach (var letter in Enumerable.Reverse(letters))
            {
                values[letter] = choices[rest % choices.Length];
                rest /= choices.Length;
            }
            rows.Add(new List<object?>([.. letters.Select(object? (letter) => values[letter]), .. formulas.Select(object? (formula) => formula.Evaluate(values))]));
        }

        return Runtime.Table.Lines([.. letters, .. formulas.Select(formula => formula.ToString())], rows);
    }
}
