using System.Numerics;
using TurboMoisil.Algorithms;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Symbolic;

/// <summary>
/// Solves differential equations with one unknown function y(t). Linear equations have the solution
/// C1*y1 + C2*y2 + ... + yp, and the values at a point decide the constants. The other part of the class
/// has the equations of order 1 that are not linear.
/// </summary>
internal sealed partial class DifferentialEquation
{
    private const int MaxOrder = 10;

    private readonly UnknownFunction _unknown;
    private readonly Symbol _time;
    private readonly (Formula Point, IReadOnlyList<Formula> Values)? _start;

    // The steps of attempts that lead nowhere are removed from the end
    private readonly List<string> _steps = [];
    private readonly List<Condition> _conditions = [];

    private DifferentialEquation(UnknownFunction unknown, Symbol time, (Formula Point, IReadOnlyList<Formula> Values)? start)
    {
        _unknown = unknown;
        _time = time;
        _start = start;
    }

    /// <summary>The solution of f = 0. The start has the values of y, y', y'' and so on at a point, or is null for all solutions.</summary>
    public static (Formula Solution, List<Condition> Conditions) Solve(
        Formula formula, Formula unknown, Symbol time, (Formula Point, IReadOnlyList<Formula> Values)? start, Action<string>? step)
    {
        if (unknown is not UnknownFunction { Order: 0 } function || !function.Argument.Equals(time))
        {
            throw new RuntimeException(Messages.NotUnknownFunction(unknown.ToString(), time.Name));
        }
        var equation = new DifferentialEquation(function, time, start);
        var solution = equation.Find(formula);
        if (step is not null) equation._steps.ForEach(step);
        return (solution, [.. equation._conditions.Distinct()]);
    }

    private bool Depends(Formula formula) => Univariate.Depends(formula, _time);

    private Formula Find(Formula formula)
    {
        var order = OrderOf(formula);
        if (_start is var (point, values))
        {
            if (values.Count != order) throw new RuntimeException(Messages.WrongValueCount(order, values.Count));
            if (Depends(point) || values.Any(Depends)) throw new RuntimeException(Messages.StartDepends(_time.Name));
        }

        // y, y' and y'' become the simple symbols y'0, y'1 and y'2
        var symbols = Enumerable.Range(0, order + 1).Select(i => new Symbol($"{_unknown.Name}'{i}")).ToList();
        var changed = formula;
        for (var i = 0; i <= order; i++) changed = Solver.Replace(changed, _unknown.Derivative(i), symbols[i]);

        var solution = SplitLinear(Simplifier.ToFraction(changed).Numerator, symbols) is var (coefficients, right)
            ? FindForLinear(coefficients, right)
            : order == 1 ? FindForFirstOrder(changed, symbols[0], symbols[1]) : null;
        if (solution is null || !IsSolution(formula, solution)) throw new RuntimeException(Messages.CannotSolveOde($"{formula} = 0"));
        return solution;
    }

    private int OrderOf(Formula formula)
    {
        var order = -1;
        formula.Contains(part =>
        {
            if (part is not UnknownFunction function) return false;
            if (function.Name != _unknown.Name) throw new RuntimeException(Messages.TwoUnknownFunctions(_unknown.ToString(), function.ToString()));
            if (!function.Argument.Equals(_time)) throw new RuntimeException(Messages.OnlyAtSameTime(_unknown.ToString(), function.ToString()));
            order = Math.Max(order, function.Order);
            return false;
        });
        return order switch
        {
            < 1 => throw new RuntimeException(Messages.NoDerivative(_unknown.ToString())),
            > MaxOrder => throw new RuntimeException(Messages.OrderTooLarge(MaxOrder)),
            _ => order
        };
    }

    // Raises no error: a wrong solution only means that this method does not work
    private bool IsSolution(Formula formula, Formula solution)
    {
        try
        {
            var difference = PutSolution(formula, solution);
            if (!difference.HasDecimals && Simplifier.IsZero(difference) == true) return true;
            var others = Univariate.SymbolsIn(difference).Where(symbol => !symbol.Equals(_time)).ToList();
            for (var i = 0; i < others.Count; i++)
            {
                difference = Simplifier.Substitute(difference, others[i].Name, new Number(new Rational(7 + 4 * i, 5 + 2 * i)));
            }
            return IsNearZeroSomewhere(difference);
        }
        catch (RuntimeException)
        {
            return false;
        }
    }

