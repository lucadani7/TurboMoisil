using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Symbolic;

/// <summary>
/// A sum like 1 - w**2/2 + w**4/24 + ..., known only up to some power of w. The powers can be negative
/// or fractions, and the coefficients are formulas without w.
/// </summary>
/// <remarks>The terms with a power of at least Order are not known. Order is null when nothing is missing.</remarks>
internal sealed record PowerSeries(IReadOnlyList<(Rational Power, Formula Coefficient)> Terms, Rational? Order)
{
    public static readonly PowerSeries Zero = new([], null);

    public static PowerSeries Of(Formula constant) => Single(constant, new Rational(0, 1));
    public static PowerSeries Single(Formula coefficient, Rational power) =>
        coefficient is Number { IsZero: true } ? Zero : new PowerSeries([(power, coefficient)], null);

    public bool IsZero => Terms.Count == 0 && Order is null;

    /// <summary>The smallest power that can appear.</summary>
    public Rational Start => Terms.Count > 0 ? Terms[0].Power
        : Order ?? throw new InvalidOperationException("0 has no first power");
}

/// <summary>Not enough terms are known to tell what the first one is.</summary>
internal sealed class NeedsMoreTermsException : Exception;

/// <summary>Writes formulas as power series in a small positive number w.</summary>
/// <param name="w">The symbol of the small number.</param>
/// <param name="logarithm">What to write for ln(w), or null if ln(w) is not allowed.</param>
/// <param name="length">How many powers to keep after the first one.</param>
internal sealed class SeriesBuilder(Symbol w, Formula? logarithm, int length)
{
    private const int MaxLength = 128;

    private static readonly Rational Nothing = new(0, 1);
    private static readonly Rational One = new(1, 1);

    /// <summary>Calls the function with more and more terms, until there are enough.</summary>
    public static T WithEnoughTerms<T>(Symbol w, Formula? logarithm, int start, Func<SeriesBuilder, T?> function) where T : class
    {
        for (var length = start; length <= MaxLength; length *= 2)
        {
            try
            {
                if (function(new SeriesBuilder(w, logarithm, length)) is { } result) return result;
            }
            catch (NeedsMoreTermsException)
            {
                // Try again with more terms
            }
        }
        throw new RuntimeException(Messages.TooManyTerms);
    }

    public PowerSeries Build(Formula formula)
    {
        if (!Univariate.Depends(formula, w)) return PowerSeries.Of(formula);
        switch (formula)
        {
            case Symbol:
                return PowerSeries.Single(Number.One, One);
            case Sum sum:
                return Add([.. sum.Terms.Select(Build)]);
            case Product product:
                return product.Parts.Select(Build).Aggregate(Multiply);
            case Power power when !Univariate.Depends(power.Exponent, w):
                return Raise(Build(power.Base), power.Exponent);
            case Power power:
                // b**g is e**(g*ln(b))
                return Exp(Multiply(Build(power.Exponent), Ln(Build(power.Base))));
            default:
                var call = (FunctionCall)formula;
                var argument = Build(call.Argument);
                return call.Name switch
                {
                    "ln" => Ln(argument),
                    "sin" => SinAndCos(argument).Sin,
                    "cos" => SinAndCos(argument).Cos,
                    "tan" => Tan(argument),
                    "arctan" => ArcTan(argument),
                    "arcsin" => ArcSin(argument),
                    _ => Add(PowerSeries.Of(Algebra.Multiply(Number.Half, Constant.Pi)), Scale(ArcSin(argument), Number.MinusOne)) // arccos
                };
        }
    }

    // ---------- Sums and products ----------

    private PowerSeries Make(IEnumerable<(Rational Power, Formula Coefficient)> terms, Rational? order)
    {
        var known = new List<(Rational Power, Formula Coefficient)>();
        foreach (var group in terms.GroupBy(term => term.Power).OrderBy(group => group.Key))
        {
            if (order is { } end && group.Key.CompareTo(end) >= 0) break;
            var coefficient = Simplifier.Expand(Algebra.Add([.. group.Select(term => term.Coefficient)]));
            switch (Simplifier.IsZero(coefficient))
            {
                case true: continue;
                case null: throw new RuntimeException(Messages.CannotDecideZero(coefficient.ToString()));
            }

            // Enough terms after the first one
            if (known.Count > 0 && group.Key.CompareTo(known[0].Power + new Rational(length, 1)) >= 0)
            {
                order = known[0].Power + new Rational(length, 1);
                break;
            }
            known.Add((group.Key, coefficient));
        }
        return new PowerSeries(known, order);
    }

