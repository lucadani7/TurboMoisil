using System.Numerics;
using TurboMoisil.Algorithms;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Symbolic;

/// <summary>Formulas seen as polynomials in one symbol. The list of coefficients starts with the constant.</summary>
internal static class Univariate
{
    private const int MaxDegree = 1000;

    /// <summary>The coefficients of an expanded formula, or null if it is not a polynomial in this symbol.</summary>
    public static List<Formula>? Coefficients(Formula formula, Symbol symbol)
    {
        var terms = new Dictionary<int, List<Formula>>();
        foreach (var term in Algebra.TermsOf(formula))
        {
            var others = new List<Formula>();
            var degree = 0;
            foreach (var factor in Algebra.FactorsOf(term))
            {
                var (@base, exponent) = Algebra.Split(factor);
                if (@base.Equals(symbol) && exponent is Number { Integer: { Sign: > 0 } power } && power <= MaxDegree) degree += (int)power;
                else if (Depends(factor, symbol)) return null;
                else others.Add(factor);
            }
            if (!terms.TryGetValue(degree, out var known)) terms[degree] = known = [];
            known.Add(Algebra.Multiply(others));
        }
        var result = Enumerable.Range(0, terms.Keys.Max() + 1)
            .Select(degree => terms.TryGetValue(degree, out var known) ? Algebra.Add(known) : Number.Zero).ToList();
        while (result.Count > 1 && result[^1] is Number { IsZero: true }) result.RemoveAt(result.Count - 1);
        return result;
    }

    /// <summary>The coefficients, for functions that work only on polynomials.</summary>
    public static List<Formula> Require(Formula formula, Symbol symbol) =>
        Coefficients(Simplifier.Expand(formula), symbol)
        ?? throw new RuntimeException(Messages.NotPolynomial(formula.ToString(), symbol.Name));

    public static bool Depends(Formula formula, Symbol symbol) => formula.Contains(part => part.Equals(symbol));

    public static Formula ToFormula(IEnumerable<Formula> coefficients, Formula symbol) => Algebra.Add([.. coefficients.Select(
        (coefficient, degree) => Algebra.Multiply(coefficient, Algebra.Raise(symbol, Number.Of(degree))))]);

    public static Formula ToFormula(BigInteger[] coefficients, Formula symbol) => ToFormula(coefficients.Select(Number.Of), symbol);

    /// <summary>The coefficients as fractions, or null if some are not.</summary>
    public static List<Rational>? Fractions(IReadOnlyList<Formula> coefficients) =>
        coefficients.All(coefficient => coefficient is Number { Fraction: not null })
            ? [.. coefficients.Select(coefficient => ((Number)coefficient).Fraction!.Value)]
            : null;

    /// <summary>
    /// Horner's scheme for the division by x - value. The coefficients start with the largest power,
    /// and the last result is the remainder.
    /// </summary>
    public static List<Formula> Horner(IReadOnlyList<Formula> coefficients, Formula value, Action<string>? step)
    {
        var row = new List<Formula>();
        foreach (var coefficient in coefficients)
        {
            row.Add(row.Count == 0
                ? coefficient
                : Simplifier.Expand(Algebra.Add(Algebra.Multiply(row[^1], value), coefficient)));
        }
        if (step is null) return row;
        foreach (var line in Steps.HornerTable(coefficients, value, row)) step(line);
        return row;
    }

    /// <summary>Divides two polynomials: a = quotient * b + rest.</summary>
    public static (Formula Quotient, Formula Remainder) Divide(Formula a, Formula b, Symbol symbol, Action<string>? step)
    {
        var (rest, divisor) = (Require(a, symbol), Require(b, symbol));
        if (divisor is [Number { IsZero: true }]) throw new RuntimeException(Messages.DivisionByZero);
        var quotient = new List<Formula>();
        while (rest.Count >= divisor.Count && rest is not [Number { IsZero: true }])
        {
            var factor = Simplifier.Simplify(Algebra.Divide(rest[^1], divisor[^1]));
            var shift = rest.Count - divisor.Count;
            var term = Algebra.Multiply(factor, Algebra.Raise(symbol, Number.Of(shift)));
            quotient.Add(term);

            // The largest power disappears
            rest = [.. rest.Take(rest.Count - 1).Select((coefficient, i) => i < shift
                ? coefficient
                : Simplifier.Simplify(Simplifier.Expand(Algebra.Subtract(coefficient, Algebra.Multiply(factor, divisor[i - shift])))))];
            while (rest.Count > 0 && rest[^1] is Number { IsZero: true }) rest.RemoveAt(rest.Count - 1);
            if (rest.Count == 0) rest.Add(Number.Zero);
            step?.Invoke(Steps.LongDivision(term, ToFormula(rest, symbol)));
        }
        return (Algebra.Add(quotient), ToFormula(rest, symbol));
    }

