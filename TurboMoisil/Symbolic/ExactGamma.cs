using TurboMoisil.Algorithms;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Symbolic;

/// <summary>The exact values of the function gamma: gamma(n) is (n - 1)!, and gamma(1/2) is sqrt(pi).</summary>
internal static class ExactGamma
{
    private const int Max = 5000;

    public static Formula Find(Formula argument, Action<string>? step)
    {
        if (argument is not Number { Fraction: { } value } || value.Denominator > 2) throw new RuntimeException(Messages.GammaNotExact(argument.ToString()));
        if (value.Denominator.IsOne && value.Numerator.Sign <= 0) throw new RuntimeException(Messages.GammaPole(argument.ToString()));
        if (value.CompareTo(new Rational(Max, 1)) > 0 || value.CompareTo(new Rational(-Max, 1)) < 0) throw new RuntimeException(Messages.MustBeBetween("x", -Max, Max));

        // gamma(x + 1) = x*gamma(x) goes down to 1 or 1/2, or up from negative numbers
        var one = new Rational(1, 1);
        var factors = one;
        var x = value;
        for (; x.CompareTo(one) > 0; x -= one) factors *= x - one;
        for (; x.Numerator.Sign < 0; x += one) factors /= x;
        var last = x.Denominator.IsOne ? Number.One : Algebra.SquareRoot(Constant.Pi);
        if (!x.Equals(value)) step?.Invoke(Steps.Gamma(argument, new Number(factors), new Number(x), last));
        return Algebra.Multiply(new Number(factors), last);
    }
}
