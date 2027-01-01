using System.Numerics;
using TurboMoisil.Algorithms;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Symbolic;

/// <summary>
/// The value of an expr in a program: a formula, and what it needs to make sense.
/// Dividing x**2 - 1 by x - 1 gives x + 1, but only for x ≠ 1, and this is not forgotten.
/// </summary>
public sealed class Expression
{
    private readonly IReadOnlyList<Condition> _conditions;

    // Conditions that a rule has just added, so they are always shown: ln(x**2) = 2*ln(x) only for x > 0
    private readonly IReadOnlyList<Condition> _added;

    internal Expression(Formula formula, IEnumerable<Condition>? conditions = null, IReadOnlyList<Condition>? added = null)
    {
        Formula = formula;
        var all = (conditions ?? []).Concat(Condition.Of(formula)).Distinct().ToList();
        _conditions = [.. all.Where(condition => !condition.FollowsFrom(all))];
        _added = added ?? [];
    }

    public Formula Formula { get; }

    internal IReadOnlyList<Condition> AllConditions => _conditions;

    public static Expression SymbolNamed(string name) => new(new Symbol(name));
    public static Expression FunctionNamed(string name, Expression argument) => new(new UnknownFunction(name, argument.Formula, 0));
    public static Expression ConstantNamed(string name) => new(Constant.Named(name));

    public static Expression From(object value) => value switch
    {
        Expression expression => expression,
        BigInteger n => new Expression(Number.Of(n)),
        Complex c => new Expression(
            Algebra.Add(new Number(c.Real), Algebra.Multiply(new Number(c.Imaginary), Constant.I))),
        _ => new Expression(new Number(value))
    };

    // Without this, infinity - infinity would be 0
    private static void RequireFinite(params Expression[] values)
    {
        if (values.Any(value => value.IsInfinite)) throw new RuntimeException(Messages.InfinityNotNumber);
    }

    // Limits, integrals and the like need to know the function
    private void RequireKnown()
    {
        Formula.Contains(part => part is UnknownFunction ? throw new RuntimeException(Messages.FunctionNotKnown(part.ToString())) : false);
    }

    private bool IsInfinite => Formula.Contains(Constant.Infinity.Equals);
    public bool IsPositiveInfinity => Formula.Equals(Constant.Infinity);
    public bool IsNegativeInfinity => Algebra.Negate(Formula).Equals(Constant.Infinity);

    // ---------- Operations ----------

    public static Expression operator -(Expression a) => new(Algebra.Negate(a.Formula), a._conditions);
    public static Expression operator +(Expression a, Expression b) => a.With(b, Algebra.Add(a.Formula, b.Formula));
    public static Expression operator -(Expression a, Expression b) => a.With(b, Algebra.Subtract(a.Formula, b.Formula));
    public static Expression operator *(Expression a, Expression b) => a.With(b, Algebra.Multiply(a.Formula, b.Formula));

    public static Expression Divide(Expression a, Expression b, Action<string>? step)
    {
        RequireFinite(a, b);
        b.RequireNotZero();
        var (quotient, nonZero) = Simplifier.Divide(a.Formula, b.Formula, step);
        return a.With(b, quotient, nonZero.SelectMany(Condition.NotZero));
    }

    public static Expression Power(Expression a, Expression b)
    {
        RequireFinite(a, b);
        if (b.Formula is not Number { Sign: < 0 }) return a.With(b, Algebra.Raise(a.Formula, b.Formula));
        a.RequireNotZero();
        return a.With(b, Algebra.Raise(a.Formula, b.Formula), Condition.NotZero(a.Formula));
    }

    public static Expression SquareRoot(Expression value, Action<string>? step)
    {
        RequireFinite(value);
        var root = Algebra.SquareRoot(value.Formula);
        if (step is null || value.Formula is not Number { Fraction: not null })
            return new Expression(root, value._conditions);
        var outside = Algebra.SplitCoefficient(root).Coefficient;
        if (outside.IsOne || root is Number) return new Expression(root, value._conditions);
        var inside = Algebra.Divide(value.Formula, Algebra.Multiply(outside, outside));
        step(Steps.TakeOutOfRoot(value.Formula, outside, inside, root));
        return new Expression(root, value._conditions);
    }

