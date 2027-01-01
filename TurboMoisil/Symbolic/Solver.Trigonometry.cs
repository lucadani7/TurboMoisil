using System.Numerics;
using TurboMoisil.Algorithms;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Symbolic;

/// <summary>
/// Trigonometric equations. Their solutions repeat, so they are written with a whole number k:
/// sin(x) = 1 for x = pi/2 + 2*k*pi.
/// </summary>
internal sealed partial class Solver
{
    // After this many whole numbers in a row, the conditions of the usual equations repeat
    private const int MaxTurns = 240;
    private const int MaxListed = 10_000;

    // ---------- One function ----------

    // The solutions of sin(u) = value, cos(u) = value or tan(u) = value
    private List<Formula> SolveForAngle(string function, Formula angle, Formula value)
    {
        if (function != "tan" && !IsBetweenMinusOneAndOne(value))
        {
            _step?.Invoke(Steps.BetweenMinusOneAndOne(new FunctionCall(function, angle), value));
            return [];
        }

        var k = NewInteger(Algebra.Add(angle, value));
        var turn = Algebra.Multiply(Constant.Pi, k);
        var twoTurns = Algebra.Multiply(Number.Of(2), turn);
        var first = Functions.Apply($"arc{function}", value);
        var isEdge = value is Number { IsOne: true } || Algebra.Negate(value) is Number { IsOne: true };
        var isZero = value is Number { IsZero: true };
        List<Formula> angles = function switch
        {
            "tan" => [Algebra.Add(first, turn)],
            _ when isZero => [Algebra.Add(first, turn)],
            _ when isEdge => [Algebra.Add(first, twoTurns)],
            "sin" => [Algebra.Add(first, twoTurns), Algebra.Add(Algebra.Subtract(Constant.Pi, first), twoTurns)],
            _ => [Algebra.Add(first, twoTurns), Algebra.Add(Algebra.Negate(first), twoTurns)]
        };
        _step?.Invoke(Steps.WhereItHasTheValue(function, first, value, angles.Count > 1, function == "tan" || isZero));
        _step?.Invoke(Steps.Angles(angle, angles));
        if (angle.Equals(_symbol)) return angles;
        return [.. angles.SelectMany(found => SolveNext(Algebra.Subtract(angle, found)))];
    }

    private static bool IsBetweenMinusOneAndOne(Formula value) => value.HasSymbols
        || !(Evaluator.Sign(Algebra.Subtract(value, Number.One)) > 0) && !(Evaluator.Sign(Algebra.Add(value, Number.One)) < 0);

    private Symbol NewInteger(Formula formula)
    {
        var used = Univariate.SymbolsIn(formula).Append(_symbol).Select(symbol => symbol.Name).ToList();
        return new Symbol(new[] { "k", "n", "m" }.Concat(Enumerable.Range(1, used.Count).Select(i => $"k{i}")).First(name => !used.Contains(name)), isInteger: true);
    }

    // ---------- More functions ----------

    // Changes an equation with several sines, cosines and tangents into one with a single function
    private List<Formula>? SolveTrigonometric(Formula formula, List<Formula> kernels)
    {
        var calls = kernels.OfType<FunctionCall>().Where(call => call.Name is "sin" or "cos" or "tan").ToList();
        if (calls.Count < 2 || calls.Count < kernels.Count) return null;
        if (FindCommonAngle(calls) is not var (angle, times)) return null;

        // Work with one angle: sin(4*x) - sin(2*x) is sin(2*u) - sin(u) for u = 2*x
        var unknown = new Symbol(_symbol.Name + "'");
        var changed = formula;
        foreach (var (call, count) in calls.Zip(times))
        {
            changed = Replace(changed, call, new FunctionCall(call.Name, Algebra.Multiply(Number.Of(count), unknown)));
        }
        if (_step is not null) ExplainCalls();
        changed = Simplifier.ToFraction(Rewriter.Unify(changed)).Numerator;
        if (Depends(changed)) return null;

        var (sin, cos) = (new Symbol("sin'"), new Symbol("cos'"));
        var polynomial = Replace(Replace(changed, new FunctionCall("sin", unknown), sin), new FunctionCall("cos", unknown), cos);
        if (Univariate.Depends(polynomial, unknown)) return null;
        return SolvePair(polynomial, sin, cos, angle);

        // sin(2*x) = 2*sin(x)*cos(x)
        void ExplainCalls()
        {
            foreach (var (call, count) in calls.Zip(times))
            {
                var simple = Simplifier.Substitute(Rewriter.Unify(new FunctionCall(call.Name, Algebra.Multiply(Number.Of(count), unknown))), unknown.Name, angle);
                if (!simple.Equals(call)) _step(Steps.Equality(call, simple));
            }
        }
    }

