using TurboMoisil.Runtime;

namespace TurboMoisil.Symbolic;

/// <summary>The order in which terms and factors are written: x**2 + x*y + 3*x + 2, and 2*sqrt(3)*pi*x.</summary>
internal static class FormulaOrder
{
    public static readonly IComparer<Formula> Terms = Comparer<Formula>.Create(CompareTerms);
    public static readonly IComparer<Formula> Factors = Comparer<Formula>.Create(CompareFactors);

    private static int CompareTerms(Formula a, Formula b)
    {
        // Large powers first
        var byDegree = Degree(b).CompareTo(Degree(a));
        if (byDegree != 0) return byDegree;

        // Then the terms with symbols, the real constants and the imaginary ones
        var byGroup = Group(a).CompareTo(Group(b));
        if (byGroup != 0) return byGroup;

        var (left, right) = (FactorsOf(a), FactorsOf(b));
        for (var i = 0; i < left.Count && i < right.Count; i++)
        {
            var (baseA, exponentA) = Algebra.Split(left[i]);
            var (baseB, exponentB) = Algebra.Split(right[i]);
            var byBase = CompareBases(baseA, baseB);
            if (byBase != 0) return byBase;
            var byExponent = ExponentValue(exponentB).CompareTo(ExponentValue(exponentA));
            if (byExponent != 0) return byExponent;
        }
        var byCount = left.Count.CompareTo(right.Count);
        if (byCount != 0) return byCount;

        // The coefficient must not matter, so that 2*x and -x have the same place
        return string.CompareOrdinal(KeyWithoutNumber(a), KeyWithoutNumber(b));
    }

    private static string KeyWithoutNumber(Formula term) => Algebra.SplitCoefficient(term).Factor?.Key ?? "";

    private static int CompareFactors(Formula a, Formula b)
    {
        // Functions and powers like e**x come last: x*e**x
        var byGroup = IsFunction(a).CompareTo(IsFunction(b));
        if (byGroup != 0) return byGroup;
        var byBase = CompareBases(Algebra.Split(a).Base, Algebra.Split(b).Base);
        return byBase != 0 ? byBase : string.CompareOrdinal(a.Key, b.Key);
    }

    private static bool IsFunction(Formula factor) =>
        factor.HasSymbols && (Algebra.Split(factor).Exponent.HasSymbols || Algebra.Split(factor).Base is FunctionCall or UnknownFunction);

    private static int CompareBases(Formula a, Formula b)
    {
        var byRank = Rank(a).CompareTo(Rank(b));
        if (byRank != 0) return byRank;
        // y'' comes before y' and y
        if (a is UnknownFunction first && b is UnknownFunction second && first.Name == second.Name && first.Order != second.Order) return second.Order.CompareTo(first.Order);
        return a is Number x && b is Number y ? Values.Compare(x.Value, y.Value) : string.CompareOrdinal(a.Key, b.Key);
    }

    private static int Rank(Formula formula) => formula switch
    {
        Number => 0,
        Constant { Name: "pi" } => 1,
        Constant { Name: "e" } => 2,
        Constant => 3,
        Symbol => 5,
        _ => formula.HasSymbols ? 6 : 4
    };

    private static int Group(Formula term)
    {
        if (term.HasSymbols) return 0;
        return term.HasImaginaryUnit ? 2 : 1;
    }

    // The factors with symbols decide first, so x*sqrt(2) stays next to x
    private static List<Formula> FactorsOf(Formula term) => term switch
    {
        Number => [],
        Product product => [.. product.Factors.OrderBy(factor => !factor.HasSymbols)],
        _ => [term]
    };

    // For e**(2*x) it is 2
    private static Rational ExponentValue(Formula exponent) =>
        Algebra.SplitCoefficient(exponent).Coefficient.Fraction ?? new Rational(0, 1);

    private static Rational Degree(Formula formula)
    {
        var zero = new Rational(0, 1);
        switch (formula)
        {
            case Symbol: return new Rational(1, 1);
            case Power { Exponent: Number { Fraction: { } exponent } } power: return Degree(power.Base) * exponent;
            case Product product: return product.Factors.Aggregate(zero, (sum, factor) => sum + Degree(factor));
            case Sum sum: return sum.Terms.Select(Degree).Max();
            default: return zero;
        }
    }
}
