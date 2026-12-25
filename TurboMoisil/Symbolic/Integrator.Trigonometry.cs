using TurboMoisil.Algorithms;

namespace TurboMoisil.Symbolic;

internal sealed partial class Integrator
{
    private Formula? FindForTrigonometry(Formula formula)
    {
        if (!formula.Contains(part => part is FunctionCall { Name: "sin" or "cos" or "tan" } call && Depends(call))) return null;
        return Try(() => FindForPowerOfTangent(formula))
            ?? Try(() => FindWithSums(formula))
            ?? Try(() => FindWithTangent(formula))
            ?? Try(() => FindWithHalfAngle(formula));
    }

    // tan(x)**2 is the derivative of tan(x), minus 1
    private Formula? FindForPowerOfTangent(Formula formula)
    {
        if (formula is not Power { Base: FunctionCall { Name: "tan" } tan, Exponent: Number { Integer: { } n } } || n < 2) return null;
        if (Slope(tan.Argument) is not { } slope) return null;
        var first = Algebra.Divide(Algebra.Raise(tan, Number.Of(n - 1)), Algebra.Multiply(Number.Of(n - 1), slope));
        return FindNext(Algebra.Raise(tan, Number.Of(n - 2))) is { } rest
            ? Explain("tangent", formula, Algebra.Subtract(first, rest))
            : null;
    }

    // ---------- Products become sums ----------

    // sin(x)**2 is 1/2 - cos(2*x)/2, which is easy to integrate
    private Formula? FindWithSums(Formula formula)
    {
        var changed = WithSums(formula);
        if (changed.Equals(Simplifier.Expand(formula))) return null;
        _steps.Add(Steps.Equality(formula, changed));
        return FindNext(changed);
    }

    /// <summary>Products of sines and cosines of a*x + b become sums, and everything else is expanded.</summary>
    public static Formula ProductsToSums(Formula formula, Symbol symbol) => new Integrator(symbol, [], [0], 0).WithSums(formula);

    private Formula WithSums(Formula formula)
    {
        var changed = Simplifier.Expand(formula);
        while (true)
        {
            var next = Simplifier.Expand(Algebra.Add([.. Algebra.TermsOf(changed).Select(CombineTwo)]));
            if (next.Equals(changed)) return changed;
            changed = next;
        }
    }

    // sin(a)*sin(b) = (cos(a - b) - cos(a + b))/2, and the same for the others
    private Formula CombineTwo(Formula term)
    {
        var calls = new List<FunctionCall>();
        foreach (var factor in Algebra.FactorsOf(term))
        {
            if (Algebra.Split(factor) is not (FunctionCall { Name: "sin" or "cos" } call, Number { Integer: { Sign: > 0 } exponent })
                || Slope(call.Argument) is null) continue;
            calls.Add(call);
            if (exponent > 1) calls.Add(call);
            if (calls.Count >= 2) break;
        }
        if (calls.Count < 2) return term;

        var (first, second) = (calls[0], calls[1]);
        if (first.Name == "cos" && second.Name == "sin") (first, second) = (second, first);
        var minus = Simplifier.Expand(Algebra.Subtract(first.Argument, second.Argument));
        var plus = Simplifier.Expand(Algebra.Add(first.Argument, second.Argument));
        var sum = (first.Name, second.Name) switch
        {
            ("sin", "sin") => Algebra.Subtract(Functions.Apply("cos", minus), Functions.Apply("cos", plus)),
            ("cos", "cos") => Algebra.Add(Functions.Apply("cos", minus), Functions.Apply("cos", plus)),
            _ => Algebra.Add(Functions.Apply("sin", plus), Functions.Apply("sin", minus))
        };
        var rest = Algebra.Divide(Algebra.Divide(term, first), second);
        return Simplifier.Expand(Algebra.Multiply(Number.Half, rest, sum));
    }

    // ---------- Fractions with sin and cos ----------

