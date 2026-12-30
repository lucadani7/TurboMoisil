using System.Numerics;
using TurboMoisil.Language;
using TurboMoisil.Runtime;
using TurboMoisil.Symbolic;

namespace TurboMoisil.Algorithms;

/// <summary>
/// Means, variances and the closest line. From integers and fractions the results are exact, and from doubles they are doubles.
/// The type checker has already made two lists have the same type of numbers.
/// </summary>
public static class Statistics
{
    // ---------- Means ----------

    public static object Mean(List<object?> values, Action<string>? step)
    {
        RequireElements("mean", values, 1);
        var sum = Sum(values);
        var mean = Divide(sum, values.Count);
        step?.Invoke(Steps.Mean(values.Count, sum, mean));
        return mean;
    }

    public static object WeightedMean(List<object?> values, List<object?> weights, Action<string>? step)
    {
        RequireElements("weightedMean", values, 1);
        RequireSameLength(values, weights);
        if (weights.Exists(weight => Values.Compare(weight, BigInteger.Zero) < 0)) throw new RuntimeException(Messages.CannotBeNegative("A weight"));
        var total = Sum(weights);
        if (IsZero(total)) throw new RuntimeException(Messages.ZeroWeights);
        var sum = Sum(Products(values, weights));
        var mean = Divide(sum, total);
        step?.Invoke(Steps.WeightedMean(sum, total, mean));
        return mean;
    }

    /// <summary>For n numbers, the root of order n of their product.</summary>
    public static object GeometricMean(List<object?> values, Action<string>? step)
    {
        RequirePositive("geometricMean", values);

        // The product of many doubles would be too large for a double
        if (values[0] is double) return Math.Exp(values.Average(value => Math.Log((double)value!)));
        var product = Arithmetic.Combine(TokenType.Star, values, 1);
        var mean = Expression.Power(Expression.From(product), Expression.From(new Rational(1, values.Count)));
        step?.Invoke(Steps.GeometricMean(values.Count, product, mean));
        return mean;
    }

    public static object HarmonicMean(List<object?> values, Action<string>? step)
    {
        RequirePositive("harmonicMean", values);
        var sum = Sum([.. values.Select(value => Divide(BigInteger.One, value!))]);
        var mean = Divide((BigInteger)values.Count, sum);
        step?.Invoke(Steps.HarmonicMean(values.Count, sum, mean));
        return mean;
    }

    public static object Median(List<object?> values, Action<string>? step)
    {
        RequireElements("median", values, 1);
        List<object?> sorted = [.. values.Order(Values.Order)];
        step?.Invoke(Steps.InOrder(sorted));
        var middle = sorted.Count / 2;
        if (sorted.Count % 2 == 1)
        {
            step?.Invoke(Steps.Middle(sorted[middle]));
            return ToQuotient(sorted[middle]!);
        }
        var (left, right) = (sorted[middle - 1]!, sorted[middle]!);
        var median = Divide(Arithmetic.Binary(TokenType.Plus, left, right), 2);
        step?.Invoke(Steps.TwoInMiddle(left, right, median));
        return median;
    }

    /// <summary>
    /// The value with a part p of the numbers before it. If the place falls between two numbers, the result is between them too.
    /// NumPy, R and Excel use the same definition, but there are others.
    /// </summary>
    public static object Quantile(List<object?> values, object part, Action<string>? step)
    {
        // 0.9 is taken as it looks, and not as the nearest double
        var p = part is double shown ? Rational.FromDecimal(shown) : (Rational)part;
        if (p.CompareTo(new Rational(0, 1)) < 0 || p.CompareTo(new Rational(1, 1)) > 0) throw new RuntimeException(Messages.PartOutside);
        return Quantiles("quantile", values, [p], step)[0]!;
    }

    public static List<object?> Quartiles(List<object?> values, Action<string>? step) =>
        Quantiles("quartiles", values, [new Rational(1, 4), new Rational(1, 2), new Rational(3, 4)], step);

