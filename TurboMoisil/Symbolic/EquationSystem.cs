using System.Numerics;
using TurboMoisil.Algorithms;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Symbolic;

/// <summary>
/// Solves systems that are not linear. Substitution and products come first, like at school,
/// and Groebner's bases help when they are not enough. Every solution is checked in the first equations.
/// </summary>
internal sealed class EquationSystem
{
    private const int MaxDepth = 25;
    private const int NeededSamples = 3;

    // Values for an unknown that seems to be free
    private static readonly Formula[] Samples = [Number.Zero, Number.One, Number.MinusOne, Number.Of(2), Number.Of(-2), Number.Half, Number.Of(3), Number.Of(5), Number.Of(-7), Number.Of(10)];

    /// <summary>There is no end to the solutions.</summary>
    private sealed class ManySolutionsException : Exception;

    private readonly NumberSet _set;
    private readonly bool _hasDecimals;
    private readonly List<string> _steps = [];
    private int _depth;
    private int _samplingDepth;

    private EquationSystem(NumberSet set, bool hasDecimals)
    {
        _set = set;
        _hasDecimals = hasDecimals;
    }

    /// <summary>The solutions, each with a value for every unknown. The equations are written as f = 0.</summary>
    public static List<List<Formula>> Solve(IReadOnlyList<Formula> equations, IReadOnlyList<Condition> conditions, IReadOnlyList<Symbol> unknowns, NumberSet set, Action<string>? step)
    {
        var system = new EquationSystem(set, equations.Any(equation => equation.HasDecimals));
        List<Dictionary<Symbol, Formula>> found;
        try
        {
            found = system.Find([.. equations], [.. unknowns]);
        }
        catch (ManySolutionsException)
        {
            throw new RuntimeException(set == NumberSet.Complex || set == NumberSet.Real ? Messages.ManySolutions : Messages.ManyRealSolutions(set.Name));
        }
        if (step is not null) system._steps.ForEach(step);

        var solutions = new List<List<Formula>>();
        foreach (var solution in found.Select(item => unknowns.Select(unknown => WithoutRounding(item[unknown])).ToList()))
        {
            var text = string.Join(", ", unknowns.Zip(solution, (unknown, value) => $"{unknown} = {value}"));
            if (!system.IsSolution(equations, conditions, unknowns, solution))
            {
                step?.Invoke(Steps.DoesNotFit(text));
                continue;
            }
            if (!solution.TrueForAll(value => Solver.IsIn(value, set)))
            {
                step?.Invoke(Steps.NotInSetTogether(text, set.Name));
                continue;
            }
            if (!solutions.Exists(other => other.Zip(solution).All(pair => system.IsSame(pair.First, pair.Second)))) solutions.Add(solution);
        }
        return InOrder(solutions);
    }

    private static Formula WithoutRounding(Formula value) =>
        value is { HasDecimals: true, HasSymbols: false, HasImaginaryUnit: true } ? FromComplex(Evaluator.ToComplex(value)) : value;

    private NumberSet BaseSet => _set == NumberSet.Complex ? _set : NumberSet.Real;

    // ---------- Checking ----------

    private bool IsSame(Formula a, Formula b) => a.Equals(b) || IsZero(Algebra.Subtract(a, b));

    private bool IsZero(Formula formula)
    {
        if (formula is Number { Fraction: not null } number) return number.IsZero;
        if (formula.HasDecimals && !formula.HasSymbols)
        {
            var size = Algebra.TermsOf(formula).Sum(term => Complex.Abs(Evaluator.ToComplex(term)));
            return Complex.Abs(Evaluator.ToComplex(formula)) <= 1e-6 * Math.Max(size, 1e-3);
        }

        // Not even thousands of digits can tell it from 0
        return Simplifier.IsZero(formula) ?? !formula.HasSymbols;
    }

    private bool IsSolution(IReadOnlyList<Formula> equations, IReadOnlyList<Condition> conditions, IReadOnlyList<Symbol> unknowns, List<Formula> values)
    {
        try
        {
            foreach (var condition in conditions)
            {
                var current = new List<Condition> { condition };
                for (var i = 0; i < values.Count; i++)
                {
                    current = [.. current.SelectMany(item => item.Substitute(unknowns[i].Name, values[i]))];
                }
            }
            return equations.All(equation => IsZero(Put(equation, unknowns, values)));
        }
        catch (RuntimeException)
        {
            return false; // something does not exist for these values, like 1/x for 0
        }
    }

