using System.Numerics;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Symbolic;

/// <summary>
/// Finds the value of a formula without symbols. Real numbers are worked out with more and more digits,
/// until two results in a row agree, so sqrt(10**20 + 1) - 10**10 is not lost to rounding.
/// </summary>
public static class Evaluator
{
    private const int FirstBits = 128;
    public const int QuickBits = 256;
    public const int MaxBits = 4096;
    private const int AgreedBits = 64; // a double has 53

    // e ** 100000 already has 43430 digits
    private const int MaxExponent = 100_000;

    /// <summary>
    /// A very close fraction, or null if the number is not real or cannot be told from 0.
    /// The number of agreed bits says how many of its first bits are surely good.
    /// </summary>
    public static Rational? ToRational(Formula formula, int maxBits = MaxBits, int agreedBits = AgreedBits)
    {
        if (formula is Number number) return number.Value as Rational? ?? Rational.FromDouble((double)number.Value);
        if (formula.HasImaginaryUnit || formula.HasSymbols) return null;

        BigInteger? previous = null;
        for (var bits = FirstBits; bits <= maxBits; bits *= 2)
        {
            var evaluation = new Evaluation(bits);
            var value = evaluation.Find(formula);
            if (!evaluation.IsReal) return null;
            if (value is { } current && previous is { } before)
            {
                var difference = BigInteger.Abs(current - (before << (bits / 2)));
                if (!current.IsZero && difference << agreedBits < BigInteger.Abs(current))
                {
                    return new Rational(current, BigInteger.One << bits);
                }
            }
            previous = value;
        }
        return null;
    }

    /// <summary>1, 0 or -1, or null if the number is not real or cannot be told from 0.</summary>
    public static int? Sign(Formula formula, int maxBits = MaxBits) => formula switch
    {
        Number number => number.Sign,
        Constant constant => constant.Name == "i" ? null : 1,
        Power { Base: Number { Sign: > 0 }, Exponent: Number } => 1,
        _ => ToRational(formula, maxBits)?.Numerator.Sign
    };

    /// <summary>The approximate value, which may be NaN. Works for complex numbers too.</summary>
    public static Complex ToComplex(Formula formula) => formula switch
    {
        Number number => number.Value is Rational r ? r.ToDouble() : (double)number.Value,
        Constant constant => constant.Name switch { "pi" => Math.PI, "e" => Math.E, _ => Complex.ImaginaryOne },
        Power power => RaiseComplex(ToComplex(power.Base), power.Exponent),
        Product product => product.Parts.Aggregate(Complex.One, (result, factor) => result * ToComplex(factor)),
        Sum sum => sum.Terms.Aggregate(Complex.Zero, (result, term) => result + ToComplex(term)),
        FunctionCall call => (Complex)Arithmetic.Function(call.Name, ToComplex(call.Argument)),
        _ => throw new ArgumentException("Symbols have no value")
    };

    private static Complex RaiseComplex(Complex value, Formula exponent)
    {
        if (exponent is not Number { Integer: { } power } || BigInteger.Abs(power) > 1000)
        {
            return Complex.Pow(value, ToComplex(exponent));
        }
        // Multiplying keeps more digits than logarithms
        var result = Complex.One;
        for (var i = 0; i < BigInteger.Abs(power); i++) result *= value;
        return power.Sign < 0 ? Complex.One / result : result;
    }

    // Numbers are integers here: x stands for x / 2**bits
    private sealed class Evaluation(int bits)
    {
        private readonly BigInteger _one = BigInteger.One << bits;

        public bool IsReal { get; private set; } = true;

        // Null when more digits are needed
        public BigInteger? Find(Formula formula)
        {
            switch (formula)
            {
                case Number number:
                    var exact = number.Value as Rational? ?? Rational.FromDouble((double)number.Value);
                    return (exact.Numerator << bits) / exact.Denominator;
                case Constant constant:
                    if (constant.Name == "infinity") throw new RuntimeException(Messages.InfinityNotNumber);
                    return constant.Name == "pi" ? Pi() : Exp(_one);
                case Sum sum:
                    var total = sum.Terms.Aggregate<Formula, BigInteger?>(BigInteger.Zero, (current, term) => current + Find(term));
                    return total;
                case Product product:
                    var result = product.Parts.Aggregate<Formula, BigInteger?>(_one, (current, factor) => current * Find(factor) >> bits);
                    return result;
                case FunctionCall call:
                    return Find(call.Argument) is { } argument ? Call(call.Name, argument) : null;
                default:
                    var power = (Power)formula;
                    if (Find(power.Base) is not { } value) return null;
                    if (power.Exponent is Number { Integer: { } integer }) return Raise(value, integer);
                    if (value.IsZero || Find(power.Exponent) is not { } exponent) return null;
                    if (value.Sign >= 0) return Exp(exponent * Log(value) >> bits);
                    IsReal = false;
                    return null;
            }
        }