    // ---------- Factors ----------

    /// <summary>Writes a polynomial as a product: x**2 - 1 is (x - 1)*(x + 1). Fractions are done above and below the line.</summary>
    public static Formula Factor(Formula formula)
    {
        var (numerator, denominator) = Simplifier.ToFraction(formula);
        return Algebra.Divide(FactorExpanded(numerator), FactorExpanded(denominator));
    }

    private static Formula FactorExpanded(Formula formula)
    {
        if (formula is not Sum sum) return formula;

        // 6*x**2*y + 3*x*y is 3*x*y * (2*x + 1)
        var (content, primitive) = Algebra.TakeContent(sum);
        var common = CommonPowers(primitive);
        var rest = Simplifier.Expand(Algebra.Divide(primitive, common));
        if (rest is not Sum other) return formula;

        var symbols = SymbolsIn(other);
        var factors = symbols switch
        {
            [var only] => Split(other, only),
            [var x, var y] => SplitHomogeneous(other, x, y),
            _ => null
        };
        return Algebra.Multiply([content, common, .. factors ?? [other]]);
    }

    public static List<Symbol> SymbolsIn(Formula formula)
    {
        var symbols = new List<Symbol>();
        formula.Contains(part =>
        {
            if (part is Symbol symbol && !symbols.Contains(symbol)) symbols.Add(symbol);
            return false;
        });
        return [.. symbols.OrderBy(symbol => symbol.Name, StringComparer.Ordinal)];
    }

    // The smallest power of each symbol that appears in all terms
    private static Formula CommonPowers(Sum sum) => Algebra.Multiply(SymbolsIn(sum).Select(symbol =>
    {
        var smallest = sum.Terms.Select(term => Algebra.FactorsOf(term).Select(Algebra.Split)
            .Where(factor => factor.Base.Equals(symbol)).Select(factor => (factor.Exponent as Number)?.Integer ?? 0).DefaultIfEmpty(0).First()).Min();
        return smallest.Sign > 0 ? Algebra.Raise(symbol, Number.Of(smallest)) : Number.One;
    }));

    private static List<Formula>? Split(Formula formula, Symbol symbol)
    {
        if (Coefficients(formula, symbol) is not { } coefficients || Fractions(coefficients) is not { } fractions) return null;
        return [.. Factorizer.Factorize(IntegerPolynomial.FromFractions(fractions))
            .Select(item => Algebra.Raise(ToFormula(item.Factor, symbol), Number.Of(item.Times)))];
    }

    // x**3 - y**3 is found from x**3 - 1, because all terms have the same degree
    private static List<Formula>? SplitHomogeneous(Sum sum, Symbol x, Symbol y)
    {
        if (Coefficients(sum, x) is not { } inX || Coefficients(sum, y) is null) return null;
        var degree = inX.Count - 1;
        for (var i = 0; i <= degree; i++)
        {
            var isRightPower = inX[i] is Number { IsZero: true }
                || Algebra.Divide(inX[i], Algebra.Raise(y, Number.Of(degree - i))) is Number;
            if (!isRightPower) return null;
        }
        var fractions = Fractions([.. inX.Select(coefficient => Simplifier.Substitute(coefficient, y.Name, Number.One))]);
        if (fractions is null) return null;
        return [.. Factorizer.Factorize(IntegerPolynomial.FromFractions(fractions)).Select(item => Algebra.Raise(
            Algebra.Add([.. item.Factor.Select((coefficient, i) => Algebra.Multiply(Number.Of(coefficient),
                Algebra.Raise(x, Number.Of(i)), Algebra.Raise(y, Number.Of(item.Factor.Length - 1 - i))))]), Number.Of(item.Times)))];
    }
}
