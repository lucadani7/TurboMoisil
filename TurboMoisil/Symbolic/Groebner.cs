using System.Numerics;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Symbolic;

/// <summary>
/// Buchberger's algorithm. It changes a system of polynomials into another one with the same solutions, where
/// the first unknowns disappear one by one, like in Gauss's elimination.
/// </summary>
internal sealed class Groebner
{
    private const int MaxSteps = 60_000;
    private const int MaxBits = 6_000;

    // The terms from the largest to the smallest. The coefficients have no common factor, and the first one is positive.
    private sealed record Poly(List<(int[] Powers, BigInteger Coefficient)> Terms)
    {
        public int[] Lead => Terms[0].Powers;
        public bool IsConstant => Lead.All(power => power == 0);
    }

    private readonly List<Poly> _basis = [];
    private int _steps;

    /// <summary>The new system, or null if some equations are not polynomials with fractions as coefficients.</summary>
    public static List<Formula>? Find(IReadOnlyList<Formula> formulas, IReadOnlyList<Symbol> unknowns)
    {
        var polynomials = new List<Poly>();
        foreach (var formula in formulas)
        {
            if (FromFormula(formula, unknowns) is not { } polynomial) return null;
            if (polynomial.Terms.Count > 0) polynomials.Add(polynomial);
        }
        var groebner = new Groebner();
        groebner.Run(polynomials);
        return groebner._basis.ConvertAll(polynomial => ToFormula(polynomial, unknowns));
    }

    private static Poly? FromFormula(Formula formula, IReadOnlyList<Symbol> unknowns)
    {
        var terms = new List<(int[] Powers, Rational Coefficient)>();
        foreach (var term in Algebra.TermsOf(Simplifier.Expand(formula)))
        {
            var (powers, coefficient) = (new int[unknowns.Count], new Rational(1, 1));
            foreach (var factor in Algebra.FactorsOf(term))
            {
                var (@base, exponent) = Algebra.Split(factor);
                var place = unknowns.ToList().FindIndex(@base.Equals);
                if (place >= 0 && exponent is Number { Integer: { Sign: > 0 } power } && power < 1000) powers[place] += (int)power;
                else if (factor is Number number) coefficient *= number.Fraction ?? Rational.FromDouble((double)number.Value);
                else return null;
            }
            if (!coefficient.Numerator.IsZero) terms.Add((powers, coefficient));
        }
        var multiple = terms.Aggregate(BigInteger.One, (lcm, term) =>
            lcm / BigInteger.GreatestCommonDivisor(lcm, term.Coefficient.Denominator) * term.Coefficient.Denominator);
        var whole = terms.ConvertAll(term => (term.Powers, term.Coefficient.Numerator * (multiple / term.Coefficient.Denominator)));
        whole.Sort((a, b) => Compare(b.Powers, a.Powers));
        return Primitive(whole);
    }

    private static Formula ToFormula(Poly polynomial, IReadOnlyList<Symbol> unknowns) => Algebra.Add([.. polynomial.Terms.Select(term =>
        Algebra.Multiply([Number.Of(term.Coefficient), .. unknowns.Select((unknown, i) => Algebra.Raise(unknown, Number.Of(term.Powers[i])))]))]);

    // The first unknown matters most, so it is eliminated first
    private static int Compare(int[] a, int[] b)
    {
        for (var i = 0; i < a.Length; i++)
        {
            if (a[i] != b[i]) return a[i].CompareTo(b[i]);
        }
        return 0;
    }

    private static bool Divides(int[] a, int[] b) => a.Zip(b).All(pair => pair.First <= pair.Second);
    private static int[] Lcm(int[] a, int[] b) => [.. a.Zip(b, Math.Max)];

    private static Poly Primitive(List<(int[] Powers, BigInteger Coefficient)> terms)
    {
        if (terms.Count == 0) return new Poly(terms);
        var content = BigInteger.Zero;
        foreach (var (_, coefficient) in terms)
        {
            content = BigInteger.GreatestCommonDivisor(content, coefficient);
            if (content.IsOne) break;
        }
        if (terms[0].Coefficient.Sign < 0) content = -content;
        return content.IsOne ? new Poly(terms) : new Poly(terms.ConvertAll(term => (term.Powers, term.Coefficient / content)));
    }

