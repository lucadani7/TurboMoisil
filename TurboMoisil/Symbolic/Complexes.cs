namespace TurboMoisil.Symbolic;

/// <summary>The real and the imaginary part of a formula. Symbols are real.</summary>
internal static class Complexes
{
    /// <summary>a + b*i, or null if the imaginary unit is hidden inside a root or a function.</summary>
    public static (Formula Real, Formula Imaginary)? Split(Formula formula)
    {
        var (real, imaginary) = (new List<Formula>(), new List<Formula>());
        foreach (var term in Algebra.TermsOf(Simplifier.Expand(formula)))
        {
            if (!term.HasImaginaryUnit)
            {
                real.Add(term);
                continue;
            }
            var rest = Algebra.Divide(term, Constant.I);
            if (rest.HasImaginaryUnit) return null;
            imaginary.Add(rest);
        }
        return (Algebra.Add([.. real]), Algebra.Add([.. imaginary]));
    }

    /// <summary>
    /// Takes the imaginary unit out of functions: e**(a + b*i) is e**a*(cos(b) + sin(b)*i). The result is longer,
    /// so this is used only for comparing.
    /// </summary>
    public static Formula TakeOut(Formula formula)
    {
        if (!formula.HasImaginaryUnit) return formula;
        switch (formula)
        {
            case Sum sum:
                return Algebra.Add([.. sum.Terms.Select(TakeOut)]);
            case Product product:
                return Algebra.Multiply([.. product.Parts.Select(TakeOut)]);
            case Power { Base: Constant { Name: "e" } } power when Split(power.Exponent) is var (a, b):
                return Algebra.Multiply(Algebra.Raise(Constant.E, a),
                    Algebra.Add(Functions.Apply("cos", b), Algebra.Multiply(Functions.Apply("sin", b), Constant.I)));
            case Power { Exponent: Number { Integer: { } exponent } } power:
                var inside = TakeOut(power.Base);
                if (exponent.Sign > 0 || Split(inside) is not var (c, d)) return Algebra.Raise(inside, power.Exponent);

                // 1/(c + d*i) is (c - d*i)/(c**2 + d**2)
                var size = Algebra.Add(Algebra.Raise(c, Number.Of(2)), Algebra.Raise(d, Number.Of(2)));
                var inverse = Algebra.Divide(Algebra.Subtract(c, Algebra.Multiply(d, Constant.I)), size);
                return Algebra.Raise(inverse, Number.Of(-exponent));
            case FunctionCall { Name: "sin" or "cos" } call when Split(call.Argument) is var (a, b):
                // The cosine of b*i is (e**b + e**(-b))/2, and its sine is i*(e**b - e**(-b))/2
                var (plus, minus) = (Algebra.Raise(Constant.E, b), Algebra.Raise(Constant.E, Algebra.Negate(b)));
                var cosine = Algebra.Multiply(Number.Half, Algebra.Add(plus, minus));
                var sine = Algebra.Multiply(Number.Half, Constant.I, Algebra.Subtract(plus, minus));
                return call.Name == "sin"
                    ? Algebra.Add(Algebra.Multiply(Functions.Apply("sin", a), cosine), Algebra.Multiply(Functions.Apply("cos", a), sine))
                    : Algebra.Subtract(Algebra.Multiply(Functions.Apply("cos", a), cosine), Algebra.Multiply(Functions.Apply("sin", a), sine));
            default:
                return formula;
        }
    }
}
