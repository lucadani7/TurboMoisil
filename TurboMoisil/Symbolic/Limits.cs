using TurboMoisil.Algorithms;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Symbolic;

public enum Side { Both, Left, Right }

/// <summary>
/// Limits. The rules from school and the comparison of growth work independently,
/// and a result is given only if they do not contradict each other.
/// </summary>
internal static class Limits
{
    public static Formula Find(Formula formula, Symbol symbol, Formula point, Side side, Action<string>? step)
    {
        if (point.HasImaginaryUnit || Univariate.Depends(point, symbol)) throw new RuntimeException(Messages.PointNotReal(point.ToString()));

        // At infinity there is only one side
        if (point.Equals(Constant.Infinity)) return Require(OneSided(formula, symbol, point, Side.Left, step), formula);
        if (point.Contains(Constant.Infinity.Equals)) return Require(OneSided(formula, symbol, point, Side.Right, step), formula);
        if (side != Side.Both)
        {
            if (!IsDefinedNear(formula, symbol, point, side)) throw new RuntimeException(Messages.NotDefinedNear(formula.ToString(), symbol.Name, point.ToString()));
            return Require(OneSided(formula, symbol, point, side, step), formula);
        }

        // For sqrt(x) at 0, only the right side counts, because there is nothing on the left
        var (hasLeft, hasRight) = (IsDefinedNear(formula, symbol, point, Side.Left), IsDefinedNear(formula, symbol, point, Side.Right));
        if (!hasLeft && !hasRight) throw new RuntimeException(Messages.NotDefinedNear(formula.ToString(), symbol.Name, point.ToString()));
        if (!hasLeft || !hasRight) return Require(OneSided(formula, symbol, point, hasRight ? Side.Right : Side.Left, step), formula);

        var right = OneSided(formula, symbol, point, Side.Right, step);
        var left = OneSided(formula, symbol, point, Side.Left, null);
        if (left.IsKnown && right.IsKnown && !left.IsSameAs(right))
        {
            throw new RuntimeException(Messages.SidesDiffer(symbol.Name, point.ToString(), left.ToString(), right.ToString()));
        }
        Require(left, formula);
        return Require(right, formula);
    }

    private static Formula Require(LimitValue limit, Formula formula) => limit.Kind switch
    {
        LimitKind.None or LimitKind.Oscillates => throw new RuntimeException(Messages.NoLimit(formula.ToString())),
        LimitKind.Unknown or LimitKind.Bounded => throw new RuntimeException(Messages.LimitNotFound(formula.ToString())),
        _ => limit.ToFormula()
    };

    public static LimitValue OneSided(Formula formula, Symbol symbol, Formula point, Side side, Action<string>? step)
    {
        var result = FindOneSided(formula, symbol, point, side, step);
        if (result.IsKnown || !Rewriter.HasTrigonometry(formula)) return result;

        // sin(x)**2 + cos(x)**2 goes up and down only in this form
        var simpler = Simplifier.Simplify(formula);
        return simpler.Equals(formula) ? result : FindOneSided(simpler, symbol, point, side, step);
    }

    private static LimitValue FindOneSided(Formula formula, Symbol symbol, Formula point, Side side, Action<string>? step)
    {
        var byGrowth = LimitValue.Unknown;
        try
        {
            byGrowth = new Growth(symbol).Limit(AtInfinity(formula, symbol, point, side));
            if (byGrowth.Value is { HasImaginaryUnit: true }) byGrowth = LimitValue.Unknown;
        }
        catch (RuntimeException)
        {
            // The function does not settle, or a sign depends on another symbol
        }

        // When the result is already known and nobody asks for steps, the rules only check it, so they get less time
        var steps = new List<string>();
        var byRules = new LimitRules(symbol, point, side, steps, byGrowth.IsKnown && step is null ? 200 : 2000).Find(formula);
        if (!byGrowth.IsKnown)
        {
            if (step is not null && byRules.IsKnown) steps.ForEach(step);
            return Simplify(byRules);
        }
        if (byRules.IsKnown && !byRules.IsSameAs(byGrowth)) return LimitValue.Unknown;
        if (step is not null)
        {
            if (byRules.IsFinite && steps.Count == 0 && !point.Contains(Constant.Infinity.Equals)) step(Steps.Continuous(symbol, point));
            else if (byRules.IsKnown) steps.ForEach(step);
            else step(Steps.Growth(formula, byGrowth.ToString()));
        }
        return Simplify(byGrowth);
    }

    private static LimitValue Simplify(LimitValue limit)
    {
        if (limit.Value is not { } value) return limit;
        var forms = new[] { value, Simplifier.Expand(value), Simplifier.Simplify(value) };
        return LimitValue.Of(forms.MinBy(form => form.PrintedLength)!);
    }

    /// <summary>Changes the variable, so that the point becomes infinity: x is replaced with a + 1/x or a - 1/x.</summary>
    public static Formula AtInfinity(Formula formula, Symbol symbol, Formula point, Side side)
    {
        if (point.Equals(Constant.Infinity)) return formula;
        if (point.Contains(Constant.Infinity.Equals)) return Simplifier.Substitute(formula, symbol.Name, Algebra.Negate(symbol));
        var small = Algebra.Raise(symbol, Number.MinusOne);
        return Simplifier.Substitute(formula, symbol.Name, side == Side.Right ? Algebra.Add(point, small) : Algebra.Subtract(point, small));
    }

    // Looks at two points very close to the given one. With e**(-14) nothing becomes an enormous fraction,
    // as (1 + x**2)**(1/x) would for x = 1/1000000.
    private static bool IsDefinedNear(Formula formula, Symbol symbol, Formula point, Side side)
    {
        if (point.HasSymbols || Univariate.SymbolsIn(formula).Count > 1) return true;
        return new[] { 14, 18 }.All(power =>
        {
            var distance = Algebra.Raise(Constant.E, Number.Of(-power));
            var near = side == Side.Right ? Algebra.Add(point, distance) : Algebra.Subtract(point, distance);
            try
            {
                var value = Simplifier.Substitute(formula, symbol.Name, near);
                return !value.HasImaginaryUnit && !value.Contains(part => part is Power { Exponent: not Number { Integer: not null } } power
                    && Evaluator.Sign(power.Base, Evaluator.QuickBits) < 0);
            }
            catch (RuntimeException error)
            {
                return error.Message == Messages.NumberTooLarge;
            }
        });
    }
}
