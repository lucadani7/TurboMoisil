using TurboMoisil.Algorithms;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Symbolic;

/// <summary>Laurent series, which can also have negative powers of x - point, and residues. The point can be complex.</summary>
internal static class Laurent
{
    public static Formula Find(Formula formula, Symbol symbol, Formula point, int degree, Action<string>? step)
    {
        RequirePoint(point, symbol);
        var (series, isEssential) = SeriesAt(formula, symbol, point, degree);
        step?.Invoke(Kind(series, isEssential, symbol, point));

        // An essential singularity has negative powers without end, so they stop at the same degree
        var difference = Algebra.Subtract(symbol, point);
        return Algebra.Add([.. series.Terms
            .Select(term => (Power: (int)term.Power.Numerator, term.Coefficient))
            .Where(term => term.Power <= degree && (!isEssential || term.Power >= -degree))
            .Select(term => Algebra.Multiply(term.Coefficient, Algebra.Raise(difference, Number.Of(term.Power))))]);
    }

    /// <summary>The coefficient of 1/(x - point).</summary>
    public static Formula Residue(Formula formula, Symbol symbol, Formula point, Action<string>? step)
    {
        while (true)
        {
            if (point.Contains(Constant.Infinity.Equals))
            {
                // With x = 1/u, infinity becomes 0
                var inverse = Algebra.Raise(symbol, Number.MinusOne);
                var changed = Simplifier.Substitute(formula, symbol.Name, inverse);
                changed = Algebra.Negate(Algebra.Multiply(changed, inverse, inverse));
                step?.Invoke(Steps.ResidueAtInfinity(symbol, changed));
                formula = changed;
                point = Number.Zero;
                continue;
            }

            RequirePoint(point, symbol);
            var (series, isEssential) = SeriesAt(formula, symbol, point, -1);
            var residue = SeriesNearPoint.Coefficient(series, -1);
            if (step is null) return residue;
            step(Kind(series, isEssential, symbol, point));
            var order = isEssential ? 0 : OrderOfPole(series);
            step(order > 0 ? Steps.ResidueAtPole(symbol, point, order, residue) : Steps.ResidueFromSeries(symbol, point, residue));
            return residue;
        }
    }

    /// <summary>The coefficients of 1/(x - point), 1/(x - point)**2 and so on.</summary>
    public static List<Formula> PrincipalPart(Formula formula, Symbol symbol, Formula point)
    {
        var series = SeriesNearPoint.Find(formula, symbol, point, -1);
        return [.. Enumerable.Range(1, OrderOfPole(series)).Select(power => SeriesNearPoint.Coefficient(series, -power))];
    }

    private static void RequirePoint(Formula point, Symbol symbol)
    {
        if (point.Contains(Constant.Infinity.Equals)) throw new RuntimeException(Messages.LaurentAtInfinity(symbol.Name));
        if (Univariate.Depends(point, symbol)) throw new RuntimeException(Messages.PointDepends(point.ToString(), symbol.Name));
    }

    private static int OrderOfPole(PowerSeries series) =>
        series.Terms.Count > 0 && series.Terms[0].Power.Numerator is { Sign: < 0 } power ? -(int)power : 0;

    private static string Kind(PowerSeries series, bool isEssential, Symbol symbol, Formula point) =>
        isEssential ? Steps.EssentialSingularity(symbol, point)
        : OrderOfPole(series) is > 0 and var order ? Steps.Pole(symbol, point, order)
        : Steps.NoPole(symbol, point);

    private static (PowerSeries Series, bool IsEssential) SeriesAt(Formula formula, Symbol symbol, Formula point, int degree)
    {
        try
        {
            return (SeriesNearPoint.Find(formula, symbol, point, degree), false);
        }
        catch (RuntimeException error) when (error.Message == Messages.NoSeries)
        {
            return EssentialSeries(formula, symbol, point, degree) is { } series
                ? (series, true)
                : throw new RuntimeException(Messages.NoLaurentSeries(formula.ToString(), symbol.Name, point.ToString()));
        }
    }

    // e**(1/x) is a Taylor series in u = 1/x. When there is no other singularity, this is true everywhere except at the point.
    private static PowerSeries? EssentialSeries(Formula formula, Symbol symbol, Formula point, int degree)
    {
        var shifted = Simplifier.Substitute(formula, symbol.Name, Algebra.Add(point, symbol));
        if (!HasNoOtherSingularity(shifted, symbol)) return null;
        var inverse = Simplifier.Substitute(shifted, symbol.Name, Algebra.Raise(symbol, Number.MinusOne));
        try
        {
            var series = SeriesNearPoint.Find(inverse, symbol, Number.Zero, Math.Max(degree, 1));
            return new PowerSeries([.. series.Terms.Reverse().Select(term => (-term.Power, term.Coefficient))], null);
        }
        catch (RuntimeException error) when (error.Message == Messages.NoSeries)
        {
            return null;
        }
    }

    // Allows only powers of x below the line, and only sin, cos and e**x, which exist everywhere
    private static bool HasNoOtherSingularity(Formula formula, Symbol symbol)
    {
        if (!Univariate.Depends(formula, symbol)) return true;
        var isGood = formula switch
        {
            Power { Exponent: Number { Integer: { } exponent } } power => exponent.Sign > 0 || IsOnlyPower(power.Base),
            Power power => Algebra.IsPositive(power.Base),
            FunctionCall call => call.Name is "sin" or "cos",
            _ => true
        };
        return isGood && formula.Parts.All(part => HasNoOtherSingularity(part, symbol));

        bool IsOnlyPower(Formula bottom) => Algebra.FactorsOf(Simplifier.ToFraction(bottom).Numerator)
            .All(factor => Algebra.Split(factor).Base.Equals(symbol) || !Univariate.Depends(factor, symbol));
    }
}