    private static Rational? Smaller(Rational? a, Rational? b)
    {
        if (a is not { } x) return b;
        if (b is not { } y) return a;
        return x.CompareTo(y) < 0 ? x : y;
    }

    private PowerSeries Add(params PowerSeries[] all) =>
        Make(all.SelectMany(series => series.Terms), all.Aggregate((Rational?)null, (order, series) => Smaller(order, series.Order)));

    private PowerSeries Multiply(PowerSeries a, PowerSeries b)
    {
        if (a.IsZero || b.IsZero) return PowerSeries.Zero;
        var order = Smaller(a.Order is { } x ? x + b.Start : null, b.Order is { } y ? y + a.Start : null);
        return Make(a.Terms.SelectMany(first => b.Terms.Select(second =>
            (first.Power + second.Power, Algebra.Multiply(first.Coefficient, second.Coefficient)))), order);
    }

    private PowerSeries Scale(PowerSeries series, Formula number) => Multiply(series, PowerSeries.Of(number));

    // The value at w = 0, and the rest
    private (Formula Constant, PowerSeries Small) SplitConstant(PowerSeries series)
    {
        if (series.IsZero) return (Number.Zero, series);
        if (series.Start.CompareTo(Nothing) < 0) throw new RuntimeException(Messages.NoSeries);
        if (series.Order is { } order && order.CompareTo(Nothing) <= 0) throw new NeedsMoreTermsException();
        var constant = series.Terms.FirstOrDefault(term => term.Power.Equals(Nothing)).Coefficient ?? Number.Zero;
        return (constant, series with { Terms = [.. series.Terms.Where(term => !term.Power.Equals(Nothing))] });
    }

    // f(0) + f(1)*u + f(2)*u**2 + ..., where u is small
    private PowerSeries Compose(PowerSeries u, Func<int, Formula> coefficient)
    {
        var result = PowerSeries.Of(coefficient(0));
        if (u.IsZero) return result;
        var parts = new List<PowerSeries> { result };
        var power = PowerSeries.Of(Number.One);
        var step = u.Start;
        for (var k = 1;; k++)
        {
            power = Multiply(power, u);
            var reached = step * new Rational(k, 1);
            if (reached.CompareTo(new Rational(length, 1)) >= 0)
            {
                parts.Add(new PowerSeries([], reached));
                return Add([.. parts]);
            }
            parts.Add(Scale(power, coefficient(k)));
        }
    }

    // ---------- Functions ----------

    // Writes the series as c * w**e * (1 + u)
    private (Formula First, Rational Power, PowerSeries Small) SplitFirst(PowerSeries series)
    {
        if (series.IsZero) throw new RuntimeException(Messages.DivisionByZero);
        if (series.Terms.Count == 0) throw new NeedsMoreTermsException();
        var (power, first) = series.Terms[0];
        var inverse = PowerSeries.Single(Algebra.Raise(first, Number.MinusOne), new Rational(0, 1) - power);
        var small = Multiply(series with { Terms = [.. series.Terms.Skip(1)] }, inverse);
        return (first, power, small);
    }

    private PowerSeries Raise(PowerSeries series, Formula exponent)
    {
        if (exponent is Number { Integer: { Sign: > 0 } whole } && whole <= 8)
        {
            return Enumerable.Repeat(series, (int)whole).Aggregate(Multiply);
        }
        if (series.IsZero && exponent is Number { Sign: > 0 }) return series;
        var (first, power, small) = SplitFirst(series);
        var start = Nothing;
        if (!power.Equals(Nothing))
        {
            if (exponent is not Number { Fraction: { } fraction }) throw new RuntimeException(Messages.NoSeries);
            start = power * fraction;
        }
        var constant = Algebra.Raise(first, exponent);
        if (constant.HasImaginaryUnit && !first.HasImaginaryUnit) throw new RuntimeException(Messages.NotRealPower);

        // (1 + u)**r = 1 + r*u + r*(r - 1)/2*u**2 + ...
        var binomials = new List<Formula> { Number.One };
        var rest = Compose(small, k =>
        {
            while (binomials.Count <= k)
            {
                var i = binomials.Count;
                binomials.Add(Algebra.Divide(Algebra.Multiply(binomials[^1], Algebra.Subtract(exponent, Number.Of(i - 1))), Number.Of(i)));
            }
            return binomials[k];
        });
        return Multiply(rest, PowerSeries.Single(constant, start));
    }

