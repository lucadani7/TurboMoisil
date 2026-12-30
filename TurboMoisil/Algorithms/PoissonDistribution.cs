using System.Numerics;
using TurboMoisil.Language;
using TurboMoisil.Runtime;
using TurboMoisil.Symbolic;

namespace TurboMoisil.Algorithms;

/// <summary>How many times something happens, if it happens at random moments and its mean is known.</summary>
public sealed class PoissonDistribution : Distribution
{
    private const int MaxTerms = 10_000;

    private readonly Rational _mean;

    public PoissonDistribution(Rational mean)
    {
        RequirePositive("The mean", mean);
        _mean = mean;
    }

    public override Rational Mean(Action<string>? step) => _mean;
    public override Rational Variance(Action<string>? step) => _mean;

    public override Expression Probability(Rational value) => value.Denominator.IsOne ? Probability(value, value) : Expression.From(new Rational(0, 1));

    public override Expression Probability(Rational? from, Rational? to)
    {
        var first = from is { } least ? BigInteger.Max(-(-least).Floor(), 0) : BigInteger.Zero;
        if (to is not { } most) return Expression.From(BigInteger.One) - Between(0, first - 1);
        return Between(first, most.Floor());
    }

    // e ** -mean * mean ** k / k!, for each k
    private Expression Between(BigInteger first, BigInteger last)
    {
        if (last < first || last.Sign < 0) return Expression.From(new Rational(0, 1));
        if (last > MaxTerms) throw new RuntimeException(Messages.TooManyValues(MaxTerms));

        // For mean = a / b, all the terms have the denominator b ** last * last!, so only integers are added
        var (a, b) = (_mean.Numerator, _mean.Denominator);
        var (sum, term, common) = (BigInteger.Zero, BigInteger.One, BigInteger.One);
        for (var k = BigInteger.Zero; k <= last; k++)
        {
            if (!k.IsZero)
            {
                term *= a;
                sum *= b * k;
                common *= b * k;
            }
            if (k >= first) sum += term;
        }
        return Expression.From(new Rational(sum, common)) * Expression.Function("exp", Expression.From(-_mean));
    }

    protected override Distribution? Plus(Distribution other) => other is PoissonDistribution poisson ? new PoissonDistribution(_mean + poisson._mean) : null;

    // The moments until the next one are exponential, so they are added until the time is over
    public override Rational Pick(RandomNumbers random)
    {
        if (_mean.CompareTo(new Rational(MaxTerms, 1)) > 0) throw new RuntimeException(Messages.TooManyValues(MaxTerms));
        var count = 0;
        for (var time = NextExponential(random); time <= _mean.ToDouble(); time += NextExponential(random)) count++;
        return new Rational(count, 1);
    }

    public override bool Equals(object? other) => other is PoissonDistribution poisson && poisson._mean == _mean;
    public override int GetHashCode() => _mean.GetHashCode();
    public override string ToString() => $"poissonDistribution({Values.Format(_mean)})";
}
