using System.Numerics;
using TurboMoisil.Runtime;

namespace TurboMoisil.Symbolic;

/// <summary>
/// A polynomial with one or more variables and fractions as coefficients. Anything that is not a sum,
/// a product or a power, like pi or sqrt(x + 1), counts as a variable too.
/// </summary>
internal sealed class Polynomial
{
    // Exponents of the variables, compared like words, so the first variable matters most
    private static readonly IComparer<int[]> ByExponents = Comparer<int[]>.Create((a, b) => a.AsSpan().SequenceCompareTo(b));

    // Euclid's algorithm gives up when the remainders grow too much
    private const int MaxRemainderTerms = 300;

    private readonly SortedDictionary<int[], Rational> _terms = new(ByExponents);

    public bool IsZero => _terms.Count == 0;
    public bool IsNumber => _terms.Count == 0 || _terms.Count == 1 && _terms.First().Key.All(exponent => exponent == 0);
    public int TermCount => _terms.Count;

    /// <summary>Reads an expanded formula. New variables are added to the list. Returns null if it is not a polynomial.</summary>
    public static Polynomial? From(Formula formula, List<Formula> variables)
    {
        var terms = new List<(Rational Coefficient, Dictionary<int, int> Exponents)>();
        foreach (var term in Algebra.TermsOf(formula))
        {
            var (coefficient, rest) = Algebra.SplitCoefficient(term);
            if (coefficient.Fraction is not { } fraction) return null;
            var exponents = new Dictionary<int, int>();
            IEnumerable<Formula> factors = rest switch
            {
                null => [],
                Product product => product.Factors,
                _ => [rest]
            };
            if (factors.Any(factor => !AddFactor(factor, variables, exponents)))
            {
                return null;
            }
            terms.Add((fraction, exponents));
        }

        var result = new Polynomial();
        foreach (var (coefficient, exponents) in terms)
        {
            result.AddTerm([.. Enumerable.Range(0, variables.Count).Select(i => exponents.GetValueOrDefault(i))], coefficient);
        }
        return result;
    }

    // x**(5/2) is x**2 * x**(1/2), where x**(1/2) is another variable
    private static bool AddFactor(Formula factor, List<Formula> variables, Dictionary<int, int> exponents)
    {
        var (@base, exponent) = Algebra.Split(factor);
        if (exponent is not Number { Fraction: { } power })
        {
            (@base, power) = (factor, new Rational(1, 1));
        }
        if (power.Numerator.Sign < 0 || power.Numerator / power.Denominator > int.MaxValue / 2) return false;
        var whole = (int)Radicals.Floor(power);
        var rest = power - new Rational(whole, 1);
        if (whole > 0) Count(@base, whole);
        if (!rest.Numerator.IsZero) Count(Algebra.Raise(@base, new Number(rest)), 1);
        return true;

        void Count(Formula variable, int times)
        {
            var index = variables.IndexOf(variable);
            if (index < 0)
            {
                index = variables.Count;
                variables.Add(variable);
            }
            exponents[index] = exponents.GetValueOrDefault(index) + times;
        }
    }

    /// <summary>Makes room for variables that were added after this polynomial was read.</summary>
    public Polynomial WithVariables(int count)
    {
        var result = new Polynomial();
        foreach (var (exponents, coefficient) in _terms)
        {
            var longer = new int[count];
            exponents.CopyTo(longer, 0);
            result.AddTerm(longer, coefficient);
        }
        return result;
    }

    public Formula ToFormula(IReadOnlyList<Formula> variables) => Algebra.Add(_terms.Select(term => Algebra.Multiply(
        [new Number(term.Value), .. term.Key.Select((exponent, i) => Algebra.Raise(variables[i], Number.Of(exponent)))])));

    private void AddTerm(int[] exponents, Rational coefficient)
    {
        var sum = _terms.TryGetValue(exponents, out var known) ? known + coefficient : coefficient;
        if (sum.Numerator.IsZero) _terms.Remove(exponents);
        else _terms[exponents] = sum;
    }

    // Adds factor * x**shift * other
    private void AddMultiple(Polynomial other, int[] shift, Rational factor)
    {
        foreach (var (exponents, coefficient) in other._terms)
        {
            AddTerm([.. exponents.Zip(shift, (a, b) => a + b)], coefficient * factor);
        }
    }

    private Polynomial Times(Polynomial other)
    {
        var result = new Polynomial();
        foreach (var (exponents, coefficient) in _terms) result.AddMultiple(other, exponents, coefficient);
        return result;
    }

    /// <summary>The quotient, or null if the division leaves a remainder.</summary>
    public Polynomial? DivideExactly(Polynomial divisor)
    {
        var quotient = new Polynomial();
        var rest = new Polynomial();
        foreach (var (exponents, coefficient) in _terms) rest.AddTerm(exponents, coefficient);
        var leading = divisor._terms.Last();
        while (!rest.IsZero)
        {
            var current = rest._terms.Last();
            int[] shift = [.. current.Key.Zip(leading.Key, (a, b) => a - b)];
            if (shift.Any(exponent => exponent < 0)) return null;
            var factor = current.Value / leading.Value;
            quotient.AddTerm(shift, factor);
            rest.AddMultiple(divisor, shift, -factor);
        }
        return quotient;
    }

    // ---------- Greatest common divisor ----------

