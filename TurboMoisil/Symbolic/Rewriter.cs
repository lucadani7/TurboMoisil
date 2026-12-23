using System.Numerics;

namespace TurboMoisil.Symbolic;

/// <summary>
/// Writes different forms of the same thing in the same way, so that they can be compared:
/// sin(2*x) becomes 2*sin(x)*cos(x), tan(x) becomes sin(x)/cos(x), and ln(x*y) becomes ln(x) + ln(y).
/// </summary>
internal static class Rewriter
{
    // sin(100*x) and sin(a + b + c + d + ...) would have too many terms
    private const int MaxSize = 32;

    public static bool HasTrigonometry(Formula formula) =>
        formula.Contains(part => part is FunctionCall { Name: "sin" or "cos" or "tan" });

    public static Formula Unify(Formula formula)
    {
        // If both x and x/2 are angles, x/2 is the unit
        var units = new Dictionary<Formula, BigInteger>();
        Map(formula, call =>
        {
            if (call.Name is not ("sin" or "cos" or "tan")) return call;
            foreach (var term in Algebra.TermsOf(Simplifier.Expand(Simplifier.ToOneFraction(call.Argument))))
            {
                if (Algebra.SplitCoefficient(term) is not ({ Fraction: { } fraction }, { HasSymbols: true } rest)) continue;
                var known = units.GetValueOrDefault(rest, BigInteger.One);
                units[rest] = known / BigInteger.GreatestCommonDivisor(known, fraction.Denominator) * fraction.Denominator;
            }
            return call;
        });
        return Map(formula, call => UnifyTrigonometry(call, units));
    }

    /// <summary>Also splits logarithms. ln(x*y) has a value when x and y are negative too, so this is only for comparing.</summary>
    public static Formula UnifyForComparing(Formula formula)
    {
        formula = Unify(formula);
        var factors = new List<Formula>();
        Map(formula, call =>
        {
            if (call.Name == "ln") AddFactors(call.Argument, factors);
            return call;
        });
        return Map(formula, call => call.Name == "ln" ? Simplifier.Expand(SplitLn(call.Argument, factors)) : call);
    }

    private static Formula UnifyTrigonometry(FunctionCall call, Dictionary<Formula, BigInteger> units)
    {
        // arccos(x) is pi/2 - arcsin(x)
        if (call.Name == "arccos") return Algebra.Subtract(Algebra.Multiply(Number.Half, Constant.Pi), Functions.Apply("arcsin", call.Argument));
        if (call.Name is not ("sin" or "cos" or "tan")) return call;
        var (sin, cos) = SinAndCos(Simplifier.Expand(Simplifier.ToOneFraction(call.Argument)), units);
        return call.Name switch
        {
            "sin" => sin,
            "cos" => cos,
            _ => Algebra.Divide(sin, cos)
        };
    }

    // Keeps a list of sums without common factors: x**2 - 1 and x - 1 are kept as x + 1 and x - 1
    private static void AddFactors(Formula argument, List<Formula> factors)
    {
        var waiting = new Stack<Formula>(SumsIn(argument));
        while (waiting.TryPop(out var sum))
        {
            sum = Simplifier.Expand(sum);
            if (sum is Sum own) sum = Algebra.TakeContent(own).Primitive;
            if (!sum.HasSymbols || factors.Contains(sum)) continue;
            var index = factors.FindIndex(factor => !Simplifier.CommonFactor(sum, factor).Equals(Number.One));
            if (index < 0)
            {
                factors.Add(sum);
                continue;
            }
            var other = factors[index];
            var common = Simplifier.CommonFactor(sum, other);
            factors.RemoveAt(index);
            foreach (var part in new[] { common, Simplifier.ToOneFraction(Algebra.Divide(sum, common)), Simplifier.ToOneFraction(Algebra.Divide(other, common)) })
            {
                waiting.Push(part);
            }
        }
    }

    private static IEnumerable<Formula> SumsIn(Formula argument) => Algebra.FactorsOf(Simplifier.ToOneFraction(argument))
        .Select(factor => Algebra.Split(factor).Base).Where(@base => @base.HasSymbols);

    private static Formula SplitLn(Formula argument, List<Formula> factors)
    {
        var rest = Simplifier.ToOneFraction(argument);
        Formula result = Number.Zero;
        var constant = Algebra.Multiply(Algebra.FactorsOf(rest).Where(part => !Algebra.Split(part).Base.HasSymbols));
        foreach (var part in Algebra.FactorsOf(rest).Where(part => Algebra.Split(part).Base.HasSymbols))
        {
            var (@base, exponent) = Algebra.Split(part);
            foreach (var factor in factors)
            {
                while (!Simplifier.CommonFactor(@base, factor).Equals(Number.One))
                {
                    @base = Simplifier.ToOneFraction(Algebra.Divide(@base, factor));
                    result = Algebra.Add(result, Algebra.Multiply(exponent, Functions.Ln(factor)));
                }
            }
            if (@base.HasSymbols) result = Algebra.Add(result, Algebra.Multiply(exponent, Functions.SplitLn(@base)));
            else constant = Algebra.Multiply(constant, Algebra.Raise(@base, exponent));
        }

        if (Algebra.IsPositive(constant)) return Algebra.Add(result, Functions.SplitLn(constant));
        // Even if the parts have no real logarithm, both sides of a comparison are split in the same way
        constant = Algebra.Negate(constant);
        result = Algebra.Add(result, Algebra.Multiply(Constant.I, Constant.Pi));
        return Algebra.Add(result, Functions.SplitLn(constant));
    }

