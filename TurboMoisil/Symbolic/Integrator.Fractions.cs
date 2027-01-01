using System.Numerics;
using TurboMoisil.Algorithms;
using TurboMoisil.Runtime;

namespace TurboMoisil.Symbolic;

internal sealed partial class Integrator
{
    // ---------- Fractions ----------

    // Splits a fraction into simple ones: 1/(x**2 - 1) is 1/(2*(x - 1)) - 1/(2*(x + 1))
    private Formula? FindForFraction(Formula formula)
    {
        var (top, bottom) = Simplifier.ToFraction(formula);
        if (Univariate.Coefficients(top, _symbol) is not { } above || Univariate.Coefficients(bottom, _symbol) is not { } below) return null;
        if (below.Count == 1)
        {
            var polynomial = Algebra.Divide(top, bottom);
            return Algebra.TermsOf(Simplifier.Expand(polynomial)) is { Count: > 1 } terms ? FindForSum(new Sum(terms)) : null;
        }

        // First take out the polynomial part
        if (above.Count >= below.Count)
        {
            var (quotient, rest) = Univariate.Divide(top, bottom, _symbol, null);
            var parts = Algebra.Add(quotient, Algebra.Divide(rest, bottom));
            if (parts.Equals(formula)) return null;
            _steps.Add(Steps.Equality(formula, parts));
            return FindNext(quotient) is { } first && (rest is Number { IsZero: true } ? Number.Zero : FindNext(Algebra.Divide(rest, bottom))) is { } second
                ? Algebra.Add(first, second)
                : null;
        }

        // The top may be the derivative of the bottom
        var ratio = Simplifier.Simplify(Algebra.Divide(top, Differentiator.Differentiate(bottom, _symbol, null)));
        if (!Depends(ratio)) return Explain("logarithm", formula, Algebra.Multiply(ratio, Functions.Ln(bottom)));

        if (FactorsOfBottom(below) is not { } factors) return null;
        if (factors.Count == 1) return FindForOneFactor(formula, above, below, factors[0]);
        if (SplitFraction(above, below, factors) is not { } pieces) return null;
        _steps.Add(Steps.PartialFractions(formula, Algebra.Add(pieces)));
        var results = new List<Formula>();
        foreach (var piece in pieces)
        {
            if (FindNext(piece) is not { } result) return null;
            results.Add(result);
        }
        return Algebra.Add(results);
    }

    // Factors of degree 1 or 2, which also may have roots as coefficients
    private List<(List<Formula> Factor, int Times)>? FactorsOfBottom(List<Formula> coefficients)
    {
        if (Univariate.Fractions(coefficients) is not { } fractions)
        {
            return coefficients.Count <= 3 ? [(coefficients, 1)] : null;
        }
        var result = new List<(List<Formula> Factor, int Times)>();
        foreach (var (factor, times) in Factorizer.Factorize(IntegerPolynomial.FromFractions(fractions)))
        {
            if (factor.Length <= 3) result.Add(([.. factor.Select(Number.Of)], times));
            else if (factor is [var c, { IsZero: true }, var b, { IsZero: true }, var a]) result.AddRange(SplitBiquadratic(a, b, c).Select(part => (part, times)));
            else return null;
        }
        return result;
    }

    // x**4 + 1 is (x**2 + sqrt(2)*x + 1) * (x**2 - sqrt(2)*x + 1)
    private static IEnumerable<List<Formula>> SplitBiquadratic(BigInteger a, BigInteger b, BigInteger c)
    {
        var (p, q) = (new Rational(b, a), new Rational(c, a));
        var discriminant = p * p - new Rational(4, 1) * q;
        if (discriminant.Numerator.Sign > 0)
        {
            // (x**2 - y1) * (x**2 - y2)
            var root = Algebra.SquareRoot(new Number(discriminant));
            foreach (var sign in new[] { root, Algebra.Negate(root) })
            {
                yield return [Algebra.Multiply(Number.Half, Algebra.Subtract(new Number(p), sign)), Number.Zero, Number.One];
            }
            yield break;
        }
        // x**4 + p*x**2 + q is (x**2 + s)**2 - (2*s - p)*x**2, where s = sqrt(q)
        var s = Algebra.SquareRoot(new Number(q));
        var m = Algebra.SquareRoot(Algebra.Subtract(Algebra.Multiply(Number.Of(2), s), new Number(p)));
        yield return [s, m, Number.One];
        yield return [s, Algebra.Negate(m), Number.One];
    }

