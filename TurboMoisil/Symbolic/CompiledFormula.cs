using System.Numerics;

namespace TurboMoisil.Symbolic;

/// <summary>Turns a formula with more symbols into a fast function on doubles. It gives NaN where there is no real value.</summary>
internal static class CompiledFormula
{
    private const int MaxMultiplications = 64;

    /// <summary>The values are given in the order of the symbols, which must contain all those of the formula.</summary>
    public static Func<double[], double> Compile(Formula formula, IReadOnlyList<Symbol> symbols)
    {
        if (!formula.HasSymbols)
        {
            var constant = Quadrature.ConstantValue(formula);
            return _ => constant;
        }
        switch (formula)
        {
            case Symbol symbol:
                var place = symbols.TakeWhile(other => !other.Equals(symbol)).Count();
                return values => values[place];
            case Sum sum:
                var terms = sum.Terms.Select(term => Compile(term, symbols)).ToArray();
                return values => terms.Sum(term => term(values));
            case Product product:
                var factors = product.Parts.Select(factor => Compile(factor, symbols)).ToArray();
                return values => factors.Aggregate(1.0, (result, factor) => result * factor(values));
            case Power power:
                return CompilePower(power, symbols);
            case FunctionCall call:
                var (function, argument) = (Quadrature.FunctionNamed(call.Name), Compile(call.Argument, symbols));
                return values => function(argument(values));
            default:
                return _ => double.NaN;
        }
    }

    private static Func<double[], double> CompilePower(Power power, IReadOnlyList<Symbol> symbols)
    {
        var @base = Compile(power.Base, symbols);
        if (power.Exponent.Equals(Number.Half)) return values => Math.Sqrt(@base(values));

        // Multiplying gives the same digits on every computer
        if (power.Exponent is Number { Integer: { } integer } && BigInteger.Abs(integer) <= MaxMultiplications)
        {
            var count = (int)BigInteger.Abs(integer);
            return values =>
            {
                var (value, result) = (@base(values), 1.0);
                for (var i = 0; i < count; i++) result *= value;
                return integer.Sign < 0 ? 1 / result : result;
            };
        }
        var exponent = Compile(power.Exponent, symbols);
        return values => Math.Pow(@base(values), exponent(values));
    }
}