    // The largest angle that fits a whole number of times in all of them
    private static (Formula Angle, List<BigInteger> Times)? FindCommonAngle(List<FunctionCall> calls)
    {
        var ratios = new List<Rational>();
        foreach (var call in calls)
        {
            if (Simplifier.ToOneFraction(Algebra.Divide(call.Argument, calls[0].Argument)) is not Number { Fraction: { } ratio }) return null;
            ratios.Add(ratio);
        }
        var denominator = ratios.Aggregate(BigInteger.One, (lcm, r) => lcm / BigInteger.GreatestCommonDivisor(lcm, r.Denominator) * r.Denominator);
        var whole = ratios.ConvertAll(r => r.Numerator * (denominator / r.Denominator));
        var divisor = whole.Aggregate(BigInteger.Zero, BigInteger.GreatestCommonDivisor);
        var angle = Simplifier.Expand(Algebra.Multiply(new Number(new Rational(divisor, denominator)), calls[0].Argument));
        return (angle, whole.ConvertAll(count => count / divisor));
    }

    // A polynomial in sin and cos of the same angle
    private List<Formula>? SolvePair(Formula polynomial, Symbol sin, Symbol cos, Formula angle)
    {
        var (sinOfAngle, cosOfAngle) = (new FunctionCall("sin", angle), new FunctionCall("cos", angle));

        // sin(x)*cos(x) - sin(x) is sin(x) * (cos(x) - 1)
        foreach (var (symbol, call) in new[] { (sin, sinOfAngle), (cos, cosOfAngle) })
        {
            if (Univariate.Coefficients(polynomial, symbol) is not { } coefficients) return null;
            if (coefficients[0] is not Number { IsZero: true }) continue;
            var rest = Simplifier.Expand(Algebra.Divide(polynomial, symbol));
            _step?.Invoke(Steps.EachFactor([call, WithCalls(rest)]));
            var solutions = SolveForAngle(call.Name, angle, Number.Zero);
            return !rest.HasSymbols ? solutions : SolvePair(rest, sin, cos, angle) is { } others ? [.. solutions, .. others] : null;
        }

        var hasSin = Univariate.Depends(polynomial, sin);
        var hasCos = Univariate.Depends(polynomial, cos);
        if (!hasSin && !hasCos) return Find(polynomial);
        if (!hasSin || !hasCos) return SolveNext(WithCalls(polynomial));

        // sin(x)**2 + cos(x)**2 = 1 can leave only one of the functions
        foreach (var function in new[] { "sin", "cos" })
        {
            var changed = Simplifier.Expand(Rewriter.RemoveSquares(WithCalls(polynomial), function));
            if (changed.Contains(part => part is FunctionCall call && call.Name == function)) continue;
            var (removed, other) = function == "sin" ? (sinOfAngle, cosOfAngle) : (cosOfAngle, sinOfAngle);
            _step?.Invoke(Steps.UseSquares(removed, other, changed));
            return SolveNext(changed);
        }

        return SolveHomogeneous(polynomial, sin, cos, angle)
            ?? SolveLinear(polynomial, sin, cos, angle)
            ?? SolveWithHalfAngle(polynomial, sin, cos, angle);

        Formula WithCalls(Formula formula) => Replace(Replace(formula, sin, sinOfAngle), cos, cosOfAngle);
    }

