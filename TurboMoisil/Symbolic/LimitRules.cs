using TurboMoisil.Algorithms;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Symbolic;

/// <summary>
/// The rules for limits from school. The cases 0/0, infinity/infinity, 0*infinity, infinity - infinity,
/// 1**infinity, 0**0 and infinity**0 do not have an answer by themselves, so the formula is changed first.
/// </summary>
internal sealed partial class LimitRules(Symbol symbol, Formula point, Side side, List<string> steps, int maxCalls, bool prefersDerivatives = false)
{
    private const int MaxDepth = 14;
    private const int MaxLength = 400; // for the text of a formula: derivatives can grow forever


    // Without it, L'Hopital is only for what cannot be found in another way
    private bool _usesOnlyDerivatives = prefersDerivatives;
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
            // 0 ** 0 is 1 as a number, but as a limit it can be anything
            if (formula.Contains(part => part is Power power && Depends(power.Exponent) && Depends(power.Base) && Simplifier.IsZero(Simplifier.Substitute(power.Base, symbol.Name, point)) != false)) return null;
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
        var byLogarithms = TryWithoutDerivatives(() => JoinLogarithms(sum));
        if (byLogarithms.IsKnown) return byLogarithms;

        // Over one line, it becomes a fraction
        var (top, bottom) = Simplifier.ToFraction(sum);
        if (Depends(bottom))
        {
            var fraction = Algebra.Divide(top, bottom);
            var result = Try(() =>
            {
                steps.Add(Steps.Indeterminate("infinity - infinity", fraction));
                return FindAndConclude(() => Find(fraction));
            });
            if (result.IsKnown) return result;
        }

        // sqrt(a) - b is (a - b**2)/(sqrt(a) + b)
        if (FindConjugate(sum) is var (conjugate, product))
        {
            var result = Try(() =>
            {
                steps.Add(Steps.Conjugate(conjugate, product));
                return FindAndConclude(() => FindForQuotient(product, conjugate));
            });
            if (result.IsKnown) return result;
        }

