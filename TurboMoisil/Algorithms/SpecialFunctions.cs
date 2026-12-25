using System.Numerics;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Algorithms;

/// <summary>Approximate values of the functions gamma and Bessel.</summary>
public static class SpecialFunctions
{
    private const double EulerGamma = 0.57721566490153286;
    private const int LargestFactorial = 170;
    private const int MaxOrder = 100;

    // For larger x, the series of Bessel's function has too many digits, but the formula for large x is very good
    private const double LargeForSeries = 10_000;
    private const double LargeForY = 25;

    // B(2)/(1*2), B(4)/(3*4), B(6)/(5*6) and so on, where B are Bernoulli's numbers
    private static readonly double[] Stirling =
        [1.0 / 12, -1.0 / 360, 1.0 / 1260, -1.0 / 1680, 1.0 / 1188, -691.0 / 360360, 1.0 / 156, -3617.0 / 122400];

    // ---------- Gamma ----------

    /// <summary>For whole numbers, gamma(n) is (n - 1)!.</summary>
    public static double Gamma(double x)
    {
        if (x == Math.Floor(x))
        {
            if (x <= 0) throw new RuntimeException(Messages.GammaPole(Values.Format(x)));
            if (x > LargestFactorial + 1) throw new RuntimeException(Messages.DoubleOverflow);
            return (double)Enumerable.Range(1, (int)x - 1).Aggregate(BigInteger.One, (result, i) => result * i);
        }
        if (x < -LargestFactorial - 1) return 0; // smaller than any double
        if (x < 0.5) return Math.PI / (SinPi(x).Real * Gamma(1 - x));

        // The same as for complex numbers, but powers of real numbers have more good digits
        var product = 1.0;
        for (; x < 12; x += 1) product *= x;
        var half = Math.Pow(x, (x - 0.5) / 2);
        var value = half * Math.Exp(-x) * (half / product) * Math.Sqrt(2 * Math.PI) * Math.Exp(StirlingSum(x).Real);
        return double.IsFinite(value) ? value : throw new RuntimeException(Messages.DoubleOverflow);
    }

    public static Complex Gamma(Complex z)
    {
        if (z.Imaginary == 0 && z.Real <= 0 && z.Real == Math.Floor(z.Real)) throw new RuntimeException(Messages.GammaPole(Values.Format(z.Real)));

        // gamma(z)*gamma(1 - z) = pi/sin(pi*z)
        if (z.Real < 0.5) return Math.PI / (SinPi(z) * Gamma(1 - z));

        // Stirling's formula is very good for large z, and gamma(z) = gamma(z + 1)/z brings z there
        var product = Complex.One;
        while (z.Real < 12)
        {
            product *= z;
            z += 1;
        }
        var half = Complex.Exp(((z - 0.5) * Complex.Log(z) - z) / 2); // two halves, because the whole can be too large
        var value = half * (half / product) * Math.Sqrt(2 * Math.PI) * Complex.Exp(StirlingSum(z));
        return Complex.IsFinite(value) ? value : throw new RuntimeException(Messages.DoubleOverflow);
    }

    private static Complex StirlingSum(Complex z)
    {
        var sum = Complex.Zero;
        for (var i = Stirling.Length - 1; i >= 0; i--) sum = sum / (z * z) + Stirling[i];
        return sum / z;
    }

    // sin(pi*z) keeps more digits when the whole part of z is taken out first
    private static Complex SinPi(Complex z)
    {
        var whole = Math.Floor(z.Real);
        var value = Complex.Sin(Math.PI * new Complex(z.Real - whole, z.Imaginary));
        return whole % 2 == 0 ? value : -value;
    }

    // ---------- Bessel ----------

    /// <summary>The function J. For orders that are not whole, x must be positive.</summary>
    public static double BesselJ(double order, double x)
    {
        RequireOrder(order);
        var isWhole = order == Math.Floor(order);
        if (x < 0)
        {
            if (!isWhole) throw new RuntimeException(Messages.BesselNeedsPositive("besselJ", Values.Format(x)));
            return order % 2 == 0 ? BesselJ(order, -x) : -BesselJ(order, -x);
        }
        if (isWhole && order < 0) return order % 2 == 0 ? BesselJ(-order, x) : -BesselJ(-order, x);
        if (x == 0)
        {
            if (order < 0) throw new RuntimeException(Messages.BesselNeedsPositive("besselJ", Values.Format(x)));
            return order == 0 ? 1 : 0;
        }
        if (x > LargeForSeries) return ForLarge(order, x).J;

        // Two halves, because the whole power can be too large
        var half = Math.Pow(x / 2, order / 2);
        var value = half / Gamma(order + 1) * (half * SumOfSeries(order, x));
        return double.IsFinite(value) ? value : throw new RuntimeException(Messages.DoubleOverflow);
    }

