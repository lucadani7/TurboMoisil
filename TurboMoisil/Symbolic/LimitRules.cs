using TurboMoisil.Algorithms;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Symbolic;

/// <summary>
/// The rules for limits from school. The cases 0/0, infinity/infinity, 0*infinity, infinity - infinity,
/// 1**infinity, 0**0 and infinity**0 do not have an answer by themselves, so the formula is changed first.
/// </summary>
internal sealed class LimitRules(Symbol symbol, Formula point, Side side, List<string> steps, int maxCalls)
{
    private const int MaxDepth = 14;
    private const int MaxLength = 400; // for the text of a formula: derivatives can grow forever


    private int _depth;
    private int _calls;

    private bool IsAtInfinity => point.Contains(Constant.Infinity.Equals);
    private bool Depends(Formula formula) => Univariate.Depends(formula, symbol);

    public LimitValue Find(Formula formula)
    {
        if (!Depends(formula)) return LimitValue.Of(formula);
        if (_depth > MaxDepth || ++_calls > maxCalls || formula.PrintedLength > MaxLength) return LimitValue.Unknown;
        _depth++;
        try
        {
            if (!IsAtInfinity && Substitute(formula) is { } value) return LimitValue.Of(value);
            return formula switch
            {
                Symbol => LimitValue.Infinite(point.Equals(Constant.Infinity) ? 1 : -1),
                Sum sum => FindForSum(sum),
                Product product => FindForProduct(product),
                Power power => FindForPower(power),
                _ => FindForFunction((FunctionCall)formula)
            };
        }
        catch (RuntimeException)
        {
            return LimitValue.Unknown;
        }
        finally
        {
            _depth--;
        }
    }

    // All functions here are continuous where they exist, so their value is the limit
    private Formula? Substitute(Formula formula)
    {
        try
        {
            var value = Simplifier.Substitute(formula, symbol.Name, point);
            return value.HasImaginaryUnit ? null : value;
        }
        catch (RuntimeException)
        {
            return null;
        }
    }

    // The sign very close to the point
    private int SignNear(Formula formula) => new Growth(symbol).Sign(Limits.AtInfinity(formula, symbol, point, side));

    private LimitValue Try(Func<LimitValue> method)
    {
        var count = steps.Count;
        var result = method();
        if (!result.IsKnown) steps.RemoveRange(count, steps.Count - count);
        return result;
    }

    // ---------- Sums ----------

    private LimitValue FindForSum(Sum sum)
    {
        var limits = sum.Terms.Select(Find).ToList();
        if (limits.Exists(limit => limit.Kind == LimitKind.Unknown || limit.Kind == LimitKind.None)) return LimitValue.Unknown;
        var (hasPlus, hasMinus) = (limits.Exists(limit => limit.Kind == LimitKind.Infinity), limits.Exists(limit => limit.Kind == LimitKind.MinusInfinity));
        if (hasPlus && hasMinus) return FindForDifference(sum);
        if (hasPlus || hasMinus) return LimitValue.Infinite(hasPlus ? 1 : -1);
        if (limits.TrueForAll(limit => limit.IsFinite)) return LimitValue.Of(Algebra.Add([.. limits.Select(limit => limit.Value!)]));
        return limits.Count(limit => !limit.IsFinite) == 1 && limits.Exists(limit => limit.Kind == LimitKind.Oscillates)
            ? LimitValue.Oscillates
            : LimitValue.Bounded;
    }

