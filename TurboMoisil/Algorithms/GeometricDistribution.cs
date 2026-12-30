using System.Numerics;
using TurboMoisil.Language;
using TurboMoisil.Runtime;
using TurboMoisil.Symbolic;

namespace TurboMoisil.Algorithms;

/// <summary>Which trial is the first that succeeds: 1, 2, 3 and so on, without an end.</summary>
public sealed class GeometricDistribution : Distribution
{
    private const int MaxTrials = 1_000_000;

    private readonly Rational _chance;

    public GeometricDistribution(Rational chance)
    {
        if (chance.Numerator.IsZero) throw new RuntimeException(Messages.NeverSucceeds);
        _chance = chance;
    }

    private Rational Failure => new Rational(1, 1) - _chance;

    public override Rational Mean(Action<string>? step)
    {
        var mean = new Rational(1, 1) / _chance;
        step?.Invoke(Steps.GeometricMeanValue(_chance, mean));
        return mean;
    }

    public override Rational Variance(Action<string>? step)
    {
        var variance = Failure / (_chance * _chance);
        step?.Invoke(Steps.GeometricVariance(_chance, variance));
        return variance;
    }

    public override Expression Probability(Rational value) =>
        value.Denominator.IsOne && value.Numerator.Sign > 0 ? Probability(value, value) : Expression.From(new Rational(0, 1));

    public override Expression Probability(Rational? from, Rational? to)
    {
        // More than k trials are needed exactly when the first k fail
        var before = from is { } least ? BigInteger.Max(-(-least).Floor(), 1) - 1 : BigInteger.Zero;
        var last = to?.Floor();
        if (last is { } end && end <= before) return Expression.From(new Rational(0, 1));
        var chance = AllFail(before) - (last is { } count ? AllFail(count) : new Rational(0, 1));
        return Expression.From(chance);
    }

    private Rational AllFail(BigInteger trials)
    {
        if (Failure.Numerator.IsZero) return new Rational(trials.IsZero ? 1 : 0, 1);
        return trials <= MaxTrials ? Failure.Power((int)trials) : throw new RuntimeException(Messages.TooManyValues(MaxTrials));
    }

    public override Rational Pick(RandomNumbers random)
    {
        if (Failure.Numerator.IsZero) return new Rational(1, 1);
        var trials = Math.Floor(Math.Log(1 - random.NextDouble()) / double.LogP1(-_chance.ToDouble())) + 1;
        return double.IsFinite(trials) ? new Rational((BigInteger)trials, 1) : throw new RuntimeException(Messages.DoubleOverflow);
    }

    public override bool Equals(object? other) => other is GeometricDistribution geometric && geometric._chance == _chance;
    public override int GetHashCode() => _chance.GetHashCode();
    public override string ToString() => $"geometricDistribution({Values.Format(_chance)})";
}