    // sin(x)**2 - 3*sin(x)*cos(x) + 2*cos(x)**2 is divided by cos(x)**2, which gives an equation in tan(x)
    private List<Formula>? SolveHomogeneous(Formula polynomial, Symbol sin, Symbol cos, Formula angle)
    {
        var degrees = Algebra.TermsOf(polynomial).Select(term => DegreeOf(term, sin) + DegreeOf(term, cos)).ToList();
        var degree = degrees.Max();
        if (degrees.Exists(other => (degree - other) % 2 != 0)) return null;

        // Terms with a smaller degree are multiplied by sin(x)**2 + cos(x)**2, which is 1
        var one = Algebra.Add(Algebra.Raise(sin, Number.Of(2)), Algebra.Raise(cos, Number.Of(2)));
        var same = Simplifier.Expand(Algebra.Add([.. Algebra.TermsOf(polynomial).Zip(degrees,
            (term, own) => Algebra.Multiply(term, Algebra.Raise(one, Number.Of((degree - own) / 2))))]));
        var inTangent = Simplifier.Substitute(Simplifier.Substitute(same, cos.Name, Number.One), sin.Name, new FunctionCall("tan", angle));
        // cos(x) = 0 is a solution only when there is no term with sin(x) alone
        var hasZeros = Univariate.Coefficients(same, sin)!.Count - 1 < degree;
        var (sinOfAngle, cosOfAngle) = (new FunctionCall("sin", angle), new FunctionCall("cos", angle));
        if (degrees.Exists(own => own < degree)) _step?.Invoke(Steps.OneIsSumOfSquares(sinOfAngle, cosOfAngle));
        _step?.Invoke(hasZeros ? Steps.Equation(cosOfAngle) : Steps.CosineIsNotZero(sinOfAngle, cosOfAngle));
        _step?.Invoke(Steps.DivideByCosine(cosOfAngle, degree, inTangent));

        var solutions = new List<Formula>();
        if (hasZeros) solutions.AddRange(SolveForAngle("cos", angle, Number.Zero));
        if (Depends(inTangent)) solutions.AddRange(SolveNext(inTangent));
        return solutions;
    }

    private static int DegreeOf(Formula term, Symbol symbol) => Univariate.Coefficients(term, symbol)!.Count - 1;

    // a*sin(x) + b*cos(x) is r*sin(x + d), where r = sqrt(a**2 + b**2) and tan(d) = b/a
    private List<Formula>? SolveLinear(Formula polynomial, Symbol sin, Symbol cos, Formula angle)
    {
        if (Univariate.Coefficients(polynomial, sin) is not [var rest, var a] || Univariate.Depends(a, cos)) return null;
        if (Univariate.Coefficients(rest, cos) is not [var c, var b]) return null;
        if (a.HasSymbols || b.HasSymbols || c.HasSymbols) return null;
        if (Evaluator.Sign(a) < 0) (a, b, c) = (Algebra.Negate(a), Algebra.Negate(b), Algebra.Negate(c));

        var r = Algebra.SquareRoot(Simplifier.Expand(Algebra.Add(Algebra.Multiply(a, a), Algebra.Multiply(b, b))));
        var shift = Functions.Apply("arctan", Simplifier.Expand(Algebra.Divide(b, a)));
        var value = Simplifier.Expand(Algebra.Divide(Algebra.Negate(c), r));
        var shifted = Algebra.Add(angle, shift);
        _step?.Invoke(Steps.OneSine(new FunctionCall("sin", angle), new FunctionCall("cos", angle), a, b, r, shift));
        _step?.Invoke(Steps.AuxiliaryAngle(r, new FunctionCall("sin", shifted), value));
        return SolveForAngle("sin", shifted, value);
    }

