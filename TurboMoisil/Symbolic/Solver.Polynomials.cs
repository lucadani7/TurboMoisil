using System.Numerics;
using TurboMoisil.Algorithms;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Symbolic;

internal sealed partial class Solver
{
    private List<Formula> SolvePolynomial(List<Formula> coefficients)
    {
        // The coefficient of the largest power may be 0 in a form that is hard to see
        while (coefficients.Count > 1 && Simplifier.IsZero(coefficients[^1]) == true) coefficients = coefficients[..^1];
        if (coefficients.Count == 1) return Find(coefficients[0]);

        if (coefficients.Exists(coefficient => coefficient.HasDecimals) && !coefficients.Exists(coefficient => coefficient.HasSymbols)) return SolveWithDecimals(coefficients);

        // x**3 - 4*x is x * (x**2 - 4)
        var solutions = new List<Formula>();
        if (coefficients[0] is Number { IsZero: true })
        {
            solutions.Add(Number.Zero);
            coefficients = [.. coefficients.SkipWhile(coefficient => coefficient is Number { IsZero: true })];
            if (coefficients.Count == 1) return Solved(solutions);
            _step?.Invoke(Steps.CommonUnknown(_symbol, Univariate.ToFormula(coefficients, _symbol)));
        }

        switch (coefficients.Count - 1)
        {
            case 1:
                _conditions.AddRange(Condition.NotZero(coefficients[1]));
                return Solved([.. solutions, Quotient(Algebra.Negate(coefficients[0]), coefficients[1])]);
            case 2:
                return [.. solutions, .. SolveQuadratic(coefficients[2], coefficients[1], coefficients[0])];
        }
        return Univariate.Fractions(coefficients) is { } fractions
            ? [.. solutions, .. SolveExact(IntegerPolynomial.FromFractions(fractions))]
            : [.. solutions, .. SolveInPowers(coefficients) ?? throw new RuntimeException(Messages.CannotSolve(Univariate.ToFormula(coefficients, _symbol).ToString()))];
    }

    private List<Formula> Solved(List<Formula> solutions)
    {
        foreach (var solution in solutions) _step?.Invoke(Steps.Solution(_symbol, solution));
        return solutions;
    }

    private static Formula Quotient(Formula a, Formula b) => Simplifier.Expand(Simplifier.Divide(a, b, null).Quotient);

    // ---------- Degree 2 ----------

    private List<Formula> SolveQuadratic(Formula a, Formula b, Formula c)
    {
        var discriminant = Simplifier.Expand(Algebra.Subtract(
            Algebra.Multiply(b, b), Algebra.Multiply(Number.Of(4), a, c)));
        // t**2 - 3 = 0 is t**2 = 3
        var isPure = b is Number { IsZero: true } && !discriminant.HasSymbols && !discriminant.HasImaginaryUnit;
        _step?.Invoke(isPure
            ? Steps.BackToUnknown(Algebra.Raise(_symbol, Number.Of(2)), Quotient(Algebra.Negate(c), a))
            : Steps.Discriminant(a, b, c, discriminant));
        _conditions.AddRange(Condition.NotZero(a));

        var minusB = Algebra.Negate(b);
        var twoA = Algebra.Multiply(Number.Of(2), a);
        if (Simplifier.IsZero(discriminant) == true) return Solved([Quotient(minusB, twoA)]);

        if (!IsComplex)
        {
            if (discriminant.HasImaginaryUnit) throw new RuntimeException(Messages.CannotSolve(Univariate.ToFormula([c, b, a], _symbol).ToString()));
            if (Evaluator.Sign(discriminant) < 0 && !discriminant.HasSymbols)
            {
                _step?.Invoke(isPure ? Steps.EvenPower(2) : Steps.NegativeDiscriminant);
                return [];
            }
        }

        var root = SquareRootOf(discriminant);
        if (!IsComplex && root.Contains(part => part is Power { Exponent: Number { Fraction.Denominator.IsOne: false } })) _conditions.AddRange(Condition.NotNegative(discriminant));
        var solutions = new List<Formula>();
        foreach (var top in new[] { Algebra.Subtract(minusB, root), Algebra.Add(minusB, root) })
        {
            var solution = discriminant.HasSymbols ? Simplifier.Divide(top, twoA, null).Quotient : Quotient(top, twoA);
            _step?.Invoke(isPure ? Steps.Solution(_symbol, solution) : Steps.QuadraticSolution(_symbol, minusB, root, twoA, solutions.Count == 0 ? "-" : "+", solution));
            solutions.Add(solution);
        }
        return solutions;
    }

