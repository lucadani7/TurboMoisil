namespace TurboMoisil.Language;

public sealed partial class TypeChecker
{
    private sealed record FixedFunction(string Signature, MoiType[] Parameters, MoiType Result);

    private static readonly MoiType IntList = new ArrayType(MoiType.Int);
    private static readonly MoiType Distances = new ArrayType(new OptionalType(MoiType.Int));

    // Functions that always take and return the same types
    private static readonly Dictionary<string, FixedFunction> FixedFunctions = new()
    {
        // Numbers
        ["gcd"] = new("gcd(int a, int b): int", [MoiType.Int, MoiType.Int], MoiType.Int),
        ["lcm"] = new("lcm(int a, int b): int", [MoiType.Int, MoiType.Int], MoiType.Int),
        ["primes"] = new("primes(int n): int[]", [MoiType.Int], IntList),
        ["isPrime"] = new("isPrime(int n): bool", [MoiType.Int], MoiType.Bool),
        ["factorize"] = new("factorize(int n): int[]", [MoiType.Int], IntList),
        ["powMod"] = new("powMod(int value, int exponent, int modulus): int", [MoiType.Int, MoiType.Int, MoiType.Int], MoiType.Int),
        ["fibonacci"] = new("fibonacci(int n): int", [MoiType.Int], MoiType.Int),

        // Texts
        ["kmp"] = new("kmp(string text, string pattern): int[]", [MoiType.String, MoiType.String], IntList),
        ["levenshtein"] = new("levenshtein(string a, string b): int", [MoiType.String, MoiType.String], MoiType.Int),
        ["longestCommonSubsequence"] =
            new("longestCommonSubsequence(string a, string b): string", [MoiType.String, MoiType.String], MoiType.String),

        // Dynamic programming
        ["knapsack"] = new("knapsack(int[] weights, int[] values, int capacity): int[]", [IntList, IntList, MoiType.Int], IntList),

        // Graphs
        ["graph"] = new("graph(int size): graph", [MoiType.Int], MoiType.Graph),
        ["digraph"] = new("digraph(int size): graph", [MoiType.Int], MoiType.Graph),
        ["totalCost"] = new("totalCost(graph g): int", [MoiType.Graph], MoiType.Int),
        ["bfs"] = new("bfs(graph g, int start): int[]", [MoiType.Graph, MoiType.Int], IntList),
        ["dfs"] = new("dfs(graph g, int start): int[]", [MoiType.Graph, MoiType.Int], IntList),
        ["dijkstra"] = new("dijkstra(graph g, int start): int?[]", [MoiType.Graph, MoiType.Int], Distances),
        ["shortestPath"] =
            new("shortestPath(graph g, int from, int to): int[]?", [MoiType.Graph, MoiType.Int, MoiType.Int], new OptionalType(IntList)),
        ["bellmanFord"] = new("bellmanFord(graph g, int start): int?[]", [MoiType.Graph, MoiType.Int], Distances),
        ["floydWarshall"] = new("floydWarshall(graph g): int?[][]", [MoiType.Graph], new ArrayType(Distances)),
        ["kruskal"] = new("kruskal(graph g): graph", [MoiType.Graph], MoiType.Graph),
        ["prim"] = new("prim(graph g): graph", [MoiType.Graph], MoiType.Graph),
        ["topologicalSort"] = new("topologicalSort(graph g): int[]", [MoiType.Graph], IntList)
    };

