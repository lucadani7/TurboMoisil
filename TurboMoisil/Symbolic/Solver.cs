using System.Numerics;
using TurboMoisil.Algorithms;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Symbolic;

/// <summary>
/// Solves f = 0. This part changes the equation until it becomes a polynomial, and checks the solutions.
/// The polynomials are solved in the other part of the class.
/// </summary>
internal sealed partial class Solver
{
    private const int MaxDepth = 8;

    private readonly Symbol _symbol;
    private readonly NumberSet _set;
    private readonly Action<string>? _step;
    private readonly int _depth;

    // Some steps, like raising both sides to a power, can add solutions that are not good
    private bool _needsCheck;

    // What the other symbols must respect, for example a ≠ 0
    private readonly List<Condition> _conditions = [];

    private Solver(Symbol symbol, NumberSet set, Action<string>? step, int depth = 0)
    {
        _symbol = symbol;
        _set = set;
        _step = step;
        _depth = depth;
    }

    /// <summary>
    /// Returns the solutions in order, and what the other symbols must respect.
    /// The given conditions are what the equation needs to make sense. An interval keeps only the solutions inside it.
    /// </summary>
    public static (List<Formula> Solutions, List<Condition> Conditions) Solve(
        Formula formula, IReadOnlyList<Condition> conditions, Symbol symbol, NumberSet set, (Formula From, Formula To)? interval, Action<string>? step,
        bool findsCubics = false)
    {
        var solver = new Solver(symbol, set, step) { FindsCubics = findsCubics };
        var solutions = new List<Formula>();
        var found = solver.Find(formula).Distinct();
        if (interval is var (from, to))
        {
            var repeats = found.Any(solution => IntegerIn(solution) is not null);
            found = [.. found.SelectMany(solution => InInterval(solution, from, to)).Distinct()];
            if (repeats) step?.Invoke(Steps.InInterval(symbol, from, to, InOrder([.. found])));
        }
        foreach (var solution in found.SelectMany(solution => KeepGoodTurns(solution, conditions, symbol, step)))
        {
            if (conditions.FirstOrDefault(condition => condition.IsBrokenBy(symbol.Name, solution)) is { } broken)
            {
                step?.Invoke(Steps.Excluded(symbol, solution, $"{broken}"));
            }
            else if (solver._needsCheck && !solver.IsSolution(formula, solution))
            {
                step?.Invoke(Steps.DoesNotCheck(symbol, solution));
            }
            else if (!solver.IsInSet(solution))
            {
                step?.Invoke(Steps.NotInSet(symbol, solution, $"{set}"));
            }
            else
            {
                solutions.Add(solution);
                var needed = conditions.Where(condition => condition.IsPositive && Univariate.Depends(condition.Formula, symbol)).ToList();
                if (needed.Count > 0) step?.Invoke(Steps.Respects(symbol, solution, needed.Select(condition => condition.ToString())));
            }
        }
        var count = solutions.Count;
        solutions = InOrder(MergeFamilies(solutions));
        if (solutions.Count < count) step?.Invoke(Steps.Together(symbol, solutions));
        return (solutions, [.. solver._conditions.Distinct()]);
    }

    private bool Depends(Formula formula) => Univariate.Depends(formula, _symbol);

    private bool IsComplex => _set == NumberSet.Complex;

    // ---------- Checking ----------

    // The solution already respects the equation without roots, so here it gives either exactly 0
    // or a value far from 0. This means that a value very close to 0 is enough.
    private bool IsSolution(Formula formula, Formula solution)
    {
        if (RootsIn(formula).Any(root => Substitute(root.Base) is { HasSymbols: false } inside && Evaluator.Sign(inside, Evaluator.QuickBits) < 0)) return false;
        var value = Substitute(formula);
        if (value.HasSymbols) return true;
        if (value.HasDecimals) return Complex.Abs(Evaluator.ToComplex(value)) < 1e-9;
        return !value.HasImaginaryUnit && Evaluator.Sign(value, Evaluator.QuickBits) is null or 0;

        Formula Substitute(Formula part) => Simplifier.Substitute(part, _symbol.Name, solution);
    }