    // Both signs are used, so the root of (a - b)**2 can be a - b
    private Formula SquareRootOf(Formula value)
    {
        if (!value.HasSymbols) return ComplexRoot(value);
        var factored = Univariate.Factor(value);
        var isSquare = Algebra.FactorsOf(factored).All(factor => factor is Number { Sign: > 0 } || IsComplex && factor is Number
            || Algebra.Split(factor).Exponent is Number { Integer.IsEven: true });
        return isSquare
            ? Algebra.Multiply(Algebra.FactorsOf(factored).Select(factor => factor is Number
                ? Algebra.SquareRoot(factor)
                : Algebra.Raise(Algebra.Split(factor).Base, Algebra.Divide(Algebra.Split(factor).Exponent, Number.Of(2)))))
            : Algebra.SquareRoot(value);
    }

    /// <summary>The root of a square like 4*a**2, or null if the formula is not a square.</summary>
    public static Formula? PerfectRoot(Formula value)
    {
        var factors = Algebra.FactorsOf(Univariate.Factor(value)).Select(Algebra.Split).ToList();
        if (!factors.TrueForAll(factor => factor.Base is Number { Sign: > 0 } || factor.Exponent is Number { Integer.IsEven: true })) return null;
        return Algebra.Multiply(factors.Select(factor => factor.Base is Number
            ? Algebra.SquareRoot(factor.Base)
            : Algebra.Raise(factor.Base, Algebra.Divide(factor.Exponent, Number.Of(2)))));
    }

    // sqrt(a + b*i) = sqrt((r + a)/2) + sqrt((r - a)/2)*i, where r is the distance to 0 and b is positive
    private static Formula ComplexRoot(Formula value)
    {
        if (!value.HasImaginaryUnit) return Algebra.SquareRoot(value);
        var parts = Algebra.TermsOf(Simplifier.Expand(value)).ToLookup(term => Algebra.FactorsOf(term).Contains(Constant.I));
        var a = Algebra.Add(parts[false]);
        var b = Algebra.Divide(Algebra.Add(parts[true]), Constant.I);
        var r = Algebra.SquareRoot(Simplifier.Expand(Algebra.Add(Algebra.Multiply(a, a), Algebra.Multiply(b, b))));
        var real = Algebra.SquareRoot(Simplifier.Expand(Algebra.Multiply(Number.Half, Algebra.Add(r, a))));
        var imaginary = Algebra.SquareRoot(Simplifier.Expand(Algebra.Multiply(Number.Half, Algebra.Subtract(r, a))));
        return Algebra.Add(real, Algebra.Multiply(Evaluator.Sign(b) < 0 ? Number.MinusOne : Number.One, imaginary, Constant.I));
    }

    // ---------- Larger degrees, with fractions as coefficients ----------

    private List<Formula> SolveExact(BigInteger[] f)
    {
        var onlyFractions = _set != NumberSet.Real && !IsComplex;
        if (!onlyFractions && SolveInPowers([.. f.Select(Number.Of)]) is { } inPowers) return inPowers;

        var solutions = new List<Formula>();
        var factors = Factorizer.Factorize(f);
        foreach (var (factor, times) in factors.Where(item => item.Factor.Length == 2))
        {
            var root = new Rational(-factor[0], factor[1]);
            solutions.Add(new Number(root));
            for (var i = 0; i < times && IntegerPolynomial.Degree(f) > 2; i++) f = DivideByRoot(f, root);
        }

        // The rest is solved with the usual formula, even if its roots are already known
        if (IntegerPolynomial.Degree(f) is 1 or 2 && factors.Exists(item => item.Factor.Length > 2 || !IsRootShown(item.Factor, f)))
        {
            return [.. solutions, .. SolvePolynomial([.. f.Select(Number.Of)])];
        }

        var others = factors.Where(item => item.Factor.Length > 2).Select(item => item.Factor).ToList();
        if (onlyFractions || others.Count == 0) return solutions;
        if (others.Count > 1) _step?.Invoke(Steps.EachFactor([.. others.Select(factor => Univariate.ToFormula(factor, _symbol))]));
        return [.. solutions, .. others.SelectMany(SolveIrreducible)];
    }