    // Writes the formula with s = sin(u) and c = cos(u), where u = a*x + b is the same everywhere
    private (Formula Top, Formula Bottom, Symbol Sin, Symbol Cos, Formula Angle)? WithOneAngle(Formula formula)
    {
        var angles = new List<Formula>();
        formula.Contains(part =>
        {
            if (part is FunctionCall { Name: "sin" or "cos" or "tan" } call && Depends(call) && !angles.Contains(call.Argument)) angles.Add(call.Argument);
            return false;
        });
        if (!angles.TrueForAll(angle => Slope(angle) is not null)) return null;
        var (sin, cos) = (new Symbol("sin'"), new Symbol("cos'"));
        if (angles is [var only])
        {
            var direct = Solver.Replace(formula, new FunctionCall("tan", only), Algebra.Divide(sin, cos));
            direct = Solver.Replace(Solver.Replace(direct, new FunctionCall("sin", only), sin), new FunctionCall("cos", only), cos);
            if (Depends(direct)) return null;
            var (above, below) = Simplifier.ToFraction(direct);
            return (above, below, sin, cos, only);
        }

        var changed = Rewriter.Unify(formula);
        FunctionCall? found = null;
        changed.Contains(part =>
        {
            if (part is FunctionCall { Name: "sin" or "cos" } call && Depends(call)) found ??= call;
            return false;
        });
        if (found is null) return null;
        changed = Solver.Replace(Solver.Replace(changed, Functions.Apply("sin", found.Argument), sin), Functions.Apply("cos", found.Argument), cos);
        if (Depends(changed)) return null;
        var (top, bottom) = Simplifier.ToFraction(changed);
        return (top, bottom, sin, cos, found.Argument);
    }

    // With t = tan(u), sin(u)**2 is t**2/(1 + t**2) and cos(u)**2 is 1/(1 + t**2)
    private Formula? FindWithTangent(Formula formula)
    {
        if (WithOneAngle(formula) is not var (top, bottom, sin, cos, angle)) return null;
        var unknown = NewUnknown(formula);
        var inTangent = Algebra.Multiply(unknown, cos);
        top = Simplifier.Expand(Simplifier.Substitute(top, sin.Name, inTangent));
        bottom = Simplifier.Expand(Simplifier.Substitute(bottom, sin.Name, inTangent));
        if (Univariate.Coefficients(top, cos) is not { } above || Univariate.Coefficients(bottom, cos) is not { } below) return null;

        // Works only if cos appears with even powers, or can be simplified until it does
        if (Parity(above) is not { } parity || Parity(below) != parity) return null;
        var one = Algebra.Add(Number.One, Algebra.Raise(unknown, Number.Of(2)));
        var changed = Algebra.Divide(InSquares(above), InSquares(below));
        changed = Simplifier.Simplify(Algebra.Divide(changed, Algebra.Multiply(Slope(angle)!, one)));
        return FindWithNewVariable(changed, unknown, Functions.Apply("tan", angle));

        Formula InSquares(List<Formula> coefficients) => Algebra.Add([.. coefficients.Select((coefficient, i) =>
            Algebra.Multiply(coefficient, Algebra.Raise(one, Number.Of(-(i - parity) / 2))))]);
    }

    // 0 if only even powers appear, 1 if only odd ones, and null for both
    private static int? Parity(List<Formula> coefficients)
    {
        var parities = coefficients.Select((coefficient, i) => (coefficient, i % 2))
            .Where(item => item.coefficient is not Number { IsZero: true }).Select(item => item.Item2).Distinct().ToList();
        return parities is [var only] ? only : null;
    }

    // With t = tan(u/2), sin(u) is 2*t/(1 + t**2) and cos(u) is (1 - t**2)/(1 + t**2)
    private Formula? FindWithHalfAngle(Formula formula)
    {
        if (WithOneAngle(formula) is not var (top, bottom, sin, cos, angle)) return null;
        var unknown = NewUnknown(formula);
        var square = Algebra.Raise(unknown, Number.Of(2));
        var one = Algebra.Add(Number.One, square);
        var changed = Algebra.Divide(top, bottom);
        changed = Simplifier.Substitute(changed, sin.Name, Algebra.Divide(Algebra.Multiply(Number.Of(2), unknown), one));
        changed = Simplifier.Substitute(changed, cos.Name, Algebra.Divide(Algebra.Subtract(Number.One, square), one));
        changed = Simplifier.Simplify(Algebra.Divide(Algebra.Multiply(Number.Of(2), changed), Algebra.Multiply(Slope(angle)!, one)));
        return FindWithNewVariable(changed, unknown, Functions.Apply("tan", Algebra.Multiply(Number.Half, angle)));
    }

    private Formula? FindWithNewVariable(Formula changed, Symbol unknown, Formula meaning)
    {
        _steps.Add(Steps.NewIntegral(unknown, meaning, changed));
        var result = new Integrator(unknown, _steps, _attempts, _depth + 1).Find(changed);
        return result is null ? null : Simplifier.Substitute(result, unknown.Name, meaning);
    }
}
