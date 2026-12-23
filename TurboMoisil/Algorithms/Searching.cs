using TurboMoisil.Runtime;

namespace TurboMoisil.Algorithms;

public static class Searching
{
    /// <summary>The position of a value in a sorted list, or null.</summary>
    public static int? BinarySearch(List<object?> v, object? value, Action<string>? step)
    {
        var (low, high) = (0, v.Count - 1);
        while (low <= high)
        {
            var middle = low + (high - low) / 2;
            step?.Invoke(Steps.Search(low, high, middle, v[middle]));
            var order = Values.Compare(v[middle], value);
            switch (order)
            {
                case 0:
                    return middle;
                case < 0:
                    low = middle + 1;
                    break;
                default:
                    high = middle - 1;
                    break;
            }
        }
        return null;
    }
}
