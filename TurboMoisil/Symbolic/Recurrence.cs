using System.Numerics;
using TurboMoisil.Algorithms;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Symbolic;

/// <summary>
/// Solves linear recurrences like f(n + 2) = f(n + 1) + f(n). With the first values, the Z transform gives the answer directly.
/// Without them, the solution is C1*f1 + C2*f2 + ... plus one solution of the whole recurrence.
/// </summary>
internal sealed class Recurrence
{
    private const int MaxOrder = 10;
    private const int ValuesToCheck = 8;

    private readonly UnknownFunction _unknown;
    private readonly Symbol _index;
    private readonly List<string> _steps = [];

    private Recurrence(UnknownFunction unknown, Symbol index)
    {
        _unknown = unknown;
        _index = index;
    }

    /// <summary>The solution of formula = 0. The start has the first place and the values from there on, or is null for all solutions.</summary>
    public static Formula Solve(Formula formula, Formula unknown, Symbol index, (int Place, IReadOnlyList<Formula> Values)? start, Action<string>? step)
    {
        if (unknown is not UnknownFunction { Order: 0 } function || !function.Argument.Equals(index))
        {
            throw new RuntimeException(Messages.NotUnknownFunction(unknown.ToString(), index.Name));
        }
        var recurrence = new Recurrence(function, index);
        var solution = recurrence.Find(formula, start);
        if (step is not null) recurrence._steps.ForEach(step);
        return solution;
    }

    private Formula Find(Formula formula, (int Place, IReadOnlyList<Formula> Values)? start)
    {
        // f(n) = 2*f(n - 1) becomes f(n + 1) = 2*f(n)
        var (first, last) = PlacesIn(formula);
        var order = last - first;
        switch (start)
        {
            case var (_, given) when given.Count != order:
                throw new RuntimeException(Messages.WrongFirstValues(order, given.Count));
            case var (_, all) when all.Any(value => Univariate.Depends(value, _index)):
                throw new RuntimeException(Messages.ValuesDepend(_index.Name));
        }

        formula = Shift(formula, -first);

        var symbols = Enumerable.Range(0, order + 1).Select(i => new Symbol($"{_unknown.Name}'{i}")).ToList();
        var changed = formula;
        for (var i = 0; i <= order; i++) changed = Solver.Replace(changed, At(i), symbols[i]);
        if (DifferentialEquation.SplitLinear(Simplifier.ToFraction(changed).Numerator, symbols) is not var (coefficients, right)) throw Unsolved(formula);
        if (coefficients.Exists(coefficient => Univariate.Depends(coefficient, _index)))
        {
            // n*f(n + 1) = 2*n*f(n) has only numbers after dividing by n
            right = Simplifier.Simplify(Algebra.Divide(right, coefficients[^1]));
            coefficients = coefficients.ConvertAll(coefficient => Simplifier.Simplify(Algebra.Divide(coefficient, coefficients[^1])));
            if (coefficients.Exists(coefficient => Univariate.Depends(coefficient, _index))) throw Unsolved(formula);
        }

        var solution = start is var (place, values)
            ? Shift(FindWithValues(coefficients, Shift(right, place), values), -place)
            : FindAll(coefficients, right);
        return !IsSolution(coefficients, right, solution, start) ? throw Unsolved(formula) : solution;
    }

    private RuntimeException Unsolved(Formula formula) => new(Messages.CannotSolveRecurrence($"{formula} = 0"));

    private Formula At(int distance) => _unknown.At(Algebra.Add(_index, Number.Of(distance)));

    private Formula Shift(Formula formula, int distance) => distance == 0
        ? formula
        : Simplifier.Substitute(formula, _index.Name, Algebra.Add(_index, Number.Of(distance)));

    private (int First, int Last) PlacesIn(Formula formula)
    {
        var places = new SortedSet<int>();
        formula.Contains(part =>
        {
            if (part is not UnknownFunction function) return false;
            if (function.Name != _unknown.Name) throw new RuntimeException(Messages.TwoUnknownFunctions(_unknown.ToString(), function.ToString()));
            if (function.Order > 0 || Algebra.Subtract(function.Argument, _index) is not Number { Integer: { } distance } || BigInteger.Abs(distance) > 1000)
            {
                throw new RuntimeException(Messages.OnlyNearPlaces(_unknown.Name, _index.Name, function.ToString()));
            }
            places.Add((int)distance);
            return false;
        });
        if (places.Count < 2) throw new RuntimeException(Messages.NotRecurrence(_unknown.Name, _index.Name));
        return places.Max - places.Min > MaxOrder ? throw new RuntimeException(Messages.OrderTooLarge(MaxOrder)) : (places.Min, places.Max);
    }

