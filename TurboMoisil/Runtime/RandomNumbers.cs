using System.Numerics;
using System.Security.Cryptography;
using TurboMoisil.Language;

namespace TurboMoisil.Runtime;

/// <summary>
/// Random numbers by the SplitMix64 method. It is written here, and not taken from .NET, so that the same seed
/// gives the same numbers on every computer and in every version. Not for passwords or other secrets.
/// </summary>
public sealed class RandomNumbers
{
    private const int WordBits = 64;

    private ulong _state = BitConverter.ToUInt64(RandomNumberGenerator.GetBytes(sizeof(ulong)));

    /// <summary>Returns what brings back the numbers that follow now.</summary>
    public Action SaveState()
    {
        var state = _state;
        return () => _state = state;
    }

    /// <summary>After the same seed, the same numbers follow.</summary>
    public void Seed(BigInteger seed) => _state = (ulong)(seed & ulong.MaxValue);

    /// <summary>At least 0 and less than 1, with all the bits that a double can keep.</summary>
    public double NextDouble() => (NextWord() >> 11) * Math.ScaleB(1, -53);

    /// <summary>An integer between two others, which can also be chosen.</summary>
    public BigInteger Next(BigInteger from, BigInteger to)
    {
        if (from > to) throw new RuntimeException(Messages.RandomBackwards(from, to));

        // Numbers that are too large are thrown away: a remainder would make the small ones more likely
        var largest = to - from;
        var bits = (int)largest.GetBitLength();
        BigInteger number;
        do
        {
            number = NextBits(bits);
        } while (number > largest);
        return from + number;
    }

    /// <summary>The Fisher-Yates shuffle: every order is equally likely.</summary>
    public void Shuffle(List<object?> v, Action<string>? step)
    {
        for (var i = v.Count - 1; i > 0; i--)
        {
            var j = (int)Next(0, i);
            (v[i], v[j]) = (v[j], v[i]);
            step?.Invoke(Algorithms.Steps.Shuffled(i, j, v));
        }
    }

    private BigInteger NextBits(int count)
    {
        var number = BigInteger.Zero;
        for (; count > 0; count -= WordBits)
        {
            var word = NextWord();
            var used = Math.Min(count, WordBits);
            number = (number << used) | (word >> (WordBits - used));
        }
        return number;
    }

    private ulong NextWord()
    {
        unchecked
        {
            _state += 0x9E3779B97F4A7C15;
            var word = _state;
            word = (word ^ (word >> 30)) * 0xBF58476D1CE4E5B9;
            word = (word ^ (word >> 27)) * 0x94D049BB133111EB;
            return word ^ (word >> 31);
        }
    }
}