    // Finds A, B, C, ... from A/(x - 1) + (B*x + C)/(x**2 + 1) + ...
    private List<Formula>? SplitFraction(List<Formula> above, List<Formula> below, List<(List<Formula> Factor, int Times)> factors)
    {
        Univariate.ToFormula(below, _symbol);
        var columns = new List<Formula>();
        var shapes = new List<(Formula Top, Formula Bottom)>();
        foreach (var (factor, times) in factors)
        {
            var @base = Univariate.ToFormula(factor, _symbol);
            for (var power = 1; power <= times; power++)
            {
                for (var degree = 0; degree < factor.Count - 1; degree++)
                {
                    var top = Algebra.Raise(_symbol, Number.Of(degree));
                    shapes.Add((top, Algebra.Raise(@base, Number.Of(power))));

                    // Multiplied by the bottom, so that only polynomials remain
                    var power1 = power;
                    var others = factors.Select(other => Algebra.Raise(Univariate.ToFormula(other.Factor, _symbol),
                        Number.Of(ReferenceEquals(other.Factor, factor) ? times - power1 : other.Times)));
                    columns.Add(Simplifier.Expand(Algebra.Multiply([top, .. others])));
                }
            }
        }

        // The factors have other numbers in front than the bottom
        var product = Univariate.Coefficients(Simplifier.Expand(Algebra.Multiply([.. factors.Select(item =>
            Algebra.Raise(Univariate.ToFormula(item.Factor, _symbol), Number.Of(item.Times)))])), _symbol)!;
        var scale = Algebra.Divide(product[^1], below[^1]);
        var target = Simplifier.Expand(Algebra.Multiply(scale, Univariate.ToFormula(above, _symbol)));
        if (FindCombination(columns, target) is not { } numbers) return null;
        return [.. shapes.Zip(numbers).GroupBy(item => item.First.Bottom)
            .Select(group => Algebra.Divide(Algebra.Add([.. group.Select(item => Algebra.Multiply(item.Second, item.First.Top))]), group.Key))
            .Where(piece => piece is not Number { IsZero: true })];
    }

    // The numbers for which numbers[0]*columns[0] + numbers[1]*columns[1] + ... = target
    private List<Formula>? FindCombination(List<Formula> columns, Formula target)
    {
        var known = columns.Append(target).Select(column => Univariate.Coefficients(column, _symbol)!).ToList();
        var height = known.Max(column => column.Count);
        var rows = Enumerable.Range(0, height)
            .Select(i => known.Select(column => i < column.Count ? column[i] : Number.Zero).ToArray()).ToList();

        // Gauss, as in LinearAlgebra, but the numbers can have roots
        for (var column = 0; column < columns.Count; column++)
        {
            var pivot = rows.FindIndex(column, row => Simplifier.IsZero(row[column]) == false);
            if (pivot < 0) return null;
            (rows[column], rows[pivot]) = (rows[pivot], rows[column]);
            var divisor = rows[column][column];
            rows[column] = [.. rows[column].Select(value => Simplifier.ToOneFraction(Algebra.Divide(value, divisor)))];
            for (var i = 0; i < rows.Count; i++)
            {
                var factor = rows[i][column];
                if (i == column || factor is Number { IsZero: true }) continue;
                rows[i] = [.. rows[i].Zip(rows[column], (a, b) => Simplifier.ToOneFraction(Algebra.Subtract(a, Algebra.Multiply(factor, b))))];
            }
        }
        return rows.Skip(columns.Count).All(row => Simplifier.IsZero(row[^1]) == true)
            ? [.. rows.Take(columns.Count).Select(row => Simplifier.Expand(row[^1]))]
            : null;
    }

    // (p*x + q) / (a*x**2 + b*x + c)**n, or a linear factor to a power
    private Formula? FindForOneFactor(Formula formula, List<Formula> above, List<Formula> below, (List<Formula> Factor, int Times) item)
    {
        var (factor, times) = item;
        var @base = Univariate.ToFormula(factor, _symbol);
        var bottom = Univariate.ToFormula(below, _symbol);
        var scale = Simplifier.ToOneFraction(Algebra.Divide(bottom, Algebra.Raise(@base, Number.Of(times))));
        if (Depends(scale)) return null;
        if (factor.Count == 2 || above.Count > 2)
        {
            // Write the top with powers of the factor
            if (times == 1 || SplitFraction(above, below, [item]) is not { } pieces) return null;
            var sum = Algebra.Add(pieces);
            if (sum.Equals(formula)) return null;
            _steps.Add(Steps.PartialFractions(formula, sum));
            return FindNext(sum);
        }

        var (c, b, a) = (factor[0], factor[1], factor[2]);
        var (q, p) = (above[0], above.Count > 1 ? above[1] : Number.Zero);
        var twoA = Algebra.Multiply(Number.Of(2), a);

        // The part with x is the derivative of the bottom, and a number of remains
        var share = Algebra.Divide(p, twoA);
        var number = Simplifier.Expand(Algebra.Subtract(q, Algebra.Multiply(share, b)));
        var first = times == 1
            ? Algebra.Multiply(share, p is Number { IsZero: true } ? Number.Zero : Functions.Ln(@base))
            : Algebra.Divide(share, Algebra.Multiply(Number.Of(1 - times), Algebra.Raise(@base, Number.Of(times - 1))));
        var second = number is Number { IsZero: true } ? Number.Zero : InverseOfQuadratic(a, b, c, @base, times);
        if (second is null) return null;
        var result = Algebra.Divide(Algebra.Add(first, Algebra.Multiply(number, second)), scale);
        // x**2 + 2*x + 5 is (x + 1)**2 + 4
        if (p is Number { IsZero: true } && times == 1 && a is Number { IsOne: true } && b is Number { IsZero: false } && Evaluator.Sign(Algebra.Subtract(Algebra.Multiply(Number.Of(4), c), Algebra.Multiply(b, b))) > 0)
        {
            var half = Algebra.Divide(b, Number.Of(2));
            _steps.Add(Steps.PerfectSquare(@base, Algebra.Add(_symbol, half), Simplifier.Expand(Algebra.Subtract(c, Algebra.Multiply(half, half)))));
        }
        return Explain("quadratic", formula, result);
    }

