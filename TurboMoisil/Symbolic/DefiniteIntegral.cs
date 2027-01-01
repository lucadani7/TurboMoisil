using TurboMoisil.Algorithms;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Symbolic;

/// <summary>
/// The integral between two numbers, as F(to) - F(from), or as a limit when an end is infinity or the function
/// does not exist there. Between the ends the function must exist everywhere, and the exact result is compared with an approximate one.
/// </summary>
internal static class DefiniteIntegral
{
    private const int PointsToLookAt = 1000;

    public static Formula Find(Formula formula, Symbol symbol, Formula from, Formula to, Action<string>? step)
    {
        if (from.HasImaginaryUnit || to.HasImaginaryUnit) throw new RuntimeException(Messages.EndNotReal((from.HasImaginaryUnit ? from : to).ToString()));
        if (from.HasSymbols || to.HasSymbols || Univariate.SymbolsIn(formula).Exists(other => !other.Equals(symbol)))
        {
            return FindWithSymbols(formula, symbol, from, to, step);
        }

        if (from.Equals(to)) return Number.Zero;
        var (low, high) = (ToDouble(from), ToDouble(to));
        var order = double.IsInfinity(low) || double.IsInfinity(high) ? low.CompareTo(high) : Evaluator.Sign(Algebra.Subtract(from, to));
        if (order is null or 0) return Number.Zero;
        if (order > 0)
        {
            step?.Invoke(Steps.SwapEnds);
            return Algebra.Negate(Find(formula, symbol, to, from, step));
        }

        RequireDefined(formula, symbol, from, to);
        var function = Quadrature.Compile(formula, symbol);
        foreach (var x in PointsBetween(low, high))
        {
            if (double.IsNaN(function(x)) && !IsAtLargeNumbers(x)) throw new RuntimeException(Messages.NotRealAt(formula.ToString(), symbol.Name, Values.Format(x)));
        }
        if (!formula.HasDecimals && !from.HasDecimals && !to.HasDecimals && FindByParity(formula, symbol, from, to, step) is { } byParity) return byParity;
        if (step is not null && !formula.HasDecimals && FindOnParts(formula, symbol, from, to, step) is { } onParts) return onParts;
        var approximate = Quadrature.IntegrateAnywhere(function, low, high, out var isPrecise);

        // A double anywhere asks for an approximate result
        if (formula.HasDecimals || from.HasDecimals || to.HasDecimals)
        {
            if (approximate is not { } value) throw new RuntimeException(Messages.IntegralDiverges(formula.ToString()));
            return new Number(isPrecise ? value : Improve(formula, symbol, from, to, value));
        }
        if (Integrator.Integrate(formula, symbol, step) is not { } antiderivative)
        {
            throw new RuntimeException(Messages.NoAntiderivative(formula.ToString()));
        }

        var original = antiderivative;
        antiderivative = ForInterval(antiderivative, symbol, Middle(low, high));
        if (step is not null) ExplainLogarithms(original, symbol, Middle(low, high), step);
        var top = ValueAt(antiderivative, symbol, to, isFromLeft: true);
        var bottom = ValueAt(antiderivative, symbol, from, isFromLeft: false);
        if (top is null || bottom is null) throw new RuntimeException(Messages.EndNotDefined(antiderivative.ToString(), symbol.Name));
        if (IsInfinite(top) || IsInfinite(bottom)) throw new RuntimeException(Messages.IntegralDiverges(formula.ToString()));
        var jumps = Jumps(antiderivative, symbol, from, to);
        var result = WithSimpleLogarithms(Simplifier.Simplify(Simplifier.Expand(Algebra.Subtract(Algebra.Add(top, jumps), bottom))));

        // Without an approximate value, the antiderivative must exist everywhere
        var isGood = approximate is { } expected
            ? Math.Abs(ToDouble(result) - expected) <= 1e-7 * (1 + Math.Abs(expected))
            : !Condition.Of(antiderivative).Any(condition => condition.Relation != Relation.NotNegative && Univariate.Depends(condition.Formula, symbol)
                && !IsOnlyAtEnd(condition, symbol, from, to));
        if (!isGood) throw new RuntimeException(Messages.NoExactIntegral(formula.ToString()));
        if (IsInfinite(from) || IsInfinite(to)) step?.Invoke(Steps.LimitAtInfinity);
        step?.Invoke(Steps.Newton(antiderivative, symbol, from, to, WithSimpleLogarithms(top), WithSimpleLogarithms(bottom), result));
        if (jumps is not Number { IsZero: true }) step?.Invoke(Steps.Jumps(jumps));
        return result;
    }