    /// <summary>
    /// The greatest common divisor, up to a number, or null if it is too hard to find. Neither polynomial can be 0.
    /// </summary>
    public static Polynomial? Gcd(Polynomial a, Polynomial b)
    {
        var variable = Math.Min(a.FirstVariable(), b.FirstVariable());
        if (variable == int.MaxValue) return One(a);

        // Euclid's algorithm in one variable. The coefficients are polynomials in the others,
        // so their common divisor is taken out separately.
        if (a.Content(variable) is not { } contentA || b.Content(variable) is not { } contentB) return null;
        if (Gcd(contentA, contentB) is not { } content) return null;
        var (x, y) = (a.DivideExactly(contentA)!, b.DivideExactly(contentB)!);
        if (x.Degree(variable) < y.Degree(variable)) (x, y) = (y, x);

        // Numbers in place of the other variables give a quick answer in the most common cases
        var expected = ExpectedDegree(x, y, variable);
        if (expected == 0) return content;
        if (expected == y.Degree(variable) && x.DivideExactly(y) is not null) return y.Times(content);

        while (!y.IsZero)
        {
            if (x.Remainder(y, variable) is not { } remainder) return null;
            if (!remainder.IsZero)
            {
                if (remainder.Content(variable) is not { } common) return null;
                remainder = remainder.DivideExactly(common)!.WithSmallNumbers();
            }
            (x, y) = (y, remainder);
        }
        return x.Times(content);
    }

    // The common divisor cannot have a larger degree than this
    private static int ExpectedDegree(Polynomial a, Polynomial b, int variable)
    {
        var (x, y) = (a.WithNumbers(variable), b.WithNumbers(variable));
        var isReliable = !x.IsZero && !y.IsZero
            && x.Degree(variable) == a.Degree(variable) && y.Degree(variable) == b.Degree(variable);
        if (!isReliable) return b.Degree(variable);
        while (!y.IsZero)
        {
            var remainder = x.Remainder(y, variable)!; // one variable, so it cannot grow
            (x, y) = (y, remainder.IsZero ? remainder : remainder.WithSmallNumbers());
        }
        return x.Degree(variable);
    }

    // Replaces all variables except one with different numbers
    private Polynomial WithNumbers(int variable)
    {
        var result = new Polynomial();
        foreach (var (exponents, coefficient) in _terms)
        {
            var value = coefficient;
            for (var i = 0; i < exponents.Length; i++)
            {
                if (i != variable) value *= new Rational(3 * i + 7, 1).Power(exponents[i]);
            }
            var only = new int[exponents.Length];
            only[variable] = exponents[variable];
            result.AddTerm(only, value);
        }
        return result;
    }

    private static Polynomial One(Polynomial like)
    {
        var one = new Polynomial();
        one.AddTerm(new int[like._terms.First().Key.Length], new Rational(1, 1));
        return one;
    }

    private int FirstVariable() => _terms.Keys
        .Select(exponents => Array.FindIndex(exponents, exponent => exponent > 0))
        .Where(index => index >= 0).DefaultIfEmpty(int.MaxValue).Min();

    private int Degree(int variable) => _terms.Keys.Max(exponents => exponents[variable]);

    // The coefficient of variable**degree, as a polynomial in the other variables
    private Polynomial Coefficient(int variable, int degree)
    {
        var result = new Polynomial();
        foreach (var (exponents, coefficient) in _terms)
        {
            if (exponents[variable] != degree) continue;
            var others = (int[])exponents.Clone();
            others[variable] = 0;
            result.AddTerm(others, coefficient);
        }
        return result;
    }

    private Polynomial? Content(int variable)
    {
        Polynomial? content = null;
        foreach (var degree in _terms.Keys.Select(exponents => exponents[variable]).Distinct())
        {
            var coefficient = Coefficient(variable, degree);
            content = content is null ? coefficient : Gcd(content, coefficient);
            if (content is null) return null;
            if (content.IsNumber) break;
        }
        return content!.IsNumber ? One(content) : content;
    }

    // Multiplies by the leading coefficient of the divisor at each step, so that no fractions appear
    private Polynomial? Remainder(Polynomial divisor, int variable)
    {
        var rest = this;
        var degree = divisor.Degree(variable);
        var leading = divisor.Coefficient(variable, degree);
        while (!rest.IsZero && rest.Degree(variable) >= degree)
        {
            var top = rest.Degree(variable);
            var shift = new int[divisor._terms.First().Key.Length];
            shift[variable] = top - degree;
            var next = rest.Times(leading);
            var part = rest.Coefficient(variable, top).Times(divisor);
            next.AddMultiple(part, shift, new Rational(-1, 1));
            if (next.TermCount > MaxRemainderTerms) return null;
            rest = next;
        }
        return rest;
    }

    // Keeps the coefficients from growing during Euclid's algorithm
    private Polynomial WithSmallNumbers()
    {
        var numerator = _terms.Values.Aggregate(BigInteger.Zero, (gcd, r) => BigInteger.GreatestCommonDivisor(gcd, r.Numerator));
        var denominator = _terms.Values.Aggregate(BigInteger.One,
            (lcm, r) => lcm / BigInteger.GreatestCommonDivisor(lcm, r.Denominator) * r.Denominator);
        var result = new Polynomial();
        result.AddMultiple(this, new int[_terms.First().Key.Length], new Rational(denominator, numerator));
        return result;
    }
}
