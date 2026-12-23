using TurboMoisil.Runtime;

namespace TurboMoisil.Algorithms;

/// <summary>Classic sorting algorithms. All of them sort the given list in place.</summary>
public static class Sorting
{
    private static void Swap(List<object?> v, int i, int j) => (v[i], v[j]) = (v[j], v[i]);

    public static void BubbleSort(List<object?> v)
    {
        for (var end = v.Count - 1; end > 0; end--)
        {
            var swapped = false;
            for (var i = 0; i < end; i++)
            {
                if (Values.Compare(v[i], v[i + 1]) <= 0) continue;
                Swap(v, i, i + 1);
                swapped = true;
            }
            if (!swapped) return; // already sorted
        }
    }

    public static void InsertionSort(List<object?> v)
    {
        for (var i = 1; i < v.Count; i++)
        {
            var value = v[i];
            var j = i;
            for (; j > 0 && Values.Compare(v[j - 1], value) > 0; j--) v[j] = v[j - 1];
            v[j] = value;
        }
    }

    public static void SelectionSort(List<object?> v)
    {
        for (var i = 0; i < v.Count - 1; i++)
        {
            var smallest = i;
            for (var j = i + 1; j < v.Count; j++)
            {
                if (Values.Compare(v[j], v[smallest]) < 0) smallest = j;
            }
            Swap(v, i, smallest);
        }
    }

    public static void MergeSort(List<object?> v) => MergeSort(v, new object?[v.Count], 0, v.Count);

    // Sorts v[from..to), using buffer as working space
    private static void MergeSort(List<object?> v, object?[] buffer, int from, int to)
    {
        if (to - from < 2) return;
        var middle = from + (to - from) / 2;
        MergeSort(v, buffer, from, middle);
        MergeSort(v, buffer, middle, to);

        var (left, right) = (from, middle);
        for (var i = from; i < to; i++)
        {
            var takeLeft = right == to || (left < middle && Values.Compare(v[left], v[right]) <= 0);
            buffer[i] = takeLeft ? v[left++] : v[right++];
        }
        for (var i = from; i < to; i++) v[i] = buffer[i];
    }

    public static void QuickSort(List<object?> v) => QuickSort(v, 0, v.Count - 1);

    private static void QuickSort(List<object?> v, int low, int high)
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

            // Recurse into the smaller part only, so the recursion never gets deep
            if (j - low < high - i)
            {
                QuickSort(v, low, j);
                low = i;
            }
            else
            {
                QuickSort(v, i, high);
                high = j;
            }
        }
    }

    public static void HeapSort(List<object?> v)
    {
        for (var i = v.Count / 2 - 1; i >= 0; i--) SiftDown(v, i, v.Count);
        for (var end = v.Count - 1; end > 0; end--)
        {
            Swap(v, 0, end); // the largest goes last
            SiftDown(v, 0, end);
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
}