    // infinity - infinity
    private LimitValue FindForDifference(Sum sum)
    {
        // Over one line, it becomes a fraction
        var (top, bottom) = Simplifier.ToFraction(sum);
        if (Depends(bottom))
        {
            var fraction = Algebra.Divide(top, bottom);
            var result = Try(() =>
            {
                steps.Add(Steps.Indeterminate("infinity - infinity", fraction));
                return Find(fraction);
            });
            if (result.IsKnown) return result;
        }

        // sqrt(a) - b is (a - b**2)/(sqrt(a) + b)
        var root = sum.Terms.FirstOrDefault(term => Algebra.FactorsOf(term).Any(factor =>
            factor is Power { Exponent: var exponent } && exponent.Equals(Number.Half) && Depends(factor)));
        if (root is not null)
        {
            var rest = Algebra.Subtract(sum, root);
            var conjugate = Algebra.Subtract(root, rest);
            var product = Simplifier.Expand(Algebra.Subtract(Algebra.Multiply(root, root), Algebra.Multiply(rest, rest)));
            var result = Try(() =>
            {
                steps.Add(Steps.Conjugate(conjugate, product));
                return FindForQuotient(product, conjugate);
            });
            if (result.IsKnown) return result;
        }

        // The largest term comes out: e**x - x is e**x * (1 - x/e**x)
        foreach (var term in sum.Terms.Where(term => Find(term).IsInfinite))
        {
            var rest = Algebra.Add([.. sum.Terms.Select(other => Algebra.Divide(other, term))]);
            var result = Try(() =>
            {
                if (Find(rest) is not { IsFinite: true, IsZero: false, Value: { } number }) return LimitValue.Unknown;
                steps.Add(Steps.LargestTerm(term, rest, number));
                return Times(Find(term), LimitValue.Of(number));
            });
            if (result.IsKnown) return result;
        }
        return LimitValue.Unknown;
    }

    // ---------- Products and fractions ----------

    private LimitValue FindForProduct(Product product)
    {
        var below = product.Factors.Where(factor => Depends(factor) && factor is Power { Exponent: Number { Sign: < 0 } }).ToList();
        var above = product.Parts.Where(factor => !below.Contains(factor)).ToList();
        if (below.Count > 0)
        {
            return FindForQuotient(Algebra.Multiply(above), Algebra.Raise(Algebra.Multiply(below), Number.MinusOne));
        }

        // 2**x * 3**(-x) is e**(x*ln(2) - x*ln(3))
        var exponentials = above.OfType<Power>().Where(power => Depends(power.Exponent) && !Depends(power.Base)).ToList();
        if (exponentials.Count == 1) exponentials.Clear();
        var limits = above.Except(exponentials).Select(factor => (Factor: factor, Limit: Find(factor))).ToList();
        if (exponentials.Count > 1)
        {
            var exponent = Collect(Algebra.Add([.. exponentials.Select(power => Algebra.Multiply(power.Exponent, Functions.Ln(power.Base)))]));
            limits.Add((Algebra.Raise(Constant.E, exponent), RaiseE(Find(exponent))));
        }
        var isZeroTimesInfinity = limits.Exists(item => item.Limit.IsZero) && limits.Exists(item => item.Limit.IsInfinite);

        // x*sin(x) is 0 again and again, and also larger and larger
        var waves = limits.Where(item => item.Limit.Kind == LimitKind.Oscillates).ToList();
        var others = limits.Except(waves).ToList();
        if (waves is [var wave] && Algebra.Split(wave.Factor).Base is FunctionCall { Name: "sin" or "cos" }
            && others.TrueForAll(item => item.Limit.IsKnown && !item.Limit.IsZero) && others.Exists(item => item.Limit.IsInfinite)) return LimitValue.None;
        return isZeroTimesInfinity
            ? FindForZeroTimesInfinity(limits)
            : limits.Select(item => item.Limit).Aggregate(Times);
    }

    // x*ln(2) - x*ln(3) is x*(ln(2) - ln(3))
    private Formula Collect(Formula formula)
    {
        if (Univariate.Coefficients(formula, symbol) is not { } coefficients) return formula;
        return Algebra.Add([.. coefficients.Select((coefficient, i) => Algebra.Multiply(coefficient, Algebra.Raise(symbol, Number.Of(i))))]);
    }

