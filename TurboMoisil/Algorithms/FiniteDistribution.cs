using System.Numerics;
using TurboMoisil.Language;
using TurboMoisil.Runtime;
using TurboMoisil.Symbolic;

namespace TurboMoisil.Algorithms;

/// <summary>
/// A random variable with a list of possible values. The chance of each value is its weight divided by the total,
/// so most calculations are only with integers.
/// </summary>
public sealed class FiniteDistribution : Distribution
{
    private const int MaxValues = 1_000_000;
    private const int MaxTrials = 10_000; // the numbers have thousands of digits by then
    private const int MaxShownTerms = 20;

    private readonly Rational[] _values; // from the smallest
    private readonly BigInteger[] _weights;
    private readonly BigInteger _total;
    private BigInteger[]? _sums; // for each value, its weight and those before it

    private FiniteDistribution(IEnumerable<KeyValuePair<Rational, BigInteger>> weights)
    {
        KeyValuePair<Rational, BigInteger>[] possible = [.. weights.Where(pair => !pair.Value.IsZero).OrderBy(pair => pair.Key)];

        // Without a common divisor, equal distributions have equal weights. The two ends usually have none already.
        var divisor = BigInteger.GreatestCommonDivisor(possible[0].Value, possible[^1].Value);
        foreach (var (_, weight) in possible)
        {
            divisor = BigInteger.GreatestCommonDivisor(divisor, weight);
            if (divisor.IsOne) break;
        }
        _values = [.. possible.Select(pair => pair.Key)];
        _weights = [.. possible.Select(pair => pair.Value / divisor)];
        _total = _weights.Aggregate(BigInteger.Zero, (sum, weight) => sum + weight);
    }

    // ---------- Kinds ----------

    /// <summary>From a table. A value can appear more than once.</summary>
    public static FiniteDistribution Of(List<object?> values, List<object?> probabilities)
    {
        if (values.Count != probabilities.Count) throw new RuntimeException(Messages.NeedsPairs(values.Count, probabilities.Count));
        if (values.Count == 0) throw new RuntimeException(Messages.NeedsElements("distribution"));
        var chances = Chances(probabilities);
        var denominator = chances.Aggregate(BigInteger.One, (common, chance) => common / BigInteger.GreatestCommonDivisor(common, chance.Denominator) * chance.Denominator);
        var weights = new Dictionary<Rational, BigInteger>();
        foreach (var (value, chance) in values.Zip(chances))
        {
            var exact = Exact(value!);
            weights[exact] = weights.GetValueOrDefault(exact) + chance.Numerator * (denominator / chance.Denominator);
        }
        return new FiniteDistribution(weights);
    }

    /// <summary>All the integers between two others are equally likely, like for a die.</summary>
    public static FiniteDistribution Uniform(BigInteger from, BigInteger to)
    {
        if (from > to) throw new RuntimeException(Messages.RandomBackwards(from, to));
        if (to - from >= MaxValues) throw new RuntimeException(Messages.TooManyValues(MaxValues));
        return new FiniteDistribution(Enumerable.Range(0, (int)(to - from) + 1).Select(i => Pair(from + i, 1)));
    }

    /// <summary>How many of some independent trials succeed, if each has the same chance.</summary>
    public static FiniteDistribution Binomial(BigInteger trials, Rational chance)
    {
        var count = Count("The number of trials", trials);
        var (success, failure) = (chance.Numerator, chance.Denominator - chance.Numerator);
        if (failure.IsZero) return new FiniteDistribution([Pair(count, 1)]);

        // Each weight comes from the one before it, without large factorials
        var weights = new List<KeyValuePair<Rational, BigInteger>>(count + 1);
        var weight = BigInteger.Pow(failure, count);
        for (var k = 0; k <= count; k++)
        {
            weights.Add(Pair(k, weight));
            weight = weight * (count - k) * success / ((k + 1) * failure);
        }
        return new FiniteDistribution(weights);
    }

    /// <summary>How many good items are among those drawn, without putting any back.</summary>
    public static FiniteDistribution Hypergeometric(BigInteger total, BigInteger good, BigInteger drawn)
    {
        var (all, kept, taken) = (Count("The number of items", total), Count("The number of good items", good), Count("The number of drawn items", drawn));
        if (kept > all || taken > all) throw new RuntimeException(Messages.MoreThanTotal(all));
        var least = Math.Max(0, taken - (all - kept));
        var most = Math.Min(kept, taken);
        var weights = new List<KeyValuePair<Rational, BigInteger>>();
        var weight = Combinatorics.Binomial(kept, least) * Combinatorics.Binomial(all - kept, taken - least);
        for (var k = least; k <= most; k++)
        {
            weights.Add(Pair(k, weight));
            weight = weight * (kept - k) * (taken - k) / ((BigInteger)(k + 1) * (all - kept - taken + k + 1));
        }
        return new FiniteDistribution(weights);
    }

