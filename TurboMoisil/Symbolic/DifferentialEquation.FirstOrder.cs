using TurboMoisil.Algorithms;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Symbolic;

internal sealed partial class DifferentialEquation
{
    // Values where the parts with t and y are separated
    private static readonly Formula[] Samples = [Number.Zero, Number.One, Number.Of(2), Number.Half, Number.Of(3)];

    // y' = f(t, y), where y is only a symbol
    private Formula? FindForFirstOrder(Formula formula, Symbol y, Symbol derivative)
    {
        var top = Simplifier.ToFraction(formula).Numerator;
        if (Univariate.Coefficients(top, derivative) is not [var rest, var coefficient]) return null;
        var slope = Simplifier.Simplify(Algebra.Negate(Algebra.Divide(rest, coefficient)));

        // y' = y**2 with y(0) = 0 has the solution 0, which is lost when dividing by y**2
        if (_start is var (point, values) && Try(() => ConstantSolution(slope, y, values[0])) is { } constant)
        {
            if (Univariate.Depends(point, y)) return null;
            _steps.Add(Steps.ConstantSolution(_unknown, constant));
            return constant;
        }
        return Try(() => FindForBernoulli(slope, y)) ?? FindBySeparating(slope, y);
    }

    private static Formula? ConstantSolution(Formula slope, Symbol y, Formula value) =>
        Simplifier.IsZero(Simplifier.Substitute(slope, y.Name, value)) == true ? value : null;

    // For y' = p*y + q*y**n, the function v = y**(1 - n) has a linear equation: v' = (1 - n)*(p*v + q)
    private Formula? FindForBernoulli(Formula slope, Symbol y)
    {
        Formula p = Number.Zero, q = Number.Zero;
        Number? power = null;
        foreach (var term in Algebra.TermsOf(Simplifier.Expand(slope)))
        {
            var (exponent, coefficient) = (Number.Zero, term);
            foreach (var factor in Algebra.FactorsOf(term))
            {
                var (@base, number) = Algebra.Split(factor);
                if (!@base.Equals(y) || number is not Number { Fraction: not null } found) continue;
                (exponent, coefficient) = (found, Algebra.Divide(term, factor));
            }
            if (Univariate.Depends(coefficient, y)) return null;
            if (exponent.IsOne)
            {
                p = Algebra.Add(p, coefficient);
                continue;
            }
            if (power is not null && !power.Equals(exponent)) return null;
            (power, q) = (exponent, Algebra.Add(q, coefficient));
        }
        if (power is null || power.IsZero) return null;

        var change = new Number(new Rational(1, 1) - power.Fraction!.Value);
        var v = new UnknownFunction(_unknown.Name == "v" ? "u" : "v", _time, 0);
        var equation = Algebra.Subtract(v.Derivative(1), Algebra.Multiply(change, Algebra.Add(Algebra.Multiply(p, v), q)));
        _steps.Add(Steps.Bernoulli(v, Algebra.Raise(_unknown, change), Simplifier.Expand(equation)));

        if (_start is null && power.Sign > 0) _steps.Add(Steps.AlsoZero(_unknown));

        (Formula, IReadOnlyList<Formula>)? start = _start is var (point, values) ? (point, [Algebra.Raise(values[0], change)]) : null;
        var (solution, conditions) = Solve(equation, v, _time, start, _steps.Add);
        _conditions.AddRange(conditions);

        // y**2 = v has two solutions, and the value at the start chooses the sign
        var result = Algebra.Raise(solution, Algebra.Raise(change, Number.MinusOne));
        if (change.Fraction!.Value.Numerator.IsEven)
        {
            if (_start is null) throw new RuntimeException(Messages.SeveralSolutions(_unknown.Name));
            var sign = Evaluator.Sign(_start.Value.Values[0]);
            if (sign is null) return null;
            if (sign < 0) result = Algebra.Negate(result);
        }
        return Shortest(result, Simplifier.Simplify(result));
    }

    // y' = g(y)*h(t) means that the integral of 1/g(y) is the integral of h(t) plus a constant
    private Formula? FindBySeparating(Formula slope, Symbol y)
    {
        if (Separate(slope, y) is not var (withY, withTime)) return null;
        if (Integrator.Integrate(Simplifier.Simplify(Algebra.Raise(withY, Number.MinusOne)), y, null) is not { } left) return null;
        if (Integrator.Integrate(withTime, _time, null) is not { } right) return null;
        _steps.Add(Steps.Separate(_unknown, withY, withTime));

        Formula constant = NewSymbol(slope, "C", "K");
        if (_start is var (point, values))
        {
            (left, right) = (NearPoint(left, y, values[0]), NearPoint(right, _time, point));
            constant = Algebra.Subtract(Simplifier.Substitute(left, y.Name, values[0]), Simplifier.Substitute(right, _time.Name, point));
        }
        right = Algebra.Add(right, constant);
        _steps.Add(Steps.Integrated(Simplifier.Substitute(left, y.Name, _unknown), right));

        var solutions = Solver.Solve(Algebra.Subtract(left, right), [], y, NumberSet.Real, null, null).Solutions;
        if (_start is not null) solutions = solutions.FindAll(StartsWell);
        return solutions switch
        {
            [var only] => Shortest(only, Simplifier.Simplify(only)),
            [] => null,
            _ => throw new RuntimeException(Messages.SeveralSolutions(_unknown.Name))
        };

        bool StartsWell(Formula solution)
        {
            var value = Simplifier.Substitute(solution, _time.Name, _start.Value.Point);
            return Simplifier.IsZero(Algebra.Subtract(value, _start.Value.Values[0])) != false;
        }
    }

    private (Formula WithY, Formula WithTime)? Separate(Formula slope, Symbol y)
    {
        foreach (var sample in Samples)
        {
            try
            {
                var withY = Simplifier.Simplify(Simplifier.Substitute(slope, _time.Name, sample));
                if (withY is Number { IsZero: true }) continue;
                withY = Algebra.Multiply(Algebra.FactorsOf(withY).Where(factor => Univariate.Depends(factor, y)));

                // e*y**2 + 6*e*y + 9*e is only y**2 + 6*y + 9 multiplied by a number
                var value = Simplifier.Substitute(withY, y.Name, Number.One);
                if (Simplifier.IsZero(value) == false) withY = Shortest(withY, Simplifier.Expand(Algebra.Divide(withY, value)));
                var withTime = Simplifier.Simplify(Algebra.Divide(slope, withY));
                return Univariate.Depends(withTime, y) ? null : (withY, withTime);
            }
            catch (RuntimeException)
            {
                // Not defined for this value of t
            }
        }
        return null;
    }
}
