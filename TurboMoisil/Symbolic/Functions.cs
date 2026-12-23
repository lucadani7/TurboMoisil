using System.Numerics;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Symbolic;

/// <summary>Builds ln, sin, cos and tan, and finds their exact values: sin(pi/6) is 1/2, and ln(8) is 3*ln(2).</summary>
public static class Functions
{
    public static Formula Apply(string name, Formula argument)
    {
        if (argument is Number { Value: double value }) return new Number(Arithmetic.Function(name, value));
        return name switch
        {
            "ln" => Ln(argument),
            "sin" => Sin(argument),
            "cos" => Cos(argument),
            "tan" => Tan(argument),
            _ => throw new ArgumentException($"Unknown function {name}")
        };
    }

    // ---------- Logarithm ----------

    /// <summary>The natural logarithm, only for positive numbers.</summary>
    public static Formula Ln(Formula argument)
    {
        if (!argument.HasSymbols && !(Evaluator.Sign(argument) > 0))
        {
            throw new RuntimeException(Messages.LogNeedsPositive(argument.ToString()));
        }
        switch (argument)
        {
            case Number { Fraction: { } number }:
                return LnOfNumber(number);
            case Constant { Name: "e" }:
                return Number.One;
            // ln(x**2) stays, because x may be negative there
            case Power power when Algebra.IsPositive(power.Base) || IsRoot(power.Exponent):
                return Algebra.Multiply(power.Exponent, Ln(power.Base));
            default:
                return new FunctionCall("ln", argument);
        }
    }

    private static bool IsRoot(Formula exponent) => exponent is Number { Fraction.Denominator.IsOne: false };

    // Powers come out: ln(8) is 3*ln(2), and ln(1/2) is -ln(2)
    private static Formula LnOfNumber(Rational number)
    {
        var powers = Radicals.PrimePowers(number).ToList();
        if (powers.Count == 0) return Number.Zero;
        var count = powers.Aggregate(BigInteger.Zero, (gcd, power) => BigInteger.GreatestCommonDivisor(gcd, power.Count));
        if (number.Numerator.IsOne) count = -count;
        var root = powers.Aggregate(new Rational(1, 1),
            (result, power) => result * new Rational(power.Prime, 1).Power((int)(power.Count / count)));
        return Algebra.Multiply(Number.Of(count), new FunctionCall("ln", new Number(root)));
    }

    /// <summary>Works out ln of products and powers: ln(x**2*y) becomes 2*ln(x) + ln(y), when x and y are positive.</summary>
    public static Formula SplitLn(Formula argument)
    {
        switch (argument)
        {
            case Product { Coefficient.Sign: < 0 } product:
                // ln(-2*x*y) is ln(2) + ln(-x*y): there is no way to know whether x or y is negative
                var positive = Algebra.Negate(product.Coefficient);
                return Algebra.Add(SplitLn(positive), Ln(Algebra.Divide(product, positive)));
            case Product product:
                return Algebra.Add(product.Parts.Select(SplitLn));
            case Power power:
                return Algebra.Multiply(power.Exponent, SplitLn(power.Base));
            case Number { Fraction: { Numerator.Sign: > 0 } number }:
                return Algebra.Add(Radicals.PrimePowers(number)
                    .Select(power => Algebra.Multiply(Number.Of(power.Count), Ln(Number.Of(power.Prime)))));
            case Sum sum:
                // ln(2*x + 2) is ln(2) + ln(x + 1)
                var content = Algebra.TakeContent(sum).Content;
                if (content.Sign < 0) content = (Number)Algebra.Negate(content);
                return Algebra.Add(SplitLn(content), Ln(Algebra.Divide(sum, content)));
            default:
                return Ln(argument);
        }
    }

    // ---------- Trigonometry ----------

    private static Formula Sin(Formula argument)
    {
        var (turns, rest) = SplitPi(argument);
        if (rest is null) return SinOfPi(turns);
        if (turns.Denominator > 2) return Odd("sin", argument);
        return Quarters(turns) switch
        {
            0 => Odd("sin", rest),
            1 => Even("cos", rest),
            2 => Algebra.Negate(Odd("sin", rest)),
            _ => Algebra.Negate(Even("cos", rest))
        };
    }

