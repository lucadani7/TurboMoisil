using TurboMoisil.Algorithms;

namespace TurboMoisil.Symbolic;

/// <summary>Other ways to write a formula, as in school, before derivatives are learned.</summary>
internal sealed partial class LimitRules
{
    // The steps found on the way are not needed
    private LimitValue Quietly(Formula formula)
    {
        var count = steps.Count;
        var result = Find(formula);
        steps.RemoveRange(count, steps.Count - count);
        return result;
    }

    // Without other steps, the last formula is simple, so only its limit is missing
    private LimitValue FindAndConclude(Func<LimitValue> method)
    {
        var count = steps.Count;
        var result = method();
        if (result.IsKnown && steps.Count == count) steps.Add(Steps.LimitIs(result.ToString()));
        return result;
    }

    // A way is good only if it reaches the end without derivatives
    private LimitValue TryWithoutDerivatives(Func<LimitValue> method)
    {
        if (_usesOnlyDerivatives) return LimitValue.Unknown;
        return Try(() =>
        {
            var count = steps.Count;
            var result = method();
            return steps.Skip(count).Any(step => step.Contains(Steps.UseDerivatives)) ? LimitValue.Unknown : result;
        });
    }

    private LimitValue FindForZeroOverZero(Formula top, Formula bottom)
    {
        Func<LimitValue>[] ways =
        [
            () => UseConjugate(top, bottom), () => UseKnownLimits(top, bottom), () => WriteTangents(top, bottom),
            () => SplitFraction(top, bottom), () => MoveToZero(top, bottom)
        ];
        // Far from 0, tangents are simpler after the variable is changed
        if (!IsAtInfinity && Simplifier.IsZero(point) == false && (top.Contains(IsTangent) || bottom.Contains(IsTangent))) ways = [ways[^1], .. ways[..^1]];
        foreach (var way in ways)
        {
            var result = TryWithoutDerivatives(way);
            if (result.IsKnown) return result;
        }
        return LimitValue.Unknown;
    }

    // ---------- Roots ----------

    private bool IsSquareRoot(Formula term) => Algebra.FactorsOf(term).Any(factor => factor is Power { Exponent: var exponent } && exponent.Equals(Number.Half) && Depends(factor));

    /// <summary>For sqrt(a) - b it gives sqrt(a) + b, and their product, a - b**2.</summary>
    private (Formula Conjugate, Formula Product)? FindConjugate(Formula formula)
    {
        if (formula is not Sum sum || sum.Terms.Where(IsSquareRoot).OrderBy(term => Algebra.SplitCoefficient(term).Coefficient.Sign < 0).FirstOrDefault() is not { } root) return null;
        var rest = Algebra.Subtract(sum, root);
        return (Algebra.Subtract(root, rest), Simplifier.Expand(Algebra.Subtract(Algebra.Multiply(root, root), Algebra.Multiply(rest, rest))));
    }

    // (sqrt(x + 4) - 2)/x is 1/(sqrt(x + 4) + 2)
    private LimitValue UseConjugate(Formula top, Formula bottom)
    {
        foreach (var (part, isAbove) in new[] { (top, true), (bottom, false) })
        {
            if (FindConjugate(part) is not var (conjugate, product) || HasRoot(product) || product.Contains(IsSquareRoot)) continue;
            var fraction = isAbove ? Algebra.Divide(product, bottom) : Algebra.Divide(top, product);
            var changed = isAbove ? Algebra.Divide(Simplifier.ToOneFraction(fraction), conjugate) : Algebra.Multiply(Simplifier.ToOneFraction(fraction), conjugate);
            steps.Add(Steps.SaysNothing("0/0"));
            steps.Add(Steps.MultiplyBoth(conjugate, changed));
            return Find(changed);
        }
        return LimitValue.Unknown;
    }

    // ---------- Trigonometry ----------

    // tan(x) - sin(x) is sin(x)*(1 - cos(x))/cos(x)
    private LimitValue WriteTangents(Formula top, Formula bottom)
    {
        if (!top.Contains(IsTangent) && !bottom.Contains(IsTangent)) return LimitValue.Unknown;
        var changed = Algebra.Divide(WithoutTangents(top), WithoutTangents(bottom));
        steps.Add(Steps.SaysNothing("0/0"));
        steps.Add(Steps.WriteTangents(changed));
        return Find(changed);
    }

    private bool IsTangent(Formula part) => part is FunctionCall { Name: "tan" } && Depends(part);

    // tan(t + pi/2) is -1/tan(t), and tan(t + pi/4) is (1 + tan(t))/(1 - tan(t))
    private static Formula TurnTangents(Formula formula, Symbol t) => Rewriter.Map(formula, call =>
    {
        if (call is not { Name: "tan", Argument: Sum sum }) return call;
        var angle = Algebra.Add([.. sum.Terms.Where(term => Univariate.Depends(term, t))]);
        var (sin, cos) = (Functions.Apply("sin", Algebra.Subtract(sum, angle)), Functions.Apply("cos", Algebra.Subtract(sum, angle)));
        return Simplifier.IsZero(cos) == true ? Algebra.Negate(Algebra.Raise(Functions.Apply("tan", angle), Number.MinusOne))
            : Simplifier.IsZero(sin) == true ? Functions.Apply("tan", angle)
            : WithSum(Algebra.Divide(sin, cos), Functions.Apply("tan", angle));
    });