    /// <summary>Works out ln, sin, cos, tan or exp.</summary>
    public static Expression Function(string name, Expression value)
    {
        RequireFinite(value);
        return new Expression(
            name == "exp" ? Algebra.Raise(Constant.E, value.Formula) : Functions.Apply(name, value.Formula), value._conditions);
    }

    public static Expression Gamma(Expression value, Action<string>? step)
    {
        RequireFinite(value);
        return new Expression(ExactGamma.Find(value.Formula, step), value._conditions);
    }

    public static Expression Legendre(int degree, Expression value, Action<string>? step)
    {
        RequireFinite(value);
        return new Expression(Symbolic.Legendre.Find(degree, value.Formula, step), value._conditions);
    }

    public static Expression Logarithm(Expression value, Expression @base)
    {
        RequireFinite(value, @base);
        var divisor = Functions.Ln(@base.Formula);
        return divisor is Number { IsZero: true } ? throw new RuntimeException(Messages.LogBaseOne) : Divide(Function("ln", value), new Expression(divisor, @base._conditions), null);
    }

    public Expression Expand() => new(Simplifier.Expand(Formula), _conditions);
    public Expression Simplify(Action<string>? step) => new(Simplifier.Simplify(Formula, step), _conditions);
    public Expression CombineLogarithms(Action<string>? step) => new(Logarithms.Combine(Formula, step), _conditions);

    public Expression ExpandLogarithms(Action<string>? step)
    {
        var result = Logarithms.Expand(Formula, step);
        return new Expression(result, _conditions, [.. Condition.Of(result).Except(_conditions).Distinct()]);
    }

    public Expression Differentiate(Expression symbol, int times, Action<string>? step)
    {
        var result = Formula;
        for (var i = 0; i < times; i++) result = Differentiator.Differentiate(result, (Symbol)symbol.Formula, step);
        return new Expression(result, _conditions);
    }

    /// <summary>A function with this derivative. Any constant can be added to it.</summary>
    public Expression Integrate(Expression symbol, Action<string>? step)
    {
        RequireKnown();
        var result = Integrator.Integrate(Formula, (Symbol)symbol.Formula, step);
        return result is not null ? new Expression(result, _conditions) : throw new RuntimeException(Messages.NoAntiderivative(Formula.ToString()));
    }

    /// <summary>The integral between two numbers.</summary>
    public Expression Integrate(Expression symbol, Expression from, Expression to, Action<string>? step)
    {
        RequireKnown();
        var unknown = (Symbol)symbol.Formula;
        var result = DefiniteIntegral.Find(Formula, unknown, from.Formula, to.Formula, step);
        return new Expression(result, from._conditions.Concat(to._conditions)
            .Concat(_conditions.Where(condition => !Univariate.Depends(condition.Formula, unknown))));
    }

    public Expression Limit(Expression symbol, Expression point, Side side, Action<string>? step)
    {
        RequireKnown();
        var unknown = (Symbol)symbol.Formula;
        return new Expression(Limits.Find(Formula, unknown, point.Formula, side, step),
            point._conditions.Concat(_conditions.Where(condition => !Univariate.Depends(condition.Formula, unknown))));
    }

    /// <summary>The polynomial closest to the function near a point.</summary>
    public Expression Taylor(Expression symbol, Expression point, int degree, Action<string>? step)
    {
        RequireKnown();
        RequireFinite(point);
        var unknown = (Symbol)symbol.Formula;
        return new Expression(Symbolic.Taylor.Find(Formula, unknown, point.Formula, degree, step),
            point._conditions.Concat(_conditions.Where(condition => !Univariate.Depends(condition.Formula, unknown))));
    }

    /// <summary>The series with negative powers too, up to the given degree.</summary>
    public Expression Laurent(Expression symbol, Expression point, int degree, Action<string>? step)
    {
        RequireKnown();
        return WithoutSymbol(Symbolic.Laurent.Find(Formula, (Symbol)symbol.Formula, point.Formula, degree, step), symbol, NearPoint(symbol, point));
    }

