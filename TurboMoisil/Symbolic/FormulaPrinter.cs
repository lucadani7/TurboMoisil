using System.Numerics;
using System.Text;
using TurboMoisil.Runtime;

namespace TurboMoisil.Symbolic;

/// <summary>
/// Writes formulas the way they are written on paper: (x + 1) / (2 * x), sqrt(6), x ** 3 / 3.
/// A fraction like 1/2 is a single number, so it has no spaces.
/// </summary>
internal static class FormulaPrinter
{
    public static string Print(Formula formula) => formula switch
    {
        Number number => Values.FormatInFormula(number.Value),
        Symbol symbol => symbol.Name,
        Constant constant => constant.Name,
        FunctionCall call => $"{call.Name}({Print(call.Argument)})",
        UnknownFunction { Order: <= 3 } function => $"{function.Name}{new string('\'', function.Order)}({Print(function.Argument)})",
        UnknownFunction function => $"diff({function.Name}({Print(function.Argument)}), {Print(function.Argument)}, {function.Order})",
        Sum sum => PrintSum(sum),
        _ => PrintProduct(formula)
    };

    /// <summary>
    /// How long a formula looks, to choose the simplest of more forms. The spaces around * / ** do not count,
    /// so a product is not longer than a sum with as many parts.
    /// </summary>
    public static int LengthOf(Formula formula)
    {
        var text = Print(formula);
        return text.Length - 2 * (text.Split(" * ").Length + text.Split(" ** ").Length + text.Split(" / ").Length - 3);
    }

    private static string PrintSum(Sum sum)
    {
        var text = new StringBuilder();
        // pi/2 + 2*k*pi: the part that repeats comes last, but k**2 - 1 stays as it is
        foreach (var term in sum.Terms.OrderBy(term => Algebra.FactorsOf(term).Any(IsInteger)))
        {
            var printed = Print(term);
            if (text.Length == 0) text.Append(printed);
            else if (printed[0] == '-') text.Append(" - ").Append(printed.AsSpan(1));
            else text.Append(" + ").Append(printed);
        }
        return text.ToString();
    }

    // Negative powers go below the line, and roots of numbers are put together
    private static string PrintProduct(Formula formula)
    {
        var (coefficient, factors) = formula is Product product
            ? (product.Coefficient, product.Factors)
            : (Number.One, [formula]);

        // (-b - sqrt(d))/(2*a), and not -(b + sqrt(d))/(2*a)
        if (coefficient.Sign < 0 && factors.Count(factor => factor is Sum) == 1 && factors.First(factor => factor is Sum) is Sum sum && HasRoot(sum))
        {
            coefficient = (Number)Algebra.Negate(coefficient);
            factors = [.. factors.Select(factor => ReferenceEquals(factor, sum) ? Algebra.Negate(sum) : factor)];
        }
        var above = new List<string>();
        var below = new List<string>();

        if (coefficient.Fraction is { } fraction)
        {
            var numerator = BigInteger.Abs(fraction.Numerator);
            if (!numerator.IsOne) above.Add($"{numerator}");
            if (!fraction.Denominator.IsOne) below.Add($"{fraction.Denominator}");
        }
        else
        {
            above.Add(Values.Format(Math.Abs((double)coefficient.Value)));
        }

        above.AddRange(PrintRoots(factors.Where(IsRootOfNumber).Cast<Power>()));
        // 2*k*pi, and not 2*pi*k
        foreach (var factor in factors.Where(factor => !IsRootOfNumber(factor)).OrderBy(factor => !IsInteger(factor)))
        {
            var (@base, exponent) = Algebra.Split(factor);
            if (exponent is Number { Sign: < 0 }) below.Add(PrintPower(@base, Algebra.Negate(exponent)));
            else above.Add(PrintPower(@base, exponent));
        }

        var sign = coefficient.Sign < 0 ? "-" : "";
        var top = above.Count == 0 ? "1" : string.Join(" * ", above);
        return below.Count switch
        {
            0 => $"{sign}{top}",
            1 => $"{sign}{top} / {below[0]}",
            _ => $"{sign}{top} / ({string.Join(" * ", below)})"
        };
    }

    private static bool IsInteger(Formula formula) => formula is Symbol { IsInteger: true };

    private static bool HasRoot(Sum sum) => sum.HasSymbols && sum.Terms.Any(term => Algebra.FactorsOf(term)
        .Any(factor => factor is Power { Exponent: Number { Fraction.Denominator.IsOne: false } }));

    private static bool IsRootOfNumber(Formula factor) =>
        factor is Power { Base: Number { Value: Rational }, Exponent: Number { Value: Rational, Sign: > 0 } };

    // 2**(1/2) * 3**(1/2) is sqrt(6)
    private static IEnumerable<string> PrintRoots(IEnumerable<Power> roots)
    {
        foreach (var group in roots.GroupBy(root => ((Number)root.Exponent).Fraction!.Value.Denominator).OrderBy(group => group.Key))
        {
            var same = group.ToList();
            if (same.Count == 1)
            {
                yield return PrintPower(same[0].Base, same[0].Exponent);
                continue;
            }
            var inside = same.Aggregate(BigInteger.One, (result, root) => result * BigInteger.Pow(
                ((Number)root.Base).Integer!.Value, (int)((Number)root.Exponent).Fraction!.Value.Numerator));
            yield return PrintPower(Number.Of(inside), new Number(new Rational(1, group.Key)));
        }
    }

    private static string PrintPower(Formula @base, Formula exponent)
    {
        if (exponent is Number { IsOne: true }) return @base is Sum ? $"({Print(@base)})" : Print(@base);
        return exponent.Equals(Number.Half) ? $"sqrt({Print(@base)})" : $"{InPower(@base)} ** {InPower(exponent)}";
    }

    // Only names and positive numbers that are not fractions need no parentheses
    private static string InPower(Formula formula)
    {
        var text = Print(formula);
        return text.All(c => char.IsLetterOrDigit(c) || c == '.') || formula is Symbol or FunctionCall or UnknownFunction ? text : $"({text})";
    }
}