    protected override Distribution? Plus(Distribution other) => other is FiniteDistribution finite ? Sum(this, finite) : null;

    private static FiniteDistribution Sum(FiniteDistribution a, FiniteDistribution b)
    {
        if ((long)a._values.Length * b._values.Length > MaxValues) throw new RuntimeException(Messages.TooManyValues(MaxValues));
        var weights = new Dictionary<Rational, BigInteger>();
        for (var i = 0; i < a._values.Length; i++)
        {
            for (var j = 0; j < b._values.Length; j++)
            {
                var value = a._values[i] + b._values[j];
                weights[value] = weights.GetValueOrDefault(value) + a._weights[i] * b._weights[j];
            }
        }
        return new FiniteDistribution(weights);
    }

    private static KeyValuePair<Rational, BigInteger> Pair(BigInteger value, BigInteger weight) => new(new Rational(value, 1), weight);

    private static int Count(string name, BigInteger number)
    {
        if (number.Sign < 0) throw new RuntimeException(Messages.CannotBeNegative(name));
        return number <= MaxTrials ? (int)number : throw new RuntimeException(Messages.TooManyValues(MaxTrials));
    }

    // ---------- Questions ----------

    public override Expression Probability(Rational value) => Probability(value, value);

    public override Expression Probability(Rational? from, Rational? to)
    {
        var sum = BigInteger.Zero;
        for (var i = 0; i < _values.Length; i++)
        {
            if (from is { } least && _values[i].CompareTo(least) < 0) continue;
            if (to is { } most && _values[i].CompareTo(most) > 0) break;
            sum += _weights[i];
        }
        return Expression.From(new Rational(sum, _total));
    }

    public override Rational Mean(Action<string>? step)
    {
        var mean = MeanOf(value => value);
        step?.Invoke(Steps.MeanOfValues(Terms(value => Values.Format(value)), mean));
        return mean;
    }

    public override Rational Variance(Action<string>? step)
    {
        var mean = Mean(step);
        var squares = MeanOf(value => value * value);
        var variance = squares - mean * mean;
        step?.Invoke(Steps.MeanOfSquares(Terms(value => $"{Steps.Part(value)} ** 2"), squares));
        step?.Invoke(Steps.VarianceFromSquares(squares, mean, variance));
        return variance;
    }

    private Rational MeanOf(Func<Rational, Rational> of)
    {
        // The values of most distributions are integers, so their denominators are not multiplied each time
        var sums = new Dictionary<BigInteger, BigInteger>();
        for (var i = 0; i < _values.Length; i++)
        {
            var value = of(_values[i]);
            sums[value.Denominator] = sums.GetValueOrDefault(value.Denominator) + value.Numerator * _weights[i];
        }
        var sum = sums.Aggregate(new Rational(0, 1), (total, pair) => total + new Rational(pair.Value, pair.Key));
        return sum / new Rational(_total, 1);
    }

    private string Terms(Func<Rational, string> show)
    {
        var terms = _values.Zip(_weights, (value, weight) => $"{show(value)} * {Steps.Part(new Rational(weight, _total))}").Take(MaxShownTerms);
        return string.Join(" + ", terms) + (_values.Length > MaxShownTerms ? " + ..." : "");
    }

    public override Rational Pick(RandomNumbers random)
    {
        if (_sums is null)
        {
            var sum = BigInteger.Zero;
            _sums = [.. _weights.Select(weight => sum += weight)];
        }
        var place = Array.BinarySearch(_sums, random.Next(1, _total));
        return _values[place >= 0 ? place : ~place];
    }

    public override bool Equals(object? other) =>
        other is FiniteDistribution { _total: var total } distribution && total == _total && distribution._values.AsSpan().SequenceEqual(_values) && distribution._weights.AsSpan().SequenceEqual(_weights);

    public override int GetHashCode() => HashCode.Combine(_values.Length, _values[0], _total);

    public override string ToString() =>
        $"{{{string.Join(", ", _values.Zip(_weights, (value, weight) => $"{Values.Format(value)}: {Values.Format(new Rational(weight, _total))}"))}}}";
}