    /// <summary>The function Y, for whole orders and positive x.</summary>
    public static double BesselY(BigInteger order, double x)
    {
        if (x <= 0) throw new RuntimeException(Messages.BesselNeedsPositive("besselY", Values.Format(x)));
        if (BigInteger.Abs(order) > MaxOrder) throw new RuntimeException(Messages.MustBeBetween("the order", -MaxOrder, MaxOrder));
        var n = (int)order;
        if (n < 0) return n % 2 == 0 ? BesselY(-order, x) : -BesselY(-order, x);

        // Y(n + 1) = 2*n/x*Y(n) - Y(n - 1)
        var (previous, current) = x > LargeForY ? (ForLarge(0, x).Y, ForLarge(1, x).Y) : (SmallY0(x), SmallY1(x));
        if (n == 0) return previous;
        for (var k = 1; k < n; k++) (previous, current) = (current, 2 * k / x * current - previous);
        return double.IsFinite(current) ? current : throw new RuntimeException(Messages.DoubleOverflow);
    }

    private static void RequireOrder(double order)
    {
        if (!(Math.Abs(order) <= MaxOrder)) throw new RuntimeException(Messages.MustBeBetween("the order", -MaxOrder, MaxOrder));
    }

    // 1 - (x/2)**2/(1*(v + 1)) + (x/2)**4/(1*2*(v + 1)*(v + 2)) - ... The terms can be much larger than the sum,
    // so doubles are not enough. Whole numbers with as many bits as needed lose nothing.
    private static double SumOfSeries(double order, double x)
    {
        var bits = 128 + (int)(3 * x) + 4 * MaxOrder;
        var (v, half) = (Rational.FromDouble(order), Rational.FromDouble(x / 2));
        var (above, below) = (half.Numerator * half.Numerator * v.Denominator, half.Denominator * half.Denominator);
        var term = BigInteger.One << bits;
        var sum = term;
        for (var k = 1; !term.IsZero; k++)
        {
            term = -term * above / (below * k * (k * v.Denominator + v.Numerator));
            sum += term;
        }

        // Keep the first 64 bits, because the whole number is too large for a double
        var extra = Math.Max(0, (int)BigInteger.Abs(sum).GetBitLength() - 64);
        return Math.ScaleB((double)(sum >> extra), extra - bits);
    }

    // Hankel's formula: sqrt(2/(pi*x))*(p*cos(c) - q*sin(c)), where c = x - v*pi/2 - pi/4
    private static (double J, double Y) ForLarge(double order, double x)
    {
        var (p, q, term) = (1.0, 0.0, 1.0);
        var square = 4 * order * order;
        for (var k = 1; k < 200; k++)
        {
            var next = term * (square - (2.0 * k - 1) * (2.0 * k - 1)) / (8.0 * k * x);
            if (Math.Abs(next) < 1e-18 || Math.Abs(next) > Math.Abs(term) && k > order) break;
            term = next;
            var sign = k % 4 < 2 ? 1 : -1;
            if (k % 2 == 0) p += sign * term;
            else q += sign * term;
        }

        // The difference x - c would lose digits, so work out the sine and the cosine of each part
        var shift = Math.PI * (order % 4 / 2 + 0.25);
        var cos = Math.Cos(x) * Math.Cos(shift) + Math.Sin(x) * Math.Sin(shift);
        var sin = Math.Sin(x) * Math.Cos(shift) - Math.Cos(x) * Math.Sin(shift);
        var size = Math.Sqrt(2 / (Math.PI * x));
        return (size * (p * cos - q * sin), size * (p * sin + q * cos));
    }

    // Neumann's series: 2/pi*((ln(x/2) + g)*J0 + 2*(J2/1 - J4/2 + J6/3 - ...)), where all terms are small
    private static double SmallY0(double x)
    {
        var sum = 0.0;
        for (var k = 1; k <= x / 2 + 15; k++) sum += (k % 2 == 1 ? 1 : -1) * BesselJ(2 * k, x) / k;
        return 2 / Math.PI * ((Math.Log(x / 2) + EulerGamma) * BesselJ(0, x) + 2 * sum);
    }

    // Y1 is -Y0', and the derivative of J(n) is (J(n - 1) - J(n + 1))/2
    private static double SmallY1(double x)
    {
        var sum = 0.0;
        for (var k = 1; k <= x / 2 + 15; k++) sum += (k % 2 == 1 ? 1 : -1) * (BesselJ(2 * k - 1, x) - BesselJ(2 * k + 1, x)) / k;
        return 2 / Math.PI * ((Math.Log(x / 2) + EulerGamma) * BesselJ(1, x) - BesselJ(0, x) / x - sum);
    }
}
