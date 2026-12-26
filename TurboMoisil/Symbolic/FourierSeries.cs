using TurboMoisil.Algorithms;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Symbolic;

/// <summary>
/// Fourier series: a0/2 + a1*cos(w*x) + b1*sin(w*x) + a2*cos(2*w*x) + ..., where w is 2*pi divided by the length of the interval.
/// The function can have several pieces, each with its own formula between two ends.
/// </summary>
internal sealed class FourierSeries
{
    private readonly IReadOnlyList<Formula> _pieces;
    private readonly IReadOnlyList<Formula> _ends;
    private readonly Symbol _symbol;
    private readonly Action<string>? _step;
    private readonly Formula _length;
    private readonly bool _isEven;
    private readonly bool _isOdd;

    /// <summary>There is one more end than pieces.</summary>
    public FourierSeries(IReadOnlyList<Formula> pieces, Symbol symbol, IReadOnlyList<Formula> ends, Action<string>? step)
    {
        if (pieces.Count == 0 || ends.Count != pieces.Count + 1) throw new RuntimeException(Messages.WrongEndCount(pieces.Count, ends.Count));
        for (var i = 0; i < ends.Count; i++)
        {
            if (ends[i].HasSymbols || ends[i].HasImaginaryUnit || ends[i].Contains(Constant.Infinity.Equals)) throw new RuntimeException(Messages.EndNotReal(ends[i].ToString()));
            if (i > 0 && Evaluator.Sign(Algebra.Subtract(ends[i], ends[i - 1])) is not 1)
            {
                throw new RuntimeException(Messages.EndsNotInOrder(ends[i - 1].ToString(), ends[i].ToString()));
            }
        }
        _pieces = pieces;
        _ends = ends;
        _symbol = symbol;
        _step = step;
        _length = Algebra.Subtract(ends[^1], ends[0]);
        (_isEven, _isOdd) = (HasSymmetry(isEven: true), HasSymmetry(isEven: false));
        if (_isEven || _isOdd) step?.Invoke(Steps.Symmetry(symbol, _isEven));
    }

    /// <summary>The first terms, up to cos(n*w*x) and sin(n*w*x).</summary>
    public Formula Sum(int count)
    {
        var first = Coefficient(Number.Zero, isCosine: true);
        _step?.Invoke(Steps.FourierCoefficient("a", Number.Zero, first));
        var terms = new List<Formula> { Algebra.Multiply(Number.Half, first) };
        for (var k = 1; k <= count; k++)
        {
            var number = Number.Of(k);
            var (a, b) = (Coefficient(number, isCosine: true), Coefficient(number, isCosine: false));
            if (!_isOdd) _step?.Invoke(Steps.FourierCoefficient("a", number, a));
            if (!_isEven) _step?.Invoke(Steps.FourierCoefficient("b", number, b));
            terms.Add(Algebra.Multiply(a, Functions.Apply("cos", Angle(number))));
            terms.Add(Algebra.Multiply(b, Functions.Apply("sin", Angle(number))));
        }
        return Algebra.Add([.. terms]);
    }

    /// <summary>The formulas of a0, ak and bk for k = 1, 2, 3, ..., and the values of k where they are not good.</summary>
    public (Formula First, Formula Cosine, Formula Sine, List<Condition> Conditions) General(Symbol index)
    {
        if (index.Equals(_symbol) || _pieces.Any(piece => Univariate.Depends(piece, index))) throw new RuntimeException(Messages.NeedsNewSymbol(index.Name));
        var first = Coefficient(Number.Zero, isCosine: true);
        _step?.Invoke(Steps.FourierCoefficient("a", Number.Zero, first));
        var k = new Symbol(index.Name, isInteger: true);
        var excluded = new SortedSet<int>();
        var a = _isOdd ? Number.Zero : GeneralCoefficient(k, isCosine: true, excluded);
        var b = _isEven ? Number.Zero : GeneralCoefficient(k, isCosine: false, excluded);
        _step?.Invoke(Steps.FourierCoefficient("a", k, a));
        _step?.Invoke(Steps.FourierCoefficient("b", k, b));

        // For sin(2*x), b2 is 1 and all others are 0, so the formula has a division by k - 2
        var conditions = new List<Condition>();
        foreach (var number in excluded.Select(value => Number.Of(value)))
        {
            conditions.Add(new Condition(Algebra.Subtract(k, number), Relation.NotZero));
            _step?.Invoke(Steps.OtherCoefficients(k, number, Coefficient(number, isCosine: true), Coefficient(number, isCosine: false)));
        }
        return (first, a, b, conditions);
    }

    private Formula Angle(Formula k) => Algebra.Divide(Algebra.Multiply(Number.Of(2), k, Constant.Pi, _symbol), _length);

    private Formula WithWave(Formula piece, Formula k, bool isCosine) => Algebra.Multiply(piece, Functions.Apply(isCosine ? "cos" : "sin", Angle(k)));

    private Formula Coefficient(Formula k, bool isCosine)
    {
        if (isCosine ? _isOdd : _isEven) return Number.Zero;
        var parts = _pieces.Select((piece, i) => DefiniteIntegral.Find(WithWave(piece, k, isCosine), _symbol, _ends[i], _ends[i + 1], null));
        var result = Simplifier.Simplify(Algebra.Divide(Algebra.Multiply(Number.Of(2), Algebra.Add([.. parts])), _length));

        // An approximate 0
        return result is Number { Value: double value } && Math.Abs(value) < 1e-13 ? Number.Zero : result;
    }