    private PowerSeries Exp(PowerSeries series)
    {
        var (constant, small) = SplitConstant(series);
        return Scale(Compose(small, k => OneOver(Factorial(k))), Algebra.Raise(Constant.E, constant));
    }

    private PowerSeries Ln(PowerSeries series)
    {
        var (first, power, small) = SplitFirst(series);
        var constant = Functions.Ln(first);
        if (!power.Equals(Nothing))
        {
            if (logarithm is null) throw new RuntimeException(Messages.NoSeries);
            constant = Algebra.Add(constant, Algebra.Multiply(new Number(power), logarithm));
        }
        // ln(1 + u) = u - u**2/2 + u**3/3 - ...
        return Compose(small, k => k == 0 ? constant : new Number(new Rational(k % 2 == 1 ? 1 : -1, k)));
    }

    private (PowerSeries Sin, PowerSeries Cos) SinAndCos(PowerSeries series)
    {
        var (constant, small) = SplitConstant(series);
        var sin = Compose(small, k => k % 2 == 0 ? Number.Zero : Signed(k % 4 == 1, k));
        var cos = Compose(small, k => k % 2 == 1 ? Number.Zero : Signed(k % 4 == 0, k));
        if (constant is Number { IsZero: true }) return (sin, cos);
        var (sinOfConstant, cosOfConstant) = (Functions.Apply("sin", constant), Functions.Apply("cos", constant));
        return (Add(Scale(cos, sinOfConstant), Scale(sin, cosOfConstant)),
            Add(Scale(cos, cosOfConstant), Scale(sin, Algebra.Negate(sinOfConstant))));

        static Formula Signed(bool isPositive, int k) => Algebra.Multiply(isPositive ? Number.One : Number.MinusOne, OneOver(Factorial(k)));
    }

    private PowerSeries Tan(PowerSeries series)
    {
        var (sin, cos) = SinAndCos(series);
        return Multiply(sin, Raise(cos, Number.MinusOne));
    }

    private PowerSeries ArcTan(PowerSeries series)
    {
        if (series.IsZero) return series;
        if (series.Start.CompareTo(Nothing) < 0)
        {
            // arctan(x) = pi/2 - arctan(1/x) for x > 0
            var first = SplitFirst(series).First;
            var sign = Evaluator.Sign(first) ?? throw new RuntimeException(Messages.SignNotKnown(first.ToString()));
            var half = Algebra.Multiply(Number.Of(sign), Number.Half, Constant.Pi);
            return Add(PowerSeries.Of(half), Scale(ArcTan(Raise(series, Number.MinusOne)), Number.MinusOne));
        }
        // The derivative is u'/(1 + u**2)
        var constant = SplitConstant(series).Constant;
        var bottom = Add(PowerSeries.Of(Number.One), Multiply(series, series));
        return Add(PowerSeries.Of(Functions.Apply("arctan", constant)), Integrate(Multiply(Differentiate(series), Raise(bottom, Number.MinusOne))));
    }

    private PowerSeries ArcSin(PowerSeries series)
    {
        if (series.IsZero) return series;
        // The derivative is u'/sqrt(1 - u**2)
        var constant = SplitConstant(series).Constant;
        var inside = Add(PowerSeries.Of(Number.One), Scale(Multiply(series, series), Number.MinusOne));
        return Add(PowerSeries.Of(Functions.Apply("arcsin", constant)),
            Integrate(Multiply(Differentiate(series), Raise(inside, Algebra.Negate(Number.Half)))));
    }

    private static PowerSeries Differentiate(PowerSeries series) => new(
        [.. series.Terms.Where(term => !term.Power.Equals(Nothing)).Select(term => (term.Power - One, Algebra.Multiply(new Number(term.Power), term.Coefficient)))],
        series.Order - One);

    private static PowerSeries Integrate(PowerSeries series) => new(
        [.. series.Terms.Select(term => (term.Power + One, Algebra.Divide(term.Coefficient, new Number(term.Power + One))))],
        series.Order + One);

    private static System.Numerics.BigInteger Factorial(int n) =>
        Enumerable.Range(1, n).Aggregate(System.Numerics.BigInteger.One, (result, i) => result * i);

    private static Formula OneOver(System.Numerics.BigInteger n) => new Number(new Rational(1, n));
}