    // ln(sqrt(2)/2) is -ln(2)/2
    private static Formula WithSimpleLogarithms(Formula formula)
    {
        var changed = Simplifier.Expand(Rewriter.Map(formula, call => call is { Name: "ln", Argument: Product or Power, HasSymbols: false } ? Functions.SplitLn(call.Argument) : call));
        return changed.PrintedLength < formula.PrintedLength ? changed : formula;
    }

    private static void ExplainLogarithms(Formula formula, Symbol symbol, double middle, Action<string> step)
    {
        var texts = new List<string>();
        Rewriter.Map(formula, call =>
        {
            if (call.Name == "ln" && Univariate.Depends(call, symbol) && Quadrature.Compile(call.Argument, symbol)(middle) < 0)
            {
                texts.Add(Steps.LogarithmOfOpposite(call.Argument, Simplifier.Expand(Algebra.Negate(call.Argument))));
            }
            return call;
        });
        foreach (var text in texts.Distinct()) step(text);
    }

    // Between -a and a, the areas of an odd function cancel out, and those of an even function are equal
    private static Formula? FindByParity(Formula formula, Symbol symbol, Formula from, Formula to, Action<string>? step)
    {
        if (!Univariate.Depends(formula, symbol) || !to.Equals(Algebra.Negate(from))) return null;
        if (IsOdd(formula, symbol))
        {
            // Without a value at the ends, like x up to infinity, each half must have a finite area
            if (!HasValue(formula, symbol, from) || !HasValue(formula, symbol, to)) Find(formula, symbol, Number.Zero, to, null);
            step?.Invoke(Steps.OddFunction(symbol, from, to));
            return Number.Zero;
        }
        // From x**3 + x**2, only x**2 remains
        if (formula is Sum sum && HasValue(formula, symbol, from) && HasValue(formula, symbol, to))
        {
            var odd = sum.Terms.Where(term => IsOdd(term, symbol)).ToList();
            if (odd.Count > 0)
            {
                var rest = Algebra.Add(sum.Terms.Except(odd));
                step?.Invoke(Steps.OddPart(Algebra.Add(odd), from, to, rest));
                return Find(rest, symbol, from, to, step);
            }
        }
        if (step is null || Simplifier.IsZero(Algebra.Subtract(Simplifier.Substitute(formula, symbol.Name, Algebra.Negate(symbol)), formula)) != true) return null;
        var steps = new List<string> { Steps.EvenFunction(symbol, from, to) };
        try
        {
            var half = Find(formula, symbol, Number.Zero, to, steps.Add);
            var result = WithSimpleLogarithms(Simplifier.Simplify(Simplifier.Expand(Algebra.Multiply(Number.Of(2), half))));
            if (Steps.TwoHalves(half, result) is { } text) steps.Add(text);
            steps.ForEach(step);
            return result;
        }
        catch (RuntimeException)
        {
            return null; // the whole integral has the better message
        }
    }

    private static bool IsOdd(Formula formula, Symbol symbol) => Univariate.Depends(formula, symbol)
        && Simplifier.IsZero(Algebra.Add(Simplifier.Substitute(formula, symbol.Name, Algebra.Negate(symbol)), formula)) == true;

    private static bool HasValue(Formula formula, Symbol symbol, Formula point)
    {
        if (IsInfinite(point)) return false;
        try
        {
            return !Simplifier.Substitute(formula, symbol.Name, point).HasImaginaryUnit;
        }
        catch (RuntimeException)
        {
            return false;
        }
    }

    // abs(x - 1) is 1 - x until 1, and x - 1 after it
    private static Formula? FindOnParts(Formula formula, Symbol symbol, Formula from, Formula to, Action<string> step)
    {
        if (IsInfinite(from) || IsInfinite(to) || AbsoluteValue.FindIn(formula, symbol) is not { } function) return null;
        var (inside, exponent) = AbsoluteValue.Find(function)!.Value;
        var steps = new List<string>();
        try
        {
            var ends = Solver.Solve(inside, [], symbol, NumberSet.Real, (from, to), null).Solutions
                .Where(point => IsLess(from, point) && IsLess(point, to)).Prepend(from).Append(to).ToList();
            var parts = ends.Zip(ends.Skip(1), (start, end) =>
            {
                var isNegative = Quadrature.Compile(inside, symbol)((ToDouble(start) + ToDouble(end)) / 2) < 0;
                return (Value: isNegative ? Simplifier.Expand(Algebra.Negate(inside)) : inside, From: start, To: end);
            }).ToList();
            steps.Add(Steps.AbsoluteOnParts(Algebra.SquareRoot(Algebra.Multiply(inside, inside)), parts, symbol));
            var results = new List<Formula>();
            foreach (var (value, start, end) in parts)
            {
                if (parts.Count > 1) steps.Add(Steps.PartOfIntegral(start, end));
                results.Add(Find(Simplifier.Simplify(Solver.Replace(formula, function, Algebra.Raise(value, Number.Of(exponent)))), symbol, start, end, steps.Add));
            }
            var result = Simplifier.Simplify(Algebra.Add(results));
            if (parts.Count > 1)
            {
                steps.Add(Steps.AllParts);
                steps.Add(Steps.AddIntegrals(results, result));
            }
            steps.ForEach(step);
            return result;
        }
        catch (RuntimeException)
        {
            return null; // the whole integral may still be found
        }
    }