    // 0*infinity: x*ln(x) is ln(x)/(1/x)
    private LimitValue FindForZeroTimesInfinity(List<(Formula Factor, LimitValue Limit)> limits)
    {
        if (limits.Exists(item => !item.Limit.IsKnown)) return LimitValue.Unknown;
        var small = Algebra.Multiply(limits.Where(item => item.Limit.IsZero).Select(item => item.Factor));
        var large = Algebra.Multiply(limits.Where(item => !item.Limit.IsZero).Select(item => item.Factor));

        // Logarithms stay above, because their derivatives are simple, and e**(-x) goes below, as e**x
        (Formula, Formula)[] ways = [(large, Algebra.Raise(small, Number.MinusOne)), (small, Algebra.Raise(large, Number.MinusOne))];
        var isLargeAbove = large.Contains(part => part is FunctionCall { Name: "ln" })
            || Algebra.FactorsOf(small).Any(factor => factor is Power power && Depends(power.Exponent));
        if (!isLargeAbove) Array.Reverse(ways);
        foreach (var (top, bottom) in ways)
        {
            var result = Try(() =>
            {
                steps.Add(Steps.AsFraction(top, bottom));
                return DifferentiateBoth(top, bottom, Find(top), Find(bottom));
            });
            if (result.IsKnown) return result;
        }
        return LimitValue.Unknown;
    }

    private static LimitValue Times(LimitValue a, LimitValue b)
    {
        if (a.Kind is LimitKind.Unknown || b.Kind is LimitKind.Unknown) return LimitValue.Unknown;
        if (a.IsFinite && b.IsFinite) return LimitValue.Of(Algebra.Multiply(a.Value!, b.Value!));
        if (b.IsZero) (a, b) = (b, a);
        if (a.IsZero)
        {
            // Something bounded times something very small is very small
            return b.Kind is LimitKind.Oscillates or LimitKind.Bounded ? a : LimitValue.Unknown;
        }
        if (a.IsKnown && b.IsKnown) return SignOf(a) * SignOf(b) is var sign and not 0 ? LimitValue.Infinite(sign) : LimitValue.Unknown;

        // sin(x) times a number, or times something that goes to infinity
        if (a.Kind != LimitKind.Oscillates) (a, b) = (b, a);
        if (a.Kind != LimitKind.Oscillates || !b.IsKnown) return a.IsInfinite || b.IsInfinite ? LimitValue.Unknown : LimitValue.Bounded;
        return b.IsFinite ? a : LimitValue.Unknown;
    }

    private static int SignOf(LimitValue limit) => limit.Kind switch
    {
        LimitKind.Infinity => 1,
        LimitKind.MinusInfinity => -1,
        _ => Evaluator.Sign(limit.Value!) ?? 0
    };

    private LimitValue FindForQuotient(Formula top, Formula bottom)
    {
        var (above, below) = (Find(top), Find(bottom));
        if (below.Kind is LimitKind.Unknown) return LimitValue.Unknown;
        if (above.IsZero && below.IsZero || above.IsInfinite && below.IsInfinite) return DifferentiateBoth(top, bottom, above, below);
        if (below.IsInfinite) return above.Kind is LimitKind.Unknown or LimitKind.None ? LimitValue.Unknown : Times(above, LimitValue.Of(Number.Zero));
        if (below.IsFinite && !below.IsZero) return Times(above, LimitValue.Of(Algebra.Raise(below.Value!, Number.MinusOne)));
        if (!below.IsZero || !above.IsKnown || SignOf(above) == 0) return LimitValue.Unknown;

        // 1/x at 0: the sign near 0 decides
        var signOfBottom = SignNear(bottom);
        var result = LimitValue.Infinite(SignOf(above) * signOfBottom);
        steps.Add(Steps.DivideBySmall(above.ToString(), signOfBottom > 0, result.ToString()));
        return result;
    }

    // ---------- L'Hopital ----------

    // For 0/0 and infinity/infinity, the limit of f/g is the limit of f'/g', but only if the second one exists.
    // Near the point, g' must also be different from 0, and this fails for functions that go up and down forever.
    private LimitValue DifferentiateBoth(Formula top, Formula bottom, LimitValue above, LimitValue below)
    {
        if (!(above.IsZero && below.IsZero || above.IsInfinite && below.IsInfinite)) return LimitValue.Unknown;
        if (NeverSettles(top) || NeverSettles(bottom)) return DivideByLargest(top, bottom, Steps.NeverSettles);
        if (point.Equals(Constant.Infinity) && (HasRoot(top) || HasRoot(bottom) || HasExponentials(top, bottom)))
        {
            // L'Hopital can go around in circles here: x/sqrt(x**2 + 1) becomes sqrt(x**2 + 1)/x,
            // and for (2**x + 3**x)/3**x the powers never go away
            var result = DivideByLargest(TakeOutOfRoots(top), TakeOutOfRoots(bottom), null);
            if (result.IsKnown) return result;
        }
        return Try(() =>
        {
            var topDerivative = Differentiator.Differentiate(top, symbol, null);
            var bottomDerivative = Differentiator.Differentiate(bottom, symbol, null);
            if (Simplifier.IsZero(bottomDerivative) != false) return LimitValue.Unknown;
            var ratio = Simplifier.Simplify(Algebra.Divide(topDerivative, bottomDerivative));
            steps.Add(Steps.LHopital(above.IsZero ? "0/0" : "infinity/infinity", top, bottom, ratio));
            return Find(ratio);
        });
    }

