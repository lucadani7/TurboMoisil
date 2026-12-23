using TurboMoisil.Algorithms;
using TurboMoisil.Runtime;

namespace TurboMoisil.Symbolic;

/// <summary>The rules of logarithms, in both directions. They hold when everything inside ln is positive.</summary>
internal static class Logarithms
{
    /// <summary>ln(x*y) becomes ln(x) + ln(y), and ln(x**2) becomes 2*ln(x).</summary>
    public static Formula Expand(Formula formula, Action<string>? step) => Rewriter.Map(formula, call =>
    {
        if (call.Name != "ln") return call;
        var result = Functions.SplitLn(call.Argument);
        if (!result.Equals(call)) step?.Invoke(Steps.Equality(call, result));
        return result;
    });

    /// <summary>ln(x) + ln(y) becomes ln(x*y), and 2*ln(x) becomes ln(x**2).</summary>
    public static Formula Combine(Formula formula, Action<string>? step)
    {
        switch (formula)
        {
            case Power power:
                return Algebra.Raise(Combine(power.Base, step), Combine(power.Exponent, step));
            case FunctionCall call:
                return Functions.Apply(call.Name, Combine(call.Argument, step));
            case Product product when !IsLogarithm(product):
                return Algebra.Multiply(product.Parts.Select(factor => Combine(factor, step)));
            case Number or Symbol or Constant:
                return formula;
        }

        var terms = Algebra.TermsOf(formula);
        var logarithms = terms.Where(IsLogarithm).ToList();
        if (logarithms.Count == 0) return Algebra.Add(terms.Select(term => Combine(term, step)));

        var inside = Simplifier.Simplify(Algebra.Multiply(logarithms.Select(term =>
        {
            var (coefficient, rest) = Algebra.SplitCoefficient(term);
            return Algebra.Raise(Combine(((FunctionCall)rest!).Argument, step), coefficient);
        })));
        var before = Algebra.Add(logarithms);
        var result = Functions.Ln(inside);
        if (!result.Equals(before)) step?.Invoke(Steps.Equality(before, result));
        return Algebra.Add([result, .. terms.Except(logarithms).Select(term => Combine(term, step))]);
    }

    // ln(x) or 3*ln(x)/2
    private static bool IsLogarithm(Formula term) =>
        Algebra.SplitCoefficient(term) is ({ Value: Rational }, FunctionCall { Name: "ln" });
}