    // p*a - q*b*x**shift, where both are in order
    private List<(int[] Powers, BigInteger Coefficient)> Combine(
        List<(int[] Powers, BigInteger Coefficient)> a, BigInteger p, List<(int[] Powers, BigInteger Coefficient)> b, BigInteger q, int[] shift)
    {
        if (++_steps > MaxSteps) throw new RuntimeException(Messages.SystemTooComplicated);
        var result = new List<(int[], BigInteger)>(a.Count + b.Count);
        var (i, j) = (0, 0);
        while (i < a.Count || j < b.Count)
        {
            int[]? moved = j < b.Count ? [.. b[j].Powers.Zip(shift, (x, y) => x + y)] : null;
            var order = moved is null ? 1 : i == a.Count ? -1 : Compare(a[i].Powers, moved);
            if (order > 0)
            {
                result.Add((a[i].Powers, a[i].Coefficient * p));
                i++;
                continue;
            }
            var coefficient = -b[j].Coefficient * q;
            if (order == 0) coefficient += a[i++].Coefficient * p;
            j++;
            if (!coefficient.IsZero) result.Add((moved!, coefficient));
        }
        if (result.Count > 0 && result[0].Item2.GetBitLength() > MaxBits) throw new RuntimeException(Messages.SystemTooComplicated);
        return result;
    }

    // Removes every term that can be divided by the first term of another polynomial
    private Poly Reduce(Poly polynomial, IReadOnlyList<Poly> others)
    {
        var terms = polynomial.Terms;
        for (var i = 0; i < terms.Count;)
        {
            var current = terms[i];
            if (others.FirstOrDefault(other => Divides(other.Lead, current.Powers)) is not { } divisor)
            {
                i++;
                continue;
            }
            var common = BigInteger.GreatestCommonDivisor(current.Coefficient, divisor.Terms[0].Coefficient);
            int[] shift = [.. current.Powers.Zip(divisor.Lead, (x, y) => x - y)];
            terms = Primitive(Combine(terms, divisor.Terms[0].Coefficient / common, divisor.Terms, current.Coefficient / common, shift)).Terms;
        }
        return Primitive(terms);
    }

    private void Run(List<Poly> polynomials)
    {
        var pairs = new List<(Poly A, Poly B, int[] Lcm)>();
        foreach (var polynomial in polynomials.OrderBy(polynomial => polynomial.Lead.Sum())) Include(Reduce(polynomial, _basis), pairs);
        while (pairs.Count > 0)
        {
            // Small pairs first, because they give the simplest polynomials
            var pair = pairs.MinBy(item => item.Lcm.Sum());
            pairs.Remove(pair);
            var (a, b, lcm) = pair;

            // Nothing new comes from first terms without common unknowns, or when a third polynomial already links the two
            if (lcm.Sum() == a.Lead.Sum() + b.Lead.Sum()) continue;
            if (_basis.Exists(c => c != a && c != b && Divides(c.Lead, lcm) && !IsWaiting(a, c) && !IsWaiting(b, c))) continue;
            var common = BigInteger.GreatestCommonDivisor(a.Terms[0].Coefficient, b.Terms[0].Coefficient);
            var left = a.Terms.ConvertAll(term => ((int[])[.. term.Powers.Zip(lcm.Zip(a.Lead, (x, y) => x - y), (x, y) => x + y)], term.Coefficient));
            var difference = Combine(left, b.Terms[0].Coefficient / common, b.Terms, a.Terms[0].Coefficient / common, [.. lcm.Zip(b.Lead, (x, y) => x - y)]);
            Include(Reduce(Primitive(difference), _basis), pairs);
        }

        // Only what is needed, in the simplest form
        for (var i = _basis.Count - 1; i >= 0; i--)
        {
            var current = _basis[i];
            if (_basis.Exists(other => other != current && Divides(other.Lead, current.Lead))) _basis.RemoveAt(i);
        }
        for (var i = 0; i < _basis.Count; i++)
        {
            var current = _basis[i];
            _basis[i] = Reduce(current, _basis.FindAll(other => other != current));
        }
        _basis.Sort((a, b) => Compare(a.Lead, b.Lead));
        return;

        bool IsWaiting(Poly first, Poly second) => pairs.Exists(pair => pair.A == first && pair.B == second || pair.A == second && pair.B == first);
    }

    private void Include(Poly polynomial, List<(Poly A, Poly B, int[] Lcm)> pairs)
    {
        if (polynomial.Terms.Count == 0) return;
        if (polynomial.IsConstant)
        {
            // 1 = 0, so there are no solutions
            _basis.Clear();
            pairs.Clear();
        }
        pairs.AddRange(_basis.Select(other => (other, polynomial, Lcm(other.Lead, polynomial.Lead))));
        _basis.Add(polynomial);
    }
}