    public Expression Residue(Expression symbol, Expression point, Action<string>? step)
    {
        RequireKnown();
        return WithoutSymbol(Symbolic.Laurent.Residue(Formula, (Symbol)symbol.Formula, point.Formula, step), symbol, NearPoint(symbol, point));
    }

    public Expression Laplace(Expression time, Expression variable, Action<string>? step)
    {
        RequireKnown();
        RequireFinite(this);
        var (result, conditions) = Symbolic.Laplace.Find(Formula, (Symbol)time.Formula, (Symbol)variable.Formula, step);
        return WithoutSymbol(result, time, conditions);
    }

    public Expression InverseLaplace(Expression variable, Expression time, Action<string>? step)
    {
        RequireKnown();
        RequireFinite(this);
        return WithoutSymbol(Symbolic.Laplace.FindInverse(Formula, (Symbol)variable.Formula, (Symbol)time.Formula, step), variable, []);
    }

    public Expression ZTransform(Expression index, Expression variable, Action<string>? step)
    {
        RequireKnown();
        RequireFinite(this);
        var (result, conditions) = Symbolic.ZTransform.Find(Formula, (Symbol)index.Formula, (Symbol)variable.Formula, step);
        return WithoutSymbol(result, index, conditions);
    }

    public Expression InverseZTransform(Expression variable, Expression index, Action<string>? step)
    {
        RequireKnown();
        RequireFinite(this);
        var (result, exceptions) = Symbolic.ZTransform.FindInverse(Formula, (Symbol)variable.Formula, (Symbol)index.Formula, step);

        // The formula for 1/(z - 2) is 2**n/2, but the first value is 0
        var excluded = exceptions.Select(exception => new Condition(Algebra.Subtract(index.Formula, Number.Of(exception.Place)), Relation.NotZero)).ToList();
        return new Expression(result, WithoutSymbol(result, variable, excluded)._conditions, excluded);
    }

    /// <summary>The sequence that solves the recurrence this = other. The start has the first place and the values from there on.</summary>
    public Expression SolveRecurrence(Expression other, Expression unknown, Expression index, (int Place, List<Expression> Values)? start, Action<string>? step)
    {
        var equation = this - other;
        if (start is var (_, all)) RequireFinite([.. all]);
        (int, IReadOnlyList<Formula>)? values = start is null ? null : (start.Value.Place, start.Value.Values.ConvertAll(value => value.Formula));
        return new Expression(Recurrence.Solve(equation.Formula, unknown.Formula, (Symbol)index.Formula, values, step), equation._conditions.Where(condition =>
            !condition.Formula.Contains(part => part is UnknownFunction) && !Univariate.Depends(condition.Formula, (Symbol)index.Formula)));
    }

    // The residue of 1/x at a is 0 only for a ≠ 0. What fails at the point is the singularity itself.
    private IEnumerable<Condition> NearPoint(Expression symbol, Expression point)
    {
        if (point.IsInfinite || !point.Formula.HasSymbols) return point._conditions;
        var name = ((Symbol)symbol.Formula).Name;
        return point._conditions.Concat(_conditions
            .Where(condition => Univariate.Depends(condition.Formula, (Symbol)symbol.Formula) && !condition.IsBrokenBy(name, point.Formula))
            .SelectMany(condition => condition.Substitute(name, point.Formula)));
    }

    // The symbol has disappeared from the result, so its conditions do too
    private Expression WithoutSymbol(Formula result, Expression symbol, IEnumerable<Condition> conditions) =>
        new(result, conditions.Concat(_conditions.Where(condition => !Univariate.Depends(condition.Formula, (Symbol)symbol.Formula))));