    private static IEnumerable<Power> RootsIn(Formula formula) => formula.Parts.SelectMany(RootsIn)
        .Concat(formula is Power { Exponent: Number { Integer: null } } root ? [root] : []);

    private bool IsInSet(Formula solution) => IsIn(solution, _set);

    /// <summary>True if the number is in this set.</summary>
    public static bool IsIn(Formula solution, NumberSet set)
    {
        if (set == NumberSet.Complex) return true;
        if (set == NumberSet.Real) return !solution.HasImaginaryUnit;
        if (solution is Number { Fraction: { } fraction })
        {
            return set == NumberSet.Rational || fraction.Denominator.IsOne && (set == NumberSet.Integer || fraction.Numerator.Sign >= 0);
        }
        if (solution.HasSymbols || solution.HasDecimals) throw new RuntimeException(Messages.CannotDecideSet(solution.ToString(), set.Name));
        if (Radicals.IsAlgebraic(solution)) return false; // roots that did not disappear are not fractions
        if (set == NumberSet.Rational || Evaluator.ToRational(solution) is not { } value)
            throw new RuntimeException(Messages.CannotDecideSet(solution.ToString(), set.Name));
        // Far from a whole number
        var distance = value - new Rational(Radicals.Floor(value + new Rational(1, 2)), 1);
        return Math.Abs(distance.ToDouble()) > 1e-15 ? false : throw new RuntimeException(Messages.CannotDecideSet(solution.ToString(), set.Name));
    }

    private static List<Formula> InOrder(List<Formula> solutions)
    {
        if (solutions.Exists(solution => solution.HasSymbols))
        {
            var families = solutions.ConvertAll(SplitFamily);
            return families.TrueForAll(family => family is { First.HasSymbols: false })
                ? [.. solutions.Zip(families).OrderBy(pair => Evaluator.ToRational(pair.Second!.Value.First) ?? new Rational(0, 1)).Select(pair => pair.First)]
                : solutions;
        }
        if (solutions.Exists(solution => solution.HasImaginaryUnit))
        {
            return [.. solutions.Select(solution => (Solution: solution, Value: Evaluator.ToComplex(solution)))
                .OrderBy(item => Math.Round(item.Value.Real, 12)).ThenBy(item => item.Value.Imaginary).Select(item => item.Solution)];
        }
        return [.. solutions.OrderBy(solution => Evaluator.ToRational(solution) ?? new Rational(0, 1))];
    }

    // ---------- Reducing the equation ----------

    private List<Formula> Find(Formula formula)
    {
        while (true)
        {
            if (_depth > MaxDepth) throw new RuntimeException(Messages.CannotSolve(formula.ToString()));
            if (!Depends(formula))
            {
                if (formula.HasSymbols && Simplifier.IsZero(formula) != true) return [];
                return Simplifier.IsZero(formula) switch
                {
                    true => throw new RuntimeException(Messages.EveryValueIsSolution(_symbol.Name)),
                    false => [],
                    null => throw new RuntimeException(Messages.CannotDecideZero(formula.ToString()))
                };
            }

            switch (formula)
            {
                // A product is 0 when one of the factors is 0
                case Product product:
                    var factors = product.Factors.Where(factor => Depends(factor) && !IsDenominator(factor)).ToList();
                    _conditions.AddRange(product.Factors.Where(factor => !Depends(factor)).SelectMany(Condition.NotZero));
                    if (factors.Count > 1) _step?.Invoke(Steps.EachFactor(factors));
                    return [.. factors.SelectMany(Find)];
                case Power { Exponent: Number { Sign: < 0 } }:
                    return [];
                case Power { Exponent: Number } power:
                    formula = power.Base;
                    continue;
                case Power power when !IsComplex: // the exponent has symbols, so the base must be positive
                    _step?.Invoke(Steps.NeverZero(power));
                    return [];
            }

            if (JoinsLogarithms(formula, _set) && JoinLogarithms(formula) is var (left, right, @base))
            {
                if (_step is not null) ExplainNumbers(formula, @base);
                _step?.Invoke(Steps.EqualLogarithms(left, right, @base));
                // Correct only when everything inside is positive, but this is checked at the end
                var next = Algebra.Subtract(left, right);
                // For the degree 1 it is easy to see, but the discriminant needs this form
                var ordered = Simplifier.ToFraction(next).Numerator;
                if (Univariate.Coefficients(ordered, _symbol) is not { Count: > 2 }) return SolveNext(next);
                _step?.Invoke(Steps.MoveToLeft(ordered));
                return SolveNext(ordered);
            }

            var (numerator, denominator) = Simplifier.ToFraction(formula);
            if (!Depends(numerator))
            {
                formula = numerator;
                continue;
            }

            if (!numerator.Equals(formula) && !numerator.Equals(Simplifier.Expand(formula))) ExplainNumerator(formula, numerator, denominator);
            if (Univariate.Coefficients(numerator, _symbol) is { } coefficients) return SolvePolynomial(coefficients);
            return IsComplex ? throw new RuntimeException(Messages.ComplexNeedsPolynomial) : SolveWithFunctions(numerator);
        }
    }