    private static Formula Put(Formula formula, IReadOnlyList<Symbol> unknowns, List<Formula> values)
    {
        for (var i = 0; i < values.Count; i++) formula = Simplifier.Substitute(formula, unknowns[i].Name, values[i]);
        return Simplifier.Expand(formula);
    }

    // By the first unknown, then by the second and so on
    private static List<List<Formula>> InOrder(List<List<Formula>> solutions)
    {
        if (solutions.Exists(solution => solution.Exists(value => value.HasSymbols))) return solutions;
        var keys = solutions.ConvertAll(solution => (Solution: solution, Values: solution.ConvertAll(Evaluator.ToComplex)));
        keys.Sort((a, b) =>
        {
            for (var i = 0; i < a.Values.Count; i++)
            {
                var difference = a.Values[i] - b.Values[i];
                if (Math.Abs(difference.Real) > 1e-9) return Math.Sign(difference.Real);
                if (Math.Abs(difference.Imaginary) > 1e-9) return Math.Sign(difference.Imaginary);
            }
            return 0;
        });
        return keys.ConvertAll(key => key.Solution);
    }

    // ---------- Reducing the system ----------

    private List<Dictionary<Symbol, Formula>> Find(List<Formula> equations, List<Symbol> unknowns)
    {
        if (++_depth > MaxDepth) throw new RuntimeException(Messages.SystemTooComplicated);
        try
        {
            if (Clean(equations, unknowns) is not { } system) return [];
            if (system.Count == 0) return unknowns.Count == 0 ? [[]] : throw new ManySolutionsException();
            if (unknowns.Find(unknown => !system.Exists(equation => Depends(equation, unknown))) is { } free)
            {
                return Find(system, [.. unknowns.Where(unknown => unknown != free)]).Count == 0 ? [] : throw new ManySolutionsException();
            }
            return FindWithOneUnknown(system, unknowns) ?? FindBySubstitution(system, unknowns) ?? FindByFactors(system, unknowns)
                ?? FindByElimination(system, unknowns) ?? FindBySplitting(system, unknowns) ?? throw new RuntimeException(Messages.CannotSolveSystem);
        }
        finally
        {
            _depth--;
        }
    }

    private static bool Depends(Formula formula, Symbol unknown) => Univariate.Depends(formula, unknown);

    // Everything above the line. Null if an equation says that a number is 0.
    private List<Formula>? Clean(List<Formula> equations, List<Symbol> unknowns)
    {
        var result = new List<Formula>();
        foreach (var equation in equations)
        {
            var formula = equation.HasDecimals ? Simplifier.Expand(equation) : Simplifier.ToFraction(equation).Numerator;
            if (!unknowns.Exists(unknown => Depends(formula, unknown)))
            {
                if (IsZero(formula)) continue;
                return formula.HasSymbols && Condition.NotZero(formula).Any() ? throw new RuntimeException(Messages.SystemDepends(formula.ToString())) : null;
            }

            // Roots like sqrt(2) can hide that a coefficient is 0
            if (!result.Contains(formula) && !IsAlwaysZero(formula, unknowns)) result.Add(formula);
        }
        return result;
    }

    private bool IsAlwaysZero(Formula formula, List<Symbol> unknowns) =>
        unknowns.FindAll(unknown => Depends(formula, unknown)) is [var only] && Univariate.Coefficients(formula, only) is { } coefficients && coefficients.TrueForAll(IsZero);