    // False while a root of the rest was not found with Horner's scheme
    private static bool IsRootShown(BigInteger[] factor, BigInteger[] rest) =>
        factor.Length != 2 || IntegerPolynomial.DivideExactly(rest, factor) is null;

    private BigInteger[] DivideByRoot(BigInteger[] f, Rational root)
    {
        _step?.Invoke(Steps.RationalRoot(_symbol, new Number(root)));
        var row = Univariate.Horner([.. f.Reverse().Select(Number.Of)], new Number(root), _step);
        var quotient = row.Take(row.Count - 1).Reverse().Select(value => ((Number)value).Fraction!.Value).ToList();
        _step?.Invoke(Steps.Remains(Univariate.ToFormula([.. quotient.Select(r => new Number(r))], _symbol)));
        return IntegerPolynomial.FromFractions(quotient);
    }

    private List<Formula> SolveIrreducible(BigInteger[] f)
    {
        var coefficients = f.Select(Number.Of).ToList<Formula>();
        if (f.Length <= 3) return SolvePolynomial(coefficients);
        if (SolveInPowers(coefficients, FindsCubics && !IsComplex ? 3 : 2) is { } solutions) return solutions;
        var formula = Univariate.ToFormula(coefficients, _symbol);
        if (!IsComplex && IntegerPolynomial.CountRealRoots(f) == 0)
        {
            _step?.Invoke(Steps.NoRealSolutions(formula));
            return [];
        }
        if (FindsCubics && f.Length == 4) return SolveCubic(f);
        throw new RuntimeException(Messages.NoExactSolution(formula.ToString()));
    }

    // x**4 - 5*x**2 + 4 is y**2 - 5*y + 4 with y = x**2. Null if this does not help.
    private List<Formula>? SolveInPowers(List<Formula> coefficients, int maxDegree = 2)
    {
        var step = Enumerable.Range(1, coefficients.Count - 1).Where(i => coefficients[i] is not Number { IsZero: true })
            .Aggregate(0, (gcd, i) => (int)BigInteger.GreatestCommonDivisor(gcd, i));
        if (step <= 1 || (coefficients.Count - 1) / step > maxDegree) return null;

        var inside = coefficients.Where((_, i) => i % step == 0).ToList();
        List<Formula> values;
        if (inside.Count == 2)
        {
            _conditions.AddRange(Condition.NotZero(inside[1]));
            values = [Quotient(Algebra.Negate(inside[0]), inside[1])];
            _step?.Invoke(Steps.BackToUnknown(Algebra.Raise(_symbol, Number.Of(step)), values[0]));
        }
        else
        {
            var name = NewUnknown(Univariate.ToFormula(coefficients, _symbol));
            var kernel = Algebra.Raise(_symbol, Number.Of(step));
            _step?.Invoke(Steps.NewUnknown(name, kernel, Univariate.ToFormula(inside, name)));
            var solver = new Solver(name, _set, _step, _depth + 1) { FindsCubics = FindsCubics };
            values = solver.SolvePolynomial(inside);
            Include(solver);
            foreach (var value in values) _step?.Invoke(Steps.BackToUnknown(kernel, value));
        }
        var solutions = new List<Formula>();
        foreach (var value in values)
        {
            if (Roots(value, step) is not { } roots) return null;
            solutions.AddRange(roots);
        }
        return Solved([.. solutions.Distinct()]);
    }