    /// <summary>Changes all function calls, starting with the inner ones.</summary>
    public static Formula Map(Formula formula, Func<FunctionCall, Formula> change) => formula switch
    {
        Sum sum => Algebra.Add(sum.Terms.Select(term => Map(term, change))),
        Product product => Algebra.Multiply(product.Parts.Select(factor => Map(factor, change))),
        Power power => Algebra.Raise(Map(power.Base, change), Map(power.Exponent, change)),
        FunctionCall call => MapCall(call, change),
        _ => formula
    };

    private static Formula MapCall(FunctionCall call, Func<FunctionCall, Formula> change)
    {
        var inner = Functions.Apply(call.Name, Map(call.Argument, change));
        return inner is FunctionCall same ? change(same) : inner;
    }

    // sin(a + b) = sin(a)*cos(b) + cos(a)*sin(b), and cos(a + b) = cos(a)*cos(b) - sin(a)*sin(b)
    private static (Formula Sin, Formula Cos) SinAndCos(Formula argument, Dictionary<Formula, BigInteger> units)
    {
        // 3*x is x + x + x. The constants stay together, because their value can be found.
        var terms = Algebra.TermsOf(argument).ToLookup(term => term.HasSymbols);
        var angles = terms[true].Select(term => (Term: term, Times: Multiple(term, units)))
            .Append((Term: Algebra.Add(terms[false]), Times: BigInteger.One)).ToList();

        // Each angle at least doubles the number of terms in the result
        var size = angles.Aggregate(BigInteger.One, (result, angle) => angle.Term is Number { IsZero: true } ? result : result * 2 * angle.Times);
        if (size > MaxSize) return (Functions.Apply("sin", argument), Functions.Apply("cos", argument));

        (Formula Sin, Formula Cos) result = (Number.Zero, Number.One);
        foreach (var (term, times) in angles)
        {
            var angle = Algebra.Divide(term, Number.Of(times));
            var (sin, cos) = (Functions.Apply("sin", angle), Functions.Apply("cos", angle));
            for (var i = 0; i < times; i++)
            {
                result = (
                    Simplifier.Expand(Algebra.Add(Algebra.Multiply(result.Sin, cos), Algebra.Multiply(result.Cos, sin))),
                    Simplifier.Expand(Algebra.Subtract(Algebra.Multiply(result.Cos, cos), Algebra.Multiply(result.Sin, sin))));
            }
        }
        return result;
    }

    private static BigInteger Multiple(Formula term, Dictionary<Formula, BigInteger> units) =>
        Algebra.SplitCoefficient(term) is ({ Fraction: { } fraction }, { } rest)
            ? BigInteger.Abs(fraction.Numerator) * (units.GetValueOrDefault(rest, fraction.Denominator) / fraction.Denominator)
            : 1;

    /// <summary>Uses sin(x)**2 + cos(x)**2 = 1 to remove the squares of one function from an expanded formula.</summary>
    public static Formula RemoveSquares(Formula formula, string function)
    {
        var other = function == "sin" ? "cos" : "sin";
        while (true)
        {
            var changed = Algebra.Add(Algebra.TermsOf(formula).Select(term => RemoveSquare(term, function, other)));
            if (changed.Equals(formula)) return formula;
            formula = changed;
        }
    }

    private static Formula RemoveSquare(Formula term, string function, string other)
    {
        foreach (var factor in Algebra.FactorsOf(term))
        {
            if (factor is not Power { Base: FunctionCall call, Exponent: Number { Integer: { } exponent } } || call.Name != function || exponent < 2) continue;
            var square = Algebra.Subtract(Number.One, Algebra.Raise(Functions.Apply(other, call.Argument), Number.Of(2)));
            var rest = Algebra.Divide(term, Algebra.Raise(call, Number.Of(2)));
            return Simplifier.Expand(Algebra.Multiply(rest, square));
        }
        return term;
    }

    /// <summary>Writes sin(x)/cos(x) as tan(x).</summary>
    public static Formula UseTangents(Formula formula)
    {
        if (formula is Sum sum) return Algebra.Add(sum.Terms.Select(UseTangents));
        var factors = Algebra.FactorsOf(formula);
        foreach (var factor in factors)
        {
            var (@base, exponent) = Algebra.Split(factor);
            if (@base is not FunctionCall { Name: "sin", HasSymbols: true } sin || exponent is not Number { Integer.Sign: > 0 }) continue;
            var cos = Algebra.Raise(Functions.Apply("cos", sin.Argument), Algebra.Negate(exponent));
            if (!factors.Contains(cos)) continue;
            var tan = Algebra.Raise(Functions.Apply("tan", sin.Argument), exponent);
            return UseTangents(Algebra.Multiply([.. factors.Where(other => !other.Equals(factor) && !other.Equals(cos)), tan]));
        }
        return formula;
    }
}