        // The largest term comes out: e**x - x is e**x * (1 - x/e**x)
        foreach (var term in sum.Terms.Where(term => Quietly(term).IsInfinite))
        {
            var rest = Algebra.Add([.. sum.Terms.Select(other => Algebra.Divide(other, term))]);
            var result = Try(() =>
            {
                var place = steps.Count;
                if (Find(rest) is not { IsFinite: true, IsZero: false, Value: { } number }) return LimitValue.Unknown;
                steps.Insert(place, Steps.LargestTerm(term, rest, number));
                return Times(Quietly(term), LimitValue.Of(number));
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
        var start = steps.Count;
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
        if (isZeroTimesInfinity)
        {
            steps.RemoveRange(start, steps.Count - start); // another form is needed, with its own steps
            return FindForZeroTimesInfinity(limits);
        }
        ExplainBounded(limits);
        return limits.Select(item => item.Limit).Aggregate(Times);
    }

    // sin(x)/x at infinity
    private void ExplainBounded(List<(Formula Factor, LimitValue Limit)> limits)
    {
        var parts = limits.Where(item => item.Limit.Kind is LimitKind.Oscillates or LimitKind.Bounded).Select(item => Algebra.SplitCoefficient(item.Factor)).ToList();
        var bounded = parts.ConvertAll(part => part.Factor ?? Number.One);
        var small = limits.Where(item => item.Limit.IsKnown).Select(item => item.Factor).Concat(parts.Select(part => part.Coefficient));
        if (bounded.Count == 0 || !limits.Exists(item => item.Limit.IsZero) || limits.Exists(item => item.Limit.IsInfinite)) return;
        steps.Add(Steps.StaysBounded(Algebra.Multiply(bounded), Algebra.Multiply(small), bounded is [FunctionCall { Name: "sin" or "cos" }]));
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
        if (JoinedLogarithms(small) is { } joined)
        {
            var result = TryWithoutDerivatives(() =>
            {
                steps.Add(Steps.Equality(small, joined));
                return FindForZeroTimesInfinity([(joined, LimitValue.Of(Number.Zero)), (large, Quietly(large))]);
            });
            if (result.IsKnown) return result;
        }

        if (!_usesOnlyDerivatives && IsPowerTimesLogarithm(small, large))
        {
            steps.Add(Steps.SaysNothing("0 * infinity"));
            steps.Add(Steps.FasterToZero(symbol, Functions.Ln(symbol), Algebra.Multiply(small, large)));
            return LimitValue.Of(Number.Zero);
        }
        if (!_usesOnlyDerivatives && SplitLogarithm(small, large)) return LimitValue.Of(Number.Zero);

        // Logarithms stay above, because their derivatives are simple, and e**(-x) goes below, as e**x
        (Formula, Formula)[] ways = [(large, Algebra.Raise(small, Number.MinusOne)), (small, Algebra.Raise(large, Number.MinusOne))];
        var isExponential = Algebra.FactorsOf(small).Any(factor => factor is Power power && Depends(power.Exponent));
        var isLargeAbove = isExponential || large.Contains(part => part is FunctionCall { Name: "ln" });
        if (!isLargeAbove) Array.Reverse(ways);
        foreach (var (top, bottom) in ways)
        {
            var result = Try(() =>
            {
                steps.Add(isExponential ? Steps.WriteAs(Algebra.Multiply(small, large), top, bottom) : Steps.AsFraction(top, bottom));
                return DifferentiateBoth(top, bottom, Quietly(top), Quietly(bottom));
            });
            if (result.IsKnown) return result;
        }
        return LimitValue.Unknown;
    }

    // At 0, 1 - cos(x) is almost x**2/2, so x*ln(1 - cos(x)) is x*ln((1 - cos(x))/x**2) + x*ln(x**2).
    // Returns true if the limit is 0, and explains why.
    private bool SplitLogarithm(Formula small, Formula large)
    {
        if (Simplifier.IsZero(point) != true || Algebra.FactorsOf(large).Where(Depends).ToList() is not [FunctionCall { Name: "ln", Argument: var inside }]) return false;
        if (!Algebra.FactorsOf(small).Where(Depends).All(factor => Algebra.Split(factor) is { Base: Symbol, Exponent: Number { Sign: > 0 } })) return false;

        var (simple, limit, known) = ((Formula)Number.One, (Formula)Number.One, new List<string>());
        foreach (var factor in Algebra.FactorsOf(inside))
        {
            var (@base, exponent) = Algebra.Split(factor);
            if (Depends(factor) && exponent is Number { Integer.Sign: > 0 } && KnownLimits.Find(@base, Depends) is { } found && IsSmall(found.Small))
            {
                known.Add(Steps.KnownLimit(@base, found.Simple, found.Limit, found.Small));
                simple = Algebra.Multiply(simple, Algebra.Raise(found.Simple, exponent));
                limit = Algebra.Multiply(limit, Algebra.Raise(found.Limit, exponent));
            }
            else simple = Algebra.Multiply(simple, factor);
        }

        // Only something like 3*x**2, and both logarithms must exist near the point
        if (Univariate.Coefficients(simple, symbol) is not { Count: > 1 } coefficients || coefficients.SkipLast(1).Any(coefficient => coefficient is not Number { IsZero: true })) return false;
        if (!Algebra.IsPositive(limit) || SignNear(simple) <= 0) return false;

        steps.Add(Steps.SaysNothing("0 * infinity"));
        var multiplier = Algebra.Divide(Algebra.Multiply(small, large), Functions.Ln(inside));
        if (known.Count > 0)
        {
            steps.AddRange(known);
            steps.Add(Steps.SplitLogarithm(inside, simple));
            steps.Add(Steps.FirstPart(multiplier, inside, simple, limit));
        }
        steps.Add(Steps.FasterToZero(symbol, Functions.Ln(simple), Algebra.Multiply(multiplier, Functions.Ln(simple))));
        return true;
    }

    // x**2 * ln(x) at 0
    private bool IsPowerTimesLogarithm(Formula small, Formula large) => Simplifier.IsZero(point) == true
        && Algebra.FactorsOf(small).Where(Depends).All(factor => Algebra.Split(factor).Base.Equals(symbol))
        && Algebra.FactorsOf(large).Where(Depends).All(factor => Algebra.Split(factor) is { Base: FunctionCall { Name: "ln", Argument: var argument }, Exponent: Number } && argument.Equals(symbol));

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
        var start = steps.Count;
        var (above, below) = (Find(top), Find(bottom));
        if (above.IsZero && below.IsZero || above.IsInfinite && below.IsInfinite) steps.RemoveRange(start, steps.Count - start);
        if (below.Kind is LimitKind.Unknown) return LimitValue.Unknown;
        if (above.IsZero && below.IsZero || above.IsInfinite && below.IsInfinite) return DifferentiateBoth(top, bottom, above, below);
        if (below.IsInfinite) ExplainBounded([(top, above), (Algebra.Raise(bottom, Number.MinusOne), LimitValue.Of(Number.Zero))]);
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
        if (!_usesOnlyDerivatives && above.IsInfinite && IsAtInfinity && IsPolynomial(top) && IsPolynomial(bottom))
        {
            var result = Try(() => DivideByLargest(top, bottom, Steps.SaysNothing("infinity/infinity")));
            if (result.IsKnown) return result;
        }
        if (!_usesOnlyDerivatives && above.IsZero)
        {
            var result = FindForZeroOverZero(top, bottom);
            if (!result.IsKnown) result = Try(() => UseKnownLimits(top, bottom));
            if (result.IsKnown) return result;
        }
        if (!_usesOnlyDerivatives && point.Equals(Constant.Infinity))
        {
            var result = CompareGrowth(top, bottom, above, below);
            if (result.IsKnown) return result;

            result = TryWithoutDerivatives(() => TakeOutOfLogarithms(top, bottom));
            if (result.IsKnown) return result;

            // (x + ln(x))/x is 1 + ln(x)/x, but dividing by a logarithm goes around in circles
            if (bottom is Sum || top is Sum && KnownGrowth.Find(bottom, symbol) is KnownGrowth.Speed.Power or KnownGrowth.Speed.Exponential)
            {
                result = Try(() =>
                {
                    var count = steps.Count;
                    var quotient = DivideByLargest(top, bottom, Steps.SaysNothing("infinity/infinity"));
                    return steps.Skip(count).Any(step => step.Contains(Steps.UseDerivatives)) ? LimitValue.Unknown : quotient;
                });
                if (result.IsKnown) return result;
            }
        }
        if (!_usesOnlyDerivatives && above.IsInfinite && !IsAtInfinity && (top.Contains(IsTangent) || bottom.Contains(IsTangent)))
        {
            var result = TryWithoutDerivatives(() => MoveToZero(top, bottom));
            if (result.IsKnown) return result;
        }
        if (point.Equals(Constant.Infinity) && (HasRoot(top) || HasRoot(bottom) || HasExponentials(top, bottom)))
        {
            // L'Hopital can go around in circles here: x/sqrt(x**2 + 1) becomes sqrt(x**2 + 1)/x,
            // and for (2**x + 3**x)/3**x the powers never go away
            var result = DivideByLargest(TakeOutOfRoots(top), TakeOutOfRoots(bottom), null);
            if (result.IsKnown) return result;
        }
        return UseDerivatives(top, bottom, above);
    }

    // ln(x)/x goes to 0, and e**x/x**3 goes to infinity
    private LimitValue CompareGrowth(Formula top, Formula bottom, LimitValue above, LimitValue below)
    {
        if (!above.IsInfinite || KnownGrowth.Find(top, symbol) is not { } first || KnownGrowth.Find(bottom, symbol) is not { } second || first == second) return LimitValue.Unknown;
        var result = first < second ? LimitValue.Of(Number.Zero) : LimitValue.Infinite(SignOf(above) * SignOf(below));
        steps.Add(Steps.SaysNothing("infinity/infinity"));
        steps.Add(Steps.GrowsSlower(symbol, first < second ? first : second, first < second ? second : first, top, bottom, result.ToString()));
        return result;
    }

    private bool IsPolynomial(Formula formula) => Univariate.Coefficients(formula, symbol) is not null;

    // sin(3*x)/x is sin(3*x)/(3*x) times 3*x/x, so it goes to 1 * 3
    private LimitValue UseKnownLimits(Formula top, Formula bottom)
    {
        var (rest, limit) = ((Formula)Number.One, (Formula)Number.One);
        var isUsed = false;
        foreach (var (factor, sign) in Algebra.FactorsOf(top).Select(factor => (factor, 1)).Concat(Algebra.FactorsOf(bottom).Select(factor => (factor, -1))))
        {
            var (@base, exponent) = Algebra.Split(factor);
            var power = Algebra.Multiply(Number.Of(sign), exponent);
            if (Depends(@base) && exponent is Number { Integer: not null } && KnownLimits.Find(@base, Depends) is { } known && IsSmall(known.Small))
            {
                if (!isUsed) steps.Add(Steps.SaysNothing("0/0"));
                steps.Add(Steps.KnownLimit(@base, known.Simple, known.Limit, known.Small));
                (rest, limit) = (Algebra.Multiply(rest, Algebra.Raise(known.Simple, power)), Algebra.Multiply(limit, Algebra.Raise(known.Limit, power)));
                isUsed = true;
            }
            else rest = Algebra.Multiply(rest, Algebra.Raise(factor, Number.Of(sign)));
        }
        if (!isUsed) return LimitValue.Unknown;

        rest = Simplifier.ToOneFraction(rest);
        var place = steps.Count;
        var other = Find(rest);
        var result = Times(other, LimitValue.Of(limit));
        if (result.IsKnown) steps.Insert(place, Steps.WhatRemains(rest, other.ToString(), limit, result.ToString()));
        return result;
    }

    // Its own steps would only repeat what is said about it
    private bool IsSmall(Formula formula)
    {
        var count = steps.Count;
        var isSmall = Find(formula).IsZero;
        steps.RemoveRange(count, steps.Count - count);
        return isSmall;
    }

    private LimitValue UseDerivatives(Formula top, Formula bottom, LimitValue above)
    {
        return Try(() =>
        {
            var topDerivative = Differentiator.Differentiate(top, symbol, null);
            var bottomDerivative = Differentiator.Differentiate(bottom, symbol, null);
            if (Simplifier.IsZero(bottomDerivative) != false) return LimitValue.Unknown;
            var ratio = Simplifier.Simplify(Algebra.Divide(topDerivative, bottomDerivative));
            steps.Add(Steps.LHopital(above.IsZero ? "0/0" : "infinity/infinity", top, bottom, ratio));
            var before = _usesOnlyDerivatives;
            _usesOnlyDerivatives = true;
            var limit = FindInsidePower(ratio);
            if (!limit.IsKnown) limit = Find(ratio);
            _usesOnlyDerivatives = before;
            return limit;
        });
    }

    // For 3*cos(x)**2/cos(3*x)**2 it is enough to look at cos(x)/cos(3*x), which has simpler derivatives
    private LimitValue FindInsidePower(Formula ratio)
    {
        var parts = Algebra.FactorsOf(ratio).Where(Depends).Select(Algebra.Split).ToList();
        if (parts.Count < 2 || parts.Exists(part => part.Exponent is not Number { Integer: not null })) return LimitValue.Unknown;
        var powers = parts.ConvertAll(part => (int)((Number)part.Exponent).Integer!.Value);
        var common = Math.Abs(powers[0]);
        if (common < 2 || powers.Exists(power => Math.Abs(power) != common) || powers.TrueForAll(power => power > 0) || powers.TrueForAll(power => power < 0)) return LimitValue.Unknown;

        var inside = Algebra.Multiply(parts.Select((part, i) => Algebra.Raise(part.Base, Number.Of(powers[i] / common))));
        var coefficient = Algebra.Multiply(Algebra.FactorsOf(ratio).Where(factor => !Depends(factor)));
        return Try(() =>
        {
            steps.Add(Steps.LookInsidePower(ratio, coefficient, inside, common));
            if (Find(inside) is not { IsFinite: true, Value: { } value }) return LimitValue.Unknown;
            var result = Algebra.Multiply(coefficient, Algebra.Raise(value, Number.Of(common)));
            steps.Add(Steps.BackToPower(coefficient, inside, value, common, result));
            return LimitValue.Of(result);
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
                var place = steps.Count;
                var (above, below) = (Find(first), Find(second));
                var quotient = below is { IsFinite: true, IsZero: false } ? Times(above, LimitValue.Of(Algebra.Raise(below.Value!, Number.MinusOne))) : LimitValue.Unknown;
                steps.Insert(place, Steps.DivideBothBy(largest, first, second, quotient.ToString()));
                return quotient;
            });
            if (result.IsKnown) return result;
        }
        return LimitValue.Unknown;
    }

