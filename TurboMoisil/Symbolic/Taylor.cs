using TurboMoisil.Algorithms;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Symbolic;

/// <summary>Taylor polynomials: f(a) + f'(a)*(x - a) + f''(a)/2*(x - a)**2 + ...</summary>
internal static class Taylor
{
    public static Formula Find(Formula formula, Symbol symbol, Formula point, int degree, Action<string>? step)
    {
        if (point.HasImaginaryUnit || Univariate.Depends(point, symbol)) throw new RuntimeException(Messages.PointNotReal(point.ToString()));

        var small = new Symbol(symbol.Name + "'");
        var shifted = Simplifier.Substitute(formula, symbol.Name, Algebra.Add(point, small));
        PowerSeries series;
        try
        {
            series = SeriesBuilder.WithEnoughTerms(small, null, degree + 1, builder =>
                builder.Build(shifted) is var result && (result.Order is not { } order || order.CompareTo(new Rational(degree, 1)) > 0) ? result : null);
        }
        catch (RuntimeException error) when (error.Message != Messages.TooManyTerms)
        {
            throw new RuntimeException(Messages.NoTaylorSeries(formula.ToString(), symbol.Name, point.ToString()));
        }

        // Negative powers or roots mean that the derivatives do not exist there
        if (series.Terms.Any(term => !term.Power.Denominator.IsOne || term.Power.Numerator.Sign < 0))
        {
            throw new RuntimeException(Messages.NoTaylorSeries(formula.ToString(), symbol.Name, point.ToString()));
        }

        var difference = Algebra.Subtract(symbol, point);
        var terms = new List<Formula>();
        var factorial = Number.One as Formula;
        for (var k = 0; k <= degree; k++)
        {
            if (k > 0) factorial = Algebra.Multiply(factorial, Number.Of(k));
            var coefficient = series.Terms.FirstOrDefault(term => term.Power.Equals(new Rational(k, 1))).Coefficient ?? Number.Zero;
            step?.Invoke(Steps.TaylorTerm(k, point, Simplifier.Expand(Algebra.Multiply(coefficient, factorial)), coefficient));
            terms.Add(Algebra.Multiply(coefficient, Algebra.Raise(difference, Number.Of(k))));
        }
        return Algebra.Add(terms);
    }
}