    private void ExplainNumerator(Formula formula, Formula numerator, Formula denominator)
    {
        if (denominator.HasSymbols) _step?.Invoke(Steps.OnlyNumerator(numerator));
        // 2*x - pi/6 = 0 and sin(x) - 1/2 = 0 are easy to see without this
        else if (Algebra.TermsOf(formula).Count(Depends) > 1) _step?.Invoke(Steps.MultiplyBy(denominator, numerator));
    }

    private static bool IsDenominator(Formula factor) => factor is Power { Exponent: Number { Sign: < 0 } };

    // Looks for something that can be seen as a new unknown, like t = e**x
    private List<Formula> SolveWithFunctions(Formula formula)
    {
        var kernels = Algebra.TermsOf(formula).SelectMany(Algebra.FactorsOf)
            .Select(factor => factor is Power { Exponent: Number { Integer: not null } } power ? power.Base : factor)
            .Where(factor => factor is not Symbol && Depends(factor)).Distinct().ToList();

        if (kernels.Count > 1 && kernels.All(kernel => kernel is FunctionCall { Name: "ln" }))
        {
            if (CombineLogarithms(formula) is not { } combined) return [];
            if (!combined.Equals(formula))
            {
                // Correct only when everything inside ln is positive, but this is checked at the end
                _step?.Invoke(Steps.Equation(combined));
                return SolveNext(combined);
            }
        }

        return SolveTrigonometric(formula, kernels)
               ?? SolveExponential(formula, kernels)
               ?? SolveWithRoots(formula, kernels)
               ?? SolveForFunction(formula, kernels)
               ?? SolveWithLogarithm(formula)
               ?? throw new RuntimeException(Messages.CannotSolve(formula.ToString()));
    }

    /// <summary>Whether an equation is solved by comparing what is inside two logarithms.</summary>
    public static bool JoinsLogarithms(Formula formula, NumberSet set) => set != NumberSet.Complex && JoinLogarithms(formula) is not null;

