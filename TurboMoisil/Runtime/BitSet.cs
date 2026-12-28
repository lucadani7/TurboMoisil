using System.Numerics;

namespace TurboMoisil.Runtime;

/// <summary>A set of indexes that grows as needed, like java.util.BitSet.</summary>
public sealed class BitSet
{
    private const int WordBits = 64;

    // Words past the end count as 0
    private ulong[] _words;

    public BitSet(int size = 0) => _words = new ulong[WordCount(size)];
    private BitSet(ulong[] words) => _words = words;

    private static int WordCount(int bits) => (int)(((long)bits + WordBits - 1) / WordBits);
    private ulong Word(int index) => index < _words.Length ? _words[index] : 0;

    public bool this[int index]
    {
        get => (Word(index / WordBits) >> (index % WordBits) & 1) == 1;
        set
        {
            var word = index / WordBits;
            if (word >= _words.Length)
            {
                if (!value) return; // already clear
                Array.Resize(ref _words, Math.Max(word + 1, Math.Min(_words.Length * 2, WordCount(int.MaxValue))));
            }
            var mask = 1UL << (index % WordBits);
            if (value) _words[word] |= mask;
            else _words[word] &= ~mask;
        }
    }

    public int Cardinality() => _words.Sum(BitOperations.PopCount);

    /// <summary>The first set bit at or after an index, or null.</summary>
    public int? NextSetBit(int from)
    {
        for (var i = from / WordBits; i < _words.Length; i++)
        {
            var word = _words[i];
            if (i == from / WordBits) word &= ulong.MaxValue << (from % WordBits);
            if (word != 0) return i * WordBits + BitOperations.TrailingZeroCount(word);
        }
        return null;
    }

    /// <summary>The first clear bit at or after an index. There is always one, because the set can grow.</summary>
    public long NextClearBit(int from)
    {
        long index = from;
        while (index <= int.MaxValue && this[(int)index]) index++;
        return index;
    }

    /// <summary>Changes the bits between two positions. The last one is not included.</summary>
    public void Flip(int from, int to)
    {
        for (var i = from; i < to; i++) this[i] = !this[i];
    }

    /// <summary>Returns what brings back the bits of now.</summary>
    public Action SaveBits()
    {
        var words = (ulong[])_words.Clone();
        return () => _words = (ulong[])words.Clone();
    }

    public void Clear() => _words = [];

    public BitSet Copy() => new((ulong[])_words.Clone());

    public static BitSet operator &(BitSet a, BitSet b) => Combine(a, b, (x, y) => x & y);
    public static BitSet operator |(BitSet a, BitSet b) => Combine(a, b, (x, y) => x | y);
    public static BitSet operator ^(BitSet a, BitSet b) => Combine(a, b, (x, y) => x ^ y);

    private static BitSet Combine(BitSet a, BitSet b, Func<ulong, ulong, ulong> combine)
    {
        var words = new ulong[Math.Max(a._words.Length, b._words.Length)];
        for (var i = 0; i < words.Length; i++) words[i] = combine(a.Word(i), b.Word(i));
        return new BitSet(words);
    }

    public bool HasSameBits(BitSet other)
    {
        for (var i = 0; i < Math.Max(_words.Length, other._words.Length); i++)
        {
            if (Word(i) != other.Word(i)) return false;
        }
        return true;
    }

    /// <summary>The indexes of the set bits, as in {2, 5}.</summary>
    public override string ToString()
    {
        var indexes = new List<int>();
        for (var i = NextSetBit(0); i is { } index; i = index < int.MaxValue ? NextSetBit(index + 1) : null)
        {
            indexes.Add(index);
        }
        return $"{{{string.Join(", ", indexes)}}}";
    }
}
