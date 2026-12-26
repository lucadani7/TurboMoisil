using System.Numerics;
using TurboMoisil.Runtime;

namespace TurboMoisil.Symbolic;

/// <summary>Works with formulas as functions on doubles: approximate integrals and quick checks.</summary>
internal static class Quadrature
{
    private const int MaxLevel = 11;
    private const int MaxPieces = 4000;

    /// <summary>The formula as a function of one symbol. It gives NaN where the formula has no real value.</summary>
    public static Func<double, double> Compile(Formula formula, Symbol symbol)
    {
        if (!Univariate.Depends(formula, symbol))
        {
            var value = formula.HasSymbols ? double.NaN : ConstantValue(formula);
            return _ => value;
        }
        switch (formula)
        {
            case Symbol:
                return x => x;
            case Sum sum:
                var terms = sum.Terms.Select(term => Compile(term, symbol)).ToArray();
                return x => terms.Sum(term => term(x));
            case Product product:
                var factors = product.Parts.Select(factor => Compile(factor, symbol)).ToArray();
                return x => factors.Aggregate(1.0, (result, factor) => result * factor(x));
            case Power power:
                var (@base, exponent) = (Compile(power.Base, symbol), Compile(power.Exponent, symbol));
                if (power.Exponent.Equals(Number.Half)) return x => Math.Sqrt(@base(x));
                return x => Math.Pow(@base(x), exponent(x));
            default:
                var call = (FunctionCall)formula;
                var (function, argument) = (FunctionNamed(call.Name), Compile(call.Argument, symbol));
                return x => function(argument(x));
        }
    }

    /// <summary>The value of a formula without symbols, or NaN if it is not real.</summary>
    public static double ConstantValue(Formula formula) => Evaluator.ToRational(formula)?.ToDouble() ?? ApproximateConstant(formula);

    /// <summary>The function on doubles with a name from the language.</summary>
    public static Func<double, double> FunctionNamed(string name) => name switch
    {
        "ln" => Math.Log,
        "sin" => Math.Sin,
        "cos" => Math.Cos,
        "tan" => Math.Tan,
        "arcsin" => Math.Asin,
        "arccos" => Math.Acos,
        _ => Math.Atan
    };

    // 0 in a form that cannot be recognized, or a number that is not real
    private static double ApproximateConstant(Formula formula)
    {
        var value = Evaluator.ToComplex(formula);
        return Math.Abs(value.Imaginary) < 1e-12 ? value.Real : double.NaN;
    }

    /// <summary>
    /// Checks a formula at many points. This is not a proof, but it is used only when there is no proof
    /// that the formula is different from 0.
    /// </summary>
    public static bool IsAlwaysNearZero(Formula formula, Symbol symbol)
    {
        if (Univariate.SymbolsIn(formula).Exists(other => !other.Equals(symbol))) return false;
        var function = Compile(formula, symbol);
        var parts = Algebra.TermsOf(formula).Select(term => Compile(term, symbol)).ToList();
        var checkedPoints = 0;
        for (var x = -9.7; x < 10; x += 0.37)
        {
            var value = function(x);
            if (!double.IsFinite(value)) continue;
            checkedPoints++;
            if (Math.Abs(value) > 1e-8 * (1 + parts.Sum(part => Math.Abs(part(x))))) return false;
        }
        return checkedPoints >= 5;
    }