    // ln(x) + ln(x - 3) - ln(10) = 0 is ln(x*(x - 3)) = ln(10), and log(x, 3) - 2 = 0 is log(x, 3) = log(9, 3).
    // The base is null for ln. Null if there is something else than logarithms with the same base.
    private static (Formula Left, Formula Right, Number? Base)? JoinLogarithms(Formula formula)
    {
        const int maxPower = 12;
        const int maxNumberPower = 1000;
        var terms = Algebra.TermsOf(formula).Select(SplitLogarithm).ToList();
        if (terms.Contains(null)) return null;
        var bases = terms.Where(term => term!.Value.Inside.HasSymbols).Select(term => term!.Value.Base).Distinct().ToList();
        if (bases is not [var @base] || terms.Exists(term => term!.Value.Inside is not Number { IsOne: true } && !Equals(term.Value.Base, @base))) return null;

        var all = terms.ConvertAll(term => term!.Value);
        // Every number is the logarithm of something, if there is a base: 2 is log(9, 3)
        if (@base is null && all.Exists(term => term.Inside is Number { IsOne: true })) return null;
        if (@base is not null) all = all.ConvertAll(term => term.Inside is Number { IsOne: true } ? term with { Inside = @base } : term);

        var denominator = all.Aggregate(BigInteger.One, (lcm, term) => lcm / BigInteger.GreatestCommonDivisor(lcm, term.Count.Denominator) * term.Count.Denominator);
        var numerator = all.Aggregate(BigInteger.Zero, (gcd, term) => BigInteger.GreatestCommonDivisor(gcd, term.Count.Numerator * (denominator / term.Count.Denominator)));
        var unit = new Rational(denominator, numerator);
        if (all.TrueForAll(term => !term.Inside.HasSymbols || term.Count.Numerator.Sign < 0)) unit = -unit;

        var (left, right) = (new List<Formula>(), new List<Formula>());
        foreach (var (count, inside, _) in all)
        {
            var power = (count * unit).Numerator;
            if (BigInteger.Abs(power) > (inside.HasSymbols ? maxPower : maxNumberPower)) return null;
            if (inside.HasSymbols && power.Sign > 0) left.Add(Algebra.Raise(inside, Number.Of(power)));
            else right.Add(Algebra.Raise(inside, Number.Of(-power)));
        }
        // 2*ln(x) = 3 is easier as ln(x) = 3/2
        if (left is [Power] && all.Count(term => term.Inside.HasSymbols) == 1 && !left[0].Equals(all.Find(term => term.Inside.HasSymbols).Inside)) return null;
        return (Algebra.Multiply(left), Algebra.Multiply(right), @base);
    }

    // log(3*x + 7, 3) + 1 is log(3 * (3*x + 7), 3), and this is not easy to see after the multiplication
    private void ExplainNumbers(Formula formula, Number? @base)
    {
        var all = Algebra.TermsOf(formula);
        var terms = all.Select(term => SplitLogarithm(term)!.Value).ToList();

        // 7*log(x, 2)/4 = 7, so log(x, 2) = 4
        if (terms.FindAll(term => term.Inside.HasSymbols) is [var only] && all.Count > 1 && !BigInteger.Abs(only.Count.Numerator * only.Count.Denominator).IsOne)
        {
            var left = all[terms.IndexOf(only)];
            var right = Algebra.Subtract(left, formula);
            var count = new Number(only.Count);
            _step!(Steps.DivideByCount(left, right, Algebra.Divide(left, count), Simplifier.Expand(Algebra.Divide(right, count))));
            return;
        }

        var sign = terms.Exists(term => term.Inside.HasSymbols && term.Count.Numerator.Sign > 0) ? -1 : 1;
        var one = new Rational(sign, 1);
        // Only for the simplest case, where nothing else changes
        if (terms.Where(term => term.Inside.HasSymbols && (term.Count * one).Numerator.Sign > 0).ToList() is not [var symbolic] || !(symbolic.Count * one).Equals(new Rational(1, 1))) return;
        if (terms.Where(term => !term.Inside.HasSymbols).ToList() is not [var number] || !(number.Count * one).Denominator.IsOne) return;

        var isPlain = number.Inside is Number { IsOne: true };
        var power = (number.Count * one).Numerator;
        if (BigInteger.Abs(power) > 1000 || isPlain && @base is null) return;
        var value = Algebra.Raise(isPlain ? @base! : number.Inside, Number.Of(power));
        _step!(Steps.JoinNumber(symbolic.Inside, value, isPlain ? Number.Of(power) : null, @base));
    }

    // 2*ln(x) is 2 and x, log(x, 3) is 1, x and the base 3, and a number has 1 inside. Null if it is something else.
    private static (Rational Count, Formula Inside, Number? Base)? SplitLogarithm(Formula term)
    {
        if (term is Number { Fraction: { } number }) return (number, Number.One, null);
        var (coefficient, rest) = Algebra.SplitCoefficient(term);
        if (coefficient.Fraction is not { } count || rest is null) return null;
        IReadOnlyList<Formula> factors = rest is Product product ? product.Factors : [rest];
        return factors switch
        {
            [FunctionCall { Name: "ln" } call] => (count, call.Argument, null),
            [FunctionCall { Name: "ln" } call, var divisor] when FormulaPrinter.BaseOf(divisor) is { } @base => (count, call.Argument, @base),
            [var divisor, FunctionCall { Name: "ln" } call] when FormulaPrinter.BaseOf(divisor) is { } @base => (count, call.Argument, @base),
            _ => null
        };
    }

