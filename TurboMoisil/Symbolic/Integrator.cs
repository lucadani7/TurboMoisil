using TurboMoisil.Algorithms;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Symbolic;

/// <summary>
/// Finds antiderivatives: a table for the simple functions, then substitution, integration by parts,
/// partial fractions and the formulas of trigonometry. A result is accepted only if its derivative is
/// the given function, so a mistake here can never give a wrong answer.
/// </summary>
internal sealed partial class Integrator
{
    private const int MaxDepth = 7;
    private const int MaxAttempts = 2000; // for the whole integral, not only for one part of it

    private readonly Symbol _symbol;
    private readonly int _depth;

    // The steps of attempts that lead nowhere are removed from the end
    private readonly List<string> _steps;
    private readonly int[] _attempts;

    private Integrator(Symbol symbol, List<string> steps, int[] attempts, int depth)
    {
        _symbol = symbol;
        _steps = steps;
        _attempts = attempts;
        _depth = depth;
    }

    /// <summary>A function with this derivative, or null if none is found.</summary>
    public static Formula? Integrate(Formula formula, Symbol symbol, Action<string>? step)
    {
        var steps = new List<string>();
        var integrator = new Integrator(symbol, steps, [0], 0);
        if (integrator.Find(formula) is not { } result) return null;
        result = Tidy(result, symbol);
        if (!IsAntiderivative(result, formula, symbol)) return null;
        if (step is not null) steps.ForEach(step);
        return result;
    }

    // Constants that were added on the way have no meaning
    private static Formula Tidy(Formula formula, Symbol symbol)
    {
        formula = Algebra.Add([.. Algebra.TermsOf(formula).Where(term => Univariate.Depends(term, symbol))]);
        var simpler = Simplifier.Simplify(formula);
        return simpler.PrintedLength < formula.PrintedLength ? simpler : formula;
    }

    private static bool IsAntiderivative(Formula result, Formula formula, Symbol symbol)
    {
        try
        {
            var difference = Algebra.Subtract(Differentiator.Differentiate(result, symbol, null), formula);
            return Simplifier.IsZero(difference) ?? Quadrature.IsAlwaysNearZero(difference, symbol);
        }
        catch (RuntimeException)
        {
            return false;
        }
    }

    private bool Depends(Formula formula) => Univariate.Depends(formula, _symbol);

    // Tries a method, and forgets its steps if it does not work
    private Formula? Try(Func<Formula?> method)
    {
        var count = _steps.Count;
        try
        {
            if (method() is { } result) return result;
        }
        catch (RuntimeException)
        {
            // This way leads to something impossible, like the logarithm of a negative number
        }
        _steps.RemoveRange(count, _steps.Count - count);
        return null;
    }

    private Formula? FindNext(Formula formula) => new Integrator(_symbol, _steps, _attempts, _depth + 1).Find(formula);

    private Formula Explain(string rule, Formula formula, Formula result)
    {
        _steps.Add(Steps.Integral(rule, formula, _symbol, result));
        return result;
    }

    private Formula? Find(Formula formula)
    {
        if (_depth > MaxDepth || ++_attempts[0] > MaxAttempts) return null;
        if (!Depends(formula)) return Algebra.Multiply(formula, _symbol);

        // Constants come out
        var factors = Algebra.FactorsOf(formula);
        var constant = Algebra.Multiply(factors.Where(factor => !Depends(factor)));
        if (!constant.Equals(Number.One))
        {
            var rest = Algebra.Multiply(factors.Where(Depends));
            return Find(rest) is { } inner ? Algebra.Multiply(constant, inner) : null;
        }

        return Try(() => FindInTable(formula))
            ?? Try(() => FindWithLogarithm(formula))
            ?? Try(() => FindForSum(formula))
            ?? Try(() => FindForFraction(formula))
            ?? Try(() => FindBySubstitution(formula))
            ?? Try(() => FindByParts(formula))
            ?? Try(() => FindForTrigonometry(formula))
            ?? Try(() => FindForRoots(formula))
            ?? Try(() => FindExpanded(formula));
    }