    private List<Dictionary<Symbol, Formula>>? FindWithOneUnknown(List<Formula> system, List<Symbol> unknowns)
    {
        // The simplest equation with only one unknown
        var simple = system.Select(equation => (Equation: equation, Unknowns: unknowns.FindAll(unknown => Depends(equation, unknown))))
            .Where(item => item.Unknowns.Count == 1).OrderBy(item => DegreeOf(item.Equation, item.Unknowns[0])).ThenBy(item => item.Equation.PrintedLength).ToList();
        if (simple.Count == 0) return null;
        var (equation, unknown) = (simple[0].Equation, simple[0].Unknowns[0]);
        var roots = Roots(equation, unknown);
        _steps.Add(Steps.RootsInSystem(equation, unknown, roots));
        var rest = system.Where(other => !ReferenceEquals(other, equation)).ToList();
        var result = new List<Dictionary<Symbol, Formula>>();
        foreach (var root in roots)
        {
            var changed = rest.ConvertAll(other => Simplifier.Substitute(other, unknown.Name, root));
            foreach (var solution in Find(changed, [.. unknowns.Where(other => other != unknown)]))
            {
                if (solution.Count > 0) _steps.Add(Steps.ValuesTogether([new(unknown, root), .. solution]));
                result.Add(new Dictionary<Symbol, Formula>(solution) { [unknown] = root });
            }
        }
        return result;
    }

    private static int DegreeOf(Formula equation, Symbol unknown) => Univariate.Coefficients(equation, unknown)?.Count ?? 1000;

    private List<Formula> Roots(Formula equation, Symbol unknown)
    {
        if (_hasDecimals && equation.HasImaginaryUnit && Univariate.Coefficients(Simplifier.Expand(equation), unknown) is { } coefficients
            && !coefficients.Exists(coefficient => coefficient.HasSymbols)) return ApproximateRoots(coefficients.ConvertAll(Evaluator.ToComplex));
        try
        {
            return Solver.Solve(equation, [], unknown, BaseSet, null, null).Solutions;
        }
        catch (RuntimeException) when (_hasDecimals && !equation.HasDecimals)
        {
            // The program asked for approximate values
            return Solver.Solve(Algebra.Add([.. Algebra.TermsOf(Simplifier.Expand(equation)).Select(ToDecimals)]), [], unknown, BaseSet, null, null).Solutions;
        }
    }

    // All roots at the same time: each one moves away from the others until the polynomial is 0 (Durand and Kerner)
    private static List<Formula> ApproximateRoots(List<Complex> coefficients)
    {
        var largest = coefficients.Max(Complex.Abs);
        while (coefficients.Count > 1 && Complex.Abs(coefficients[^1]) < 1e-12 * largest) coefficients.RemoveAt(coefficients.Count - 1);
        var monic = coefficients.ConvertAll(coefficient => coefficient / coefficients[^1]);
        var size = 1 + monic.Take(monic.Count - 1).Select(Complex.Abs).DefaultIfEmpty(0).Max();
        var roots = Enumerable.Range(0, monic.Count - 1).Select(i => Complex.FromPolarCoordinates(size, 0.4 + 2 * Math.PI * i / (monic.Count - 1))).ToArray();
        for (var round = 0; round < 1000; round++)
        {
            var change = 0.0;
            for (var i = 0; i < roots.Length; i++)
            {
                var value = Complex.Zero;
                for (var k = monic.Count - 1; k >= 0; k--) value = value * roots[i] + monic[k];
                var others = roots.Where((_, j) => j != i).Aggregate(Complex.One, (product, other) => product * (roots[i] - other));
                if (others == Complex.Zero) others = 1e-12;
                var move = value / others;
                roots[i] -= move;
                change = Math.Max(change, Complex.Abs(move));
            }
            if (change < 1e-15 * size) break;
        }
        return [.. roots.Select(FromComplex)];
    }

    // A part like 1e-18 next to 0.7 is only a rounding error
    private static Formula FromComplex(Complex value)
    {
        var smallest = 1e-13 * Complex.Abs(value);
        var real = new Number(Math.Abs(value.Real) < smallest ? 0.0 : value.Real);
        return Math.Abs(value.Imaginary) < smallest ? real : Algebra.Add(real, Algebra.Multiply(new Number(value.Imaginary), Constant.I));
    }

    private static Formula ToDecimals(Formula term)
    {
        var (coefficient, rest) = Algebra.SplitCoefficient(term);
        var number = new Number(coefficient.Fraction?.ToDouble() ?? (double)coefficient.Value);
        return rest is null ? number : Algebra.Multiply(number, rest);
    }

