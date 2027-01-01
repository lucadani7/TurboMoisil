using TurboMoisil.Runtime;

namespace TurboMoisil.SecondLook;

/// <summary>The same values in other orders.</summary>
public static class ListChanges
{
    private const int ShortLength = 4;

    // All of them for a short list, and otherwise the ones where mistakes are more frequent
    public static IEnumerable<List<object?>> Orders(List<object?> list)
    {
        if (list.Count <= ShortLength) return Permutations(list);
        List<object?> sorted = [.. list.Order(Values.Order)];
        List<object?> reversed = [.. Enumerable.Reverse(sorted)];
        return [sorted, reversed, [.. Enumerable.Reverse(list)], [.. list[1..], list[0]], [reversed[0], .. sorted[..^1]], [.. sorted[1..], sorted[0]]];
    }

    private static IEnumerable<List<object?>> Permutations(List<object?> list)
    {
        if (list.Count == 0) return [[]];
        return list.SelectMany((value, i) => Permutations([.. list[..i], .. list[(i + 1)..]]).Select(rest => (List<object?>)[value, .. rest]));
    }
}