    // Null if this gives the logarithm of a negative number, because then the parts cannot all be positive
    private Formula? CombineLogarithms(Formula formula)
    {
        try
        {
            return Logarithms.Combine(formula, null);
        }
        catch (RuntimeException)
        {
            _step?.Invoke(Steps.NotAllPositive);
            return null;
        }
    }

    // The next equation in the same unknown
    // 27*2**x = 12*3**x: the logarithm of both sides gives a simple equation
    private List<Formula>? SolveWithLogarithm(Formula formula)
    {
        if (IsComplex || Algebra.TermsOf(Simplifier.Expand(formula)) is not [var first, var second]) return null;
        var ratio = Algebra.Negate(Algebra.Divide(first, second));
        var (constant, sum) = ((Formula)Number.One, new List<Formula>());
        foreach (var factor in Algebra.FactorsOf(ratio))
        {
            if (!Depends(factor)) constant = Algebra.Multiply(constant, factor);
            else if (factor is Power power && Algebra.IsPositive(power.Base)) sum.Add(Algebra.Multiply(power.Exponent, Functions.SplitLn(power.Base)));
            else return null;
        }
        if (constant.HasSymbols) return null;
        if (!Algebra.IsPositive(constant))
        {
            _step?.Invoke(Steps.OnlyPositive(Algebra.Divide(ratio, constant)));
            return [];
        }
        var equation = Simplifier.Expand(Algebra.Add([Functions.SplitLn(constant), .. sum]));
        _step?.Invoke(Steps.TakeLogarithm(equation));
        return SolveNext(equation).ConvertAll(solution => Simplifier.Simplify(solution));
    }

    private List<Formula> SolveNext(Formula formula)
    {
        var next = new Solver(_symbol, _set, _step, _depth + 1) { FindsCubics = FindsCubics };
        var solutions = next.Find(formula);
        Include(next);
        return solutions;
    }

    private void Include(Solver other)
    {
        _needsCheck |= other._needsCheck;
        _conditions.AddRange(other._conditions);
    }

    // A name that the equation does not use yet
    private Symbol NewUnknown(Formula formula)
    {
        var used = Univariate.SymbolsIn(formula).Append(_symbol).Select(symbol => symbol.Name).ToList();
        return new Symbol(new[] { "t", "u", "v", "w" }.Concat(Enumerable.Range(1, used.Count).Select(i => $"t{i}")).First(name => !used.Contains(name)));
    }

    // Solves the equation in a new unknown, then goes back from each value to the old one
    private List<Formula> SolveWithUnknown(Formula kernel, Func<Symbol, Formula> change, Func<Formula, List<Formula>> goBack)
    {
        var unknown = NewUnknown(Algebra.Add(kernel, change(_symbol)));
        var equation = change(unknown);
        _step?.Invoke(Steps.NewUnknown(unknown, kernel, equation));
        var solver = new Solver(unknown, NumberSet.Real, _step, _depth + 1) { FindsCubics = FindsCubics };
        var values = solver.Find(equation).Distinct().Where(value => !value.HasImaginaryUnit).ToList();
        Include(solver);
        var solutions = new List<Formula>();
        foreach (var value in values)
        {
            _step?.Invoke(Steps.BackToUnknown(kernel, value));
            solutions.AddRange(goBack(value));
        }
        return solutions;
    }