    // cos(x) is sin(x + pi/2)
    private static Formula Cos(Formula argument)
    {
        var (turns, rest) = SplitPi(argument);
        if (rest is null) return SinOfPi(turns + new Rational(1, 2));
        if (turns.Denominator > 2) return Even("cos", argument);
        return Quarters(turns) switch
        {
            0 => Even("cos", rest),
            1 => Algebra.Negate(Odd("sin", rest)),
            2 => Algebra.Negate(Even("cos", rest)),
            _ => Odd("sin", rest)
        };
    }

    private static Formula Tan(Formula argument)
    {
        var (turns, rest) = SplitPi(argument);
        if (rest is not null) return Odd("tan", turns.Denominator.IsOne ? rest : argument);

        var (sin, cos) = (SinOfPi(turns), SinOfPi(turns + new Rational(1, 2)));
        return cos is Number { IsZero: true } ? throw new RuntimeException(Messages.TanUndefined(argument.ToString())) : Algebra.Divide(sin, cos);
    }

    // Splits x + pi/2 into 1/2 and x. A multiple of pi has no rest.
    private static (Rational Turns, Formula? Other) SplitPi(Formula argument)
    {
        if (argument is Number { IsZero: true }) return (new Rational(0, 1), null);
        foreach (var term in Algebra.TermsOf(argument))
        {
            var (coefficient, factor) = Algebra.SplitCoefficient(term);
            if (factor is not Constant { Name: "pi" } || coefficient.Fraction is not { } turns) continue;
            var rest = Algebra.Subtract(argument, term);
            return (turns, rest is Number { IsZero: true } ? null : rest);
        }
        return (new Rational(0, 1), argument);
    }

    // How many times pi/2 fits, from 0 to 3
    private static int Quarters(Rational turns)
    {
        var quarters = (turns * new Rational(2, 1)).Numerator % 4;
        return (int)(quarters.Sign < 0 ? quarters + 4 : quarters);
    }

    // sin(-x) is -sin(x)
    private static Formula Odd(string name, Formula argument) => StartsWithMinus(argument)
        ? Algebra.Negate(new FunctionCall(name, Algebra.Negate(argument)))
        : new FunctionCall(name, argument);

    // cos(-x) is cos(x)
    private static Formula Even(string name, Formula argument) =>
        new FunctionCall(name, StartsWithMinus(argument) ? Algebra.Negate(argument) : argument);

    private static bool StartsWithMinus(Formula argument) =>
        Algebra.SplitCoefficient(Algebra.TermsOf(argument)[0]).Coefficient.Sign < 0;

    // sin(turns * pi)
    private static Formula SinOfPi(Rational turns)
    {
        // Move the angle between 0 and pi/2
        var one = new Rational(1, 1);
        var whole = Radicals.Floor(turns);
        var angle = turns - new Rational(whole, 1);
        if (angle.CompareTo(new Rational(1, 2)) > 0) angle = one - angle;
        var value = SinOfAcute(angle);
        return whole.IsEven ? value : Algebra.Negate(value);
    }

    private static Formula SinOfAcute(Rational angle)
    {
        var known = (angle * new Rational(12, 1)) switch
        {
            { Denominator.IsOne: false } => null,
            { Numerator: var twelfths } => (int)twelfths switch
            {
                0 => Number.Zero,
                1 => Algebra.Divide(Algebra.Subtract(Root(6), Root(2)), Number.Of(4)),
                2 => Number.Half,
                3 => Algebra.Divide(Root(2), Number.Of(2)),
                4 => Algebra.Divide(Root(3), Number.Of(2)),
                5 => Algebra.Divide(Algebra.Add(Root(6), Root(2)), Number.Of(4)),
                _ => Number.One
            }
        };
        if (known is not null) return known;

        // sin(2*pi/5) is cos(pi/10), so only angles under pi/4 are used
        return angle.CompareTo(new Rational(1, 4)) <= 0
            ? new FunctionCall("sin", OfPi(angle))
            : new FunctionCall("cos", OfPi(new Rational(1, 2) - angle));
    }

    private static Formula OfPi(Rational turns) => Algebra.Multiply(new Number(turns), Constant.Pi);
    private static Formula Root(int n) => Algebra.SquareRoot(Number.Of(n));
}