    public Expression Substitute(Expression symbol, Expression value)
    {
        if (value.IsInfinite) throw new RuntimeException(Messages.UseLimit(Formula.ToString(), symbol.ToString(), value.ToString()));
        var name = ((Symbol)symbol.Formula).Name;
        var conditions = _conditions.SelectMany(condition => condition.Substitute(name, value.Formula)).ToList();
        return new Expression(Simplifier.Substitute(Formula, name, value.Formula), conditions.Concat(value._conditions));
    }

    // ---------- Polynomials and equations ----------

    /// <summary>The solutions of this = other.</summary>
    public List<Expression> Solve(
        Expression other, Expression symbol, NumberSet set, (Expression From, Expression To)? interval, Action<string>? step)
    {
        var unknown = (Symbol)symbol.Formula;
        var equation = this - other;
        equation.RequireKnown();
        var needed = equation._conditions.Where(condition => condition.IsPositive && Univariate.Depends(condition.Formula, unknown)).ToList();
        if (needed.Count > 0) step?.Invoke(Steps.Needs(needed.Select(condition => condition.ToString())));
        // If the logarithms are joined on each side, there is no reason to move them first
        if (other.Formula is not Number { IsZero: true } && !Solver.JoinsLogarithms(equation.Formula, set)) step?.Invoke(Steps.MoveToLeft(equation.Formula));
        var (solutions, conditions) = Solver.Solve(equation.Formula, equation._conditions, unknown, set, Ends(interval), step, findsCubics: true);
        return solutions.ConvertAll(solution => new Expression(solution,
            conditions.Concat(equation._conditions.SelectMany(condition => condition.Substitute(unknown.Name, solution)))));
    }

    /// <summary>The first terms of the Fourier series of a function with one or more pieces.</summary>
    public static Expression FourierSeries(List<Expression> pieces, Expression symbol, List<Expression> ends, int count, Action<string>? step)
    {
        var series = SeriesOf(pieces, symbol, ends, step);
        return new Expression(series.Sum(count), ConditionsWithout(symbol, pieces));
    }

    /// <summary>The coefficients a0, ak and bk, where k is any positive whole number.</summary>
    public static List<Expression> FourierCoefficients(List<Expression> pieces, Expression symbol, List<Expression> ends, Expression index, Action<string>? step)
    {
        var (first, cosine, sine, excluded) = SeriesOf(pieces, symbol, ends, step).General((Symbol)index.Formula);
        var conditions = ConditionsWithout(symbol, pieces).ToList();
        return [new Expression(first, conditions), new Expression(cosine, conditions.Concat(excluded), excluded), new Expression(sine, conditions.Concat(excluded), excluded)];
    }

    private static FourierSeries SeriesOf(List<Expression> pieces, Expression symbol, List<Expression> ends, Action<string>? step)
    {
        foreach (var piece in pieces) piece.RequireKnown();
        RequireFinite([.. pieces]);
        return new FourierSeries(pieces.ConvertAll(piece => piece.Formula), (Symbol)symbol.Formula, ends.ConvertAll(end => end.Formula), step);
    }

    private static IEnumerable<Condition> ConditionsWithout(Expression symbol, List<Expression> pieces) =>
        pieces.SelectMany(piece => piece._conditions).Where(condition => !Univariate.Depends(condition.Formula, (Symbol)symbol.Formula));

    /// <summary>
    /// The function that solves the differential equation this = other. The start has the values of the function
    /// and its derivatives at a point.
    /// </summary>
    public Expression SolveOde(Expression other, Expression unknown, Expression time, (Expression Point, List<Expression> Values)? start, Action<string>? step)
    {
        var equation = this - other;
        if (start is var (point, all)) RequireFinite([point, .. all]);
        (Formula, IReadOnlyList<Formula>)? values = start is null ? null : (start.Value.Point.Formula, start.Value.Values.ConvertAll(value => value.Formula));
        var (solution, conditions) = DifferentialEquation.Solve(equation.Formula, unknown.Formula, (Symbol)time.Formula, values, step);
        return new Expression(solution, conditions.Concat(equation._conditions.Where(condition =>
            !condition.Formula.Contains(part => part is UnknownFunction) && !Univariate.Depends(condition.Formula, (Symbol)time.Formula))));
    }