    // The solution sin(t) of y' = sqrt(1 - y**2) is good only as long as cos(t) is positive, so one interval is enough
    private bool IsNearZeroSomewhere(Formula difference)
    {
        const int needed = 8;
        const double distance = 0.02;
        var function = Quadrature.Compile(difference, _time);
        var parts = Algebra.TermsOf(difference).Select(term => Quadrature.Compile(term, _time)).ToList();
        if (_start is ({ HasSymbols: false } point, _))
        {
            var start = Evaluator.ToComplex(point).Real;
            return IsGood(start, 1) || IsGood(start, -1);
        }
        return Enumerable.Range(-50, 100).Any(i => IsGood(i * 0.19, 1));

        bool IsGood(double start, int direction) => Enumerable.Range(1, needed).All(i =>
        {
            var x = start + direction * distance * i;
            var value = Math.Abs(function(x));
            return double.IsFinite(value) && value <= 1e-8 * (1 + parts.Sum(part => Math.Abs(part(x))));
        });
    }

    private Formula PutSolution(Formula formula, Formula solution)
    {
        var derivative = solution;
        for (var i = 0; formula.Contains(part => part is UnknownFunction); i++)
        {
            formula = Solver.Replace(formula, _unknown.Derivative(i), derivative);
            derivative = Differentiator.Differentiate(derivative, _time, null);
        }
        return formula;
    }

    private Formula? Try(Func<Formula?> method)
    {
        var (steps, conditions) = (_steps.Count, _conditions.Count);
        Formula? result;
        try
        {
            result = method();
        }
        catch (RuntimeException)
        {
            result = null;
        }
        if (result is not null) return result;
        _steps.RemoveRange(steps, _steps.Count - steps);
        _conditions.RemoveRange(conditions, _conditions.Count - conditions);
        return null;
    }

    private static Formula NearPoint(Formula formula, Symbol symbol, Formula point) =>
        point.HasSymbols || point.HasImaginaryUnit ? formula : DefiniteIntegral.ForInterval(formula, symbol, Evaluator.ToComplex(point).Real);

    private static Formula Shortest(params Formula[] forms) => forms.MinBy(form => $"{form}".Length)!;

    // ---------- Linear equations ----------

    // a0*y + a1*y' + a2*y'' = right, or null if y appears in another way
    private static (List<Formula> Coefficients, Formula Right)? SplitLinear(Formula formula, List<Symbol> symbols)
    {
        var coefficients = symbols.ConvertAll(_ => new List<Formula>());
        var right = new List<Formula>();
        foreach (var term in Algebra.TermsOf(Simplifier.Expand(formula)))
        {
            var used = symbols.FindAll(symbol => Univariate.Depends(term, symbol));
            if (used.Count == 0)
            {
                right.Add(Algebra.Negate(term));
                continue;
            }
            if (used.Count > 1) return null;
            var coefficient = Algebra.Divide(term, used[0]);
            if (Univariate.Depends(coefficient, used[0])) return null;
            coefficients[symbols.IndexOf(used[0])].Add(coefficient);
        }
        return (coefficients.ConvertAll(terms => (Formula)Algebra.Add([.. terms])), Algebra.Add([.. right]));
    }

    private Formula? FindForLinear(List<Formula> coefficients, Formula right)
    {
        // Dividing by the first coefficient may leave only numbers, like in t*y'' + t*y = 0
        if (!coefficients.TrueForAll(coefficient => !Depends(coefficient)))
        {
            var divided = coefficients.ConvertAll(coefficient => Simplifier.Simplify(Algebra.Divide(coefficient, coefficients[^1])));
            if (divided.TrueForAll(coefficient => !Depends(coefficient)))
            {
                (coefficients, right) = (divided, Simplifier.Simplify(Algebra.Divide(right, coefficients[^1])));
            }
        }

        if (coefficients.TrueForAll(coefficient => !Depends(coefficient)))
        {
            if (Try(() => FindWithLaplace(coefficients, right)) is { } solution) return solution;
            return FindWithBasis(coefficients, right, FindBasis(coefficients), isConstant: true);
        }
        if (coefficients.Count == 2) return FindWithFactor(coefficients, right);
        return FindEulerBasis(coefficients) is { } basis ? FindWithBasis(coefficients, right, basis, isConstant: false) : null;
    }

