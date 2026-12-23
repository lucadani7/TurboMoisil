using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Symbolic;

/// <summary>What a formula needs to make sense: something must be different from 0, or positive.</summary>
/// <param name="IsPositive">True for formula > 0, and false for formula ≠ 0.</param>
public sealed record Condition(Formula Formula, bool IsPositive)
{
    /// <summary>The conditions that can be seen in a formula: denominators, and what is inside ln and tan.</summary>
    public static IEnumerable<Condition> Of(Formula formula)
    {
        if (!formula.HasSymbols) return [];
        var own = formula switch
        {
            Power { Exponent: Number { Sign: < 0 } } power => NotZero(power.Base),
            FunctionCall { Name: "ln" } call => Positive(call.Argument),
            FunctionCall { Name: "tan" } call => NotZero(Functions.Apply("cos", call.Argument)),
            _ => []
        };
        return formula.Parts.SelectMany(Of).Concat(own);
    }

    /// <summary>x**2 * (x - 1) is not 0 when x and x - 1 are not.</summary>
    public static IEnumerable<Condition> NotZero(Formula formula) => formula switch
    {
        _ when !formula.HasSymbols => [],
        Product product => product.Factors.SelectMany(NotZero),
        Power { Exponent: Number } power => NotZero(power.Base),
        Power { Base.HasSymbols: false } => [], // 2**x is never 0
        FunctionCall { Name: "ln" } call => NotZero(Algebra.Subtract(call.Argument, Number.One)), // ln(1) is 0
        Sum sum when IsAlwaysPositive(sum) => [],
        Sum sum => [new Condition(Algebra.TakeContent(sum).Primitive, false)],
        _ => [new Condition(formula, false)]
    };

    /// <summary>x**2 is positive when x is not 0, and 3*x is positive when x is.</summary>
    public static IEnumerable<Condition> Positive(Formula formula)
    {
        switch (formula)
        {
            case var _ when !formula.HasSymbols:
                return [];
            case Power { Exponent: Number { Integer.IsEven: true } } power:
                return NotZero(power.Base);
            case Power { Exponent: Number } power:
                return Positive(power.Base);
            case Power power when Algebra.IsPositive(power.Base):
                return [];
            case FunctionCall { Name: "ln" } call: // ln(x) > 0 when x > 1
                return Positive(Algebra.Subtract(call.Argument, Number.One));
            case Sum sum when IsAlwaysPositive(sum):
                return [];
            case Sum sum:
                var (content, primitive) = Algebra.TakeContent(sum);
                return [new Condition(content.Sign < 0 ? Algebra.Negate(primitive) : primitive, true)];
            case Product product:
                // Squares and positive factors do not change the sign
                var conditions = new List<Condition>();
                Formula rest = Number.Of(product.Coefficient.Sign);
                foreach (var factor in product.Factors)
                {
                    if (factor is Power { Exponent: Number { Integer.IsEven: true } } square) conditions.AddRange(NotZero(square.Base));
                    else if (factor is not Power { Exponent: Number } && !Positive(factor).Any()) continue;
                    else rest = Algebra.Multiply(rest, factor is Power { Exponent: Number { Integer: not null } } odd ? odd.Base : factor);
                }
                return conditions.Concat(rest is Product ? [new Condition(rest, true)] : Positive(rest));
            default:
                return [new Condition(formula, true)];
        }
    }

    /// <summary>x ≠ 0 follows from x > 1, and x*y > 0 follows from x > 0 and y > 0.</summary>
    public bool FollowsFrom(IReadOnlyCollection<Condition> others)
    {
        return IsPositive switch
        {
            false when (IsGreater(Formula) || IsGreater(Algebra.Negate(Formula))) => true,
            false => false,
            _ => IsGreater(Formula) || Formula is Product { Coefficient.IsOne: true } product &&
                product.Factors.All(factor => others.Contains(new Condition(factor, true)))
        };

        // x > 0 and x ≠ 0 follow from x > 1
        bool IsGreater(Formula formula) => others.Any(other => other.IsPositive && other != this
            && Algebra.Subtract(formula, other.Formula) is { HasSymbols: false } difference && Evaluator.Sign(difference) >= 0);
    }

    // Symbols are real, so x**2 + 1 is always positive
    private static bool IsAlwaysPositive(Sum sum) => sum.Terms.Any(term => !term.HasSymbols) && sum.Terms.All(term =>
        Algebra.FactorsOf(term).All(factor => factor is Power { Exponent: Number { Integer.IsEven: true } } or Power { Base: Constant { Name: "e" } }
            || Algebra.IsPositive(factor)));

    /// <summary>Gives a value to a symbol. Fails if the condition does not hold for it.</summary>
    public IEnumerable<Condition> Substitute(string symbol, Formula value)
    {
        var changed = Simplifier.Substitute(Formula, symbol, value);
        var isBroken = Simplifier.IsZero(changed) == true || IsPositive && !changed.HasSymbols && Evaluator.Sign(changed) < 0;
        if (isBroken) throw new RuntimeException(Messages.ExcludedValue(symbol, value.ToString(), ToString()));
        return IsPositive ? Positive(changed) : NotZero(changed);
    }

    // Linear conditions are solved: 2*x - 1 ≠ 0 is x ≠ 1/2, and 1 - x > 0 is x < 1
    public override string ToString()
    {
        foreach (var term in Algebra.TermsOf(Formula))
        {
            var withSymbols = Algebra.FactorsOf(term).Where(factor => factor.HasSymbols).ToList();
            if (withSymbols is not [Symbol symbol]) continue;
            var others = Algebra.Subtract(Formula, term);
            var coefficient = Algebra.Divide(term, symbol);
            if (others.Contains(part => part.Equals(symbol)) || IsPositive && Evaluator.Sign(coefficient) is null) continue;
            var sign = !IsPositive ? "≠" : Evaluator.Sign(coefficient) > 0 ? ">" : "<";
            return $"{symbol} {sign} {Algebra.Negate(Algebra.Divide(others, coefficient))}";
        }
        return $"{Formula} {(IsPositive ? ">" : "≠")} 0";
    }
}