    private static (Formula From, Formula To)? Ends((Expression From, Expression To)? interval)
    {
        if (interval is not var (from, to)) return null;
        foreach (var end in new[] { from.Formula, to.Formula })
        {
            if (end.HasSymbols || end.HasImaginaryUnit || end.Contains(Constant.Infinity.Equals)) throw new RuntimeException(Messages.EndNotReal(end.ToString()));
        }
        return Evaluator.Sign(Algebra.Subtract(to.Formula, from.Formula)) < 0 ? throw new RuntimeException(Messages.IntervalBackwards(from.ToString(), to.ToString())) : (from.Formula, to.Formula);
    }

    public Expression Factor() => new(Univariate.Factor(Formula), _conditions);

    /// <summary>The coefficients, starting with the largest power.</summary>
    public List<Expression> Coefficients(Expression symbol) =>
        [.. Univariate.Require(Formula, (Symbol)symbol.Formula).AsEnumerable().Reverse().Select(coefficient => new Expression(coefficient, _conditions))];

    public List<Expression> Horner(Expression symbol, Expression value, Action<string>? step)
    {
        var coefficients = Univariate.Require(Formula, (Symbol)symbol.Formula);
        coefficients.Reverse();
        return Univariate.Horner(coefficients, value.Formula, step).ConvertAll(result => With(value, result));
    }

    public (Expression Quotient, Expression Remainder) DivideAsPolynomials(Expression divisor, Expression symbol, Action<string>? step)
    {
        var (quotient, rest) = Univariate.Divide(Formula, divisor.Formula, (Symbol)symbol.Formula, step);
        return (With(divisor, quotient), With(divisor, rest));
    }

    public Expression CommonFactor(Expression other)
    {
        var common = Simplifier.CommonFactor(Formula, other.Formula);
        return With(other, common is Sum sum ? Algebra.TakeContent(sum).Primitive : common);
    }

    private Expression With(Expression other, Formula formula, IEnumerable<Condition>? conditions = null)
    {
        RequireFinite(this, other);
        return new Expression(formula, _conditions.Concat(other._conditions).Concat(conditions ?? []));
    }

    private void RequireNotZero()
    {
        var isZero = Simplifier.IsZero(Formula);
        switch (isZero)
        {
            case true:
                throw new RuntimeException(Messages.DivisionByZero);
            case null when !Formula.HasSymbols:
                throw new RuntimeException(Messages.CannotDecideZero(Formula.ToString()));
        }
    }

    /// <summary>True if the two are always equal, where both have a meaning.</summary>
    public bool HasSameValue(Expression other)
    {
        if (Formula.Equals(other.Formula)) return true;
        if (IsInfinite || other.IsInfinite) return false;
        return Simplifier.IsZero(Algebra.Subtract(Formula, other.Formula))
            ?? throw new RuntimeException(Messages.CannotDecideEqual(Formula.ToString(), other.Formula.ToString()));
    }

    // ---------- Conversions ----------

    public object ToNumber(string type)
    {
        RequireFinite(this);
        if (Formula.HasSymbols) throw new RuntimeException(Messages.HasSymbols(Formula.ToString(), type));
        if (Formula is Number number) return Arithmetic.Convert(number.Value, type);
        switch (type)
        {
            case "complex" when Formula.HasImaginaryUnit:
                var value = Evaluator.ToComplex(Formula);
                return Complex.IsFinite(value) ? value : throw new RuntimeException(Messages.DoubleOverflow);
            case "rational":
                throw new RuntimeException(Messages.NotFraction(Formula.ToString()));
        }

        if (Formula.HasImaginaryUnit) throw new RuntimeException(Messages.NotReal(Formula.ToString()));
        return Evaluator.ToRational(Formula) is not { } approximation ? throw new RuntimeException(Messages.NoValueFound(Formula.ToString())) : Arithmetic.Convert(approximation, type);
    }

