namespace TurboMoisil.Language;

/// <summary>The built-in functions that change their first argument, so they do not work on a constant.</summary>
public static class ChangingFunctions
{
    private static readonly HashSet<string> Names =
    [
        "append", "insert", "remove", "removeAt", "removeAll", "clear", "fill", "reverse", "rotate", "shuffle",
        "sort", "sortBy", "bubbleSort", "insertionSort", "selectionSort", "mergeSort", "quickSort", "heapSort", "countingSort", "radixSort",
        "nextPermutation", "previousPermutation", "push", "pop", "enqueue", "dequeue", "add", "update", "increase", "flip", "addEdge"
    ];

    public static bool Contains(string function) => Names.Contains(function);
}