    // All solutions of x**n = value
    private List<Formula>? Roots(Formula value, int n)
    {
        if (value is Number { IsZero: true }) return [value];
        if (n == 2 && IsComplex) return WithBothSigns(SquareRootOf(value));
        if (value.HasSymbols)
        {
            if (IsComplex || n % 2 == 1) return null;
            _conditions.AddRange(Condition.NotNegative(value));
            return WithBothSigns(n == 2 ? SquareRootOf(value) : Algebra.Raise(value, new Number(new Rational(1, n))));
        }
        if (value.HasImaginaryUnit)
        {
            // Two square roots, then half of the power
            return IsComplex && n % 2 == 0 ? RootsOfEach(WithBothSigns(ComplexRoot(value)), n / 2) : null;
        }

        var isNegative = Evaluator.Sign(value) < 0;
        var size = Algebra.Raise(isNegative ? Algebra.Negate(value) : value, new Number(new Rational(1, n)));
        if (!IsComplex)
        {
            if (n % 2 == 1) return [isNegative ? Algebra.Negate(size) : size];
            if (!isNegative) return WithBothSigns(size);
            _step?.Invoke(Steps.EvenPower(n));
            return [];
        }

        // The roots are at equal angles on a circle: -8 has the angle pi, and 8 has the angle 0
        return [.. Enumerable.Range(0, n).Select(i =>
        {
            var angle = Algebra.Multiply(new Number(new Rational(2 * i + (isNegative ? 1 : 0), n)), Constant.Pi);
            var direction = Algebra.Add(Functions.Apply("cos", angle), Algebra.Multiply(Functions.Apply("sin", angle), Constant.I));
            return Simplifier.Expand(Algebra.Multiply(size, direction));
        })];
    }

    private List<Formula>? RootsOfEach(List<Formula> values, int n)
    {
        if (n == 1) return values;
        var solutions = new List<Formula>();
        foreach (var value in values)
        {
            if (Roots(value, n) is not { } roots) return null;
            solutions.AddRange(roots);
        }
        return solutions;
    }

    private static List<Formula> WithBothSigns(Formula root) => [Algebra.Negate(root), root];

    // ---------- Decimals ----------

    // The coefficients are read as they are printed: 0.1 is 1/10
    private List<Formula> SolveWithDecimals(List<Formula> coefficients)
    {
        if (_set != NumberSet.Real && !IsComplex) throw new RuntimeException(Messages.DecimalsNeedReal(_set.Name));
        var fractions = new List<Rational>();
        foreach (var coefficient in coefficients)
        {
            if (Evaluator.ToRational(coefficient) is not { } value)
            {
                throw new RuntimeException(Messages.CannotSolve(Univariate.ToFormula(coefficients, _symbol).ToString()));
            }
            fractions.Add(coefficient is Number { Value: double d } ? Rational.FromDecimal(d) : value);
        }
        var f = IntegerPolynomial.WithoutRepeatedRoots(IntegerPolynomial.FromFractions(fractions));
        var real = IntegerPolynomial.RealRoots(f).ConvertAll(root => root.ToDouble());
        var solutions = real.ConvertAll<Formula>(root => new Number(root));
        return Solved(IsComplex ? [.. solutions, .. ComplexRoots(f, real)] : solutions);
    }

    // The method of Durand and Kerner: all roots are improved at the same time
    private static IEnumerable<Formula> ComplexRoots(BigInteger[] f, List<double> real)
    {
        var degree = IntegerPolynomial.Degree(f);
        if (degree == real.Count) return [];
        var coefficients = f.Select(coefficient => new Complex(new Rational(coefficient, f[^1]).ToDouble(), 0)).ToArray();
        var size = 1 + coefficients.Take(degree).Max(Complex.Abs);
        var roots = Enumerable.Range(0, degree).Select(i => Complex.FromPolarCoordinates(Math.Pow(size, 0.5), 0.4 + 2 * Math.PI * i / degree)).ToArray();
        for (var round = 0; round < 2000; round++)
        {
            var change = 0.0;
            for (var i = 0; i < degree; i++)
            {
                var value = coefficients.Reverse().Aggregate(Complex.Zero, (result, coefficient) => result * roots[i] + coefficient);
                var others = roots.Where((_, j) => j != i).Aggregate(Complex.One, (result, root) => result * (roots[i] - root));
                if (others == Complex.Zero) others = 1e-300;
                var shift = value / others;
                roots[i] -= shift;
                change = Math.Max(change, Complex.Abs(shift) / Math.Max(Complex.Abs(roots[i]), 1e-300));
            }
            if (change < 1e-15) break;
        }

        // The real ones are already known better. The others come in pairs.
        var upper = roots.OrderByDescending(root => root.Imaginary).Take((degree - real.Count) / 2);
        return upper.SelectMany(root => new[] { ToFormula(Complex.Conjugate(root)), ToFormula(root) });
    }

    private static Formula ToFormula(Complex value) => Algebra.Add(new Number(value.Real), Algebra.Multiply(new Number(value.Imaginary), Constant.I));
}