    /// <summary>Close enough to the exact value to be rounded to a number of decimals.</summary>
    public Rational ToRational(int decimals)
    {
        const double bitsPerDigit = 3.33;
        const int guardBits = 16;
        const int maxBits = 1 << 14;

        // The first approximation also finds the errors: symbols, infinity, complex numbers
        var known = ToNumber("double");
        if (Formula is Number number) return (Rational)Arithmetic.Convert(number.Value, "rational");
        var wholeBits = Math.Max(0, (int)Math.Log2(Math.Abs((double)known)) + 1);
        return Evaluator.ToRational(Formula, maxBits, wholeBits + (int)(decimals * bitsPerDigit) + guardBits)
            ?? throw new RuntimeException(Messages.TooManyDecimals(MaxDecimals));
    }

    /// <summary>|a|, which is sqrt(a ** 2) when the sign is not known, and sqrt(a ** 2 + b ** 2) for a + b*i.</summary>
    public Expression Absolute()
    {
        RequireFinite(this);
        if (Formula.HasImaginaryUnit)
        {
            var (real, imaginary) = Complexes.Split(Formula) ?? throw new RuntimeException(Messages.NoValueFound(Formula.ToString()));
            return SquareRoot(new Expression(Algebra.Add(Square(real), Square(imaginary)), _conditions), null);
        }
        if (Formula.HasSymbols) return SquareRoot(new Expression(Square(Formula), _conditions), null);
        return SignOf(Formula) < 0 ? -this : this;

        static Formula Square(Formula formula) => Algebra.Raise(formula, Number.Of(2));
    }

    /// <summary>The integer given by floor, ceil or round.</summary>
    public BigInteger ToInteger(string function)
    {
        if (Formula is Number number) return Arithmetic.ToInteger(function, number.Value);
        return function switch
        {
            "floor" => Floor(Formula),
            "ceil" => -Floor(Algebra.Negate(Formula)),
            _ when SignOf(Formula) < 0 => -Floor(Algebra.Add(Algebra.Negate(Formula), Number.Half)),
            _ => Floor(Algebra.Add(Formula, Number.Half))
        };
    }

    private static BigInteger Floor(Formula formula)
    {
        const int decimals = 20;
        var value = new Expression(formula).ToRational(decimals);
        var nearest = value.Round(0).Numerator;

        // Very close to an integer, only the sign of the difference tells on which side the number is
        var difference = value - new Rational(nearest, 1);
        if (!difference.Round(decimals / 2).Numerator.IsZero) return value.Floor();
        return SignOf(Algebra.Subtract(formula, Number.Of(nearest))) < 0 ? nearest - 1 : nearest;
    }

    private static int SignOf(Formula formula)
    {
        if (formula.HasSymbols) throw new RuntimeException(Messages.HasSymbols(formula.ToString(), "int"));
        return Evaluator.Sign(formula) ?? throw new RuntimeException(Messages.SignNotKnown(formula.ToString()));
    }

    /// <summary>For numbers like pi. Fractions can have more.</summary>
    private const int MaxDecimals = 1000;

    // ---------- Conditions ----------

    /// <summary>Everything that the formula needs, like x ≠ 1 or x > 0.</summary>
    public List<string> Conditions() => [.. _conditions.Select(condition => condition.ToString())];

    // Shows only the conditions that cannot be seen in the formula
    public override string ToString()
    {
        var visible = Condition.Of(Formula).ToList();
        var hidden = _conditions.Where(condition => condition.Relation == Relation.Integer || _added.Contains(condition) || !visible.Exists(other => Covers(other, condition)))
            .OrderBy(condition => condition.Relation != Relation.Integer).ToList();
        return hidden.Count == 0 ? Formula.ToString() : $"{Formula}, for {string.Join(", ", hidden)}";
    }

    /// <summary>Inside a list, parentheses keep the conditions next to the formula.</summary>
    public string ToElement()
    {
        var text = ToString();
        return text == Formula.ToString() ? text : $"({text})";
    }

    private static bool Covers(Condition visible, Condition condition) => condition.Relation == Relation.NotZero
        ? visible.Relation != Relation.Integer && Simplifier.HasFactor(visible.Formula, condition.Formula)
        : visible.Equals(condition);
}