    // Shown when a call has the wrong number of arguments. T stands for any type.
    private static readonly Dictionary<string, (string Signature, int Min, int Max)> Builtins = new()
    {
        // Text and output
        ["print"] = ("print(values...): void", 0, int.MaxValue),
        ["concat"] = ("concat(values...): string", 0, int.MaxValue),

        // Lists
        ["len"] = ("len(T[] v): int", 1, 1),
        ["append"] = ("append(T[] v, T value): void", 2, 2),
        ["range"] = ("range(int from, int to, int step): int[], where step is optional", 2, 3),
        ["equals"] = ("equals(a, b): bool, for two lists or two bitsets", 2, 2),
        ["compare"] = ("compare(T[] a, T[] b): int", 2, 2),
        ["mismatch"] = ("mismatch(T[] a, T[] b): int?", 2, 2),
        ["fill"] = ("fill(T[] v, T value): void", 2, 2),
        ["copyOf"] = ("copyOf(v), for a list or a bitset", 1, 1),
        ["copyOfRange"] = ("copyOfRange(T[] v, int from, int to): T[]", 3, 3),
        ["sort"] = ("sort(T[] v): void", 1, 1),
        ["bubbleSort"] = ("bubbleSort(T[] v): void", 1, 1),
        ["insertionSort"] = ("insertionSort(T[] v): void", 1, 1),
        ["selectionSort"] = ("selectionSort(T[] v): void", 1, 1),
        ["mergeSort"] = ("mergeSort(T[] v): void", 1, 1),
        ["quickSort"] = ("quickSort(T[] v): void", 1, 1),
        ["heapSort"] = ("heapSort(T[] v): void", 1, 1),
        ["binarySearch"] = ("binarySearch(T[] v, T value): int?", 2, 2),
        ["longestIncreasingSubsequence"] = ("longestIncreasingSubsequence(T[] v): T[]", 1, 1),

        // Bitsets
        ["bitset"] = ("bitset(int size): bitset, where size is optional and only reserves space", 0, 1),
        ["cardinality"] = ("cardinality(bitset b): int", 1, 1),
        ["nextSetBit"] = ("nextSetBit(bitset b, int from): int?", 2, 2),
        ["nextClearBit"] = ("nextClearBit(bitset b, int from): int", 2, 2),
        ["flip"] = ("flip(bitset b, int from, int to): void", 3, 3),

        // Graphs
        ["addEdge"] = ("addEdge(graph g, int from, int to, int cost): void, where cost is optional", 3, 4),

        // Numbers
        ["div"] = ("div(a, b): rational, or the wider type of a and b", 2, 2),
        ["intdiv"] = ("intdiv(int a, int b): int", 2, 2),
        ["sqrt"] = ("sqrt(x): expr, or double for a double", 1, 1),

        // Conversions
        ["int"] = ("int(x): int", 1, 1),
        ["rational"] = ("rational(x): rational", 1, 1),
        ["double"] = ("double(x): double", 1, 1),
        ["complex"] = ("complex(real, imaginary): complex, where imaginary is optional", 1, 2),
        ["expr"] = ("expr(x): expr", 1, 1)
    };

    private MoiType CheckBuiltin(CallExpr call)
    {
        if (FixedFunctions.TryGetValue(call.Function, out var function)) return CheckFixedFunction(call, function);
        if (!Builtins.TryGetValue(call.Function, out var builtin))
        {
            throw Error(call, Messages.UnknownFunction(call.Function));
        }
        var args = call.Arguments;
        if (args.Count < builtin.Min || args.Count > builtin.Max) throw Error(call, Messages.Usage(builtin.Signature));

        switch (call.Function)
        {
            case "print":
                foreach (var argument in args) CheckValue(argument);
                return MoiType.Void;

            case "concat":
                foreach (var argument in args) CheckValue(argument);
                return MoiType.String;

            case "len":
                var measured = CheckNotNull(args[0]);
                return measured is ArrayType || measured == MoiType.String
                    ? MoiType.Int
                    : throw Error(args[0], Messages.ExpectedList(measured));

            case "append" or "fill":
                var list = CheckListArgument(args[0]);
                if (list.HasUnknown) CheckValue(args[1]);
                else Expect(args[1], list.Element);
                return MoiType.Void;

            case "range":
                foreach (var argument in args) Expect(argument, MoiType.Int);
                if (args.Count == 3) RequireNotZeroStep(args[2]);
                return new ArrayType(MoiType.Int);

            case "equals":
                if (CheckListOrBitSet(args[0]) == MoiType.BitSet) Expect(args[1], MoiType.BitSet);
                else CheckSameLists(args);
                return MoiType.Bool;

            case "compare":
                RequireOrdered(CheckSameLists(args), args[0]);
                return MoiType.Int;

            case "mismatch":
                CheckSameLists(args);
                return new OptionalType(MoiType.Int);

            case "copyOf":
                return CheckListOrBitSet(args[0]);

            case "copyOfRange":
                Expect(args[1], MoiType.Int);
                Expect(args[2], MoiType.Int);
                return CheckListArgument(args[0]);

            case "sort" or "bubbleSort" or "insertionSort" or "selectionSort"
                or "mergeSort" or "quickSort" or "heapSort":
                RequireOrdered(CheckListArgument(args[0]).Element, args[0]);
                return MoiType.Void;

            case "longestIncreasingSubsequence":
                var sequence = CheckListArgument(args[0]);
                RequireOrdered(sequence.Element, args[0]);
                return sequence;

            case "binarySearch":
                var searched = CheckListArgument(args[0]).Element;
                RequireOrdered(searched, args[0]);
                Expect(args[1], searched);
                return new OptionalType(MoiType.Int);

            case "addEdge":
                Expect(args[0], MoiType.Graph);
                foreach (var argument in args.Skip(1)) Expect(argument, MoiType.Int);
                return MoiType.Void;

            case "bitset":
                if (args.Count == 1) Expect(args[0], MoiType.Int);
                return MoiType.BitSet;

            case "cardinality":
                Expect(args[0], MoiType.BitSet);
                return MoiType.Int;

            case "nextSetBit" or "nextClearBit":
                Expect(args[0], MoiType.BitSet);
                Expect(args[1], MoiType.Int);
                return call.Function == "nextSetBit" ? new OptionalType(MoiType.Int) : MoiType.Int;

            case "flip":
                Expect(args[0], MoiType.BitSet);
                Expect(args[1], MoiType.Int);
                Expect(args[2], MoiType.Int);
                return MoiType.Void;

            case "div":
                return CheckDivision(call);

            case "intdiv":
                Expect(args[0], MoiType.Int);
                Expect(args[1], MoiType.Int);
                RequireNotZero(args[1]);
                return MoiType.Int;

            // Exact until a double appears
            case "sqrt":
                var root = CheckNumeric(args[0], call);
                return root == MoiType.Double || root == MoiType.Complex ? root : MoiType.Expr;

            case "complex":
                if (args.Count == 1)
                {
                    CheckNumeric(args[0], call);
                }
                else
                {
                    Expect(args[0], MoiType.Double);
                    Expect(args[1], MoiType.Double);
                }
                return MoiType.Complex;

            case "expr":
                CheckNumeric(args[0], call);
                return MoiType.Expr;

            // int, rational, double. An expr may still fail when the program runs, if it has symbols.
            default:
                var source = CheckNumeric(args[0], call);
                if (source == MoiType.Complex || source == MoiType.Symbol)
                {
                    throw Error(args[0], Messages.CannotConvert(source, call.Function));
                }
                return new SimpleType(call.Function);
        }
    }

