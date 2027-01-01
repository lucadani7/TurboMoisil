using System.Numerics;

namespace TurboMoisil.Symbolic;

/// <summary>
/// The absolute value of a formula is kept as sqrt(u**2), so that all the rules for powers also work for it.
/// Here it is recognized, to be written and explained as abs(u).
/// </summary>
internal static class AbsoluteValue
{
    /// <summary>For sqrt((x - 1)**2) it is x - 1 and 1, and for (x**2)**(3/2) it is x and 3. Null if it is not the absolute value of something.</summary>
    public static (Formula Inside, int Exponent)? Find(Formula formula) =>
        formula is Power { Exponent: Number exponent } power ? Find(power.Base, exponent) : null;

    public static (Formula Inside, int Exponent)? Find(Formula @base, Number exponent)
    {
        if (exponent.Fraction is not { Denominator.IsEven: true } || @base is not (Power or Product { Coefficient.IsOne: true }) || @base.HasImaginaryUnit) return null;
        var parts = new List<(Formula Base, int Exponent)>();
        foreach (var factor in Algebra.FactorsOf(@base).Where(factor => factor is not Number))
        {
            // Every part must be a square, and have a whole power after the root
            if (factor is not Power { Base: var inside, Exponent: Number { Integer: { IsEven: true } } own }) return null;
            if (Algebra.Multiply(own, exponent) is not Number { Integer: { } whole } || BigInteger.Abs(whole) > 1000 || whole.IsZero) return null;
            parts.Add((inside, (int)whole));
        }
        var common = parts.Aggregate(0, (result, part) => (int)BigInteger.GreatestCommonDivisor(result, part.Exponent));
        if (common == 0) return null;
        if (parts.TrueForAll(part => part.Exponent < 0)) common = -common;
        return (Algebra.Multiply(parts.Select(part => Algebra.Raise(part.Base, Number.Of(part.Exponent / common)))), common);
    }

    /// <summary>An absolute value from the formula that depends on the symbol and has no other one inside, or null.</summary>
    public static Formula? FindIn(Formula formula, Symbol symbol)
    {
        foreach (var part in formula.Parts)
        {
            if (FindIn(part, symbol) is { } inner) return inner;
        }
        return Find(formula) is not null && Univariate.Depends(formula, symbol) ? formula : null;
    }

    /// <summary>Where u is 0, if u is as simple as x - 2. There, abs(u) has a corner.</summary>
    public static Formula? CornerOf(Formula inside, Symbol symbol) => Univariate.Coefficients(inside, symbol) is [var free, var slope] && slope is Number
        ? Algebra.Divide(Algebra.Negate(free), slope)
        : null;

    /// <summary>x**2/abs(x) is abs(x).</summary>
    public static Formula Cancel(Formula formula)
    {
        if (formula is not Product product) return formula;
        foreach (var factor in product.Factors)
        {
            if (factor is not Power { Base: Power { Exponent: Number } square, Exponent: Number { Sign: < 0 } exponent } || Find(factor) is null) continue;
            var rest = Algebra.Divide(product, factor);
            var (top, bottom) = Simplifier.ToFraction(Algebra.Divide(rest, square));
            if (!bottom.Equals(Simplifier.ToFraction(rest).Denominator)) continue;
            return Cancel(Algebra.Multiply(Algebra.Divide(top, bottom), Algebra.Raise(square, Algebra.Add(exponent, Number.One))));
        }
        return formula;
    }
}