    // From x + y = 7 comes y = 7 - x, which goes into the other equations
    private List<Dictionary<Symbol, Formula>>? FindBySubstitution(List<Formula> system, List<Symbol> unknowns)
    {
        var ways = new List<(Formula Equation, Symbol Unknown, Formula Value)>();
        foreach (var equation in system)
        {
            foreach (var unknown in unknowns.AsEnumerable().Reverse())
            {
                if (SplitLinear(equation, unknown) is not var (coefficient, rest) || unknowns.Exists(other => Depends(coefficient, other)) || IsZero(coefficient)) continue;
                if (coefficient.HasSymbols && Condition.NotZero(coefficient).Any()) continue;
                ways.Add((equation, unknown, Simplifier.Expand(Algebra.Negate(Algebra.Divide(rest, coefficient)))));
            }
        }
        if (ways.Count == 0) return null;
        var best = ways.MinBy(way => way.Value.PrintedLength);
        _steps.Add(Steps.Express(best.Equation, best.Unknown, best.Value));
        return PutInOthers(system, unknowns, best.Equation, best.Unknown, best.Value);
    }

    private List<Dictionary<Symbol, Formula>> PutInOthers(List<Formula> system, List<Symbol> unknowns, Formula equation, Symbol unknown, Formula value)
    {
        var changed = system.Where(other => !ReferenceEquals(other, equation)).Select(other => Simplifier.Substitute(other, unknown.Name, value)).ToList();
        List<Symbol> others = [.. unknowns.Where(other => other != unknown)];
        var result = new List<Dictionary<Symbol, Formula>>();
        foreach (var solution in Find(changed, others))
        {
            try
            {
                var known = Put(value, others, others.ConvertAll(other => solution[other]));
                if (known.HasSymbols || known.HasDecimals) known = Matrix.Tidy(known);
                result.Add(new Dictionary<Symbol, Formula>(solution) { [unknown] = known });
            }
            catch (RuntimeException)
            {
                // 12/x does not exist for x = 0
            }
        }
        return result;
    }

    // coefficient*unknown + rest
    private static (Formula Coefficient, Formula Remainder)? SplitLinear(Formula equation, Symbol unknown) =>
        Univariate.Coefficients(Simplifier.Expand(equation), unknown) is [var rest, var coefficient] ? (coefficient, rest) : null;

    // (x - y)*(x + y) = 0 means x - y = 0 or x + y = 0
    private List<Dictionary<Symbol, Formula>>? FindByFactors(List<Formula> system, List<Symbol> unknowns)
    {
        if (_hasDecimals) return null;
        foreach (var equation in system)
        {
            var factors = Algebra.FactorsOf(Univariate.Factor(equation)).Select(factor => Algebra.Split(factor).Base)
                .Where(factor => unknowns.Exists(unknown => Depends(factor, unknown))).Distinct().ToList();
            if (factors.Count == 0 || factors is [var only] && Simplifier.Expand(only).Equals(equation)) continue;
            if (factors.Count > 1) _steps.Add(Steps.EachFactor(factors));
            var others = system.Where(other => !ReferenceEquals(other, equation)).ToList();
            return [.. factors.SelectMany(factor => Find([factor, .. others], unknowns))];
        }
        return null;
    }

    // Changes the system so that an equation has only the last unknown
    private List<Dictionary<Symbol, Formula>>? FindByElimination(List<Formula> system, List<Symbol> unknowns)
    {
        if (Groebner.Find(system, unknowns) is not { } basis) return null;
        if (basis is [Number])
        {
            _steps.Add(Steps.Contradiction);
            return [];
        }
        var isFinite = unknowns.TrueForAll(unknown => basis.Exists(equation => IsLedByPower(equation, unknown, unknowns)));
        if (!isFinite) return _set == NumberSet.Complex ? throw new ManySolutionsException() : FindForManyComplex(basis, unknowns);
        _steps.Add(Steps.Eliminate(basis));
        return FindWithOneUnknown(basis, unknowns);
    }

    // True if the first term is only a power of the unknown. The unknowns before it must not appear.
    private static bool IsLedByPower(Formula equation, Symbol unknown, List<Symbol> unknowns)
    {
        if (unknowns.TakeWhile(other => other != unknown).Any(other => Depends(equation, other)) || !Depends(equation, unknown)) return false;
        return Univariate.Coefficients(equation, unknown) is { } coefficients && !unknowns.Exists(other => Depends(coefficients[^1], other));
    }