    private MoiType CheckFixedFunction(CallExpr call, FixedFunction function)
    {
        if (call.Arguments.Count != function.Parameters.Length) throw Error(call, Messages.Usage(function.Signature));
        for (var i = 0; i < function.Parameters.Length; i++) Expect(call.Arguments[i], function.Parameters[i]);
        return function.Result;
    }

    private MoiType CheckDivision(CallExpr call)
    {
        var left = CheckNumeric(call.Arguments[0], call);
        var right = CheckNumeric(call.Arguments[1], call);
        RequireNotZero(call.Arguments[1]);
        var result = ArithmeticType(left, right)!; // both are numeric
        return result == MoiType.Int ? MoiType.Rational : result;
    }

    private MoiType CheckNumeric(Expr argument, CallExpr call)
    {
        var type = CheckNotNull(argument);
        return type.IsNumber || type.IsSymbolic
            ? type
            : throw Error(argument, Messages.ExpectedNumber(call.Function, type));
    }

    private ArrayType CheckListArgument(Expr argument)
    {
        var type = CheckNotNull(argument);
        return type as ArrayType ?? throw Error(argument, Messages.ExpectedList(type));
    }

    private MoiType CheckListOrBitSet(Expr argument)
    {
        var type = CheckNotNull(argument);
        return type is ArrayType || type == MoiType.BitSet
            ? type
            : throw Error(argument, Messages.ExpectedListOrBitSet(type));
    }

    // Returns the type of the elements
    private MoiType CheckSameLists(IReadOnlyList<Expr> args)
    {
        var left = CheckListArgument(args[0]);
        var right = CheckListArgument(args[1]);
        return MoiType.Common(left, right) is ArrayType common
            ? common.Element
            : throw Error(args[1], Messages.WrongType(left, right));
    }

    private static void RequireOrdered(MoiType element, Expr position)
    {
        var isOrdered = element.IsRealNumber || element == MoiType.String || element == MoiType.Unknown;
        if (!isOrdered) throw Error(position, Messages.NotOrdered(element));
    }

    private static void RequireNotZeroStep(Expr step)
    {
        if (step is IntegerExpr { Value.IsZero: true }) throw Error(step, Messages.ZeroStep);
    }
}
