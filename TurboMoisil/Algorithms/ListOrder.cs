using System.Numerics;
using TurboMoisil.Runtime;

namespace TurboMoisil.Algorithms;

/// <summary>Small algorithms that move or compare the elements of a list.</summary>
public static class ListOrder
{
    /// <summary>The position of the smallest or of the largest element, the first one if there are more.</summary>
    public static int IndexOfExtreme(List<object?> v, bool isMax)
    {
        var best = 0;
        for (var i = 1; i < v.Count; i++)
        {
            var order = Values.Compare(v[i], v[best]);
            if (isMax ? order > 0 : order < 0) best = i;
        }
        return best;
    }

    /// <summary>The different elements, in the order of their first appearance.</summary>
    public static List<object?> Unique(List<object?> v)
    {
        var seen = new SortedSet<object?>(Values.Order);
        return v.FindAll(seen.Add);
    }

    /// <summary>Moves the elements to the left, in a circle, by a number of places. A negative number moves them to the right.</summary>
    public static void Rotate(List<object?> v, BigInteger places)
    {
        if (v.Count == 0) return;
        var first = (int)((places % v.Count + v.Count) % v.Count);
        List<object?> rotated = [.. v[first..], .. v[..first]];
        for (var i = 0; i < v.Count; i++) v[i] = rotated[i];
    }

    /// <summary>
    /// Changes a list into the next permutation in dictionary order, or into the one before.
    /// After the last one it starts again from the first, and the result is false.
    /// </summary>
    public static bool MovePermutation(List<object?> v, bool isNext, Action<string>? step)
    {
        // The end of the list that is already in its last order
        var tail = v.Count - 1;
        while (tail > 0 && !IsBefore(v[tail - 1], v[tail])) tail--;
        if (tail > 0)
        {
            var other = v.Count - 1;
            while (!IsBefore(v[tail - 1], v[other])) other--;
            step?.Invoke(Steps.SwapPlaces(tail - 1, v[tail - 1], other, v[other]));
            (v[tail - 1], v[other]) = (v[other], v[tail - 1]);
        }
        var start = Math.Max(tail, 0);
        v.Reverse(start, v.Count - start);
        step?.Invoke(Steps.ReversedFrom(start, v));
        return tail > 0;

        bool IsBefore(object? a, object? b) => isNext ? Values.Compare(a, b) < 0 : Values.Compare(a, b) > 0;
    }

    /// <summary>In a sorted list, the first position whose element is at least the value, or greater than it.</summary>
    public static int Bound(List<object?> v, object? value, bool isUpper, Action<string>? step)
    {
        var (low, high) = (0, v.Count);
        while (low < high)
        {
            var middle = low + (high - low) / 2;
            step?.Invoke(Steps.Search(low, high - 1, middle, v[middle]));
            var order = Values.Compare(v[middle], value);
            if (order < 0 || isUpper && order == 0) low = middle + 1;
            else high = middle;
        }
        return low;
    }
}
