using TurboMoisil.Runtime;
using TurboMoisil.Symbolic;

namespace TurboMoisil.Algorithms;

/// <summary>
/// The bell curve, for things made of many small causes, like heights or errors of measuring.
/// Its probabilities cannot be written with roots and powers, so they are doubles.
/// </summary>
public sealed class NormalDistribution : Distribution
{
    private readonly Rational _mean;
    private readonly Rational _variance; // and not the deviation, which is not always a fraction for a sum

    private NormalDistribution(Rational mean, Rational variance) => (_mean, _variance) = (mean, variance);

    public static NormalDistribution Of(Rational mean, Rational deviation)
    {
        RequirePositive("The standard deviation", deviation);
        return new NormalDistribution(mean, deviation * deviation);
    }

    public override Rational Mean(Action<string>? step) => _mean;
    public override Rational Variance(Action<string>? step) => _variance;

    // Among infinitely many possible values, one alone has no chance
    public override Expression Probability(Rational value) => Expression.From(new Rational(0, 1));

    public override Expression Probability(Rational? from, Rational? to) => Expression.From(ErrorFunction.NormalBetween(
        from is { } least ? Deviations(least) : double.NegativeInfinity,
        to is { } most ? Deviations(most) : double.PositiveInfinity));

    // How many standard deviations a value is above the mean
    private double Deviations(Rational value) => (value - _mean).ToDouble() / Math.Sqrt(_variance.ToDouble());

    protected override Distribution? Plus(Distribution other) =>
        other is NormalDistribution normal ? new NormalDistribution(_mean + normal._mean, _variance + normal._variance) : null;

    // The method of Box and Muller
    public override Rational Pick(RandomNumbers random)
    {
        var length = Math.Sqrt(2 * NextExponential(random));
        return Rounded(_mean.ToDouble() + Math.Sqrt(_variance.ToDouble()) * length * Math.Cos(2 * Math.PI * random.NextDouble()));
    }

    public override bool Equals(object? other) => other is NormalDistribution normal && normal._mean == _mean && normal._variance == _variance;
    public override int GetHashCode() => HashCode.Combine(_mean, _variance);
    public override string ToString() => $"normalDistribution({Values.Format(_mean)}, {Values.Format(StandardDeviation(null))})";
}