    // The integral of a sum is the sum of the integrals
    private Formula? FindForSum(Formula formula)
    {
        if (formula is not Sum sum) return null;
        var results = new List<Formula>();
        foreach (var term in sum.Terms)
        {
            if (FindNext(term) is not { } result) return null;
            results.Add(result);
        }
        return Algebra.Add(results);
    }

    private Formula? FindExpanded(Formula formula)
    {
        var expanded = Simplifier.Expand(formula);
        if (!expanded.Equals(formula)) return FindNext(expanded);
        var simplified = Simplifier.Simplify(formula);
        return simplified.Equals(formula) ? null : FindNext(simplified);
    }

    // ---------- The table ----------

    // Functions of a*x + b. The result is divided by a.
    private Formula? FindInTable(Formula formula)
    {
        var (@base, exponent) = Algebra.Split(formula);
        if (!Depends(exponent) && Slope(@base) is { } slope)
        {
            if (Algebra.Add(exponent, Number.One) is Number { IsZero: true })
            {
                return Explain("logarithm", formula, Algebra.Divide(Functions.Ln(@base), slope));
            }
            var next = Algebra.Add(exponent, Number.One);
            return Explain("power", formula, Algebra.Divide(Algebra.Raise(@base, next), Algebra.Multiply(next, slope)));
        }
        if (!Depends(@base) && Slope(exponent) is { } speed)
        {
            return Explain("exponential", formula, Algebra.Divide(formula, Algebra.Multiply(speed, Functions.Ln(@base))));
        }

        // 1/cos(x)**2 and 1/sin(x)**2
        if (@base is FunctionCall { Name: "cos" or "sin" } inverse && exponent is Number { Integer: var power } && power == -2
            && Slope(inverse.Argument) is { } rate)
        {
            var (sin, cos) = (Functions.Apply("sin", inverse.Argument), Functions.Apply("cos", inverse.Argument));
            var result = inverse.Name == "cos" ? Functions.Apply("tan", inverse.Argument) : Algebra.Negate(Algebra.Divide(cos, sin));
            return Explain("table", formula, Algebra.Divide(result, rate));
        }
        if (formula is not FunctionCall call || Slope(call.Argument) is not { } a) return null;
        if (Try(() => ExplainFunction(call)) is { } explained) return explained;
        var u = call.Argument;
        var one = Number.One;
        var square = Algebra.Multiply(u, u);
        Formula antiderivative = call.Name switch
        {
            "sin" => Algebra.Negate(Functions.Apply("cos", u)),
            "cos" => Functions.Apply("sin", u),
            "tan" => Algebra.Negate(Functions.Ln(Functions.Apply("cos", u))),
            "ln" => Algebra.Subtract(Algebra.Multiply(u, call), u),
            "arcsin" => Algebra.Add(Algebra.Multiply(u, call), Algebra.SquareRoot(Algebra.Subtract(one, square))),
            "arccos" => Algebra.Subtract(Algebra.Multiply(u, call), Algebra.SquareRoot(Algebra.Subtract(one, square))),
            _ => Algebra.Subtract(Algebra.Multiply(u, call), Algebra.Multiply(Number.Half, Functions.Ln(Algebra.Add(one, square)))) // arctan
        };
        return Explain(call.Name, formula, Algebra.Divide(antiderivative, a));
    }

    // tan(x) is sin(x)/cos(x), and ln(x) is ln(x) * 1, where 1 is the derivative of x
    private Formula? ExplainFunction(FunctionCall call)
    {
        if (call.Name is "sin" or "cos") return null;
        if (call.Argument is not Symbol) return SubstituteWith(call, call.Argument);
        if (call.Name != "tan") return ByParts(call, Number.One);
        var cos = Functions.Apply("cos", call.Argument);
        var fraction = Algebra.Divide(Functions.Apply("sin", call.Argument), cos);
        _steps.Add(Steps.Equality(call, fraction));
        return SubstituteWith(fraction, cos);
    }

