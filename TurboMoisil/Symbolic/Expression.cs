using TurboMoisil.Algorithms;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Symbolic;

/// <summary>
/// The value of an expr in a program: a formula, and what must not be 0 for it to make sense.
/// Dividing x**2 - 1 by x - 1 gives x + 1, but only for x ≠ 1, and this is not forgotten.
/// </summary>
public sealed class Expression
{
    // Formulas that cannot be 0, including the denominators that still appear
    private readonly IReadOnlyList<Formula> _nonZero;

    private Expression(Formula formula, params IEnumerable<Formula> nonZero)
    {
        Formula = formula;
        _nonZero = [.. nonZero.Concat(Denominators(formula)).SelectMany(FactorsToCheck).Distinct()];
    }

    public Formula Formula { get; }

    public static Expression SymbolNamed(string name) => new(new Symbol(name));
    public static Expression ConstantNamed(string name) => new(Constant.Named(name));

    public static Expression From(object value) => value switch
    {
        Expression expression => expression,
        System.Numerics.BigInteger n => new Expression(Number.Of(n)),
        System.Numerics.Complex c => new Expression(
            Algebra.Add(new Number(c.Real), Algebra.Multiply(new Number(c.Imaginary), Constant.I))),
        _ => new Expression(new Number(value))
    };

    // ---------- Operations ----------

    public static Expression operator -(Expression a) => new(Algebra.Negate(a.Formula), a._nonZero);
    public static Expression operator +(Expression a, Expression b) => a.With(b, Algebra.Add(a.Formula, b.Formula));
    public static Expression operator -(Expression a, Expression b) => a.With(b, Algebra.Subtract(a.Formula, b.Formula));
    public static Expression operator *(Expression a, Expression b) => a.With(b, Algebra.Multiply(a.Formula, b.Formula));

    public static Expression Divide(Expression a, Expression b, Action<string>? step)
    {
        b.RequireNotZero();
        var (quotient, nonZero) = Simplifier.Divide(a.Formula, b.Formula, step);
        return a.With(b, quotient, nonZero);
    }

    public static Expression Power(Expression a, Expression b)
    {
        if (b.Formula is not Number { Sign: < 0 }) return a.With(b, Algebra.Raise(a.Formula, b.Formula));
        a.RequireNotZero();
        return a.With(b, Algebra.Raise(a.Formula, b.Formula), a.Formula);
    }

    public static Expression SquareRoot(Expression value, Action<string>? step)
    {
        var root = Algebra.SquareRoot(value.Formula);
        if (step is not null && value.Formula is Number { Fraction: not null })
        {
            var outside = Algebra.SplitCoefficient(root).Coefficient;
            if (!outside.IsOne && root is not Number)
            {
                var inside = Algebra.Divide(value.Formula, Algebra.Multiply(outside, outside));
                step(Steps.TakeOutOfRoot(value.Formula, outside, inside, root));
            }
        }
        return new Expression(root, value._nonZero);
    }

    public Expression Expand() => new(Simplifier.Expand(Formula), _nonZero);
    public Expression Simplify(Action<string>? step) => new(Simplifier.Simplify(Formula, step), _nonZero);

    public Expression Substitute(Expression symbol, Expression value)
    {
        var name = ((Symbol)symbol.Formula).Name;
        var conditions = new List<Formula>();
        foreach (var condition in _nonZero)
        {
            var changed = Simplifier.Substitute(condition, name, value.Formula);
            if (Simplifier.IsZero(changed) == true)
            {
                throw new RuntimeException(Messages.ExcludedValue(name, value.Formula.ToString(), PrintCondition(condition)));
            }
            conditions.Add(changed);
        }
        return new Expression(Simplifier.Substitute(Formula, name, value.Formula), conditions.Concat(value._nonZero));
    }

    private Expression With(Expression other, Formula formula, params IEnumerable<Formula> nonZero) =>
        new(formula, _nonZero.Concat(other._nonZero).Concat(nonZero));

    private void RequireNotZero()
    {
        var isZero = Simplifier.IsZero(Formula);
        if (isZero == true) throw new RuntimeException(Messages.DivisionByZero);
        if (isZero is null && !Formula.HasSymbols) throw new RuntimeException(Messages.CannotDecideZero(Formula.ToString()));
    }