    // 4**x - 3 * 2**x + 2: with t = 2**x it is t**2 - 3*t + 2
    private List<Formula>? SolveExponential(Formula formula, List<Formula> kernels)
    {
        var exponentials = kernels.OfType<Power>().Where(power => !Depends(power.Base) && Depends(power.Exponent)).ToList();
        if (exponentials.Count == 0 || exponentials.Count < kernels.Count || !exponentials.TrueForAll(power => Algebra.IsPositive(power.Base))) return null;

        // Write each one as e**(something), and compare the exponents
        var exponents = exponentials.ConvertAll(power => Simplifier.Expand(Algebra.Multiply(power.Exponent, Functions.SplitLn(power.Base))));
        var ratios = new List<Rational>();
        foreach (var exponent in exponents)
        {
            if (Simplifier.ToOneFraction(Algebra.Divide(exponent, exponents[0])) is not Number { Fraction: { } ratio }) return null;
            ratios.Add(ratio);
        }
        var denominator = ratios.Aggregate(BigInteger.One, (lcm, r) => lcm / BigInteger.GreatestCommonDivisor(lcm, r.Denominator) * r.Denominator);
        var numerator = ratios.Aggregate(BigInteger.Zero, (gcd, r) => BigInteger.GreatestCommonDivisor(gcd, r.Numerator * (denominator / r.Denominator)));
        var unit = new Rational(numerator, denominator);
        var kernel = exponentials.Zip(ratios).FirstOrDefault(pair => pair.Second.Equals(unit)).First
            ?? (Power)Algebra.Raise(exponentials[0].Base, Algebra.Multiply(new Number(unit), exponentials[0].Exponent));

        var total = Simplifier.Expand(Algebra.Multiply(new Number(unit), exponents[0]));
        var placeholder = new Symbol(_symbol.Name + "'");
        var changed = formula;
        foreach (var (power, ratio) in exponentials.Zip(ratios))
        {
            changed = Replace(changed, power, Algebra.Raise(placeholder, new Number(ratio / unit)));
        }
        changed = Simplifier.ToFraction(changed).Numerator;
        if (!Depends(changed))
            return SolveWithUnknown(kernel, unknown => Simplifier.Substitute(changed, placeholder.Name, unknown),
                value =>
                {
                    if (value.HasSymbols || Algebra.IsPositive(value))
                        return SolveNext(Algebra.Subtract(total,
                            value.HasSymbols ? Functions.Ln(value) : Functions.SplitLn(value)));
                    _step?.Invoke(Steps.OnlyPositive(kernel));
                    return [];

                });
        // x*2**x - 3*2**x is 2**x * (x - 3), and 2**x is never 0
        var parts = Univariate.Coefficients(changed, placeholder)?.Where(part => part is not Number { IsZero: true }).ToList();
        if (parts is not [var rest]) return null;
        _step?.Invoke(Steps.NeverZero(kernel));
        _step?.Invoke(Steps.Equation(rest));
        return SolveNext(rest);

    }

    /// <summary>Puts a value in place of a part of a formula.</summary>
    public static Formula Replace(Formula formula, Formula old, Formula value)
    {
        if (formula.Equals(old)) return value;
        return formula switch
        {
            Sum sum => Algebra.Add([.. sum.Terms.Select(term => Replace(term, old, value))]),
            Product product => Algebra.Multiply([.. product.Parts.Select(factor => Replace(factor, old, value))]),
            Power power => Algebra.Raise(Replace(power.Base, old, value), Replace(power.Exponent, old, value)),
            FunctionCall call => Functions.Apply(call.Name, Replace(call.Argument, old, value)),
            UnknownFunction function => function.At(Replace(function.Argument, old, value)),
            _ => formula
        };
    }

