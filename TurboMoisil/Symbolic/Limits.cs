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
        if (!hasLeft || !hasRight) step?.Invoke(Steps.OnlyOneSide(formula, symbol, point, hasLeft));
        if (!hasLeft || !hasRight) return Require(OneSided(formula, symbol, point, hasRight ? Side.Right : Side.Left, step), formula);

        // Usually the steps are the same on both sides, but abs(x) is x on the right and -x on the left
        var (onLeft, onRight) = (new List<string>(), new List<string>());
        var right = OneSided(formula, symbol, point, Side.Right, step is null ? null : onRight.Add);
        var isDifferent = onRight.Exists(text => text.StartsWith(Steps.ToTheRight, StringComparison.Ordinal));
        var left = OneSided(formula, symbol, point, Side.Left, isDifferent ? onLeft.Add : null);

        // 1/(x - 1) at 1: each side needs its own explanation
        if (step is not null && !isDifferent && onRight.Count > 0 && left.IsKnown && right.IsKnown && !left.IsSameAs(right))
        {
            onLeft.Add(Steps.BothSides(symbol, point, true));
            OneSided(formula, symbol, point, Side.Left, onLeft.Add);
            onRight.Insert(0, Steps.BothSides(symbol, point, false));
        }
        foreach (var text in onLeft.Concat(onRight)) step!(text);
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
        // abs(x) has no derivative at 0, so L'Hopital would only confuse
        var hasCorner = step is not null && HasCorner(formula, symbol, point);
        if (step is not null && byRules.IsKnown && !hasCorner) steps = AddWayWithDerivatives(steps, byRules, formula, symbol, point, side);
        if (!byGrowth.IsKnown)
        {
            if (step is not null && byRules.IsKnown) steps.ForEach(step);
            return Simplify(byRules);
        }
        if (byRules.IsKnown && !byRules.IsSameAs(byGrowth)) return LimitValue.Unknown;
        if (step is not null)
        {
            if (byRules.IsFinite && steps.Count == 0 && !point.Contains(Constant.Infinity.Equals)) step(Steps.Continuous(formula, symbol, point, Simplify(byGrowth).ToString()));
            else if (byRules.IsKnown && !(hasCorner && steps.Exists(text => text.Contains(Steps.UseDerivatives)) && ExplainBySign(formula, symbol, point, side, byGrowth, step))) steps.ForEach(step);
            else if (byRules.IsKnown) return Simplify(byGrowth);
            else if (!ExplainFromInfinity(formula, symbol, point, byGrowth, step) && !ExplainBySign(formula, symbol, point, side, byGrowth, step)) step(Steps.Growth(formula, byGrowth.ToString()));
        }
        return Simplify(byGrowth);
    }

    private static bool HasCorner(Formula formula, Symbol symbol, Formula point) => formula.Contains(part =>
    {
        if (part.Equals(symbol) || AbsoluteValue.Find(part) is not var (inside, _) || !Univariate.Depends(inside, symbol) || point.Contains(Constant.Infinity.Equals)) return false;
        try
        {
            return Simplifier.IsZero(Simplifier.Substitute(inside, symbol.Name, point)) != false;
        }
        catch (RuntimeException)
        {
            return false;
        }
    });

    // sqrt(x**2 + 1)/x at -infinity is easier with t = -x, which is positive
    private static bool ExplainFromInfinity(Formula formula, Symbol symbol, Formula point, LimitValue limit, Action<string> step)
    {
        if (!Algebra.Negate(point).Equals(Constant.Infinity) || AbsoluteValue.FindIn(formula, symbol) is not null) return false;
        var t = new Symbol(symbol.Name == "t" ? "u" : "t");
        if (Univariate.Depends(formula, t)) return false;
        var changed = Simplifier.Substitute(formula, symbol.Name, Algebra.Negate(t));
        var steps = new List<string> { Steps.ChangeVariable(t, Algebra.Negate(symbol), Constant.Infinity, changed) };
        if (!new LimitRules(t, Constant.Infinity, Side.Left, steps, 2000).Find(changed).IsSameAs(limit)) return false;
        steps.ForEach(step);
        return true;
    }

    // abs(x)/x is -1 on the left of 0, where abs(x) is -x
    private static bool ExplainBySign(Formula formula, Symbol symbol, Formula point, Side side, LimitValue limit, Action<string> step)
    {
        var steps = new List<string>();
        var changed = formula;
        try
        {
            while (AbsoluteValue.FindIn(changed, symbol) is { } function)
            {
                var (inside, exponent) = AbsoluteValue.Find(function)!.Value;
                var isNegative = new Growth(symbol).Sign(AtInfinity(inside, symbol, point, side)) < 0;
                var value = isNegative ? Algebra.Negate(inside) : inside;
                steps.Add(Steps.SignNear(Algebra.SquareRoot(Algebra.Multiply(inside, inside)), value, symbol, point, side));
                changed = Solver.Replace(changed, function, Algebra.Raise(value, Number.Of(exponent)));
            }
        }
        catch (RuntimeException)
        {
            return false;
        }
        if (steps.Count == 0) return false;
        changed = Simplifier.Simplify(changed);
        var isConstant = !Univariate.Depends(changed, symbol);
        steps.Add(Steps.Becomes(formula, changed, isConstant));
        if (!isConstant && !OneSided(changed, symbol, point, side, steps.Add).IsSameAs(limit)) return false;
        steps.ForEach(step);
        return true;
    }

    // L'Hopital is learned later than limits. If it was not needed, but works too, the two ways are shown one after the other, each to its end.
    private static List<string> AddWayWithDerivatives(List<string> steps, LimitValue limit, Formula formula, Symbol symbol, Formula point, Side side)
    {
        const int maxDerivatives = 3;
        if (steps.Exists(IsDerivative)) return steps;
        var others = new List<string>();
        var other = new LimitRules(symbol, point, side, others, 2000, prefersDerivatives: true).Find(formula);
        if (!other.IsKnown || !other.IsSameAs(limit) || others.Count(IsDerivative) is 0 or > maxDerivatives) return steps;
        return [Steps.WithoutDerivatives, .. ToTheEnd(steps), Steps.WithDerivatives, .. ToTheEnd(others)];

        bool IsDerivative(string text) => text.Contains(Steps.UseDerivatives);

        IEnumerable<string> ToTheEnd(List<string> way)
        {
            var value = Simplify(limit).ToString();
            return way[^1].EndsWith($" {value}") && !IsDerivative(way[^1]) ? way : way.Append(Steps.LimitIs(value));
        }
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
