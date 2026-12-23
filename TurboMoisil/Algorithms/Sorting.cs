using System.Numerics;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Algorithms;

/// <summary>
/// Classic sorting algorithms. All of them sort the given list in place,
/// and describe each step to the listener, if there is one.
/// </summary>
public static class Sorting
{
    private const int MaxCountingRange = 100_000_000;

    private static void Swap(List<object?> v, int i, int j) => (v[i], v[j]) = (v[j], v[i]);

    public static void BubbleSort(List<object?> v, Action<string>? step)
    {
        for (var end = v.Count - 1; end > 0; end--)
        {
            var swapped = false;
            for (var i = 0; i < end; i++)
            {
                if (Values.Compare(v[i], v[i + 1]) <= 0) continue;
                Swap(v, i, i + 1);
                step?.Invoke(Steps.Swap(v, i, i + 1));
                swapped = true;
            }
            if (!swapped) return; // already sorted
        }
    }

    public static void InsertionSort(List<object?> v, Action<string>? step)
    {
        for (var i = 1; i < v.Count; i++)
        {
            var value = v[i];
            var j = i;
            for (; j > 0 && Values.Compare(v[j - 1], value) > 0; j--) v[j] = v[j - 1];
            v[j] = value;
            step?.Invoke(Steps.Insert(v, j));
        }
    }

    public static void SelectionSort(List<object?> v, Action<string>? step)
    {
        for (var i = 0; i < v.Count - 1; i++)
        {
            var smallest = i;
            for (var j = i + 1; j < v.Count; j++)
            {
                if (Values.Compare(v[j], v[smallest]) < 0) smallest = j;
            }
            Swap(v, i, smallest);
            step?.Invoke(Steps.Select(v, i));
        }
    }

    public static void MergeSort(List<object?> v, Action<string>? step) =>
        MergeSort(v, new object?[v.Count], 0, v.Count, step);

    // Sorts v[from..to), using buffer as working space
    private static void MergeSort(List<object?> v, object?[] buffer, int from, int to, Action<string>? step)
    {
        if (to - from < 2) return;
        var middle = from + (to - from) / 2;
        MergeSort(v, buffer, from, middle, step);
        MergeSort(v, buffer, middle, to, step);

        var (left, right) = (from, middle);
        for (var i = from; i < to; i++)
        {
            var takeLeft = right == to || (left < middle && Values.Compare(v[left], v[right]) <= 0);
            buffer[i] = takeLeft ? v[left++] : v[right++];
        }
        step?.Invoke(Steps.Merge(v[from..middle], v[middle..to], [.. buffer[from..to]]));
        for (var i = from; i < to; i++) v[i] = buffer[i];
    }

    public static void QuickSort(List<object?> v, Action<string>? step) => QuickSort(v, 0, v.Count - 1, step);

    private static void QuickSort(List<object?> v, int low, int high, Action<string>? step)
    {
        while (low < high)
        {
            var pivot = v[low + (high - low) / 2];
            var (i, j) = (low, high);
            while (i <= j)
            {
                while (Values.Compare(v[i], pivot) < 0) i++;
                while (Values.Compare(v[j], pivot) > 0) j--;
                if (i <= j) Swap(v, i++, j--);
            }
            step?.Invoke(Steps.Partition(v, pivot, low, high));

            // Recurse into the smaller part only, so the recursion never gets deep
            if (j - low < high - i)
            {
                QuickSort(v, low, j, step);
                low = i;
            }
            else
            {
                QuickSort(v, i, high, step);
                high = j;
            }
        }
    }

    public static void HeapSort(List<object?> v, Action<string>? step)
    {
        for (var i = v.Count / 2 - 1; i >= 0; i--) SiftDown(v, i, v.Count);
        if (v.Count > 1) step?.Invoke(Steps.HeapBuilt(v));
        for (var end = v.Count - 1; end > 0; end--)
        {
            Swap(v, 0, end); // the largest goes last
            SiftDown(v, 0, end);
            step?.Invoke(Steps.HeapRemove(v, end));
        }
    }

    // Moves a value down until both of its children are smaller
    private static void SiftDown(List<object?> v, int root, int count)
    {
        while (2 * root + 1 < count)
        {
            var child = 2 * root + 1;
            if (child + 1 < count && Values.Compare(v[child + 1], v[child]) > 0) child++;
            if (Values.Compare(v[root], v[child]) >= 0) return;
            Swap(v, root, child);
            root = child;
        }
    }

    /// <summary>Counts how many times each value appears. Only for ints that are close to each other.</summary>
    public static void CountingSort(List<object?> v, Action<string>? step)
    {
        if (v.Count == 0) return;
        var smallest = v.Min(value => (BigInteger)value!);
        var range = v.Max(value => (BigInteger)value!) - smallest + 1;
        if (range > MaxCountingRange) throw new RuntimeException(Messages.CountingRange);

        var counts = new int[(int)range];
        foreach (var value in v) counts[(int)((BigInteger)value! - smallest)]++;

        var position = 0;
        for (var i = 0; i < counts.Length; i++)
        {
            if (counts[i] == 0) continue;
            step?.Invoke(Steps.Count(smallest + i, counts[i]));
            for (var j = 0; j < counts[i]; j++) v[position++] = smallest + i;
        }
    }

    /// <summary>Sorts ints by their last digit, then by the one before it, and so on.</summary>
    public static void RadixSort(List<object?> v, Action<string>? step)
    {
        if (v.Count == 0) return;

        // Subtracting the smallest value makes all of them positive
        var smallest = v.Min(value => (BigInteger)value!);
        var rest = v.Select(value => (BigInteger)value! - smallest).ToList();
        var largest = rest.Max();
        for (BigInteger unit = 1; unit <= largest; unit *= 10)
        {
            var buckets = Enumerable.Range(0, 10).Select(_ => new List<BigInteger>()).ToArray();
            foreach (var value in rest) buckets[(int)(value / unit % 10)].Add(value);
            rest = [.. buckets.SelectMany(bucket => bucket)];
            step?.Invoke(Steps.Radix(unit, smallest, rest.Select(value => value + smallest)));
        }
        for (var i = 0; i < v.Count; i++) v[i] = rest[i] + smallest;
    }
}
