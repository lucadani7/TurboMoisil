using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Symbolic;

/// <summary>The power series of a function in x - point, which must be the same on both sides of the point.</summary>
internal static class SeriesNearPoint
{
    /// <summary>All the terms up to the given degree. Only whole powers are allowed, but they can be negative.</summary>
    public static PowerSeries Find(Formula formula, Symbol symbol, Formula point, int degree)
    {
        var right = OneSide(formula, symbol, point, degree, isRight: true);

        // sqrt(x**2) is x on the right and -x on the left, so one side is not enough
        var left = OneSide(formula, symbol, point, degree, isRight: false);
        return IsSame(right, left, degree) ? right : throw new RuntimeException(Messages.NoSeries);
    }

    /// <summary>The coefficient of (x - point)**power.</summary>
    public static Formula Coefficient(PowerSeries series, int power) =>
        series.Terms.FirstOrDefault(term => term.Power.Equals(new Rational(power, 1))).Coefficient ?? Number.Zero;

    // The builder needs a positive symbol, so on the left x is point - small
    private static PowerSeries OneSide(Formula formula, Symbol symbol, Formula point, int degree, bool isRight)
    {
        var small = new Symbol(symbol.Name + "'");
        var shifted = Simplifier.Substitute(formula, symbol.Name, isRight ? Algebra.Add(point, small) : Algebra.Subtract(point, small));
        var end = new Rational(degree, 1);
        var series = SeriesBuilder.WithEnoughTerms(small, null, Math.Max(degree, 0) + 1, builder =>
            builder.Build(shifted) is var result && (result.Order is not { } order || order.CompareTo(end) > 0) ? result : null);
        return series.Terms.All(term => term.Power.Denominator.IsOne) ? series : throw new RuntimeException(Messages.NoSeries);
    }

    private static bool IsSame(PowerSeries right, PowerSeries left, int degree)
    {
        var powers = right.Terms.Concat(left.Terms).Select(term => (int)term.Power.Numerator).Where(power => power <= degree).Distinct();
        return powers.All(power =>
        {
            var other = Coefficient(left, power);
            if (power % 2 != 0) other = Algebra.Negate(other);
            return Simplifier.IsZero(Algebra.Subtract(Coefficient(right, power), other)) != false;
        });
    }
}