    // ---------- Powers and functions ----------

    private LimitValue FindForPower(Power power)
    {
        var @base = Find(power.Base);
        var start = steps.Count;
        var exponent = Find(power.Exponent);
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
            var limit = exponent.Kind switch
            {
                LimitKind.Finite => LimitValue.Of(Algebra.Raise(power.Base, exponent.Value!)),
                LimitKind.Oscillates or LimitKind.Bounded => exponent,
                LimitKind.Infinity or LimitKind.MinusInfinity when growth != 0 =>
                    SignOf(exponent) * growth > 0 ? LimitValue.Infinite(1) : LimitValue.Of(Number.Zero),
                _ => LimitValue.Unknown
            };
            // Without this, the steps of the exponent look like those of the whole formula
            if (limit.IsKnown && steps.Count > start)
            {
                steps.Insert(start, Steps.LookAtExponent(power.Exponent));
                steps.Add(Steps.PowerGoesTo(power, power.Base, exponent.ToFormula(), limit.ToString()));
            }
            return limit;
        }

        // 1**infinity: ln(u) is almost u - 1 here, so the limit of u**v is e to the limit of (u - 1)*v
        if (@base.Value is Number { IsOne: true } && exponent.IsInfinite)
        {
            var small = Simplifier.ToOneFraction(Algebra.Subtract(power.Base, Number.One));
            var product = Simplifier.Simplify(Algebra.Multiply(small, power.Exponent));
            steps.RemoveRange(start, steps.Count - start); // the new form says everything about the exponent
            steps.Add(Steps.OneToInfinity);
            steps.Add(Steps.HereUAndV(small, power.Exponent, product));
            return FindForExponentOfE(product);
        }