    // The difference F(to) - F(from) can have more good digits
    private static double Improve(Formula formula, Symbol symbol, Formula from, Formula to, double value)
    {
        if (Integrator.Integrate(formula, symbol, null) is not { } antiderivative) return value;
        antiderivative = ForInterval(antiderivative, symbol, Middle(ToDouble(from), ToDouble(to)));
        if (ValueAt(antiderivative, symbol, to, isFromLeft: true) is not { } top
            || ValueAt(antiderivative, symbol, from, isFromLeft: false) is not { } bottom) return value;
        var better = ToDouble(Algebra.Subtract(top, bottom));
        return Math.Abs(better - value) < 1e-6 * (1 + Math.Abs(value)) ? better : value;
    }

    // ln(x) from 0 to 1 needs x > 0, and this fails only at the end, where the limit is used
    private static bool IsOnlyAtEnd(Condition condition, Symbol symbol, Formula from, Formula to)
    {
        try
        {
            RequireDefined(condition.IsPositive ? Functions.Ln(condition.Formula) : Algebra.Raise(condition.Formula, Number.MinusOne), symbol, from, to);
            return true;
        }
        catch (RuntimeException)
        {
            return false;
        }
    }

    private static bool IsInfinite(Formula formula) => formula.Contains(Constant.Infinity.Equals);

    // The value at an end, or the limit if there is no value: arctan(tan(x/2)) at pi, or -e**(-x) at infinity
    private static Formula? ValueAt(Formula formula, Symbol symbol, Formula end, bool isFromLeft)
    {
        if (!IsInfinite(end))
        {
            try
            {
                return Simplifier.Substitute(formula, symbol.Name, end);
            }
            catch (RuntimeException)
            {
                // Look at the limit
            }
        }
        var limit = Limits.OneSided(formula, symbol, end, isFromLeft ? Side.Left : Side.Right, null);
        return limit.IsKnown ? limit.ToFormula() : null;
    }

    // Points where the function must have a value, closer to 0 when an end is infinite
    private static IEnumerable<double> PointsBetween(double low, double high) => Enumerable.Range(1, PointsToLookAt - 1).Select(i =>
    {
        var part = (double)i / PointsToLookAt;
        return (double.IsInfinity(low), double.IsInfinity(high)) switch
        {
            (true, true) => Math.Tan(Math.PI * (part - 0.5)),
            (false, true) => low + part / (1 - part),
            (true, false) => high - part / (1 - part),
            _ => low + (high - low) * part
        };
    });

    // infinity*0 for doubles is not a problem of the function itself
    private static bool IsAtLargeNumbers(double x) => Math.Abs(x) > 50;

    private static double Middle(double low, double high) => PointsBetween(low, high).ElementAt(PointsToLookAt / 2 - 1);

    private static (Formula Constant, Formula Changing) SplitConstant(Formula formula, Symbol symbol)
    {
        var factors = Algebra.FactorsOf(formula).ToLookup(factor => Univariate.Depends(factor, symbol));
        return (Algebra.Multiply(factors[false]), Algebra.Multiply(factors[true]));
    }

    // arctan(tan(x/2)) falls from pi/2 to -pi/2 at x = pi, although the area under the function has no jump
    private static Formula Jumps(Formula formula, Symbol symbol, Formula from, Formula to)
    {
        var jumps = new List<Formula>();
        if (IsInfinite(from) || IsInfinite(to)) return Number.Zero; // checked with the approximate value
        foreach (var term in Algebra.TermsOf(formula))
        {
            var (coefficient, rest) = SplitConstant(term, symbol);
            if (rest is not FunctionCall { Name: "arctan" } call) continue;
            foreach (var condition in Condition.Of(call.Argument).Where(condition => condition.Relation == Relation.NotZero))
            {
                foreach (var point in Solver.Solve(condition.Formula, [], symbol, NumberSet.Real, (from, to), null).Solutions)
                {
                    if (Evaluator.Sign(Algebra.Subtract(point, from)) is not > 0 || Evaluator.Sign(Algebra.Subtract(to, point)) is not > 0) continue;
                    if (ValueAt(call, symbol, point, isFromLeft: true) is { } before && ValueAt(call, symbol, point, isFromLeft: false) is { } after)
                    {
                        jumps.Add(Algebra.Multiply(coefficient, Algebra.Subtract(before, after)));
                    }
                }
            }
        }
        return Algebra.Add(jumps);
    }