    private Symbol NewSymbol(IEnumerable<Formula> formulas, params string[] names)
    {
        var used = formulas.SelectMany(Univariate.SymbolsIn).Append(_index).Select(symbol => symbol.Name).ToHashSet();
        return new Symbol(names.FirstOrDefault(name => !used.Contains(name)) ?? names[0] + "'");
    }

    // ---------- With the first values ----------

    // The transform of f(n + 2) is z**2*F - z**2*f(0) - z*f(1), so the recurrence becomes a simple equation
    private Formula FindWithValues(List<Formula> coefficients, Formula right, IReadOnlyList<Formula> values)
    {
        var z = NewSymbol([right, .. coefficients, .. values], "z", "w", "s");
        var known = new List<Formula> { ZTransform.Find(right, _index, z, null).Transform };
        for (var i = 1; i < coefficients.Count; i++)
        {
            for (var j = 0; j < i; j++) known.Add(Algebra.Multiply(coefficients[i], values[j], Algebra.Raise(z, Number.Of(i - j))));
        }
        var polynomial = Univariate.ToFormula(coefficients, z);
        var top = Algebra.Add([.. known]);
        _steps.Add(Steps.TransformedRecurrence(polynomial, _unknown.Name.ToUpperInvariant(), z, top));
        var (solution, exceptions) = ZTransform.FindInverse(Algebra.Divide(top, polynomial), z, _index, _steps.Add);
        return exceptions.Count == 0 ? solution : throw Unsolved(solution);
    }

    // ---------- All solutions ----------

    private Formula FindAll(List<Formula> coefficients, Formula right)
    {
        var z = NewSymbol([right, .. coefficients], "z", "w", "s");
        var polynomial = Univariate.ToFormula(coefficients, z);

        // Each root r gives r**n, and also n*r**n and so on if it appears more than once
        var basis = new List<Formula>();
        for (var i = 0; i < coefficients.Count - 1; i++)
        {
            foreach (var term in Algebra.TermsOf(Simplifier.Expand(ZTransform.FindInverse(Algebra.Divide(Algebra.Raise(z, Number.Of(i + 1)), polynomial), z, _index, null).Sequence)))
            {
                var function = Algebra.Multiply(Algebra.FactorsOf(term).Where(factor => Univariate.Depends(factor, _index)));
                if (!basis.Contains(function)) basis.Add(function);
            }
        }
        _steps.Add(Steps.CharacteristicEquation(polynomial, z, new Poles(Number.One, polynomial, z, Algebra.Raise(polynomial, Number.MinusOne)).Find()));
        if (basis.Count != coefficients.Count - 1) throw new RuntimeException(Messages.RootsNotFound($"{polynomial} = 0"));
        basis.Sort(FormulaOrder.Terms);

        // One solution of the whole recurrence starts with 0. What also solves the recurrence without the right side is not needed.
        Formula particular = Number.Zero;
        if (right is not Number { IsZero: true })
        {
            var transform = Algebra.Divide(ZTransform.Find(right, _index, z, null).Transform, polynomial);
            var terms = Algebra.TermsOf(Simplifier.Expand(ZTransform.FindInverse(transform, z, _index, null).Sequence)).ToList();
            terms.RemoveAll(term => basis.Contains(Algebra.Multiply(Algebra.FactorsOf(term).Where(factor => Univariate.Depends(factor, _index)))));
            particular = Algebra.Add([.. terms]);
            _steps.Add(Steps.ParticularSolution(particular));
        }
        var name = NewSymbol([right, .. coefficients], "C1", "K1").Name[..1];
        return Algebra.Add([particular, .. basis.Select((function, i) => Algebra.Multiply(new Symbol(basis.Count == 1 ? name : $"{name}{i + 1}"), function))]);
    }

    // ---------- Checking ----------

    private bool IsSolution(List<Formula> coefficients, Formula right, Formula solution, (int Place, IReadOnlyList<Formula> Values)? start)
    {
        var place = start?.Place ?? 0;
        if (start is var (_, values) && values.Where((value, i) => !IsZeroAt(Algebra.Subtract(solution, value), place + i)).Any()) return false;
        var difference = Algebra.Add([Algebra.Negate(right), .. coefficients.Select((coefficient, i) => Algebra.Multiply(coefficient, Shift(solution, i)))]);
        return Enumerable.Range(place, ValuesToCheck).All(n => IsZeroAt(difference, n));
    }

    private bool IsZeroAt(Formula formula, int n)
    {
        var value = Simplifier.Substitute(formula, _index.Name, Number.Of(n));
        var others = Univariate.SymbolsIn(value);
        for (var i = 0; i < others.Count; i++) value = Simplifier.Substitute(value, others[i].Name, new Number(new Rational(7 + 4 * i, 5 + 2 * i)));
        var size = Algebra.TermsOf(value).Sum(term => Complex.Abs(Evaluator.ToComplex(term)));
        return Complex.Abs(Evaluator.ToComplex(value)) <= 1e-9 * (1 + size);
    }
}