    // x**2 + y**2 = 0 has many complex solutions, but only one that is real
    private List<Dictionary<Symbol, Formula>> FindForManyComplex(List<Formula> basis, List<Symbol> unknowns)
    {
        if (basis is [var only] && FindForQuadratic(only, unknowns) is { } solutions) return solutions;

        // If real solutions appear for several values of an unknown, there is no end to them
        if (_samplingDepth < 2)
        {
            _samplingDepth++;
            var steps = _steps.Count;
            try
            {
                foreach (var unknown in unknowns)
                {
                    if (Samples.Where(value => HasSolutionsWith(basis, unknowns, unknown, value)).Take(NeededSamples).Count() == NeededSamples) throw new ManySolutionsException();
                }
            }
            finally
            {
                _samplingDepth--;
                _steps.RemoveRange(steps, _steps.Count - steps);
            }
        }
        throw new RuntimeException(Messages.CannotSolveSystem);
    }

    private bool HasSolutionsWith(List<Formula> basis, List<Symbol> unknowns, Symbol unknown, Formula value)
    {
        try
        {
            return Find(basis.ConvertAll(equation => Simplifier.Substitute(equation, unknown.Name, value)), [.. unknowns.Where(other => other != unknown)])
                .Exists(solution => solution.Values.All(item => !item.HasImaginaryUnit));
        }
        catch (ManySolutionsException)
        {
            return true;
        }
        catch (RuntimeException)
        {
            return false;
        }
    }

    // A quadratic that has a smallest or a largest value: this value decides whether there are none, one or many solutions
    private List<Dictionary<Symbol, Formula>>? FindForQuadratic(Formula formula, List<Symbol> unknowns)
    {
        var gradient = unknowns.ConvertAll(unknown => Differentiator.Differentiate(formula, unknown, null));
        var hessian = gradient.ConvertAll(derivative => unknowns.ConvertAll(unknown => Differentiator.Differentiate(derivative, unknown, null)));
        if (hessian.Exists(row => row.Exists(value => value is not Number))) return null;
        var signs = Enumerable.Range(1, unknowns.Count).Select(size =>
        {
            var minor = Matrix.Build(size, size, (i, j) => hessian[i][j]);
            return ((Number)LinearSolver.Determinant(minor, null).Formula).Sign;
        }).ToList();
        var isSmallest = signs.TrueForAll(sign => sign > 0);
        var isLargest = signs.Select((sign, i) => i % 2 == 0 ? -sign : sign).All(sign => sign > 0);
        if (!isSmallest && !isLargest) return null;

        var point = Find(gradient, unknowns)[0];
        var value = Put(formula, unknowns, unknowns.ConvertAll(unknown => point[unknown]));
        _steps.Add(Steps.Extreme(formula, value, isSmallest));
        if (IsZero(value)) return [point];
        return Evaluator.Sign(value) == (isSmallest ? 1 : -1) ? [] : throw new ManySolutionsException();
    }

    // From x*y = a comes y = a/x, but only for x different from 0, which is a separate case
    private List<Dictionary<Symbol, Formula>>? FindBySplitting(List<Formula> system, List<Symbol> unknowns)
    {
        var ways = new List<(Formula Equation, Symbol Unknown, Formula Coefficient, Formula Remainder)>();
        foreach (var equation in system)
        {
            foreach (var unknown in unknowns.AsEnumerable().Reverse())
            {
                if (SplitLinear(equation, unknown) is var (coefficient, rest)) ways.Add((equation, unknown, coefficient, rest));
            }
        }
        if (ways.Count == 0) return null;
        var (chosen, solved, divisor, other) = ways.MinBy(way => way.Coefficient.PrintedLength + way.Remainder.PrintedLength);
        var value = Simplifier.Simplify(Algebra.Negate(Algebra.Divide(other, divisor)));
        _steps.Add(Steps.Express(chosen, solved, value));
        var result = PutInOthers(system, unknowns, chosen, solved, value);
        try
        {
            result.AddRange(Find([divisor, other, .. system.Where(equation => !ReferenceEquals(equation, chosen))], unknowns));
        }
        catch (RuntimeException error) when (error.Message.StartsWith(Messages.DependsOnSymbols, StringComparison.Ordinal))
        {
            // x = 0 is possible only for special values of the parameters
        }
        return result;
    }
}