    // The transform of y' is s*Y - y(0), so the equation becomes one without derivatives
    private Formula? FindWithLaplace(List<Formula> coefficients, Formula right)
    {
        if (_start is not (Number { IsZero: true }, var values)) return null;
        var s = NewSymbol(right, "s", "p", "z");
        var (transform, _) = Laplace.Find(right, _time, s, null);

        // y'' becomes s**2*Y - s*y(0) - y'(0)
        var known = new List<Formula> { transform };
        for (var i = 1; i < coefficients.Count; i++)
        {
            for (var j = 0; j < i; j++) known.Add(Algebra.Multiply(coefficients[i], values[j], Algebra.Raise(s, Number.Of(i - 1 - j))));
        }
        var polynomial = Univariate.ToFormula(coefficients, s);
        var top = Algebra.Add([.. known]);
        _steps.Add(Steps.TransformedEquation(polynomial, _unknown.Name.ToUpperInvariant(), s, top));
        var solution = Laplace.FindInverse(Algebra.Divide(top, polynomial), s, _time, _steps.Add);
        return Shortest(solution, Simplifier.Simplify(solution));
    }

    private Symbol NewSymbol(Formula formula, params string[] names)
    {
        var used = Univariate.SymbolsIn(formula).Concat((_start?.Values ?? []).SelectMany(Univariate.SymbolsIn)).Append(_time).Select(symbol => symbol.Name).ToHashSet();
        return new Symbol(names.FirstOrDefault(name => !used.Contains(name)) ?? names[0] + "'");
    }

    // ---------- Solutions without the right side ----------

    private List<Formula> FindBasis(List<Formula> coefficients)
    {
        var r = NewSymbol(Algebra.Add([.. coefficients]), "r", "q", "z");
        return BasisFromRoots(Univariate.ToFormula(coefficients, r), r, _time);
    }

    // For t**2*y'' + b*t*y' + c*y = 0 the solutions are powers of t
    private List<Formula>? FindEulerBasis(List<Formula> coefficients)
    {
        var shift = coefficients.Count - 1;
        var constants = coefficients.Select((coefficient, i) => Simplifier.Simplify(
            Algebra.Divide(Algebra.Multiply(coefficient, Algebra.Raise(_time, Number.Of(shift - i))), coefficients[^1]))).ToList();
        if (constants.Exists(Depends)) return null;

        // The derivatives of t**r are r*t**(r - 1), r*(r - 1)*t**(r - 2) and so on
        var r = NewSymbol(Algebra.Add([.. constants]), "r", "q", "z");
        Formula polynomial = Number.Zero, product = Number.One;
        for (var i = 0; i < constants.Count; i++)
        {
            polynomial = Algebra.Add(polynomial, Algebra.Multiply(constants[i], product));
            product = Algebra.Multiply(product, Algebra.Subtract(r, Number.Of(i)));
        }
        _steps.Add(Steps.TryPowers(_time, r));
        return BasisFromRoots(Simplifier.Expand(polynomial), r, Functions.Ln(_time));
    }

    // e**(r*x) for each root r, multiplied by x, x**2, ... for multiple roots. Here x is t, or ln(t) for Euler's equation.
    private List<Formula> BasisFromRoots(Formula polynomial, Symbol r, Formula x)
    {
        List<Formula> roots;
        try
        {
            roots = Solver.Solve(polynomial, [], r, NumberSet.Complex, null, null).Solutions;
        }
        catch (RuntimeException)
        {
            throw new RuntimeException(Messages.RootsNotFound($"{polynomial} = 0"));
        }
        _steps.Add(Steps.CharacteristicEquation(polynomial, r, roots));

        var basis = new List<Formula>();
        var known = new List<Formula>();
        foreach (var root in roots)
        {
            var times = CountRoot(polynomial, r, root);
            if (!root.HasImaginaryUnit)
            {
                for (var i = 0; i < times; i++) basis.Add(Algebra.Multiply(Algebra.Raise(x, Number.Of(i)), Algebra.Raise(Constant.E, Algebra.Multiply(root, x))));
                continue;
            }

            // The roots a + b*i and a - b*i give e**(a*x)*cos(b*x) and e**(a*x)*sin(b*x)
            if (Complexes.Split(root) is not var (real, imaginary)) throw new RuntimeException(Messages.RootsNotFound($"{polynomial} = 0"));
            var other = Algebra.Subtract(real, Algebra.Multiply(imaginary, Constant.I));
            if (known.Exists(item => IsSame(item, other))) continue;
            known.Add(root);
            if (Evaluator.Sign(imaginary) < 0) imaginary = Algebra.Negate(imaginary);
            foreach (var name in new[] { "cos", "sin" })
            {
                for (var i = 0; i < times; i++)
                {
                    basis.Add(Algebra.Multiply(Algebra.Raise(x, Number.Of(i)), Algebra.Raise(Constant.E, Algebra.Multiply(real, x)),
                        Functions.Apply(name, Algebra.Multiply(imaginary, x))));
                }
            }
        }
        if (basis.Count != Univariate.Require(polynomial, r).Count - 1) throw new RuntimeException(Messages.RootsNotFound($"{polynomial} = 0"));
        return basis;
    }