    // With t = tan(x/2), sin(x) = 2*t/(1 + t**2) and cos(x) = (1 - t**2)/(1 + t**2)
    private List<Formula> SolveWithHalfAngle(Formula polynomial, Symbol sin, Symbol cos, Formula angle)
    {
        var tan = new FunctionCall("tan", Algebra.Multiply(Number.Half, angle));
        var square = Algebra.Raise(tan, Number.Of(2));
        var one = Algebra.Add(Number.One, square);
        var changed = Simplifier.Substitute(
            Simplifier.Substitute(polynomial, sin.Name, Algebra.Divide(Algebra.Multiply(Number.Of(2), tan), one)),
            cos.Name, Algebra.Divide(Algebra.Subtract(Number.One, square), one));
        var equation = Simplifier.ToFraction(changed).Numerator;
        _step?.Invoke(Steps.HalfAngle(tan, equation));

        // tan(x/2) does not exist for x = pi, so this one is checked separately
        var atPi = Simplifier.Substitute(Simplifier.Substitute(polynomial, sin.Name, Number.Zero), cos.Name, Number.MinusOne);
        var solutions = new List<Formula>();
        if (Simplifier.IsZero(atPi) == true) solutions.AddRange(SolveForAngle("cos", angle, Number.MinusOne));
        return [.. solutions, .. SolveNext(equation)];
    }

    // ---------- Solutions that repeat ----------

    private static Symbol? IntegerIn(Formula formula) => Univariate.SymbolsIn(formula).Find(symbol => symbol.IsInteger);

    // Splits pi/2 + 2*k*pi into pi/2, 2*pi and k
    private static (Formula First, Formula Period, Symbol Integer)? SplitFamily(Formula solution)
    {
        if (IntegerIn(solution) is not { } k || Univariate.Coefficients(Simplifier.Expand(solution), k) is not [var first, var period]) return null;
        return first.Contains(IsIntegerSymbol) || period.HasSymbols ? null : (first, period, k);
    }

    private static bool IsIntegerSymbol(Formula formula) => formula is Symbol { IsInteger: true };

    private static Formula ToFamily((Formula First, Formula Period, Symbol Integer) family) =>
        Algebra.Add(family.First, Algebra.Multiply(family.Period, family.Integer));

    // Keeps only the values of k that respect the conditions: from k*pi/2, where cos(x) is not 0, only k*pi remains
    private static IEnumerable<Formula> KeepGoodTurns(Formula solution, IReadOnlyList<Condition> conditions, Symbol symbol, Action<string>? explain)
    {
        if (SplitFamily(solution) is not var (first, period, k)) return [solution];
        var turns = BigInteger.One;
        var repeating = new List<Condition>();
        foreach (var condition in conditions)
        {
            var changed = Simplifier.Substitute(condition.Formula, symbol.Name, solution);
            if (condition.Relation == Relation.Integer || !changed.Contains(IsIntegerSymbol) || PeriodOf(changed, k) is not { } own) continue;
            turns = turns / BigInteger.GreatestCommonDivisor(turns, own) * own;
            repeating.Add(condition);
        }
        if (repeating.Count == 0) return [solution];
        if (turns > MaxTurns) throw new RuntimeException(Messages.TooManyTurns);

        var isGood = Enumerable.Range(0, (int)turns).Select(i =>
            repeating.TrueForAll(condition => !condition.IsBrokenBy(symbol.Name, Simplifier.Substitute(solution, k.Name, Number.Of(i))))).ToArray();
        if (isGood.All(good => good)) return [solution];
        var step = Enumerable.Range(1, isGood.Length).First(size => isGood.Length % size == 0
            && Enumerable.Range(0, isGood.Length).All(i => isGood[i] == isGood[i % size]));
        var good = MergeFamilies([.. Enumerable.Range(0, step).Where(i => isGood[i]).Select(i => ToFamily((
            Algebra.Add(first, Algebra.Multiply(period, Number.Of(i))), Algebra.Multiply(period, Number.Of(step)), k)))]);
        explain?.Invoke(Steps.SomeTurnsAreNotGood(symbol, solution, repeating.Select(condition => condition.ToString()).Distinct(), good));
        return good;
    }

    /// <summary>True for formulas like cos(k*pi), which has only the values 1 and -1.</summary>
    public static bool IsNeverZero(Formula formula) => IntegerIn(formula) is { } k && Univariate.SymbolsIn(formula).Count == 1
        && PeriodOf(formula, k) is { } period && period <= MaxTurns
        && Enumerable.Range(0, (int)period).All(i => Simplifier.IsZero(Simplifier.Substitute(formula, k.Name, Number.Of(i))) == false);