        private BigInteger? Call(string name, BigInteger argument)
        {
            if (name == "ln")
            {
                if (argument.IsZero) return null;
                IsReal &= argument.Sign > 0;
                return IsReal ? Log(argument) : null;
            }
            switch (name)
            {
                case "arctan":
                    return ArcTan(argument);
                case "arcsin" or "arccos":
                    // arcsin(x) = arctan(x / sqrt(1 - x**2))
                    var side = (_one << bits) - argument * argument;
                    IsReal &= side.Sign >= 0;
                    if (side.Sign <= 0) return null;
                    var arcSin = ArcTan((argument << bits) / Radicals.SquareRoot(side));
                    return name == "arcsin" ? arcSin : Pi() / 2 - arcSin;
            }
            var (sin, cos) = SinAndCos(argument);
            return name switch
            {
                "sin" => sin,
                "cos" => cos,
                _ => cos.IsZero ? null : (sin << bits) / cos
            };
        }

        private BigInteger? Raise(BigInteger value, BigInteger exponent)
        {
            RequireSmall(BigInteger.Abs(exponent) * BigInteger.Max(1, value.GetBitLength() - bits));
            var result = _one;
            for (var rest = BigInteger.Abs(exponent); !rest.IsZero; rest >>= 1)
            {
                if (!rest.IsEven) result = result * value >> bits;
                if (rest > 1) value = value * value >> bits;
            }
            if (exponent.Sign > 0) return result;
            return result.IsZero ? null : (_one << bits) / result;
        }

        private static void RequireSmall(BigInteger exponent)
        {
            if (BigInteger.Abs(exponent) > MaxExponent) throw new RuntimeException(Messages.NumberTooLarge);
        }

        // e**x = (e**(x / 2**k))**(2**k), where the small power is found with 1 + x + x**2/2! + ...
        private BigInteger Exp(BigInteger x)
        {
            RequireSmall(x >> bits);
            var halvings = (int)Math.Max(0, x.GetBitLength() - bits + 8);
            var extra = 2 * halvings + 16;
            x <<= extra - halvings;
            var one = _one << extra;
            var (sum, term) = (one, one);
            for (var i = 1; !term.IsZero && term != -1; i++)
            {
                term = (term * x >> (bits + extra)) / i;
                sum += term;
            }
            for (var i = 0; i < halvings; i++) sum = sum * sum >> (bits + extra);
            return sum >> extra;
        }

        // sin(x) = x - x**3/3! + x**5/5! - ... and cos(x) = 1 - x**2/2! + x**4/4! - ...
        private (BigInteger Sin, BigInteger Cos) SinAndCos(BigInteger x)
        {
            x = BigInteger.Remainder(x, 2 * Pi());
            var (sin, cos, term) = (BigInteger.Zero, _one, _one);
            for (var i = 1; !term.IsZero; i++)
            {
                term = term * x / (_one * i);
                if (i % 2 == 1) sin += i % 4 == 1 ? term : -term;
                else cos += i % 4 == 0 ? term : -term;
            }
            return (sin, cos);
        }

        // Newton's method for e**y = x. Each step triples the number of correct digits.
        private BigInteger Log(BigInteger x)
        {
            var guess = BigInteger.Log(x) - bits * Math.Log(2);
            var y = Rational.FromDouble(guess) is var start ? (start.Numerator << bits) / start.Denominator : 0;
            for (var correct = 40; correct < bits * 2; correct *= 3)
            {
                var power = Exp(y);
                y += ((x - power) << (bits + 1)) / (x + power);
            }
            return y;
        }

        // Machin: pi = 16 * atan(1/5) - 4 * atan(1/239)
        private BigInteger Pi() => 16 * ArcTanOfInverse(5) - 4 * ArcTanOfInverse(239);

        // arctan(x) = x - x**3/3 + x**5/5 - ..., after x is made small
        private BigInteger ArcTan(BigInteger x)
        {
            if (x.Sign < 0) return -ArcTan(-x);
            if (x > _one) return Pi() / 2 - ArcTan((_one << bits) / x);
            const int halvings = 4;
            for (var i = 0; i < halvings; i++)
            {
                // tan(a/2) = tan(a) / (1 + sqrt(1 + tan(a)**2))
                x = (x << bits) / (_one + Radicals.SquareRoot((_one << bits) + x * x));
            }
            var (sum, power, square) = (x, x, x * x >> bits);
            for (var i = 3; !power.IsZero; i += 2)
            {
                power = power * square >> bits;
                sum += i % 4 == 3 ? -power / i : power / i;
            }
            return sum << halvings;
        }

        private BigInteger ArcTanOfInverse(int n)
        {
            var power = _one / n;
            var sum = power;
            for (var i = 3; !power.IsZero; i += 2)
            {
                power /= -n * n;
                sum += power / i;
            }
            return sum;
        }
    }
}
