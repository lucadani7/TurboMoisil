using TurboMoisil.Algorithms;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Symbolic;

/// <summary>Legendre's polynomials: 1, x, (3*x**2 - 1)/2 and so on. Each one comes from the two before it.</summary>
internal static class Legendre
{
    private const int MaxDegree = 200;

    public static Formula Find(int degree, Formula argument, Action<string>? step)
    {
        if (degree is < 0 or > MaxDegree) throw new RuntimeException(Messages.MustBeBetween("n", 0, MaxDegree));

        // k*P(k) = (2*k - 1)*x*P(k - 1) - (k - 1)*P(k - 2)
        Formula previous = Number.One, current = argument;
        if (degree == 0) return previous;
        for (var k = 2; k <= degree; k++)
        {
            var next = Algebra.Subtract(
                Algebra.Multiply(new Number(new Rational(2 * k - 1, k)), argument, current),
                Algebra.Multiply(new Number(new Rational(k - 1, k)), previous));
            (previous, current) = (current, Simplifier.Expand(next));
            step?.Invoke(Steps.Legendre(k, current));
        }
        return current;
    }
}