    private Formula GeneralCoefficient(Symbol k, bool isCosine, SortedSet<int> excluded)
    {
        var parts = new List<Formula>();
        for (var i = 0; i < _pieces.Count; i++)
        {
            var formula = Integrator.ProductsToSums(WithWave(_pieces[i], k, isCosine), _symbol);
            if (formula is Number { IsZero: true }) continue;
            if (Integrator.Integrate(formula, _symbol, null) is not { } antiderivative) throw new RuntimeException(Messages.NoAntiderivative(formula.ToString()));
            foreach (var condition in Condition.Of(formula).Concat(Condition.Of(antiderivative)))
            {
                if (Univariate.Depends(condition.Formula, _symbol)) throw new RuntimeException(Messages.NoGeneralCoefficient(formula.ToString()));
                if (condition.Relation == Relation.NotZero && Univariate.Depends(condition.Formula, k)) excluded.UnionWith(PositiveZeros(condition.Formula, k));
            }
            parts.Add(Algebra.Subtract(
                Simplifier.Substitute(antiderivative, _symbol.Name, _ends[i + 1]), Simplifier.Substitute(antiderivative, _symbol.Name, _ends[i])));
        }
        var result = Algebra.Divide(Algebra.Multiply(Number.Of(2), Algebra.Add([.. parts])), _length);
        return TakeOutSign(Rewriter.Map(Simplifier.Expand(result), call => WithoutHalfTurns(call, k)), k);
    }

    // (-1)**k goes in front when all the terms have it
    private static Formula TakeOutSign(Formula formula, Symbol k)
    {
        var sign = Algebra.Raise(Number.MinusOne, k);
        var terms = Algebra.TermsOf(Simplifier.Expand(formula));
        return !terms.All(term => Algebra.FactorsOf(term).Contains(sign)) ? WithFactorsBelow(Algebra.Add([.. terms])) : Algebra.Multiply(sign, WithFactorsBelow(Algebra.Add([.. terms.Select(term => Algebra.Divide(term, sign))])));
    }

    // Several pieces over one line can become very long, so the shortest form wins
    private static Formula WithFactorsBelow(Formula formula)
    {
        var simple = Simplifier.Simplify(formula);
        var (top, bottom) = Simplifier.ToFraction(simple);
        var factored = Algebra.Divide(Factor(top), Factor(bottom));
        var shortest = simple.PrintedLength < formula.PrintedLength ? simple : formula;
        return factored.PrintedLength <= shortest.PrintedLength + 2 ? factored : shortest;
    }

    // pi*(k**2 + 1), and not pi + pi*k**2
    private static Formula Factor(Formula formula)
    {
        if (formula is not Sum sum) return formula;
        var common = Algebra.FactorsOf(sum.Terms[0]).Where(factor => factor is not Number && sum.Terms.All(term => Algebra.FactorsOf(term).Contains(factor))).ToList();
        var rest = Algebra.Add([.. sum.Terms.Select(term => common.Aggregate(term, Algebra.Divide))]);
        return Algebra.Multiply([.. common, rest]);
    }

    private static IEnumerable<int> PositiveZeros(Formula formula, Symbol k)
    {
        try
        {
            var plain = new Symbol(k.Name);
            return Solver.Solve(Simplifier.Substitute(formula, k.Name, plain), [], plain, NumberSet.Real, null, null).Solutions
                .OfType<Number>().Where(number => number is { Integer: not null, Sign: > 0 }).Select(number => (int)number.Integer!.Value).ToList();
        }
        catch (RuntimeException)
        {
            throw new RuntimeException(Messages.NoGeneralCoefficient(formula.ToString()));
        }
    }

    // cos(k*pi + c) is (-1)**k * cos(c), and the same for sin
    private static Formula WithoutHalfTurns(FunctionCall call, Symbol k)
    {
        if (call.Name is not ("sin" or "cos")) return call;
        var turns = new Rational(0, 1);
        var rest = new List<Formula>();
        var halfTurn = Algebra.Multiply(k, Constant.Pi);
        foreach (var term in Algebra.TermsOf(Simplifier.Expand(call.Argument)))
        {
            if (Algebra.Divide(term, halfTurn) is Number { Fraction: { Denominator.IsOne: true } count }) turns += count;
            else rest.Add(term);
        }
        var value = Functions.Apply(call.Name, Algebra.Add([.. rest]));
        return turns.Numerator.IsEven ? value : Algebra.Multiply(Algebra.Raise(Number.MinusOne, k), value);
    }

    // f(-x) = f(x) on an interval like (-pi, pi). With several pieces, each one is compared with its mirror image.
    private bool HasSymmetry(bool isEven)
    {
        if (_ends.Where((t, i) => Simplifier.IsZero(Algebra.Add(t, _ends[^(i + 1)])) != true).Any())
        {
            return false;
        }
        for (var i = 0; i < _pieces.Count; i++)
        {
            try
            {
                var mirror = Simplifier.Substitute(_pieces[^(i + 1)], _symbol.Name, Algebra.Negate(_symbol));
                if (Simplifier.IsZero(isEven ? Algebra.Subtract(_pieces[i], mirror) : Algebra.Add(_pieces[i], mirror)) != true) return false;
            }
            catch (RuntimeException)
            {
                return false; // like ln(x), which has no value for -x
            }
        }
        return true;
    }
}