        // u**v is e**(v*ln(u))
        var form = @base.IsKnown && exponent.IsKnown ? $"{InPower(@base)} ** {InPower(exponent)}" : null;
        var isIndeterminate = @base.IsZero && exponent.IsZero || @base.IsInfinite && exponent.IsZero;
        var logarithm = Algebra.Multiply(power.Exponent, Functions.Ln(power.Base));
        return Try(() =>
        {
            if (!isIndeterminate) return RaiseE(Find(logarithm));
            steps.Add(Steps.AsExponential(form!, power, logarithm));
            return FindForExponentOfE(logarithm);
        });

        static string InPower(LimitValue limit) => limit.Kind == LimitKind.MinusInfinity ? "(-infinity)" : $"{limit}";
    }

    private LimitValue FindForExponentOfE(Formula exponent)
    {
        var limit = Find(exponent);
        var result = RaiseE(limit);
        if (result.IsKnown) steps.Add(Steps.WholeLimit(limit.ToFormula(), result.ToString()));
        return result;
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
        var start = steps.Count;
        var argument = Find(call.Argument);
        switch (call.Name)
        {
            case "ln" when argument.IsZero:
                steps.Add(Steps.LogarithmAtZero(call));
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
                var infinite = LimitValue.Infinite(SignNear(call));
                steps.Add(Steps.TangentAtPole(call.Argument, infinite.ToString()));
                return infinite;
            case "arctan" when argument.IsInfinite:
                var quarter = LimitValue.Of(Algebra.Multiply(Number.Of(SignOf(argument)), Number.Half, Constant.Pi));
                steps.Add(Steps.ArctanAtInfinity(call, argument.ToString(), quarter.ToString()));
                return quarter;
            case "arctan" when !argument.IsFinite:
                return LimitValue.Bounded;
        }
        if (!argument.IsFinite) return LimitValue.Unknown;
        var result = Functions.Apply(call.Name, argument.Value!);
        if (steps.Count > start) steps.Add(Steps.FunctionGoesTo(call, argument.Value!, result));
        return LimitValue.Of(result);
    }
}