    private static Formula WithSum(Formula first, Formula second) =>
        Algebra.Divide(Algebra.Add(first, second), Algebra.Subtract(Number.One, Algebra.Multiply(first, second)));

    private static Formula WithoutTangents(Formula formula)
    {
        var (above, below) = Simplifier.ToFraction(Rewriter.Map(formula, call => call.Name == "tan"
            ? Algebra.Divide(Functions.Apply("sin", call.Argument), Functions.Apply("cos", call.Argument))
            : call));
        if (above is not Sum sum) return Algebra.Divide(above, below);
        var common = Algebra.Multiply(Algebra.FactorsOf(sum.Terms[0]).Where(factor => factor is not Number && sum.Terms.All(term => Algebra.FactorsOf(term).Contains(factor))));
        var rest = Algebra.Add([.. sum.Terms.Select(term => Algebra.Divide(term, common))]);
        return Algebra.Divide(Algebra.Multiply(common, rest), below);
    }

    // ---------- Sums ----------

    // (3**x - 2**x)/x is (3**x - 1)/x + (1 - 2**x)/x
    private LimitValue SplitFraction(Formula top, Formula bottom)
    {
        if (top is not Sum sum || sum.Terms.Count(Depends) is < 2 or > 4) return LimitValue.Unknown;
        var parts = new List<Formula>();
        foreach (var term in sum.Terms.Where(Depends))
        {
            if (Quietly(term) is not { IsFinite: true, Value: { } value }) return LimitValue.Unknown;
            parts.Add(Algebra.Subtract(term, value));
        }
        if (Simplifier.IsZero(Algebra.Subtract(Algebra.Add(parts), sum)) != true) return LimitValue.Unknown;

        steps.Add(Steps.SaysNothing("0/0"));
        steps.Add(Steps.SplitFraction(parts, bottom));
        var limits = new List<Formula>();
        foreach (var part in parts)
        {
            steps.Add(Steps.LookAt(part, bottom));
            if (Find(Simplifier.ToOneFraction(Algebra.Divide(part, bottom))) is not { IsFinite: true, Value: { } limit }) return LimitValue.Unknown;
            limits.Add(limit);
        }
        var result = Algebra.Add(limits);
        steps.Add(Steps.AddLimits(limits, result));
        return LimitValue.Of(result);
    }

    // ---------- Changing the variable ----------

    // sin(x)/(x - pi) at pi is -sin(t)/t at 0
    private LimitValue MoveToZero(Formula top, Formula bottom)
    {
        if (IsAtInfinity || Simplifier.IsZero(point) != false) return LimitValue.Unknown;
        var t = new Symbol(symbol.Name == "t" ? "u" : "t");
        var formula = Algebra.Divide(top, bottom);
        if (Univariate.Depends(formula, t)) return LimitValue.Unknown;
        var moved = TurnTangents(Simplifier.Substitute(formula, symbol.Name, Algebra.Add(t, point)), t);
        var changed = moved.Contains(part => part is FunctionCall { Name: "tan" }) ? Simplifier.ToOneFraction(moved) : Simplifier.Simplify(moved);
        steps.Add(Steps.ChangeVariable(t, Algebra.Subtract(symbol, point), Number.Zero, changed));
        return new LimitRules(t, Number.Zero, side, steps, maxCalls - _calls).Find(changed);
    }

    // ---------- Logarithms ----------

    private bool IsLogarithm(Formula term) => Depends(term) && Algebra.SplitCoefficient(term).Factor is FunctionCall { Name: "ln" };

    // ln(x + 1) - ln(x) is ln((x + 1)/x)
    private LimitValue JoinLogarithms(Sum sum)
    {
        if (JoinedLogarithms(sum) is not { } joined) return LimitValue.Unknown;
        steps.Add(Steps.SaysNothing("infinity - infinity"));
        steps.Add(Steps.Equality(sum, joined));
        return Find(joined);
    }

    private Formula? JoinedLogarithms(Formula formula)
    {
        if (formula is not Sum sum || sum.Terms.Count(IsLogarithm) < 2) return null;
        var joined = Logarithms.Combine(sum, null);
        return joined.Equals(sum) ? null : joined;
    }

    // ln(x**2 + x) is 2*ln(x) + ln(1 + 1/x), and the second part goes to 0
    private LimitValue TakeOutOfLogarithms(Formula top, Formula bottom)
    {
        var equalities = new List<(Formula Before, Formula After)>();
        var (above, below) = (Change(top), Change(bottom));
        if (equalities.Count == 0) return LimitValue.Unknown;
        steps.Add(Steps.SaysNothing("infinity/infinity"));
        foreach (var (before, after) in equalities) steps.Add(Steps.Equality(before, after));
        return DivideByLargest(above, below, null);

        Formula Change(Formula formula) => Rewriter.Map(formula, call =>
        {
            if (call is not { Name: "ln", Argument: Sum sum } || !Depends(call) || !Quietly(sum).IsInfinite) return call;
            foreach (var term in sum.Terms.Where(Depends))
            {
                var largest = Algebra.SplitCoefficient(term).Factor!;
                var rest = Simplifier.Expand(Algebra.Divide(sum, largest));
                if (Quietly(rest) is not { IsFinite: true, IsZero: false }) continue;
                var logarithm = largest is Power power ? Algebra.Multiply(power.Exponent, Functions.Ln(power.Base)) : Functions.Ln(largest);
                var changed = Algebra.Add(logarithm, Functions.Ln(rest));
                equalities.Add((call, changed));
                return changed;
            }
            return call;
        });
    }
}
