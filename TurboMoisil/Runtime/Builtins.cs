using System.Numerics;
using TurboMoisil.Algorithms;
using TurboMoisil.Language;

namespace TurboMoisil.Runtime;

/// <summary>The built-in functions, except print. The type checker has already checked the arguments.</summary>
public static class Builtins
{
    private const int MaxListSize = 100_000_000;
    private const int MaxGraphSize = 10_000_000;

    public static object? Call(string function, object?[] args)
    {
        switch (function)
        {
            case "concat": return string.Concat(args.Select(Values.Format));

            // Lists
            case "len": return (BigInteger)(args[0] is string s ? s.Length : List(args[0]).Count);
            case "append": List(args[0]).Add(args[1]); return null;
            case "range": return Range(Int(args[0]), Int(args[1]), args.Length == 3 ? Int(args[2]) : 1);
            case "equals": return Values.AreEqual(args[0], args[1]);
            case "compare": return (BigInteger)Values.Compare(args[0], args[1]);
            case "mismatch": return Index(Values.FirstDifference(List(args[0]), List(args[1])));
            case "fill": Fill(List(args[0]), args[1]); return null;
            case "copyOf": return args[0] is BitSet bits ? bits.Copy() : new List<object?>(List(args[0]));
            case "copyOfRange": return CopyOfRange(List(args[0]), Int(args[1]), Int(args[2]));
            case "sort": List(args[0]).Sort(Values.Compare); return null;
            case "bubbleSort": Sorting.BubbleSort(List(args[0])); return null;
            case "insertionSort": Sorting.InsertionSort(List(args[0])); return null;
            case "selectionSort": Sorting.SelectionSort(List(args[0])); return null;
            case "mergeSort": Sorting.MergeSort(List(args[0])); return null;
            case "quickSort": Sorting.QuickSort(List(args[0])); return null;
            case "heapSort": Sorting.HeapSort(List(args[0])); return null;
            case "binarySearch": return Index(BinarySearch(List(args[0]), args[1]));

            case "longestIncreasingSubsequence": return DynamicProgramming.LongestIncreasingSubsequence(List(args[0]));

            // Bitsets
            case "bitset": return new BitSet(args.Length == 0 ? 0 : BitIndex(args[0]));
            case "cardinality": return (BigInteger)Bits(args[0]).Cardinality();
            case "nextSetBit": return Index(Bits(args[0]).NextSetBit(BitIndex(args[1])));
            case "nextClearBit": return (BigInteger)Bits(args[0]).NextClearBit(BitIndex(args[1]));
            case "flip": Bits(args[0]).Flip(BitIndex(args[1]), BitIndex(args[2])); return null;

            // Numbers
            case "div": return Arithmetic.Divide(args[0]!, args[1]!);
            case "intdiv": return Arithmetic.DivideIntegers(Int(args[0]), Int(args[1]));
            case "gcd": return BigInteger.GreatestCommonDivisor(Int(args[0]), Int(args[1]));
            case "lcm": return NumberTheory.Lcm(Int(args[0]), Int(args[1]));
            case "primes": return ToList(NumberTheory.Primes(Int(args[0])));
            case "isPrime": return NumberTheory.IsPrime(Int(args[0]));
            case "factorize": return ToList(NumberTheory.Factorize(Int(args[0])));
            case "powMod": return NumberTheory.PowMod(Int(args[0]), Int(args[1]), Int(args[2]));
            case "fibonacci": return NumberTheory.Fibonacci(Int(args[0]));
            case "sqrt": return Arithmetic.SquareRoot(args[0]!);
            case "complex" when args.Length == 2: return new Complex((double)args[0]!, (double)args[1]!);
            case "int" or "rational" or "double" or "complex": return Arithmetic.Convert(args[0]!, function);
            case "expr": throw new RuntimeException(Messages.SymbolicNotReady);

            // Texts
            case "kmp": return ToList(TextAlgorithms.Kmp(Text(args[0]), Text(args[1])));
            case "levenshtein": return (BigInteger)TextAlgorithms.Levenshtein(Text(args[0]), Text(args[1]));
            case "longestCommonSubsequence": return TextAlgorithms.LongestCommonSubsequence(Text(args[0]), Text(args[1]));

            // Dynamic programming
            case "knapsack": return ToList(DynamicProgramming.Knapsack(Ints(args[0]), Ints(args[1]), Int(args[2])));

            // Graphs
            case "graph" or "digraph": return NewGraph(Int(args[0]), function == "digraph");
            case "addEdge":
                GraphOf(args[0]).AddEdge(Node(args[0], args[1]), Node(args[0], args[2]), args.Length == 4 ? Int(args[3]) : 1);
                return null;
            case "totalCost":
                return GraphOf(args[0]).Edges.Aggregate(BigInteger.Zero, (sum, edge) => sum + edge.Cost);
            case "bfs": return ToList(GraphAlgorithms.BreadthFirst(GraphOf(args[0]), Node(args[0], args[1])));
            case "dfs": return ToList(GraphAlgorithms.DepthFirst(GraphOf(args[0]), Node(args[0], args[1])));
            case "dijkstra": return ToList(GraphAlgorithms.Dijkstra(GraphOf(args[0]), Node(args[0], args[1])));
            case "bellmanFord": return ToList(GraphAlgorithms.BellmanFord(GraphOf(args[0]), Node(args[0], args[1])));
            case "floydWarshall": return ToRows(GraphAlgorithms.FloydWarshall(GraphOf(args[0])));
            case "shortestPath":
                var path = GraphAlgorithms.ShortestPath(GraphOf(args[0]), Node(args[0], args[1]), Node(args[0], args[2]));
                return path is null ? null : ToList(path);
            case "kruskal": return GraphAlgorithms.Kruskal(GraphOf(args[0]));
            case "prim": return GraphAlgorithms.Prim(GraphOf(args[0]));
            case "topologicalSort": return ToList(GraphAlgorithms.TopologicalSort(GraphOf(args[0])));

            default: throw new ArgumentException($"Unknown function {function}");
        }
    }

