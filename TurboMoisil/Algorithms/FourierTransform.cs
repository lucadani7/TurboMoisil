using System.Numerics;

namespace TurboMoisil.Algorithms;

/// <summary>
/// The fast Fourier transform: X[k] is the sum of v[j]*e**(-2*pi*i*j*k/n). The list is split into p parts,
/// where p is the smallest prime factor of its length, so any length works, not only powers of 2.
/// </summary>
public static class FourierTransform
{
    public static List<Complex> Transform(IReadOnlyList<Complex> values, Action<string>? step) =>
        Clean(Split(values, Turns(values.Count, -1), step), values);

    /// <summary>Finds the values from their transform.</summary>
    public static List<Complex> Inverse(IReadOnlyList<Complex> values, Action<string>? step)
    {
        var result = Clean(Split(values, Turns(values.Count, 1), step), values);
        if (values.Count > 1) step?.Invoke(Steps.DivideByLength(values.Count));
        return result.ConvertAll(value => value / values.Count);
    }

    // e**(2*pi*i*j/n) for each j. The multiples of a quarter are exact.
    private static Complex[] Turns(int n, int direction) => [.. Enumerable.Range(0, n).Select(j =>
    {
        if (4L * j % n != 0) return Complex.FromPolarCoordinates(1, direction * 2 * Math.PI * j / n);
        return (4L * j / n) switch
        {
            0 => Complex.One,
            1 => new Complex(0, direction),
            2 => -Complex.One,
            _ => new Complex(0, -direction)
        };
    })];

    private static List<Complex> Split(IReadOnlyList<Complex> values, Complex[] turns, Action<string>? step)
    {
        var n = values.Count;
        if (n <= 1) return [.. values];
        var p = SmallestFactor(n);
        var size = n / p;
        if (size > 1) step?.Invoke(Steps.SplitForFourier(values, p));

        // Part r has the values from the places r, r + p, r + 2*p and so on
        var parts = Enumerable.Range(0, p)
            .Select(r => Split([.. Enumerable.Range(0, size).Select(i => values[r + i * p])], turns, step)).ToList();
        var scale = turns.Length / n;
        var result = new List<Complex>(n);
        for (var k = 0; k < n; k++)
        {
            var sum = parts[0][k % size];
            for (var r = 1; r < p; r++) sum += parts[r][k % size] * turns[(long)r * k % n * scale];
            result.Add(sum);
        }
        step?.Invoke(Steps.FourierOf(values, result));
        return result;
    }

    private static int SmallestFactor(int n)
    {
        for (var p = 2; p <= n / p; p++)
        {
            if (n % p == 0) return p;
        }
        return n;
    }

    // A result like 1E-17 is only a rounding error when the values are around 1
    private static List<Complex> Clean(List<Complex> result, IReadOnlyList<Complex> values)
    {
        var smallest = 1e-15 * values.Sum(value => value.Magnitude);
        return result.ConvertAll(value => new Complex(Round(value.Real), Round(value.Imaginary)));

        double Round(double part) => Math.Abs(part) < smallest ? 0 : part;
    }
}
