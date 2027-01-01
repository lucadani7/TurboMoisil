namespace TurboMoisil.Symbolic;

/// <summary>
/// What is learned by heart about infinity/infinity: logarithms grow slower than any power of x,
/// and powers of x grow slower than exponentials, like 2**x or e**(3*x).
/// </summary>
internal static class KnownGrowth
{
    public enum Speed { Logarithm, Power, Exponential }

    /// <summary>How fast a product goes to infinity together with x. Null if it is not clear at first sight.</summary>
    public static Speed? Find(Formula formula, Symbol symbol)
    {
        Speed? speed = null;
        foreach (var factor in Algebra.FactorsOf(formula).Where(factor => Univariate.Depends(factor, symbol)))
        {
            // x*ln(x) grows a little faster than x, so two different speeds are not compared here
            if (FindForFactor(factor, symbol) is not { } own || speed is { } other && other != own) return null;
            speed = own;
        }
        return speed;
    }

    private static Speed? FindForFactor(Formula factor, Symbol symbol)
    {
        if (factor is Power exponential && !Univariate.Depends(exponential.Base, symbol))
        {
            return IsPolynomial(exponential.Exponent, symbol) ? Speed.Exponential : null;
        }
        var (@base, exponent) = Algebra.Split(factor);
        if (exponent is not Number { Sign: > 0 }) return null;
        if (@base is FunctionCall { Name: "ln", Argument: var argument }) return IsPolynomial(argument, symbol) ? Speed.Logarithm : null;
        return IsPolynomial(@base, symbol) ? Speed.Power : null;
    }

    private static bool IsPolynomial(Formula formula, Symbol symbol) => Univariate.Coefficients(formula, symbol) is { Count: > 1 };
}