    /// <summary>The same as Integrate, but the ends can be infinite.</summary>
    public static double? IntegrateAnywhere(Func<double, double> function, double from, double to, out bool isPrecise)
    {
        isPrecise = true;
        if (!double.IsInfinity(from) && !double.IsInfinity(to)) return Integrate(function, from, to, out isPrecise);
        if (double.IsInfinity(from))
        {
            if (!double.IsInfinity(to)) return IntegrateAnywhere(x => function(-x), -to, double.PositiveInfinity, out isPrecise);
            var left = IntegrateAnywhere(x => function(-x), 0, double.PositiveInfinity, out var isLeftPrecise);
            var right = IntegrateAnywhere(function, 0, double.PositiveInfinity, out var isRightPrecise);
            isPrecise = isLeftPrecise && isRightPrecise;
            return left + right;
        }

        // First up to from + 1, and then x = from + 1/t, so that infinity becomes 0
        var near = Integrate(function, from, from + 1, out var isNearPrecise);
        var far = Integrate(t =>
        {
            var value = function(from + 1 / t);
            return value == 0 || double.IsNaN(value) && t < 0.01 ? 0 : value / t / t;
        }, 0, 1, out var isFarPrecise);
        isPrecise = isNearPrecise && isFarPrecise;
        return near + far;
    }

    /// <summary>
    /// The approximate integral, or null if the values do not settle. The method tanh-sinh puts more and more points
    /// near the ends, so it works even when the function is infinite there.
    /// The result is less precise when the function is infinite at an end different from 0.
    /// </summary>
    public static double? Integrate(Func<double, double> function, double from, double to, out bool isPrecise)
    {
        isPrecise = true;
        if (from.Equals(to)) return 0;
        var pieces = new Stack<(double From, double To, int Depth)>();
        pieces.Push((from, to, 0));
        var (total, lost, count) = (0.0, 0.0, 0);
        while (pieces.TryPop(out var piece))
        {
            if (++count > MaxPieces) return null;
            if (IntegratePiece(function, piece.From, piece.To, ref isPrecise) is { } value)
            {
                // Kahan's sum keeps the digits that would be lost
                var next = value - lost;
                var sum = total + next;
                lost = sum - total - next;
                total = sum;
                continue;
            }
            if (piece.Depth > 40) return null;
            var middle = piece.From + (piece.To - piece.From) / 2;
            pieces.Push((middle, piece.To, piece.Depth + 1));
            pieces.Push((piece.From, middle, piece.Depth + 1));
        }
        return total;
    }

    private static double? IntegratePiece(Func<double, double> function, double from, double to, ref bool isPrecise)
    {
        var half = (to - from) / 2;
        var center = from + half;
        var middle = function(center);
        if (!double.IsFinite(middle)) return null;
        var sum = middle * Math.PI / 2;
        var before = double.NaN;
        var last = new double[2]; // what the last points near each end add
        for (var level = 0; level <= MaxLevel; level++)
        {
            var step = Math.Pow(0.5, level);
            for (var t = level == 0 ? 1.0 : step; t < 6; t += level == 0 ? 1.0 : 2 * step)
            {
                // How far from the end, as a part of the half
                var u = Math.PI / 2 * Math.Sinh(t);
                var weight = Math.PI / 2 * Math.Cosh(t) / Math.Pow(Math.Cosh(u), 2);
                var distance = half / (Math.Exp(u) * Math.Cosh(u));
                var (left, right) = (from + distance, to - distance);

                // The points that are too close to an end are lost to rounding
                foreach (var (point, end, side) in new[] { (left, from, 0), (right, to, 1) })
                {
                    if (point.Equals(end) || weight == 0) continue;
                    var value = function(point);
                    if (!double.IsFinite(value)) return null;
                    last[side] = weight * value;
                    sum += last[side];
                }
            }
            var total = sum * step * half;

            // The area near an end never becomes small, as for 1/x at 0
            if (level > 3 && last.Any(value => Math.Abs(value * half) > 1e-6 * (Math.Abs(total) + Math.Abs(half * middle)))) return null;
            if (level > 3 && Math.Abs(total - before) <= 1e-14 * Math.Abs(total) + 1e-300) return total;
            if (level > 5 && Math.Abs(total - before) <= 1e-13 * (Math.Abs(total) + Math.Abs(half * middle))) return total;
            if (level == MaxLevel && Math.Abs(total - before) <= 1e-7 * Math.Abs(total))
            {
                isPrecise = false;
                return total;
            }
            before = total;
        }
        return null;
    }
}