    private bool NeverSettles(Formula formula) => formula.Contains(part =>
        part is FunctionCall { Name: "sin" or "cos" or "tan" } call && Depends(call) && !Find(call.Argument).IsFinite);

    private bool HasRoot(Formula formula) => formula.Contains(part => part is Power { Base: Sum, Exponent: Number { Fraction.Denominator.IsOne: false } } root && Depends(root));

    private bool HasExponentials(params Formula[] formulas) => formulas.SelectMany(Algebra.TermsOf)
        .Count(term => Algebra.FactorsOf(term).Any(factor => factor is Power power && Depends(power.Exponent))) > 1;

    // For x > 0, sqrt(x**2 + x) is x*sqrt(1 + 1/x)
    private Formula TakeOutOfRoots(Formula formula) => formula switch
    {
        Sum sum => Algebra.Add([.. sum.Terms.Select(TakeOutOfRoots)]),
        Product product => Algebra.Multiply([.. product.Parts.Select(TakeOutOfRoots)]),
        Power { Base: Sum inside, Exponent: Number { Fraction.Denominator.IsOne: false } exponent } when Univariate.Coefficients(inside, symbol) is { Count: > 1 } coefficients =>
            Algebra.Multiply(
                Algebra.Raise(symbol, Algebra.Multiply(Number.Of(coefficients.Count - 1), exponent)),
                Algebra.Raise(Simplifier.Expand(Algebra.Divide(inside, Algebra.Raise(symbol, Number.Of(coefficients.Count - 1)))), exponent)),
        _ => formula
    };

    // (x + sin(x))/x: dividing by x gives (1 + sin(x)/x)/1
    private LimitValue DivideByLargest(Formula top, Formula bottom, string? reason)
    {
        foreach (var term in Algebra.TermsOf(Simplifier.Expand(bottom)).Where(term => !NeverSettles(term)))
        {
            // Without constants and roots that go to a number
            var largest = Algebra.Multiply(Algebra.FactorsOf(term).Where(factor => Depends(factor) && !Find(factor).IsFinite));
            if (!Depends(largest)) continue;
            var result = Try(() =>
            {
                var (first, second) = (Simplifier.Expand(Algebra.Divide(Simplifier.Expand(top), largest)), Simplifier.Expand(Algebra.Divide(Simplifier.Expand(bottom), largest)));
                if (reason is not null) steps.Add(reason);
                steps.Add(Steps.DivideBothBy(largest, first, second));
                var (above, below) = (Find(first), Find(second));
                return below is { IsFinite: true, IsZero: false } ? Times(above, LimitValue.Of(Algebra.Raise(below.Value!, Number.MinusOne))) : LimitValue.Unknown;
            });
            if (result.IsKnown) return result;
        }
        return LimitValue.Unknown;
    }

    // ---------- Powers and functions ----------