    // sqrt(x + 1) = x - 1 is raised to the second power
    private List<Formula>? SolveWithRoots(Formula formula, List<Formula> kernels)
    {
        var roots = kernels.OfType<Power>().Where(power => power.Exponent is Number { Fraction: not null, Integer: null }).ToList();
        if (roots.Count == 0) return null;
        _needsCheck = true;

        // All roots of the same thing: x + sqrt(x) - 6 is t**2 + t - 6
        var inside = roots[0].Base;
        if (roots.TrueForAll(root => root.Base.Equals(inside)) && roots.Count == kernels.Count)
        {
            var index = roots.Aggregate(BigInteger.One, (lcm, root) =>
            {
                var denominator = ((Number)root.Exponent).Fraction!.Value.Denominator;
                return lcm / BigInteger.GreatestCommonDivisor(lcm, denominator) * denominator;
            });
            var kernel = Algebra.Raise(inside, new Number(new Rational(1, index)));
            var unknown = new Symbol(_symbol.Name + "'");
            var changed = inside is Symbol
                ? Simplifier.Substitute(ReplaceRoots(unknown), _symbol.Name, Algebra.Raise(unknown, Number.Of(index)))
                : ReplaceRoots(unknown);
            if (!Depends(changed) && (inside is Symbol || roots.Count > 1))
            {
                return SolveWithUnknown(kernel, name => Simplifier.Substitute(changed, unknown.Name, name), value =>
                {
                    switch (value.HasSymbols)
                    {
                        case false when value is not Number { IsZero: true } && !Algebra.IsPositive(value):
                            _step?.Invoke(Steps.OnlyPositive(kernel));
                            return [];
                        case true:
                            _conditions.AddRange(Condition.NotNegative(value));
                            break;
                    }

                    return SolveNext(Algebra.Subtract(inside, Simplifier.Expand(Algebra.Raise(value, Number.Of(index)))));
                });
            }

            Formula ReplaceRoots(Symbol name) => roots.Aggregate(formula, (result, root) => Replace(result, root,
                Algebra.Raise(name, Algebra.Multiply(root.Exponent, Number.Of(index)))));
        }

        // a*root + b = 0, so a**n * inside = (-b)**n
        foreach (var root in roots)
        {
            var unknown = new Symbol(_symbol.Name + "'");
            if (Univariate.Coefficients(Replace(formula, root, unknown), unknown) is not [var b, var a]) continue;
            var fraction = ((Number)root.Exponent).Fraction!.Value;
            var index = Number.Of(fraction.Denominator);
            var left = Algebra.Multiply(Algebra.Raise(a, index), Algebra.Raise(root.Base, Number.Of(fraction.Numerator)));
            var equation = Simplifier.Expand(Algebra.Subtract(left, Algebra.Raise(Algebra.Negate(b), index)));
            _step?.Invoke(Steps.RaiseBothSides(Algebra.Multiply(a, root), Algebra.Negate(b), index, equation));
            return SolveNext(equation);
        }
        return null;
    }

    // ln(x) = 2, or 2*sin(x)**2 - 5*sin(x) + 2 = 0
    private List<Formula>? SolveForFunction(Formula formula, List<Formula> kernels)
    {
        if (kernels is not [FunctionCall call]) return null;
        var placeholder = new Symbol(_symbol.Name + "'");
        var changed = Replace(formula, call, placeholder);
        return Depends(changed) ? null : SolveWithValue();

        List<Formula> SolveWithValue()
        {
            var isSimple = Univariate.Coefficients(changed, placeholder) is { Count: 2 };
            if (!isSimple) return SolveWithUnknown(call, name => Simplifier.Substitute(changed, placeholder.Name, name), GoBack);
            var solver = new Solver(placeholder, NumberSet.Real, null, _depth + 1) { FindsCubics = FindsCubics };
            var values = solver.Find(changed);
            Include(solver);
            foreach (var value in values) _step?.Invoke(Steps.BackToUnknown(call, value));
            return [.. values.SelectMany(GoBack)];
        }

        List<Formula> GoBack(Formula value)
        {
            return call.Name switch
            {
                "ln" => GoBackFromLogarithm(value),
                "sin" or "cos" or "tan" => SolveForAngle(call.Name, call.Argument, value),
                _ => GoBackFromArc(value)
            };
        }

        // ln(x - 1) = 4*ln(2) means x - 1 = 16
        List<Formula> GoBackFromLogarithm(Formula value)
        {
            var inside = Algebra.Raise(Constant.E, value);
            if (call.Argument is not Symbol || value is not Number) _step?.Invoke(Steps.WithoutLogarithm(call.Argument, value, inside));
            return SolveNext(Algebra.Subtract(call.Argument, inside));
        }

        // arcsin(x) = pi/6 means x = sin(pi/6), but only if pi/6 is a possible value of arcsin
        List<Formula> GoBackFromArc(Formula value)
        {
            _needsCheck = true;
            return call.Name == "arctan" && Simplifier.IsZero(Functions.Apply("cos", value)) == true
                ? []
                : SolveNext(Algebra.Subtract(call.Argument, FromArc()));

            Formula FromArc()
            {
                _step?.Invoke(Steps.BackFromArc(call.Argument, call.Name[3..], value));
                return Functions.Apply(call.Name[3..], value);
            }
        }
    }
}
