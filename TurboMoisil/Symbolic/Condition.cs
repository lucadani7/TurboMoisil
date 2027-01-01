using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Symbolic;

public enum Relation { NotZero, Positive, NotNegative, Integer, Outside }

/// <summary>
/// What a formula needs to make sense: something must be different from 0, positive, at least 0, a whole number,
/// or outside a circle, like |z| > 2.
/// </summary>
public sealed record Condition(Formula Formula, Relation Relation)
{
    public bool IsPositive => Relation == Relation.Positive;

    /// <summary>For |z| > 2 it is 2, and for the other relations it is not used.</summary>
    public Formula Radius { get; private init; } = Number.Zero;

    /// <summary>|formula| > |radius|, where both can be complex.</summary>
    public static Condition Outside(Formula formula, Formula radius)
    {
        if (!radius.HasSymbols && Complexes.Split(radius) is var (real, imaginary))
        {
            radius = Simplifier.Simplify(Algebra.SquareRoot(Simplifier.Expand(Algebra.Add(Algebra.Multiply(real, real), Algebra.Multiply(imaginary, imaginary)))));
        }
        return new Condition(formula, Relation.Outside) { Radius = radius };
    }

    // |z| > 2, |z| > |a|
    private string PrintOutside() => $"|{Formula}| > {(Radius.HasSymbols ? $"|{Radius}|" : Radius)}";

    // Larger polynomials are not split into factors, because this is done for each division
    private const int MaxDegree = 12;

    /// <summary>The conditions that can be seen in a formula: denominators, and what is inside ln and tan.</summary>
    public static IEnumerable<Condition> Of(Formula formula)
    {
        if (!formula.HasSymbols) return [];
        var own = formula switch
        {
            Power { Exponent: Number { Sign: < 0 } } power => NotZero(power.Base),
            FunctionCall { Name: "ln" } call => Positive(call.Argument),
            FunctionCall { Name: "tan" } call => NotZero(Functions.Apply("cos", call.Argument)),
            FunctionCall { Name: "arcsin" or "arccos" } call =>
                NotNegative(Algebra.Add(call.Argument, Number.One)).Concat(NotNegative(Algebra.Subtract(Number.One, call.Argument))),
            Symbol { IsInteger: true } => [new Condition(formula, Relation.Integer)],
            _ => []
        };
        return formula.Parts.SelectMany(Of).Concat(own);
    }

    /// <summary>x**2 * (x - 1) is not 0 when x and x - 1 are not.</summary>
    public static IEnumerable<Condition> NotZero(Formula formula) => formula switch
    {
        _ when !formula.HasSymbols || Solver.IsNeverZero(formula) => [],
        Product product => product.Factors.SelectMany(NotZero),
        Power { Exponent: Number } power => NotZero(power.Base),
        Power { Base.HasSymbols: false } => [], // 2**x is never 0
        FunctionCall { Name: "ln" } call => NotZero(Algebra.Subtract(call.Argument, Number.One)), // ln(1) is 0
        Sum sum when IsAlwaysPositive(sum) || IsFarFromZero(sum) => [],
        Sum sum => FactorsOf(Algebra.TakeContent(sum).Primitive).Select(factor => new Condition(factor, Relation.NotZero)),
        _ => [new Condition(formula, Relation.NotZero)]
    };

    // x**2 - 1 is not 0 when x - 1 and x + 1 are not. Factors like x**2 + x + 1 are never 0.
    private static IEnumerable<Formula> FactorsOf(Sum sum)
    {
        if (Univariate.SymbolsIn(sum) is not [var symbol] || Univariate.Coefficients(sum, symbol) is not { } coefficients
            || Univariate.Fractions(coefficients) is not { } fractions || fractions.Count > MaxDegree + 1) return [sum];
        return Factorizer.Factorize(IntegerPolynomial.FromFractions(fractions))
            .Where(item => IntegerPolynomial.CountRealRoots(item.Factor) > 0)
            .OrderByDescending(item => item.Factor.Length == 2 ? new Rational(item.Factor[0], item.Factor[1]) : new Rational(0, 1))
            .Select(item => Univariate.ToFormula(item.Factor, symbol));
    }