    // After how many values of k the formula repeats, or null if it does not
    private static BigInteger? PeriodOf(Formula formula, Symbol k)
    {
        switch (formula)
        {
            case FunctionCall { Name: "sin" or "cos" or "tan" } call when Univariate.Coefficients(Simplifier.Expand(call.Argument), k) is [_, var step]:
                return Algebra.Divide(step, Constant.Pi) is Number { Fraction: { } turns } ? 2 * turns.Denominator : null;
            case Symbol symbol when symbol.Equals(k):
                return null;
        }
        var period = BigInteger.One;
        foreach (var part in formula.Parts)
        {
            if (PeriodOf(part, k) is not { } own) return null;
            period = period / BigInteger.GreatestCommonDivisor(period, own) * own;
        }
        return period;
    }

    // pi/6 + 2*k*pi and 7*pi/6 + 2*k*pi are together pi/6 + k*pi
    private static List<Formula> MergeFamilies(List<Formula> solutions)
    {
        for (var i = 0; i < solutions.Count; i++)
        {
            for (var j = 0; j < solutions.Count; j++)
            {
                if (i == j || SplitFamily(solutions[i]) is not { } a) continue;
                if (SplitFamily(solutions[j]) is not { } b)
                {
                    if (solutions[j].HasSymbols || !IsWhole(solutions[j], a.First, a.Period)) continue;
                    solutions.RemoveAt(j);
                    return MergeFamilies(solutions);
                }
                if (IsWhole(b.Period, Number.Zero, a.Period) && IsWhole(b.First, a.First, a.Period))
                {
                    solutions.RemoveAt(j);
                    return MergeFamilies(solutions);
                }
                var half = Algebra.Multiply(Number.Half, a.Period);
                if (!a.Period.Equals(b.Period) || !IsWhole(b.First, a.First, half)) continue;

                // Start from the first solution that is not negative
                var first = a.First;
                if (Algebra.Divide(first, half) is Number { Fraction: { } position })
                {
                    first = Algebra.Subtract(first, Algebra.Multiply(Number.Of(Radicals.Floor(position)), half));
                }
                solutions[Math.Min(i, j)] = ToFamily((first, half, a.Integer));
                solutions.RemoveAt(Math.Max(i, j));
                return MergeFamilies(solutions);
            }
        }
        return solutions;

        // True if value - start is a whole number of steps
        static bool IsWhole(Formula value, Formula start, Formula step) =>
            Simplifier.ToOneFraction(Algebra.Divide(Algebra.Subtract(value, start), step)) is Number { Integer: not null };
    }

    // ---------- Intervals ----------

    // The solutions between two numbers, including them
    private static IEnumerable<Formula> InInterval(Formula solution, Formula from, Formula to)
    {
        if (IntegerIn(solution) is null)
        {
            if (solution.HasSymbols) throw new RuntimeException(Messages.CannotDecideInterval(solution.ToString()));
            return !solution.HasImaginaryUnit && !IsLess(solution, from) && !IsLess(to, solution) ? [solution] : [];
        }
        if (SplitFamily(solution) is not var (first, period, k) || first.HasSymbols)
        {
            throw new RuntimeException(Messages.CannotDecideInterval(solution.ToString()));
        }

        // first + k*period is between from and to
        var (low, high) = (Turns(from), Turns(to));
        if (low > high) (low, high) = (high, low);
        if (high - low > MaxListed) throw new RuntimeException(Messages.TooManySolutions(MaxListed));
        var solutions = new List<Formula>();
        for (var i = low - 1; i <= high + 1; i++)
        {
            var value = Simplifier.Substitute(solution, k.Name, Number.Of(i));
            if (!IsLess(value, from) && !IsLess(to, value)) solutions.Add(value);
        }
        return solutions;

        BigInteger Turns(Formula end) => Radicals.Floor(
            Evaluator.ToRational(Simplifier.Expand(Algebra.Divide(Algebra.Subtract(end, first), period))) ?? new Rational(0, 1));
    }

    private static bool IsLess(Formula a, Formula b) => Evaluator.Sign(Simplifier.Expand(Algebra.Subtract(a, b)), Evaluator.QuickBits) < 0;
}
