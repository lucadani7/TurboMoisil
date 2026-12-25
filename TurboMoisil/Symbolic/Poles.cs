using System.Numerics;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Symbolic;

/// <summary>
/// The poles of a fraction top/bottom, and the coefficients of its simple fractions. The first form of the fraction
/// helps when the bottom has lost its factors: (z - 2)*(z**2 - 2*z*cos(1) + 1) is easy to solve only like this.
/// </summary>
internal sealed class Poles(Formula top, Formula bottom, Symbol variable, Formula firstForm)
{
    private const int MaxOrder = 50;

    private Formula _fraction = Algebra.Divide(top, bottom);

    /// <summary>All the poles, complex ones too.</summary>
    public List<Formula> Find()
    {
        if (!Univariate.Depends(bottom, variable)) return [];
        try
        {
            return Roots(bottom);
        }
        catch (RuntimeException)
        {
            return FindFromFactors() ?? throw new RuntimeException(Messages.PolesNotFound(Algebra.Divide(top, bottom).ToString()));
        }
    }

    private List<Formula> Roots(Formula formula) => Solver.Solve(formula, [], variable, NumberSet.Complex, null, null).Solutions;

    private List<Formula>? FindFromFactors()
    {
        if (firstForm.HasDecimals) return null;
        var factors = new List<Formula>();
        firstForm.Contains(part =>
        {
            if (part is Power { Exponent: Number { Sign: < 0 } } power && Univariate.Depends(power.Base, variable) && !factors.Contains(power.Base)) factors.Add(power.Base);
            return false;
        });
        try
        {
            var poles = new List<Formula>();
            foreach (var root in factors.SelectMany(Roots))
            {
                if (!poles.Exists(pole => Simplifier.IsZero(Algebra.Subtract(pole, root)) == true)) poles.Add(root);
            }
            _fraction = firstForm;
            return poles;
        }
        catch (RuntimeException)
        {
            return null;
        }
    }

    /// <summary>The coefficients of 1/(x - pole), 1/(x - pole)**2 and so on, or null if they are not found.</summary>
    public List<Formula>? PartAt(Formula pole)
    {
        if (!bottom.HasDecimals && !pole.HasDecimals)
        {
            return Laurent.PrincipalPart(_fraction, variable, pole) is { Count: < MaxOrder } part ? part : null;
        }

        // An approximate pole is never exactly a zero of the bottom, so divide by the derivative of the bottom there
        var slope = Simplifier.Substitute(Differentiator.Differentiate(bottom, variable, null), variable.Name, pole);
        if (slope.HasSymbols || Complex.Abs(Evaluator.ToComplex(slope)) < 1e-6) return null;
        var value = Evaluator.ToComplex(Algebra.Divide(Simplifier.Substitute(top, variable.Name, pole), slope));
        return [Algebra.Add(new Number(value.Real), Algebra.Multiply(new Number(value.Imaginary), Constant.I))];
    }
}