    // x*ln(x): the logarithm is differentiated, and the polynomial is integrated
    private Formula? FindWithLogarithm(Formula formula)
    {
        var factors = Algebra.FactorsOf(formula);
        return factors.Any(factor => Algebra.Split(factor).Base is FunctionCall { Name: "ln" })
            && factors.All(factor => Algebra.Split(factor).Base is FunctionCall { Name: "ln", Argument: Symbol } || Univariate.Coefficients(factor, _symbol) is not null)
            ? FindByParts(formula)
            : null;
    }

    // The a from a*x + b, or null if the formula has another form
    private Formula? Slope(Formula formula) =>
        Depends(formula) && Univariate.Coefficients(Simplifier.Expand(formula), _symbol) is [_, var a] ? a : null;

    // ---------- Substitution ----------

    // The integral of f(g(x)) * g'(x) is F(g(x))
    private Formula? FindBySubstitution(Formula formula)
    {
        foreach (var inner in Candidates(formula))
        {
            if (Try(() => SubstituteWith(formula, inner)) is { } result) return result;
        }
        return null;
    }

    private List<Formula> Candidates(Formula formula)
    {
        var candidates = new List<Formula>();
        Collect(formula);
        // For sin(x)*cos(x) both are good, but with t = sin(x) there is no minus
        return Algebra.FactorsOf(formula).Where(Depends).All(factor => factor is FunctionCall { Name: "sin" or "cos" })
            ? [.. candidates.OrderBy(candidate => candidate is FunctionCall { Name: "cos" })]
            : candidates;

        void Collect(Formula part)
        {
            if (!Depends(part) || part is Symbol) return;
            // In x * e**(x**2), t = x**2 is simpler than t = e**(x**2)
            if (part is Power { Base: var number, Exponent: var inExponent } && !Depends(number)) Collect(inExponent);
            if (!part.Equals(formula)) Add(part);
            if (part is Power power)
            {
                // e**(2*x) can be (e**x)**2, and sqrt(x) can appear as x**(3/2)
                if (!Depends(power.Base) && Slope(power.Exponent) is not null) Add(Algebra.Raise(power.Base, _symbol));
                if (power.Exponent is Number { Fraction: { Denominator.IsOne: false } fraction })
                {
                    Add(Algebra.Raise(power.Base, new Number(new Rational(1, fraction.Denominator))));
                }
                // sin(x)**3 is (1 - cos(x)**2) * sin(x)
                if (power is { Base: FunctionCall { Name: "sin" or "cos" } call, Exponent: Number { Integer: { IsEven: false, Sign: > 0 } } } && Slope(call.Argument) is not null)
                {
                    Add(Functions.Apply(call.Name == "sin" ? "cos" : "sin", call.Argument));
                }
                // x**5 * e**(x**3)
                if (power.Base is Symbol && power.Exponent is Number { Integer: { } whole } && whole.IsEven && whole > 2) Add(Algebra.Raise(_symbol, Number.Of(2)));
            }
            foreach (var inside in part.Parts) Collect(inside);
        }

        void Add(Formula candidate)
        {
            if (candidate is Symbol or Product { Factors: [Symbol] } || Slope(candidate) is not null || candidates.Contains(candidate)) return;
            candidates.Add(candidate);
        }
    }

