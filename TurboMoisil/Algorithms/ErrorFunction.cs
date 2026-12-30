namespace TurboMoisil.Algorithms;

/// <summary>The area under the bell curve, with almost all the digits of a double.</summary>
public static class ErrorFunction
{
    // Below this, the series needs few terms. Above, the continued fraction does.
    private const double SeriesLimit = 2.5;
    private const int FractionTerms = 100;

    /// <summary>The probability between two values, for the mean 0 and the standard deviation 1.</summary>
    public static double NormalBetween(double from, double to)
    {
        var (a, b) = (from / Math.Sqrt(2), to / Math.Sqrt(2));

        // Far from the mean, two numbers near 1 would lose their digits when subtracted
        if (a >= 0) return (Outside(a) - Outside(b)) / 2;
        if (b <= 0) return (Outside(-b) - Outside(-a)) / 2;
        return (Inside(b) + Inside(-a)) / 2;
    }

    // The probability from -x to x, for x that is not negative: erf(x)
    private static double Inside(double x) => x < SeriesLimit ? Series(x) : 1 - Fraction(x);

    // The probability outside -x and x: erfc(x)
    private static double Outside(double x) => x < SeriesLimit ? 1 - Series(x) : Fraction(x);

    private static double Series(double x)
    {
        var (sum, term) = (x, x);
        for (var n = 1; term > sum * 1e-17; n++)
        {
            term *= 2 * x * x / (2 * n + 1);
            sum += term;
        }
        return 2 / Math.Sqrt(Math.PI) * Math.Exp(-x * x) * sum;
    }

    private static double Fraction(double x)
    {
        if (double.IsInfinity(x)) return 0;
        var rest = x;
        for (var n = FractionTerms; n > 0; n--) rest = x + n / 2.0 / rest;
        return Math.Exp(-x * x) / Math.Sqrt(Math.PI) / rest;
    }
}