    private static List<object?> List(object? value) => (List<object?>)value!;
    private static string Text(object? value) => (string)value!;
    private static Graph GraphOf(object? value) => (Graph)value!;
    private static List<BigInteger> Ints(object? value) => [.. List(value).Select(Int)];
    private static BitSet Bits(object? value) => (BitSet)value!;
    private static BigInteger Int(object? value) => (BigInteger)value!;
    private static object? Index(int? value) => value is { } index ? (BigInteger)index : null;

    private static List<object?> ToList(IEnumerable<int> items) => [.. items.Select(item => (object?)(BigInteger)item)];
    private static List<object?> ToList(IEnumerable<BigInteger> items) => [.. items.Select(item => (object?)item)];
    private static List<object?> ToList(IEnumerable<BigInteger?> items) => [.. items.Select(item => (object?)item)];

    private static List<object?> ToRows(BigInteger?[,] table)
    {
        var rows = new List<object?>();
        for (var i = 0; i < table.GetLength(0); i++)
        {
            var row = new List<object?>();
            for (var j = 0; j < table.GetLength(1); j++) row.Add(table[i, j]);
            rows.Add(row);
        }
        return rows;
    }

    private static Graph NewGraph(BigInteger size, bool isDirected)
    {
        if (size.Sign < 0) throw new RuntimeException(Messages.CannotBeNegative("size"));
        if (size > MaxGraphSize) throw new RuntimeException(Messages.NumberTooLarge);
        return new Graph((int)size, isDirected);
    }

    private static int Node(object? graph, object? value)
    {
        var node = Int(value);
        var size = GraphOf(graph).Size;
        return node.Sign >= 0 && node < size ? (int)node : throw new RuntimeException(Messages.NoSuchNode(node, size));
    }

    public static int BitIndex(object? value)
    {
        var index = Int(value);
        return index.Sign >= 0 && index <= int.MaxValue
            ? (int)index
            : throw new RuntimeException(Messages.InvalidBitIndex(index));
    }

    private static List<object?> Range(BigInteger from, BigInteger to, BigInteger step)
    {
        if (step.IsZero) throw new RuntimeException(Messages.ZeroStep);

        // The number of steps, rounded up
        var count = BigInteger.Max(0, (to - from + step - step.Sign) / step);
        if (count > MaxListSize) throw new RuntimeException(Messages.NumberTooLarge);

        var result = new List<object?>((int)count);
        for (var i = 0; i < count; i++) result.Add(from + i * step);
        return result;
    }

    private static void Fill(List<object?> list, object? value)
    {
        for (var i = 0; i < list.Count; i++) list[i] = value;
    }

    private static List<object?> CopyOfRange(List<object?> list, BigInteger from, BigInteger to)
    {
        if (from.Sign < 0 || from > to || to > list.Count)
        {
            throw new RuntimeException(Messages.InvalidRange(from, to, list.Count));
        }
        return list.GetRange((int)from, (int)(to - from));
    }

    private static int? BinarySearch(List<object?> list, object? value)
    {
        var (low, high) = (0, list.Count - 1);
        while (low <= high)
        {
            var middle = low + (high - low) / 2;
            var order = Values.Compare(list[middle], value);
            if (order == 0) return middle;
            if (order < 0) low = middle + 1;
            else high = middle - 1;
        }
        return null;
    }
}