    private Formula? SubstituteWith(Formula formula, Formula inner)
    {
        var derivative = Differentiator.Differentiate(inner, _symbol, null);
        if (derivative is Number { IsZero: true }) return null;

        var unknown = NewUnknown(formula);
        var (top, bottom) = Simplifier.ToFraction(Algebra.Divide(formula, derivative));
        if (inner is FunctionCall { Name: "sin" or "cos" } call)
        {
            // cos(x)**3 is (1 - sin(x)**2) * cos(x)
            var other = call.Name == "sin" ? "cos" : "sin";
            (top, bottom) = (Rewriter.RemoveSquares(top, other), Rewriter.RemoveSquares(bottom, other));
        }
        var changed = ReplaceInner(Algebra.Divide(top, bottom), inner, unknown);
        if (changed is null || Depends(changed)) return null;

        changed = Simplifier.Simplify(changed);
        _steps.Add(Steps.Substitution(unknown, inner, derivative, _symbol, changed));
        var result = new Integrator(unknown, _steps, _attempts, _depth + 1).Find(changed);
        return result is null ? null : Simplifier.Substitute(result, unknown.Name, inner);
    }

    private Symbol NewUnknown(Formula formula)
    {
        var used = Univariate.SymbolsIn(formula).Append(_symbol).Select(symbol => symbol.Name).ToList();
        return new Symbol(new[] { "t", "u", "v", "w" }.Concat(Enumerable.Range(1, used.Count).Select(i => $"t{i}")).First(name => !used.Contains(name)));
    }

    // Writes a formula with t = inner, also inside powers: with t = x**2, x**6 is t**3
    private Formula? ReplaceInner(Formula formula, Formula inner, Symbol unknown)
    {
        // x**2 + 1 = t also means x**2 = t - 1
        var powerOfSymbol = 0;
        Formula valueOfPower = unknown;
        if (Univariate.Coefficients(Simplifier.Expand(inner), _symbol) is { Count: > 2 } coefficients
            && coefficients.Skip(1).SkipLast(1).All(coefficient => coefficient is Number { IsZero: true }))
        {
            powerOfSymbol = coefficients.Count - 1;
            valueOfPower = Algebra.Divide(Algebra.Subtract(unknown, coefficients[0]), coefficients[^1]);
        }
        var (innerBase, innerExponent) = Algebra.Split(inner);
        return Change(formula);

        Formula Change(Formula part)
        {
            if (part.Equals(inner)) return unknown;
            if (part is Symbol && inner is FunctionCall { Name: "ln", Argument: Symbol }) return Algebra.Raise(Constant.E, unknown);
            if (!Depends(part)) return part;
            switch (part)
            {
                case Sum sum:
                    return Algebra.Add([.. sum.Terms.Select(Change)]);
                case Product product:
                    return Algebra.Multiply([.. product.Parts.Select(Change)]);
                case FunctionCall call:
                    return Functions.Apply(call.Name, Change(call.Argument));
                case Power power:
                    if (power.Base.Equals(_symbol) && powerOfSymbol > 1 && power.Exponent is Number { Integer: { } whole } && (whole % powerOfSymbol).IsZero)
                    {
                        return Algebra.Raise(valueOfPower, Number.Of(whole / powerOfSymbol));
                    }
                    if (power.Base.Equals(innerBase) && !innerExponent.Equals(Number.One)
                        && Simplifier.ToOneFraction(Algebra.Divide(power.Exponent, innerExponent)) is Number { Integer: not null } ratio)
                    {
                        return Algebra.Raise(unknown, ratio);
                    }
                    if (power.Exponent is Sum exponent && !Depends(power.Base))
                    {
                        // e**(x + 2) is e**x * e**2
                        return Algebra.Multiply([.. exponent.Terms.Select(term => Change(new Power(power.Base, term)))]);
                    }
                    return Algebra.Raise(Change(power.Base), Change(power.Exponent));
                default:
                    return part;
            }
        }
    }

    // ---------- By parts ----------