    private static bool IsSame(Formula a, Formula b)
    {
        var difference = Algebra.Subtract(a, b);
        return difference is { HasDecimals: true, HasSymbols: false }
            ? Complex.Abs(Evaluator.ToComplex(difference)) < 1e-9
            : Simplifier.IsZero(difference) == true;
    }

    // A double root is also a root of the derivative
    private static int CountRoot(Formula polynomial, Symbol r, Formula root)
    {
        var times = 1;
        while (true)
        {
            polynomial = Differentiator.Differentiate(polynomial, r, null);
            if (!Univariate.Depends(polynomial, r) || !IsSame(Simplifier.Expand(Simplifier.Substitute(polynomial, r.Name, root)), Number.Zero)) return times;
            times++;
        }
    }

    // ---------- The whole solution ----------

    private Formula? FindWithBasis(List<Formula> coefficients, Formula right, List<Formula> basis, bool isConstant)
    {
        Formula? particular = Number.Zero;
        if (right is not Number { IsZero: true })
        {
            particular = isConstant ? Try(() => FindParticularWithLaplace(coefficients, right, basis)) : null;
            particular ??= Try(() => FindByVariation(Algebra.Divide(right, coefficients[^1]), basis));
            if (particular is null) return null;
            _steps.Add(Steps.ParticularSolution(particular));
        }
        return Combine(basis, particular);
    }

    // With 0 as all the values at 0. The parts that also solve the equation without the right side are not needed.
    private Formula? FindParticularWithLaplace(List<Formula> coefficients, Formula right, List<Formula> basis)
    {
        var s = NewSymbol(right, "s", "p", "z");
        var transform = Laplace.Find(right, _time, s, null).Transform;
        var solution = Laplace.FindInverse(Algebra.Divide(transform, Univariate.ToFormula(coefficients, s)), s, _time, null);
        return WithoutBasis(solution, basis);
    }

    private Formula WithoutBasis(Formula solution, List<Formula> basis)
    {
        var terms = Algebra.TermsOf(Simplifier.Expand(solution)).ToList();
        terms.RemoveAll(term => basis.Exists(item => !Depends(Simplifier.Simplify(Algebra.Divide(term, item)))));
        return Algebra.Add([.. terms]);
    }

    // The constants of the solution without the right side become functions: u1*y1 + u2*y2
    private Formula? FindByVariation(Formula right, List<Formula> basis)
    {
        // u1'*y1 + u2'*y2 = 0 and u1'*y1' + u2'*y2' = right
        var rows = DerivativesOf(basis);
        var values = basis.Select((_, i) => i == basis.Count - 1 ? right : Number.Zero).ToList();
        if (SolveSystem(rows, values) is not { } derivatives) return null;
        var terms = new List<Formula>();
        for (var i = 0; i < basis.Count; i++)
        {
            if (Integrator.Integrate(derivatives[i], _time, null) is not { } function) return null;
            terms.Add(Algebra.Multiply(function, basis[i]));
        }
        if (basis.Count > 1) _steps.Add(Steps.Variation(basis, derivatives, _time));
        var whole = Algebra.Add([.. terms]);
        var expanded = WithoutBasis(whole, basis);
        return Shortest(expanded, Simplifier.Simplify(expanded));
    }