    /// <summary>True if the two are always equal, where both have a meaning.</summary>
    public bool HasSameValue(Expression other)
    {
        if (Formula.Equals(other.Formula)) return true;
        return Simplifier.IsZero(Algebra.Subtract(Formula, other.Formula))
            ?? throw new RuntimeException(Messages.CannotDecideEqual(Formula.ToString(), other.Formula.ToString()));
    }

    // ---------- Conversions ----------

    public object ToNumber(string type)
    {
        if (Formula.HasSymbols) throw new RuntimeException(Messages.HasSymbols(Formula.ToString(), type));
        if (Formula is Number number) return Arithmetic.Convert(number.Value, type);
        switch (type)
        {
            case "complex" when Formula.HasImaginaryUnit:
                var value = Evaluator.ToComplex(Formula);
                return System.Numerics.Complex.IsFinite(value) ? value : throw new RuntimeException(Messages.DoubleOverflow);
            case "rational":
                throw new RuntimeException(Messages.NotFraction(Formula.ToString()));
        }

        if (Formula.HasImaginaryUnit) throw new RuntimeException(Messages.NotReal(Formula.ToString()));
        if (Evaluator.ToRational(Formula) is not { } approximation)
        {
            throw new RuntimeException(Messages.NoValueFound(Formula.ToString()));
        }
        return Arithmetic.Convert(approximation, type);
    }

    // ---------- Conditions ----------

    private static IEnumerable<Formula> Denominators(Formula formula) => formula.HasSymbols
        ? formula.Parts.SelectMany(Denominators).Concat(formula is Power { Exponent: Number { Sign: < 0 } } power ? [power.Base] : [])
        : [];

    // x**2 * (x - 1) is not 0 when x and x - 1 are not
    private static IEnumerable<Formula> FactorsToCheck(Formula formula) => formula switch
    {
        _ when !formula.HasSymbols => [],
        Product product => product.Factors.SelectMany(FactorsToCheck),
        Power { Exponent: Number } power => FactorsToCheck(power.Base),
        Power power when !power.Base.HasSymbols => [], // 2**x is never 0
        Sum sum when IsAlwaysPositive(sum) => [],
        Sum sum => [Algebra.TakeContent(sum).Primitive],
        _ => [formula]
    };

    // Symbols are real, so x**2 + 1 is never 0
    private static bool IsAlwaysPositive(Sum sum) => sum.Terms.Any(term => !term.HasSymbols) && sum.Terms.All(term =>
    {
        var (coefficient, rest) = Algebra.SplitCoefficient(term);
        if (coefficient.Sign < 0) return false;
        IEnumerable<Formula> factors = rest switch
        {
            null => [],
            Product product => product.Factors,
            _ => [rest]
        };
        return factors.All(factor => factor is Power { Base: Symbol, Exponent: Number { Integer.IsEven: true } }
            || !factor.HasSymbols && Evaluator.Sign(factor) > 0);
    });

    /// <summary>Everything that must be different, like x ≠ 1.</summary>
    public List<string> Conditions() => [.. _nonZero.Select(PrintCondition)];

    // A linear condition is solved: 2*x - 1 ≠ 0 is x ≠ 1/2
    private static string PrintCondition(Formula nonZero)
    {
        foreach (var term in Algebra.TermsOf(nonZero))
        {
            var (_, rest) = Algebra.SplitCoefficient(term);
            IReadOnlyList<Formula> factors = rest is Product product ? product.Factors : rest is null ? [] : [rest];
            var withSymbols = factors.Where(factor => factor.HasSymbols).ToList();
            if (withSymbols is not [Symbol symbol]) continue;
            var others = Algebra.Subtract(nonZero, term);
            if (others.Contains(part => part.Equals(symbol))) continue;
            return $"{symbol} ≠ {Algebra.Negate(Algebra.Divide(others, Algebra.Divide(term, symbol)))}";
        }
        return $"{nonZero} ≠ 0";
    }

    // Shows only the conditions that cannot be seen in the denominators
    public override string ToString()
    {
        var visible = Denominators(Formula).ToList();
        var hidden = _nonZero.Where(condition => !visible.Exists(denominator => Simplifier.HasFactor(denominator, condition))).ToList();
        return hidden.Count == 0 ? Formula.ToString() : $"{Formula}, for {string.Join(", ", hidden.Select(PrintCondition))}";
    }
}