    private static List<object?> Quantiles(string function, List<object?> values, List<Rational> parts, Action<string>? step)
    {
        RequireElements(function, values, 1);
        List<object?> sorted = [.. values.Order(Values.Order)];
        step?.Invoke(Steps.InOrder(sorted));
        return [.. parts.Select(object? (part) => At(sorted, part, step))];
    }

    private static object At(List<object?> sorted, Rational part, Action<string>? step)
    {
        var place = new Rational(sorted.Count - 1, 1) * part;
        var position = (int)place.Floor();
        var left = sorted[position]!;
        if (place.Denominator.IsOne)
        {
            step?.Invoke(Steps.ExactPlace(part, sorted.Count, position, left));
            return ToQuotient(left);
        }

        var right = sorted[position + 1]!;
        var rest = place - new Rational(position, 1);
        var difference = Arithmetic.Binary(TokenType.Minus, right, left);
        var result = Arithmetic.Binary(TokenType.Plus, left, Arithmetic.Binary(TokenType.Star, rest, difference));
        step?.Invoke(Steps.BetweenPlaces(part, sorted.Count, place, left, right, rest, result));
        return result;
    }

    // ---------- How often ----------

    public static SortedDictionary<object, object?> Frequencies(List<object?> values)
    {
        var result = new SortedDictionary<object, object?>(Values.Order);
        foreach (var value in values) result[value!] = result.GetValueOrDefault(value!) is BigInteger count ? count + 1 : BigInteger.One;
        return result;
    }

    /// <summary>The values that appear most often, from the smallest.</summary>
    public static List<object?> Modes(List<object?> values)
    {
        RequireElements("modes", values, 1);
        var frequencies = Frequencies(values);
        var most = frequencies.Values.Max(count => (BigInteger)count!);
        return [.. frequencies.Where(pair => (BigInteger)pair.Value! == most).Select(pair => pair.Key)];
    }

    // ---------- How far from the mean ----------

    /// <summary>The variance divides by the number of values, and the one of a sample by one less.</summary>
    public static object Variance(string function, List<object?> values, bool isSample, Action<string>? step)
    {
        RequireElements(function, values, isSample ? 2 : 1);
        var variance = Covariance(values, values, isSample);
        if (step is not null) ExplainVariance(values, isSample, variance, step);
        return variance;
    }

    public static object StandardDeviation(string function, List<object?> values, bool isSample, Action<string>? step)
    {
        var variance = Variance(function, values, isSample, step);
        var deviation = Arithmetic.SquareRoot(variance);
        step?.Invoke(Steps.DeviationFromVariance(variance, deviation));
        return deviation;
    }

    private static void ExplainVariance(List<object?> values, bool isSample, object variance, Action<string> step)
    {
        var mean = Mean(values, step);
        List<object?> squares = [.. values.Select(value => Square(Arithmetic.Binary(TokenType.Minus, value!, mean)))];
        step(Steps.SquaredDifferences(squares));
        step(Steps.Variance(Sum(squares), values.Count, isSample, variance));
    }

    // ---------- Two lists ----------

    public static object Covariance(List<object?> xs, List<object?> ys)
    {
        RequireElements("covariance", xs, 1);
        RequireSameLength(xs, ys);
        return Covariance(xs, ys, isSample: false);
    }

    public static object Correlation(List<object?> xs, List<object?> ys, Action<string>? step)
    {
        RequireElements("correlation", xs, 2);
        RequireSameLength(xs, ys);
        var (varianceX, varianceY) = (Covariance(xs, xs, isSample: false), Covariance(ys, ys, isSample: false));
        if (IsZero(varianceX) || IsZero(varianceY)) throw new RuntimeException(Messages.EqualValues("correlation"));
        var covariance = Covariance(xs, ys, isSample: false);