    // Without values, it is not possible to know what is between the ends. Works if the function always exists.
    private static Formula FindWithSymbols(Formula formula, Symbol symbol, Formula from, Formula to, Action<string>? step)
    {
        if (IsInfinite(from) || IsInfinite(to)) throw new RuntimeException(Messages.EndsNeedValuesForLimit(formula.ToString()));
        if (Condition.Of(formula).Any(condition => Univariate.Depends(condition.Formula, symbol)) || formula.Contains(part =>
                part is Power { Exponent: Number { Integer: null } } root && Univariate.Depends(root.Base, symbol)))
        {
            throw new RuntimeException(Messages.EndsNeedValues(formula.ToString()));
        }
        if (FindByParity(formula, symbol, from, to, step) is { } byParity)
        {
            return byParity;
        }
        if (Integrator.Integrate(formula, symbol, step) is not { } antiderivative)
        {
            throw new RuntimeException(Messages.NoAntiderivative(formula.ToString()));
        }
        if (Condition.Of(antiderivative).Any(condition => Univariate.Depends(condition.Formula, symbol)))
        {
            throw new RuntimeException(Messages.EndsNeedValues(formula.ToString()));
        }
        var (top, bottom) = (Simplifier.Substitute(antiderivative, symbol.Name, to), Simplifier.Substitute(antiderivative, symbol.Name, from));
        var result = Simplifier.Simplify(Algebra.Subtract(top, bottom));
        step?.Invoke(Steps.Newton(antiderivative, symbol, from, to, top, bottom, result));
        return result;
    }

    private static double ToDouble(Formula formula)
    {
        if (formula.Equals(Constant.Infinity)) return double.PositiveInfinity;
        return IsInfinite(formula) ? double.NegativeInfinity : (double)new Expression(formula).ToNumber("double");
    }

    // ln(x) and ln(-x) have the same derivative, so choose the one that exists in the interval
    public static Formula ForInterval(Formula formula, Symbol symbol, double middle) => formula switch
    {
        Sum sum => Algebra.Add([.. sum.Terms.Select(term => ForInterval(term, symbol, middle))]),
        Product product => Algebra.Multiply([.. product.Parts.Select(factor => ForInterval(factor, symbol, middle))]),
        Power power => Algebra.Raise(ForInterval(power.Base, symbol, middle), power.Exponent),
        FunctionCall { Name: "ln" } call when Univariate.Depends(call, symbol) && Quadrature.Compile(call.Argument, symbol)(middle) < 0 =>
            Functions.Ln(Simplifier.Expand(Algebra.Negate(call.Argument))),
        _ => formula
    };

    // 1/x cannot be integrated from -1 to 1, even if F(1) - F(-1) gives a number
    private static void RequireDefined(Formula formula, Symbol symbol, Formula from, Formula to)
    {
        foreach (var condition in Condition.Of(formula).Where(condition => Univariate.Depends(condition.Formula, symbol)).Distinct())
        {
            List<Formula> zeros;
            try
            {
                var interval = IsInfinite(from) || IsInfinite(to) ? ((Formula, Formula)?)null : (from, to);
                zeros = Solver.Solve(condition.Formula, [], symbol, NumberSet.Real, interval, null).Solutions;
            }
            catch (RuntimeException)
            {
                RequireSameSign(formula, condition.Formula, symbol, ToDouble(from), ToDouble(to));
                continue;
            }
            var inside = zeros.Find(zero => zero.HasSymbols || IsLess(from, zero) && IsLess(zero, to));
            if (inside is not null && condition.Relation != Relation.NotNegative)
            {
                throw new RuntimeException(Messages.NotDefinedAt(formula.ToString(), symbol.Name, inside.ToString()));
            }
        }
    }

    private static bool IsLess(Formula a, Formula b)
    {
        if (IsInfinite(a) || IsInfinite(b)) return ToDouble(a) < ToDouble(b);
        return Evaluator.Sign(Algebra.Subtract(b, a)) > 0;
    }

    // The place where the condition fails cannot be found exactly
    private static void RequireSameSign(Formula formula, Formula condition, Symbol symbol, double from, double to)
    {
        var function = Quadrature.Compile(condition, symbol);
        var last = 0;
        foreach (var x in PointsBetween(from, to))
        {
            var sign = double.IsNaN(function(x)) ? 0 : Math.Sign(function(x));
            if (sign == 0 || last != 0 && sign != last)
            {
                throw new RuntimeException(Messages.NotDefinedAt(formula.ToString(), symbol.Name, Values.Format(x)));
            }
            last = sign;
        }
    }
}
