using TurboMoisil.Runtime;
using TurboMoisil.Symbolic;

namespace TurboMoisil.Algorithms;

/// <summary>The time until something happens, if it happens at random moments. The rate is how many times it happens in a unit of time.</summary>
public sealed class ExponentialDistribution : Distribution
{
    private readonly Rational _rate;

    public ExponentialDistribution(Rational rate)
    {
        RequirePositive("The rate", rate);
        _rate = rate;
    }

    public override Rational Mean(Action<string>? step) => new Rational(1, 1) / _rate;
    public override Rational Variance(Action<string>? step) => new Rational(1, 1) / (_rate * _rate);

    // Among infinitely many possible times, one alone has no chance
    public override Expression Probability(Rational value) => Expression.From(new Rational(0, 1));

    public override Expression Probability(Rational? from, Rational? to) => LongerThan(from ?? new Rational(0, 1)) - (to is { } most ? LongerThan(most) : Expression.From(new Rational(0, 1)));

    private Expression LongerThan(Rational time) =>
        time.Numerator.Sign <= 0 ? Expression.From(new Rational(1, 1)) : Expression.Function("exp", Expression.From(-_rate * time));

    public override Rational Pick(RandomNumbers random) => Rounded(NextExponential(random) / _rate.ToDouble());

    public override bool Equals(object? other) => other is ExponentialDistribution exponential && exponential._rate == _rate;
    public override int GetHashCode() => _rate.GetHashCode();
    public override string ToString() => $"exponentialDistribution({Values.Format(_rate)})";
}