    // The integral of 1 / (a*x**2 + b*x + c)**n
    private Formula? InverseOfQuadratic(Formula a, Formula b, Formula c, Formula quadratic, int n)
    {
        var minusD = Simplifier.Expand(Algebra.Subtract(Algebra.Multiply(Number.Of(4), a, c), Algebra.Multiply(b, b)));
        var line = Algebra.Add(Algebra.Multiply(Number.Of(2), a, _symbol), b); // the derivative of the bottom
        if (n > 1)
        {
            if (InverseOfQuadratic(a, b, c, quadratic, n - 1) is not { } before) return null;
            var size = Algebra.Multiply(Number.Of(n - 1), minusD);
            return Algebra.Add(
                Algebra.Divide(line, Algebra.Multiply(size, Algebra.Raise(quadratic, Number.Of(n - 1)))),
                Algebra.Multiply(Algebra.Divide(Algebra.Multiply(Number.Of(2 * (2 * n - 3)), a), size), before));
        }

        if (minusD.HasSymbols)
        {
            // 1/(x**2 + a**2) works, because the root of 4*a**2 is known
            var perfect = Solver.PerfectRoot(minusD);
            return perfect is null ? null : Algebra.Multiply(Algebra.Divide(Number.Of(2), perfect), Functions.Apply("arctan", Simplifier.Simplify(Algebra.Divide(line, perfect))));
        }
        if (Evaluator.Sign(minusD) > 0)
        {
            var root = Algebra.SquareRoot(minusD);
            return Algebra.Multiply(Algebra.Divide(Number.Of(2), root), Functions.Apply("arctan", Simplifier.Expand(Algebra.Divide(line, root))));
        }

        var realRoot = Algebra.SquareRoot(Algebra.Negate(minusD));
        return Algebra.Divide(Algebra.Subtract(
            Functions.Ln(Algebra.Subtract(line, realRoot)), Functions.Ln(Algebra.Add(line, realRoot))), realRoot);
    }

    // ---------- Roots ----------

    private Formula? FindForRoots(Formula formula)
    {
        var roots = new List<Power>();
        formula.Contains(part =>
        {
            if (part is Power { Exponent: Number { Fraction.Denominator.IsOne: false } } power && Depends(power.Base) && !roots.Contains(power)) roots.Add(power);
            return false;
        });
        if (roots.Count == 0 || !roots.TrueForAll(root => root.Base.Equals(roots[0].Base))) return null;

        var inside = roots[0].Base;
        return Univariate.Coefficients(Simplifier.Expand(inside), _symbol) switch
        {
            [var b, var a] => FindForLinearRoot(formula, roots, a, b),
            [var c, var b, var a] => FindForQuadraticRoot(formula, a, b, c, inside),
            _ => null
        };
    }

    // With t = sqrt(a*x + b), x is (t**2 - b)/a and no roots remain
    private Formula? FindForLinearRoot(Formula formula, List<Power> roots, Formula a, Formula b)
    {
        var index = roots.Aggregate(BigInteger.One, (lcm, root) =>
        {
            var denominator = ((Number)root.Exponent).Fraction!.Value.Denominator;
            return lcm / BigInteger.GreatestCommonDivisor(lcm, denominator) * denominator;
        });
        var unknown = NewUnknown(formula);
        var changed = roots.Aggregate(formula, (result, root) => Solver.Replace(
            result, root, Algebra.Raise(unknown, Algebra.Multiply(root.Exponent, Number.Of(index)))));
        var value = Algebra.Divide(Algebra.Subtract(Algebra.Raise(unknown, Number.Of(index)), b), a);
        changed = Simplifier.Substitute(changed, _symbol.Name, value);
        changed = Simplifier.Simplify(Algebra.Multiply(changed, Differentiator.Differentiate(value, unknown, null)));

        var kernel = Algebra.Raise(roots[0].Base, new Number(new Rational(1, index)));
        _steps.Add(Steps.NewVariable(unknown, kernel, _symbol, value, changed));
        var result = new Integrator(unknown, _steps, _attempts, _depth + 1).Find(changed);
        return result is null ? null : Simplifier.Substitute(result, unknown.Name, kernel);
    }