    // The integral of u*v' is u*v minus the integral of u'*v
    private Formula? FindByParts(Formula formula)
    {
        var factors = Algebra.FactorsOf(formula).Where(Depends).ToList();

        // Logarithms and inverse functions become simpler when they are differentiated
        var difficult = factors.Find(factor => Algebra.Split(factor) is
            (FunctionCall { Name: "ln" or "arcsin" or "arccos" or "arctan" }, Number { Integer.Sign: > 0 }));
        if (difficult is not null) return ByParts(difficult, Algebra.Multiply(factors.Where(factor => !ReferenceEquals(factor, difficult))));

        // So do polynomials, if the rest can be integrated many times
        var polynomials = factors.Where(factor => Univariate.Coefficients(Simplifier.Expand(factor), _symbol) is not null).ToList();
        var others = factors.Except(polynomials).ToList();
        var isSimple = others.Count > 0 && others.TrueForAll(factor => factor switch
        {
            FunctionCall { Name: "sin" or "cos" } call => Slope(call.Argument) is not null,
            Power power => !Depends(power.Base) && Slope(power.Exponent) is not null
                || power is { Base: FunctionCall { Name: "sin" or "cos" } inverse, Exponent: Number { Integer: var exponent } } && exponent == -2 && Slope(inverse.Argument) is not null,
            _ => false
        });
        if (polynomials.Count > 0)
        {
            return isSimple ? ByParts(Simplifier.Expand(Algebra.Multiply(polynomials)), Algebra.Multiply(others)) : null;
        }
        return isSimple ? FindForExponentialAndSine(others) : null;
    }

    private Formula? ByParts(Formula u, Formula derivativeOfV)
    {
        if (new Integrator(_symbol, [], _attempts, _depth + 1).Find(derivativeOfV) is not { } v) return null;
        v = Tidy(v, _symbol);
        var derivativeOfU = Differentiator.Differentiate(u, _symbol, null);
        var next = Simplifier.Simplify(Algebra.Multiply(derivativeOfU, v));
        _steps.Add(Steps.ByParts(u, derivativeOfU, v, derivativeOfV, next, _symbol));
        return FindNext(next) is { } rest ? Algebra.Subtract(Algebra.Multiply(u, v), rest) : null;
    }

    // Integrating e**(a*x)*sin(b*x) twice gives the same integral again, so it can be found like an unknown
    private Formula? FindForExponentialAndSine(List<Formula> factors)
    {
        var powers = factors.OfType<Power>().Where(power => !Depends(power.Base)).ToList();
        var calls = factors.OfType<FunctionCall>().ToList();
        if (calls is not [var call] || powers.Count != factors.Count - 1 || powers.Count == 0) return null;
        var a = Algebra.Add([.. powers.Select(power => Algebra.Multiply(Slope(power.Exponent)!, Functions.Ln(power.Base)))]);
        var b = Slope(call.Argument)!;
        var (sin, cos) = (Functions.Apply("sin", call.Argument), Functions.Apply("cos", call.Argument));
        var top = call.Name == "sin"
            ? Algebra.Subtract(Algebra.Multiply(a, sin), Algebra.Multiply(b, cos))
            : Algebra.Add(Algebra.Multiply(a, cos), Algebra.Multiply(b, sin));
        var size = Algebra.Add(Algebra.Multiply(a, a), Algebra.Multiply(b, b));
        var formula = Algebra.Multiply(factors);
        var result = Algebra.Divide(Algebra.Multiply([.. powers, top]), size);

        // u is the sine or the cosine both times, and after two derivatives it is the same, times -b**2
        var exponential = Algebra.Multiply(powers);
        var v = Algebra.Divide(exponential, a);
        var derivative = Differentiator.Differentiate(call, _symbol, null);
        var second = Differentiator.Differentiate(derivative, _symbol, null);
        _steps.Add(Steps.ByParts(call, derivative, v, exponential, Algebra.Multiply(derivative, v), _symbol));
        _steps.Add(Steps.ByParts(derivative, second, Algebra.Divide(v, a), v, Algebra.Divide(Algebra.Multiply(second, v), a), _symbol));
        _steps.Add(Steps.SameIntegral(formula, _symbol, Algebra.Subtract(Algebra.Multiply(call, v), Algebra.Divide(Algebra.Multiply(derivative, v), a)),
            Algebra.Divide(Algebra.Multiply(b, b), Algebra.Multiply(a, a)), result));
        return result;
    }
}
