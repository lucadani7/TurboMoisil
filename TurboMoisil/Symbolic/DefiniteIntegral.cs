using TurboMoisil.Algorithms;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Symbolic;

/// <summary>
/// The integral between two numbers, as F(to) - F(from). The function must exist everywhere between them,
/// and the exact result is compared with an approximate one.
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

        var order = Evaluator.Sign(Algebra.Subtract(to, from));
        if (order is null or 0) return Number.Zero;
        if (order < 0)
        {
            step?.Invoke(Steps.SwapEnds);
            return Algebra.Negate(Find(formula, symbol, to, from, step));
        }

        RequireDefined(formula, symbol, from, to);
        var (low, high) = (ToDouble(from), ToDouble(to));
        var function = Quadrature.Compile(formula, symbol);
        for (var i = 1; i < PointsToLookAt; i++)
        {
            var x = low + (high - low) * i / PointsToLookAt;
            if (double.IsNaN(function(x))) throw new RuntimeException(Messages.NotRealAt(formula.ToString(), symbol.Name, Values.Format(x)));
        }
        var approximate = Quadrature.Integrate(function, low, high, out var isPrecise);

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

        antiderivative = ForInterval(antiderivative, symbol, (low + high) / 2);
        if (ValueAt(antiderivative, symbol, to, isFromLeft: true) is not { } top || ValueAt(antiderivative, symbol, from, isFromLeft: false) is not { } bottom)
        {
            throw new RuntimeException(Messages.EndNotDefined(antiderivative.ToString(), symbol.Name));
        }
        var jumps = Jumps(antiderivative, symbol, from, to);
        var result = Simplifier.Simplify(Simplifier.Expand(Algebra.Subtract(Algebra.Add(top, jumps), bottom)));

        // Without an approximate value, the antiderivative must exist everywhere
        var isGood = approximate is { } expected
            ? Math.Abs(ToDouble(result) - expected) <= 1e-7 * (1 + Math.Abs(expected))
            : !Condition.Of(antiderivative).Any(condition => condition.Relation != Relation.NotNegative && Univariate.Depends(condition.Formula, symbol));
        if (!isGood) throw new RuntimeException(Messages.NoExactIntegral(formula.ToString()));
        step?.Invoke(Steps.Newton(antiderivative, symbol, from, to, top, bottom, result));
        if (jumps is not Number { IsZero: true }) step?.Invoke(Steps.Jumps(jumps));
        return result;
    }

    // The difference F(to) - F(from) can have more good digits
    private static double Improve(Formula formula, Symbol symbol, Formula from, Formula to, double value)
    {
        if (Integrator.Integrate(formula, symbol, null) is not { } antiderivative) return value;
        antiderivative = ForInterval(antiderivative, symbol, (ToDouble(from) + ToDouble(to)) / 2);
        if (ValueAt(antiderivative, symbol, to, isFromLeft: true) is not { } top
            || ValueAt(antiderivative, symbol, from, isFromLeft: false) is not { } bottom) return value;
        var better = ToDouble(Algebra.Subtract(top, bottom));
        return Math.Abs(better - value) < 1e-6 * (1 + Math.Abs(value)) ? better : value;
    }

    // The value at an end. For arctan(tan(x/2)) at pi, where tan does not exist, this is the limit pi/2.
    private static Formula? ValueAt(Formula formula, Symbol symbol, Formula end, bool isFromLeft)
    {
        try
        {
            return Simplifier.Substitute(formula, symbol.Name, end);
        }
        catch (RuntimeException)
        {
            // Look at the parts
        }
        switch (formula)
        {
            case Sum sum:
                var terms = sum.Terms.Select(term => ValueAt(term, symbol, end, isFromLeft)).ToList();
                return terms.Contains(null) ? null : Algebra.Add(terms.Select(term => term!));
            case Product product:
                var (coefficient, rest) = SplitConstant(product, symbol);
                return rest is FunctionCall && ValueAt(rest, symbol, end, isFromLeft) is { } value ? Algebra.Multiply(coefficient, value) : null;
            case FunctionCall { Name: "arctan" } call:
                var point = ToDouble(end);
                var near = Quadrature.Compile(call.Argument, symbol)(point + (isFromLeft ? -1 : 1) * 1e-7 * (1 + Math.Abs(point)));
                if (Math.Abs(near) < 1000) return null;
                var half = Algebra.Multiply(Number.Half, Constant.Pi);
                return near > 0 ? half : Algebra.Negate(half);
            default:
                return null;
        }
    }

    private static (Formula Constant, Formula Changing) SplitConstant(Formula formula, Symbol symbol)
    {
        var factors = Algebra.FactorsOf(formula).ToLookup(factor => Univariate.Depends(factor, symbol));
        return (Algebra.Multiply(factors[false]), Algebra.Multiply(factors[true]));
    }

    // arctan(tan(x/2)) falls from pi/2 to -pi/2 at x = pi, although the area under the function has no jump
    private static Formula Jumps(Formula formula, Symbol symbol, Formula from, Formula to)
    {
        var jumps = new List<Formula>();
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
        if (Condition.Of(formula).Any(condition => Univariate.Depends(condition.Formula, symbol)) || formula.Contains(part =>
                part is Power { Exponent: Number { Integer: null } } root && Univariate.Depends(root.Base, symbol)))
        {
            throw new RuntimeException(Messages.EndsNeedValues(formula.ToString()));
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

    private static double ToDouble(Formula formula) => (double)new Expression(formula).ToNumber("double");

    // ln(x) and ln(-x) have the same derivative, so choose the one that exists in the interval
    private static Formula ForInterval(Formula formula, Symbol symbol, double middle) => formula switch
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
                zeros = Solver.Solve(condition.Formula, [], symbol, NumberSet.Real, (from, to), null).Solutions;
            }
            catch (RuntimeException)
            {
                RequireSameSign(formula, condition.Formula, symbol, ToDouble(from), ToDouble(to));
                continue;
            }
            var inside = zeros.Find(zero => Evaluator.Sign(Algebra.Subtract(zero, from)) > 0 && Evaluator.Sign(Algebra.Subtract(to, zero)) > 0);
            if (inside is not null && condition.Relation != Relation.NotNegative)
            {
                throw new RuntimeException(Messages.NotDefinedAt(formula.ToString(), symbol.Name, inside.ToString()));
            }
        }
    }

    // The place where the condition fails cannot be found exactly
    private static void RequireSameSign(Formula formula, Formula condition, Symbol symbol, double from, double to)
    {
        var function = Quadrature.Compile(condition, symbol);
        var last = 0;
        for (var i = 1; i < PointsToLookAt; i++)
        {
            var x = from + (to - from) * i / PointsToLookAt;
            var sign = double.IsNaN(function(x)) ? 0 : Math.Sign(function(x));
            if (sign == 0 || last != 0 && sign != last)
            {
                throw new RuntimeException(Messages.NotDefinedAt(formula.ToString(), symbol.Name, Values.Format(x)));
            }
            last = sign;
        }
    }
}