    // P/sqrt(q) is the derivative of Q*sqrt(q) + n*L, where L is the integral of 1/sqrt(q)
    private Formula? FindForQuadraticRoot(Formula formula, Formula a, Formula b, Formula c, Formula inside)
    {
        var root = Algebra.SquareRoot(inside);
        var quadratic = Simplifier.Expand(inside);
        var (top, bottom) = Simplifier.ToFraction(Solver.Replace(Algebra.Multiply(formula, root), root, root));
        var product = Simplifier.Expand(Algebra.Divide(top, bottom));
        if (Univariate.Coefficients(product, _symbol) is not { } coefficients) return null;

        var derivative = Differentiator.Differentiate(quadratic, _symbol, null);
        var degree = coefficients.Count - 1;
        var columns = Enumerable.Range(0, degree).Select(i =>
        {
            var power = Algebra.Raise(_symbol, Number.Of(i));
            return Simplifier.Expand(Algebra.Add(
                Algebra.Multiply(Differentiator.Differentiate(power, _symbol, null), quadratic),
                Algebra.Multiply(Number.Half, power, derivative)));
        }).Append(Number.One).ToList();
        if (FindCombination(columns, product) is not { } numbers) return null;

        var last = numbers[^1] is Number { IsZero: true } ? Number.Zero : InverseOfRoot(a, b, c, root);
        if (last is null) return null;
        var isExplained = ExplainWithSine(formula, a, b, c, root);
        var polynomial = Univariate.ToFormula(numbers.SkipLast(1).DefaultIfEmpty(Number.Zero), _symbol);
        return Explain(isExplained ? $"back to {_symbol}" : AbsoluteValue.FindIn(formula, _symbol) is null ? "quadratic root" : "absolute value", formula, Algebra.Add(Algebra.Multiply(polynomial, root), Algebra.Multiply(numbers[^1], last)));
    }

    // For sqrt(4 - x**2), x = 2*sin(t) makes the root disappear
    private bool ExplainWithSine(Formula formula, Formula a, Formula b, Formula c, Formula root)
    {
        if (b is not Number { IsZero: true } || a is not Number { Sign: < 0 } || c is not Number { Sign: > 0 } || formula.Equals(Algebra.Raise(root, Number.MinusOne))) return false;
        var width = Algebra.SquareRoot(Algebra.Divide(c, Algebra.Negate(a)));
        var unknown = NewUnknown(formula);
        var (sin, cos) = (Functions.Apply("sin", unknown), Functions.Apply("cos", unknown));
        var value = Algebra.Multiply(width, sin);
        return Try(() =>
        {
            var changed = Simplifier.Substitute(Solver.Replace(formula, root, Algebra.Multiply(Algebra.SquareRoot(c), cos)), _symbol.Name, value);
            changed = Algebra.Multiply(changed, width, cos);
            _steps.Add(Steps.NewVariable(unknown, Functions.Apply("arcsin", Algebra.Divide(_symbol, width)), _symbol, value, changed));
            return new Integrator(unknown, _steps, _attempts, _depth + 1).Find(changed);
        }) is not null;
    }

    // The integral of 1/sqrt(a*x**2 + b*x + c)
    private Formula? InverseOfRoot(Formula a, Formula b, Formula c, Formula root)
    {
        var twoA = Algebra.Multiply(Number.Of(2), a);
        switch (Evaluator.Sign(a))
        {
            case > 0:
                var size = Algebra.SquareRoot(a);
                var inside = Algebra.Add(_symbol, Algebra.Divide(b, twoA), Algebra.Divide(root, size));
                return Algebra.Divide(Functions.Ln(inside), size);
            case < 0:
                var discriminant = Simplifier.Expand(Algebra.Subtract(Algebra.Multiply(b, b), Algebra.Multiply(Number.Of(4), a, c)));
                var width = discriminant.HasSymbols ? Solver.PerfectRoot(discriminant) : Algebra.SquareRoot(discriminant);
                if (width is null) return null;
                var line = Simplifier.Expand(Algebra.Divide(Algebra.Negate(Algebra.Add(Algebra.Multiply(twoA, _symbol), b)), width));
                return Algebra.Divide(Functions.Apply("arcsin", line), Algebra.SquareRoot(Algebra.Negate(a)));
            default:
                return null;
        }
    }
}