        // Rounding could give 1.0000000000000002
        object correlation = covariance is double both
            ? Math.Clamp(both / (Math.Sqrt((double)varianceX) * Math.Sqrt((double)varianceY)), -1, 1)
            : Arithmetic.Divide(covariance, Arithmetic.SquareRoot(Arithmetic.Binary(TokenType.Star, varianceX, varianceY)));
        step?.Invoke(Steps.Correlation(covariance, varianceX, varianceY, correlation));
        return correlation;
    }

    /// <summary>The line with the smallest sum of the squares of the vertical distances to the points.</summary>
    public static Expression LinearRegression(List<object?> xs, List<object?> ys, Expression x, Action<string>? step)
    {
        RequireElements("linearRegression", xs, 2);
        RequireSameLength(xs, ys);
        var variance = Covariance(xs, xs, isSample: false);
        if (IsZero(variance)) throw new RuntimeException(Messages.VerticalLine);
        var covariance = Covariance(xs, ys, isSample: false);
        var (meanX, meanY) = (Mean(xs, null), Mean(ys, null));
        var slope = Divide(covariance, variance);
        var constant = Arithmetic.Binary(TokenType.Minus, meanY, Arithmetic.Binary(TokenType.Star, slope, meanX));
        if (step is not null)
        {
            step(Steps.TwoMeans(meanX, meanY));
            step(Steps.Slope(covariance, variance, slope));
            step(Steps.PassesThroughMeans(meanX, meanY, slope, constant));
        }
        return Expression.From(slope) * x + Expression.From(constant);
    }

    // The mean of the products of the differences from the two means
    private static object Covariance(List<object?> xs, List<object?> ys, bool isSample)
    {
        var count = xs.Count;
        var divisor = isSample ? count - 1 : count;
        if (xs[0] is double)
        {
            var (meanX, meanY) = ((double)Mean(xs, null), (double)Mean(ys, null));
            var products = xs.Zip(ys, object? (x, y) => ((double)x! - meanX) * ((double)y! - meanY));
            return Divide(Sum([.. products]), divisor);
        }

        // The same thing, but with few fractions. For doubles, it would lose digits.
        var sum = Arithmetic.Binary(TokenType.Star, (BigInteger)count, Sum(Products(xs, ys)));
        var difference = Arithmetic.Binary(TokenType.Minus, sum, Arithmetic.Binary(TokenType.Star, Sum(xs), Sum(ys)));
        return Divide(difference, (BigInteger)count * divisor);
    }

    // ---------- Numbers ----------

    private static object Sum(List<object?> values) => Arithmetic.Combine(TokenType.Plus, values, 0);

    private static List<object?> Products(List<object?> a, List<object?> b) =>
        [.. a.Zip(b, object? (x, y) => Arithmetic.Binary(TokenType.Star, x!, y!))];

    private static object Square(object value) => Arithmetic.Binary(TokenType.Star, value, value);

    private static object Divide(object a, BigInteger b) => Arithmetic.Divide(a, b);
    private static object Divide(object a, object b) => Arithmetic.Divide(a, b);

    // The median of integers is a fraction, even when it is one of them
    private static object ToQuotient(object value) => value is BigInteger n ? new Rational(n, 1) : value;

    private static bool IsZero(object number) => Values.Compare(number, BigInteger.Zero) == 0;

    // ---------- Requirements ----------

    private static void RequireElements(string function, List<object?> values, int least)
    {
        if (values.Count < least) throw new RuntimeException(least == 1 ? Messages.NeedsElements(function) : Messages.NeedsTwoElements(function));
    }

    private static void RequirePositive(string function, List<object?> values)
    {
        RequireElements(function, values, 1);
        if (values.Exists(value => Values.Compare(value, BigInteger.Zero) <= 0)) throw new RuntimeException(Messages.NeedsPositive(function));
    }

    private static void RequireSameLength(List<object?> a, List<object?> b)
    {
        if (a.Count != b.Count) throw new RuntimeException(Messages.NeedsPairs(a.Count, b.Count));
    }
}
