using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Symbolic;

/// <summary>
/// Finds limits when x goes to infinity with the algorithm of Gruntz: the parts that change fastest are
/// written with a very small number w, and the first term of the power series in w gives the limit.
/// There is no guessing, but functions like sin(x), which never settle, are not allowed.
/// </summary>
internal sealed class Growth(Symbol symbol)
{
    private const int MaxCalls = 600;

    private readonly Dictionary<Formula, LimitValue> _limits = [];
    private int _calls;

    public LimitValue Limit(Formula formula)
    {
        if (!Depends(formula)) return LimitValue.Of(formula);
        if (formula is Symbol) return LimitValue.Infinite(1);
        if (_limits.TryGetValue(formula, out var known)) return known;
        var (first, power) = FirstTerm(formula);
        var result = power.Numerator.Sign switch
        {
            > 0 => LimitValue.Of(Number.Zero),
            < 0 => LimitValue.Infinite(Sign(first)),
            _ => Limit(first)
        };
        _limits[formula] = result;
        return result;
    }

    /// <summary>1, 0 or -1: the sign of the formula when x is very large.</summary>
    public int Sign(Formula formula)
    {
        if (!Depends(formula)) return Evaluator.Sign(formula) ?? SignOfConstant(formula);
        switch (formula)
        {
            case Symbol:
                return 1;
            case Product product:
                return product.Parts.Aggregate(1, (sign, factor) => sign * Sign(factor));
            case Power power when Algebra.IsPositive(power.Base):
                return 1;
        }
        return Sign(FirstTerm(formula).First);
    }

    private static int SignOfConstant(Formula formula) => Simplifier.IsZero(formula) == true
        ? 0
        : throw new RuntimeException(Messages.SignNotKnown(formula.ToString()));

    private bool Depends(Formula formula) => Univariate.Depends(formula, symbol);

    // ---------- What changes fastest ----------

    // ln of a power is easy: ln(x**x) is x*ln(x)
    private static Formula Ln(Formula formula) => formula is Power power
        ? Simplifier.Expand(Algebra.Multiply(power.Exponent, Functions.Ln(power.Base)))
        : Functions.Ln(formula);

    // The parts of the formula that change fastest: from x + e**x it is only e**x
    private List<Formula> Fastest(Formula formula)
    {
        if (!Depends(formula)) return [];
        switch (formula)
        {
            case Symbol:
                return [formula];
            case Power power when Depends(power.Exponent):
                var inside = Faster(Fastest(power.Exponent), Fastest(power.Base));
                return Limit(Ln(power)).IsInfinite ? Faster([power], inside) : inside;
            case FunctionCall { Name: "sin" or "cos" or "tan" } call when Limit(call.Argument).IsInfinite:
                throw new RuntimeException(Messages.NoSeries);
        }
        return formula.Parts.Select(Fastest).Aggregate(new List<Formula>(), Faster);
    }

    // Compares the logarithms: e**x is faster than x**100 because x is faster than 100*ln(x)
    private List<Formula> Faster(List<Formula> a, List<Formula> b)
    {
        if (a.Count == 0 || a.SequenceEqual(b)) return b;
        if (b.Count == 0) return a;
        if (a.Contains(symbol) && !b.Contains(symbol)) return IsFasterThanSymbol(b[0]) ? b : a;
        if (b.Contains(symbol) && !a.Contains(symbol)) return IsFasterThanSymbol(a[0]) ? a : b;
        if (!a.Intersect(b).Any())
        {
            var ratio = Limit(Algebra.Divide(Ln(a[0]), Ln(b[0])));
            if (ratio.IsInfinite) return a;
            if (ratio.Value is Number { IsZero: true }) return b;
        }
        return [.. a.Union(b)];
    }

    // e**x is faster than x, but e**sqrt(ln(x)) is slower
    private bool IsFasterThanSymbol(Formula part)
    {
        var logarithm = Ln(part);
        if (HasSymbolOutsideLn(logarithm)) return true;
        var changed = Simplifier.Substitute(logarithm, symbol.Name, Algebra.Raise(Constant.E, symbol));
        return !Limit(Algebra.Divide(changed, symbol)).IsZero;
    }

    private bool HasSymbolOutsideLn(Formula formula) => formula.Equals(symbol)
        || formula is not FunctionCall { Name: "ln" } && formula.Parts.Any(HasSymbolOutsideLn);

    // The first term of the series, as a coefficient and a power of w
    private (Formula First, Rational Power) FirstTerm(Formula formula)
    {
        if (++_calls > MaxCalls) throw new RuntimeException(Messages.TooManyTerms);
        var fastest = Fastest(formula);
        for (var i = 0; fastest.Contains(symbol); i++)
        {
            // Only powers can be written with w, so use e**x in place of x. The limit is the same.
            if (i > 5) throw new RuntimeException(Messages.TooManyTerms);
            formula = Simplifier.Substitute(formula, symbol.Name, Algebra.Raise(Constant.E, symbol));
            fastest = Fastest(formula);
        }
        if (fastest.Count == 0) return (formula, new Rational(0, 1));

        var simplest = fastest.MinBy(part => part.Key.Length)!;
        var logarithm = Ln(simplest);
        if (Sign(logarithm) > 0) logarithm = Algebra.Negate(logarithm);

        // Each part is w**c * e**(something slower)
        var w = new Symbol(symbol.Name + "'w");
        foreach (var part in fastest.OrderByDescending(part => part.Key.Length))
        {
            var own = Ln(part);
            if (Limit(Algebra.Divide(own, logarithm)) is not { Value: Number { Fraction: { } power } }) throw new RuntimeException(Messages.NoSeries);
            var rest = Simplifier.Expand(Algebra.Subtract(own, Algebra.Multiply(new Number(power), logarithm)));
            formula = Solver.Replace(formula, part, Algebra.Multiply(Algebra.Raise(w, new Number(power)), Algebra.Raise(Constant.E, rest)));
        }

        return SeriesBuilder.WithEnoughTerms(w, logarithm, 2, builder =>
        {
            var series = builder.Build(formula);
            if (series.IsZero) return Tuple.Create((Formula)Number.Zero, new Rational(0, 1));
            return series.Terms.Count == 0 ? null : Tuple.Create(series.Terms[0].Coefficient, series.Terms[0].Power);
        }).ToValueTuple();
    }
}