    private LimitValue FindForPower(Power power)
    {
        var (@base, exponent) = (Find(power.Base), Find(power.Exponent));
        if (!Depends(power.Exponent))
        {
            if (power.Exponent is not Number number) return LimitValue.Unknown;
            switch (@base.Kind)
            {
                case LimitKind.Finite when !@base.IsZero:
                    return LimitValue.Of(Algebra.Raise(@base.Value!, number));
                case LimitKind.Finite when number.Sign > 0:
                    return LimitValue.Of(Number.Zero);
                case LimitKind.Finite:
                    var result = LimitValue.Infinite(number.Integer is { IsEven: true } or null ? 1 : SignNear(power.Base));
                    steps.Add(Steps.DivideBySmall("1", result.Kind == LimitKind.Infinity, result.ToString()));
                    return result;
                case LimitKind.Infinity or LimitKind.MinusInfinity when number.Sign < 0:
                    return LimitValue.Of(Number.Zero);
                case LimitKind.Infinity:
                    return @base;
                case LimitKind.MinusInfinity when number.Integer is { } whole:
                    return LimitValue.Infinite(whole.IsEven ? 1 : -1);
                case LimitKind.Oscillates or LimitKind.Bounded when number.Integer is { Sign: > 0 }:
                    return @base;
                default:
                    return LimitValue.Unknown;
            }
        }

        if (!Depends(power.Base))
        {
            // 2**x grows, and (1/2)**x becomes small
            var growth = Evaluator.Sign(Functions.Ln(power.Base)) ?? 0;
            return exponent.Kind switch
            {
                LimitKind.Finite => LimitValue.Of(Algebra.Raise(power.Base, exponent.Value!)),
                LimitKind.Oscillates or LimitKind.Bounded => exponent,
                LimitKind.Infinity or LimitKind.MinusInfinity when growth != 0 =>
                    SignOf(exponent) * growth > 0 ? LimitValue.Infinite(1) : LimitValue.Of(Number.Zero),
                _ => LimitValue.Unknown
            };
        }

        // 1**infinity: ln(u) is almost u - 1 here, so the limit of u**v is e to the limit of (u - 1)*v
        if (@base.Value is Number { IsOne: true } && exponent.IsInfinite)
        {
            var product = Simplifier.Simplify(Algebra.Multiply(Simplifier.Expand(Algebra.Subtract(power.Base, Number.One)), power.Exponent));
            steps.Add(Steps.OneToInfinity(power, product));
            return RaiseE(Find(product));
        }

        // u**v is e**(v*ln(u))
        var form = @base.IsKnown && exponent.IsKnown ? $"{InPower(@base)} ** {InPower(exponent)}" : null;
        var isIndeterminate = @base.IsZero && exponent.IsZero || @base.IsInfinite && exponent.IsZero;
        var logarithm = Algebra.Multiply(power.Exponent, Functions.Ln(power.Base));
        return Try(() =>
        {
            if (isIndeterminate) steps.Add(Steps.AsExponential(form!, power, logarithm));
            return RaiseE(Find(logarithm));
        });

        static string InPower(LimitValue limit) => limit.Kind == LimitKind.MinusInfinity ? "(-infinity)" : $"{limit}";
    }

    private static LimitValue RaiseE(LimitValue limit) => limit.Kind switch
    {
        LimitKind.Finite => LimitValue.Of(Algebra.Raise(Constant.E, limit.Value!)),
        LimitKind.Infinity => limit,
        LimitKind.MinusInfinity => LimitValue.Of(Number.Zero),
        _ => LimitValue.Unknown
    };

    private LimitValue FindForFunction(FunctionCall call)
    {
        var argument = Find(call.Argument);
        switch (call.Name)
        {
            case "ln" when argument.IsZero:
                return LimitValue.Infinite(-1);
            case "ln" when argument.Kind == LimitKind.Infinity:
                return argument;
            case "sin" or "cos" when argument.IsInfinite:
                return LimitValue.Oscillates;
            case "tan" when argument.IsInfinite:
                return LimitValue.None;
            case "sin" or "cos" when !argument.IsFinite:
                return LimitValue.Bounded; // whatever happens inside
            case "tan" when argument.IsFinite && Simplifier.IsZero(Functions.Apply("cos", argument.Value!)) == true:
                return LimitValue.Infinite(SignNear(call));
            case "arctan" when argument.IsInfinite:
                return LimitValue.Of(Algebra.Multiply(Number.Of(SignOf(argument)), Number.Half, Constant.Pi));
            case "arctan" when !argument.IsFinite:
                return LimitValue.Bounded;
        }
        return argument.IsFinite ? LimitValue.Of(Functions.Apply(call.Name, argument.Value!)) : LimitValue.Unknown;
    }
}