    /// <summary>The same rules as for positive formulas, but 0 is allowed.</summary>
    public static IEnumerable<Condition> NotNegative(Formula formula) => formula switch
    {
        _ when !formula.HasSymbols => [],
        Power { Exponent: Number { Integer.IsEven: true } } => [],
        Sum sum when IsAlwaysPositive(sum) => [],
        Sum sum => [new Condition(Algebra.Divide(sum, new Number(Abs(Algebra.TakeContent(sum).Content.Fraction!.Value))), Relation.NotNegative)],
        Product product => [new Condition(Algebra.Divide(product, new Number(Abs(product.Coefficient.Fraction ?? new Rational(1, 1)))), Relation.NotNegative)],
        _ => [new Condition(formula, Relation.NotNegative)]
    };

    private static Rational Abs(Rational r) => r.Numerator.Sign < 0 ? -r : r;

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
                return [new Condition(content.Sign < 0 ? Algebra.Negate(primitive) : primitive, Relation.Positive)];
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
                return conditions.Concat(rest is Product ? [new Condition(rest, Relation.Positive)] : Positive(rest));
            default:
                return [new Condition(formula, Relation.Positive)];
        }
    }

    /// <summary>x ≠ 0 follows from x > 1, 3*x + 7 > 0 from x > -2, and x*y > 0 follows from x > 0 and y > 0.</summary>
    public bool FollowsFrom(IReadOnlyCollection<Condition> others)
    {
        return Relation switch
        {
            Relation.NotZero => IsGreater(Formula) || IsGreater(Algebra.Negate(Formula)),
            Relation.NotNegative => IsGreater(Formula),
            Relation.Integer => false,
            Relation.Outside => !Radius.HasSymbols && others.Any(other => other.Relation == Relation.Outside && other != this && other.Formula.Equals(Formula)
                && !other.Radius.HasSymbols && Evaluator.Sign(Algebra.Subtract(other.Radius, Radius)) > 0),
            _ => IsGreater(Formula) || Formula is Product { Coefficient.IsOne: true } product &&
                product.Factors.All(factor => others.Contains(new Condition(factor, Relation.Positive)))
        };

        // x > 0 and x ≠ 0 follow from x > 1
        bool IsGreater(Formula formula) => others.Any(other => other.IsPositive && other != this
            && Algebra.Subtract(WithUnitSlope(formula), WithUnitSlope(other.Formula)) is { HasSymbols: false } difference && Evaluator.Sign(difference) >= 0);
    }

    // 3*x + 7 becomes x + 7/3, which is easier to compare with x + 2
    private static Formula WithUnitSlope(Formula formula) =>
        Univariate.SymbolsIn(formula) is [var symbol] && Univariate.Coefficients(formula, symbol) is { Count: 2 } coefficients && Univariate.Fractions(coefficients) is [_, var slope]
            ? Simplifier.Expand(Algebra.Divide(formula, new Number(Abs(slope))))
            : formula;

    // cos(x) + 2 is never 0, because cos(x) is at least -1
    private static bool IsFarFromZero(Sum sum)
    {
        var (constant, change) = (new Rational(0, 1), new Rational(0, 1));
        foreach (var term in sum.Terms)
        {
            var (coefficient, rest) = Algebra.SplitCoefficient(term);
            if (coefficient.Fraction is not { } size) return false;
            if (rest is null) constant += size;
            else if (Algebra.FactorsOf(rest).All(factor => Algebra.Split(factor) is (FunctionCall { Name: "sin" or "cos" }, Number { Integer.Sign: > 0 }) || factor is Number)) change += Abs(size);
            else return false;
        }
        return Abs(constant).CompareTo(change) > 0;
    }

    // Symbols are real, so x**2 + 1 is always positive
    private static bool IsAlwaysPositive(Sum sum) => sum.Terms.Any(term => !term.HasSymbols) && sum.Terms.All(term =>
        Algebra.FactorsOf(term).All(factor => factor is Power { Exponent: Number { Integer.IsEven: true } } or Power { Base: Constant { Name: "e" } }
            || Algebra.IsPositive(factor)))
        || IsQuadraticAboveZero(sum);

    // x**2 + x + 3 has a negative discriminant, so it never changes its sign
    private static bool IsQuadraticAboveZero(Sum sum) =>
        Univariate.SymbolsIn(sum) is [var symbol] && Univariate.Coefficients(sum, symbol) is { Count: 3 } coefficients && Univariate.Fractions(coefficients) is [var c, var b, var a]
        && a.Numerator.Sign > 0 && (b * b - new Rational(4, 1) * a * c).Numerator.Sign < 0;

    /// <summary>Gives a value to a symbol. Fails if the condition does not hold for it.</summary>
    public IEnumerable<Condition> Substitute(string symbol, Formula value)
    {
        if (IsBrokenBy(symbol, value)) throw new RuntimeException(Messages.ExcludedValue(symbol, value.ToString(), ToString()));
        var changed = Simplifier.Substitute(Formula, symbol, value);
        if (Relation == Relation.Outside)
        {
            var radius = Simplifier.Substitute(Radius, symbol, value);
            return changed.HasSymbols || radius.HasSymbols ? [Outside(changed, radius)] : [];
        }
        return Relation switch
        {
            Relation.NotZero => NotZero(changed),
            Relation.Positive => Positive(changed),
            Relation.NotNegative => NotNegative(changed),
            _ => changed is Symbol ? [new Condition(changed, Relation.Integer)] : []
        };
    }

    /// <summary>True if the condition does not hold for this value of the symbol.</summary>
    public bool IsBrokenBy(string symbol, Formula value)
    {
        var changed = Simplifier.Substitute(Formula, symbol, value);
        if (Relation == Relation.Outside)
        {
            var radius = Simplifier.Substitute(Radius, symbol, value);
            return !changed.HasSymbols && !radius.HasSymbols
                && System.Numerics.Complex.Abs(Evaluator.ToComplex(changed)) <= System.Numerics.Complex.Abs(Evaluator.ToComplex(radius));
        }
        if (Relation == Relation.Integer) return !changed.HasSymbols && changed is not Number { Integer: not null };
        if (Relation != Relation.NotNegative && Simplifier.IsZero(changed) == true) return true;
        return Relation != Relation.NotZero && !changed.HasSymbols && Evaluator.Sign(changed) < 0;
    }

    // Linear conditions are solved: 2*x - 1 ≠ 0 is x ≠ 1/2, and 1 - x > 0 is x < 1
    public override string ToString()
    {
        if (Relation == Relation.Integer) return $"{Formula} in Z";
        if (Relation == Relation.Outside) return PrintOutside();
        foreach (var term in Algebra.TermsOf(Formula))
        {
            var withSymbols = Algebra.FactorsOf(term).Where(factor => factor.HasSymbols).ToList();
            if (withSymbols is not [Symbol or UnknownFunction]) continue;
            var symbol = withSymbols[0];
            var others = Algebra.Subtract(Formula, term);
            var coefficient = Algebra.Divide(term, symbol);
            var direction = Relation == Relation.NotZero ? 1 : Evaluator.Sign(coefficient);
            if (others.Contains(part => part.Equals(symbol)) || direction is null) continue;
            return $"{symbol} {Sign(direction > 0)} {Algebra.Negate(Algebra.Divide(others, coefficient))}";
        }
        return $"{Formula} {Sign(isGreater: true)} 0";
    }

    private string Sign(bool isGreater) => Relation switch
    {
        Relation.NotZero => "≠",
        Relation.Positive => isGreater ? ">" : "<",
        _ => isGreater ? "≥" : "≤"
    };
}