    // y1, y2 on the first row, and their derivatives below
    private List<List<Formula>> DerivativesOf(List<Formula> functions)
    {
        var rows = new List<List<Formula>> { functions };
        for (var i = 1; i < functions.Count; i++) rows.Add(rows[^1].ConvertAll(function => Differentiator.Differentiate(function, _time, null)));
        return rows;
    }

    // y' + p*y = q becomes (m*y)' = m*q, where m = e**(the integral of p)
    private Formula? FindWithFactor(List<Formula> coefficients, Formula right)
    {
        var p = Simplifier.Simplify(Algebra.Divide(coefficients[0], coefficients[1]));
        var q = Simplifier.Simplify(Algebra.Divide(right, coefficients[1]));
        if (Integrator.Integrate(p, _time, null) is not { } integral) return null;
        var factor = Simplifier.Simplify(Algebra.Raise(Constant.E, Simplifier.Expand(integral)));
        var product = Simplifier.Simplify(Algebra.Multiply(factor, q));
        _steps.Add(Steps.IntegratingFactor(factor, _unknown, product));
        if (Integrator.Integrate(product, _time, null) is not { } whole) return null;
        var basis = Algebra.Raise(factor, Number.MinusOne);
        var particular = Algebra.Multiply(whole, basis);
        return Combine([basis], Shortest(particular, Simplifier.Expand(particular), Simplifier.Simplify(particular)));
    }

    // C1*y1 + C2*y2 + yp. The values at the start give a system for the constants.
    private Formula? Combine(List<Formula> basis, Formula particular)
    {
        var used = NewSymbol(Algebra.Add([particular, .. basis]), "C1", "K1").Name[..1];
        var constants = basis.Select((_, i) => new Symbol(basis.Count == 1 ? used : $"{used}{i + 1}")).ToList();
        var general = Algebra.Add([particular, .. basis.Select((function, i) => Algebra.Multiply(constants[i], function))]);
        if (_start is not var (point, values)) return general;

        // The primitive of 1/t is ln(-t) when the start is negative
        (general, particular) = (NearPoint(general, _time, point), NearPoint(particular, _time, point));
        basis = basis.ConvertAll(function => NearPoint(function, _time, point));
        _steps.Add(Steps.GeneralSolution(general));
        List<List<Formula>> rows;
        List<Formula> right;
        try
        {
            rows = DerivativesOf(basis).ConvertAll(row => row.ConvertAll(AtStart));
            right = [];
            foreach (var value in values)
            {
                right.Add(Algebra.Subtract(value, AtStart(particular)));
                particular = Differentiator.Differentiate(particular, _time, null);
            }
        }
        catch (RuntimeException)
        {
            throw new RuntimeException(Messages.BadStart(_time.Name, point.ToString()));
        }
        if (SolveSystem(rows, right) is not { } solution) throw new RuntimeException(Messages.BadStart(_time.Name, point.ToString()));
        _steps.Add(Steps.Constants(constants, solution));
        for (var i = 0; i < constants.Count; i++) general = Simplifier.Substitute(general, constants[i].Name, solution[i]);
        return Shortest(general, Simplifier.Expand(general), Simplifier.Simplify(general));

        Formula AtStart(Formula function) => Simplifier.Substitute(function, _time.Name, point);
    }

    // Gauss: null if there is not exactly one solution
    private static List<Formula>? SolveSystem(List<List<Formula>> rows, List<Formula> right)
    {
        var matrix = rows.Select((row, i) => row.Append(right[i]).ToList()).ToList();
        for (var column = 0; column < matrix.Count; column++)
        {
            var pivot = matrix.FindIndex(column, row => Simplifier.IsZero(row[column]) == false);
            if (pivot < 0) return null;
            (matrix[column], matrix[pivot]) = (matrix[pivot], matrix[column]);
            var first = matrix[column][column];
            matrix[column] = matrix[column].ConvertAll(value => Simplifier.Simplify(Algebra.Divide(value, first)));
            for (var i = 0; i < matrix.Count; i++)
            {
                var times = matrix[i][column];
                if (i == column || times is Number { IsZero: true }) continue;
                matrix[i] = [.. matrix[i].Zip(matrix[column], (a, b) => Simplifier.Simplify(Algebra.Subtract(a, Algebra.Multiply(times, b))))];
            }
        }
        return matrix.ConvertAll(row => row[^1]);
    }
}
