using System.Numerics;
using TurboMoisil.Language;
using TurboMoisil.Runtime;
using TurboMoisil.Symbolic;

namespace TurboMoisil.Algorithms;

/// <summary>A random variable: its possible values, and how likely each of them is. It never changes.</summary>
public abstract class Distribution
{
    public abstract Rational Mean(Action<string>? step);
    public abstract Rational Variance(Action<string>? step);

    /// <summary>The chance of one value.</summary>
    public abstract Expression Probability(Rational value);

    /// <summary>The chance of a value between two others, which count too. Null means that there is no limit on that side.</summary>
    public abstract Expression Probability(Rational? from, Rational? to);

    public abstract Rational Pick(RandomNumbers random);

    public object StandardDeviation(Action<string>? step)
    {
        var variance = Variance(step);
        var deviation = Arithmetic.SquareRoot(variance);
        step?.Invoke(Steps.DeviationFromVariance(variance, deviation));
        return deviation;
    }

    /// <summary>The sum of two variables that do not depend on each other.</summary>
    public static Distribution operator +(Distribution a, Distribution b) => a.Plus(b) ?? throw new RuntimeException(Messages.CannotAddDistributions);

    /// <summary>The sum, or null if it is not one of the known distributions.</summary>
    protected virtual Distribution? Plus(Distribution other) => null;

    // ---------- Random values ----------

    // The time until the next of some random moments, when there is one in each unit of time
    protected static double NextExponential(RandomNumbers random) => -Math.Log(1 - random.NextDouble());

    // More decimals would be shown as a long fraction
    protected static Rational Rounded(double value) => Rational.FromDouble(value).Round(RandomDecimals);

    private const int RandomDecimals = 10;

    protected static void RequirePositive(string name, Rational number)
    {
        if (number.Numerator.Sign <= 0) throw new RuntimeException(Messages.MustBePositive(name));
    }

    // ---------- Numbers from a program ----------

    /// <summary>A number as it looks, so 0.1 is 1/10 and not the nearest double.</summary>
    public static Rational Exact(object number) => number is double shown ? Rational.FromDecimal(shown) : (Rational)Arithmetic.Convert(number, "rational");

    /// <summary>A number from 0 to 1.</summary>
    public static Rational Chance(object number)
    {
        var chance = Exact(number);
        if (chance.Numerator.Sign >= 0 && chance.Numerator <= chance.Denominator) return chance;
        throw new RuntimeException(Messages.NotAChance(Values.Format(number), isPercentage: chance.Numerator.Sign > 0 && chance.Numerator <= 100 * chance.Denominator));
    }

    /// <summary>Chances that add up to 1.</summary>
    public static List<Rational> Chances(List<object?> numbers)
    {
        List<Rational> chances = [.. numbers.Select(number => Chance(number!))];
        var sum = chances.Aggregate(new Rational(0, 1), (total, chance) => total + chance);

        // Calculated doubles can miss 1 by very little
        var allowed = numbers.Exists(number => number is double) ? 1e-9 : 0;
        if (Math.Abs((sum - new Rational(1, 1)).ToDouble()) > allowed) throw new RuntimeException(Messages.ChancesDoNotAddUp(Values.Format(sum)));
        return chances;
    }

    // ---------- The rule of Bayes ----------

    /// <summary>
    /// The chance of each cause, after something was observed. Before is the chance of each cause without knowing that,
    /// and observed is how likely the observation is for each cause.
    /// </summary>
    public static List<object?> Bayes(List<object?> before, List<object?> observed, Action<string>? step)
    {
        if (before.Count != observed.Count) throw new RuntimeException(Messages.NeedsPairs(before.Count, observed.Count));
        if (before.Count == 0) throw new RuntimeException(Messages.NeedsElements("bayes"));
        List<Rational> both = [.. Chances(before).Zip(observed, (cause, chance) => cause * Chance(chance!))];
        var total = both.Aggregate((sum, chance) => sum + chance);
        if (total.Numerator.IsZero) throw new RuntimeException(Messages.ImpossibleObservation);
        List<object?> after = [.. both.Select(object? (chance) => chance / total)];
        if (step is not null)
        {
            step(Steps.CausesAndObservation([.. both]));
            step(Steps.TotalChance(total));
            step(Steps.DividedByTotal(after));
        }
        return after;
    }
}
