namespace TurboMoisil.Language;

public sealed partial class TypeChecker
{
    private sealed record FixedFunction(string Signature, MoiType[] Parameters, MoiType Result);

    private static readonly MoiType IntList = new ArrayType(MoiType.Int);
    private static readonly MoiType IntRows = new ArrayType(IntList);
    private static readonly MoiType RationalList = new ArrayType(MoiType.Rational);
    private static readonly MoiType PointList = new ArrayType(MoiType.Point);
    private static readonly MoiType[] TwoPoints = [MoiType.Point, MoiType.Point];
    private static readonly MoiType[] FourPoints = [.. TwoPoints, .. TwoPoints];
    private static readonly MoiType Distances = new ArrayType(new OptionalType(MoiType.Int));

    // Functions that always take and return the same types
    private static readonly Dictionary<string, FixedFunction> FixedFunctions = new()
    {
        // Explanations
        ["showSteps"] = new("showSteps(): void", [], MoiType.Void),
        ["hideSteps"] = new("hideSteps(): void", [], MoiType.Void),

        // Numbers
        ["gcd"] = new("gcd(int a, int b): int", [MoiType.Int, MoiType.Int], MoiType.Int),
        ["lcm"] = new("lcm(int a, int b): int", [MoiType.Int, MoiType.Int], MoiType.Int),
        ["primes"] = new("primes(int n): int[]", [MoiType.Int], IntList),
        ["isPrime"] = new("isPrime(int n): bool", [MoiType.Int], MoiType.Bool),
        ["factorize"] = new("factorize(int n): int[]", [MoiType.Int], IntList),
        ["powMod"] = new("powMod(int value, int exponent, int modulus): int", [MoiType.Int, MoiType.Int, MoiType.Int], MoiType.Int),
        ["fibonacci"] = new("fibonacci(int n): int", [MoiType.Int], MoiType.Int),
        ["countingSort"] = new("countingSort(int[] v): void", [IntList], MoiType.Void),
        ["radixSort"] = new("radixSort(int[] v): void", [IntList], MoiType.Void),
        ["extendedGcd"] = new("extendedGcd(int a, int b): int[], with [gcd, x, y]", [MoiType.Int, MoiType.Int], IntList),
        ["modInverse"] = new("modInverse(int value, int modulus): int?", [MoiType.Int, MoiType.Int], new OptionalType(MoiType.Int)),
        ["totient"] = new("totient(int n): int", [MoiType.Int], MoiType.Int),
        ["chineseRemainder"] =
            new("chineseRemainder(int[] remainders, int[] moduli): int?", [IntList, IntList], new OptionalType(MoiType.Int)),
        ["gauss"] =
            new("gauss(rational[][] coefficients, rational[] constants): rational[]?",
                [new ArrayType(RationalList), RationalList], new OptionalType(RationalList)),

        // Counting and backtracking
        ["binomial"] = new("binomial(int n, int k): int", [MoiType.Int, MoiType.Int], MoiType.Int),
        ["partitions"] = new("partitions(int n): int[][]", [MoiType.Int], IntRows),
        ["countPartitions"] = new("countPartitions(int n): int", [MoiType.Int], MoiType.Int),
        ["hanoi"] = new("hanoi(int disks): int[][], with [from, to] pairs", [MoiType.Int], IntRows),
        ["queens"] = new("queens(int n): int[][]", [MoiType.Int], IntRows),
        ["knightTour"] = new("knightTour(int n): int[][]?", [MoiType.Int], new OptionalType(IntRows)),

        // Texts
        ["kmp"] = new("kmp(string text, string pattern): int[]", [MoiType.String, MoiType.String], IntList),
        ["levenshtein"] = new("levenshtein(string a, string b): int", [MoiType.String, MoiType.String], MoiType.Int),
        ["longestCommonSubsequence"] =
            new("longestCommonSubsequence(string a, string b): string", [MoiType.String, MoiType.String], MoiType.String),

        // Dynamic programming
        ["knapsack"] = new("knapsack(int[] weights, int[] values, int capacity): int[]", [IntList, IntList, MoiType.Int], IntList),
        ["subsetSum"] = new("subsetSum(int[] numbers, int sum): int[]?", [IntList, MoiType.Int], new OptionalType(IntList)),
        ["coinChange"] = new("coinChange(int[] coins, int sum): int[]?", [IntList, MoiType.Int], new OptionalType(IntList)),
        ["matrixChain"] = new("matrixChain(int[] sizes): int", [IntList], MoiType.Int),
        ["matrixChainOrder"] = new("matrixChainOrder(int[] sizes): string", [IntList], MoiType.String),
        ["activitySelection"] = new("activitySelection(int[] starts, int[] ends): int[]", [IntList, IntList], IntList),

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
        ["topologicalSort"] = new("topologicalSort(graph g): int[]", [MoiType.Graph], IntList),
        ["components"] = new("components(graph g): int[][]", [MoiType.Graph], IntRows),
        ["strongComponents"] = new("strongComponents(graph g): int[][]", [MoiType.Graph], IntRows),
        ["criticalNodes"] = new("criticalNodes(graph g): int[]", [MoiType.Graph], IntList),
        ["criticalEdges"] = new("criticalEdges(graph g): int[][], with [from, to] pairs", [MoiType.Graph], IntRows),
        ["isBipartite"] = new("isBipartite(graph g): bool", [MoiType.Graph], MoiType.Bool),
        ["bipartition"] = new("bipartition(graph g): int[][]?", [MoiType.Graph], new OptionalType(IntRows)),
        ["eulerianCycle"] = new("eulerianCycle(graph g): int[]?", [MoiType.Graph], new OptionalType(IntList)),
        ["eulerianPath"] = new("eulerianPath(graph g): int[]?", [MoiType.Graph], new OptionalType(IntList)),
        ["hamiltonianCycle"] = new("hamiltonianCycle(graph g): int[]?", [MoiType.Graph], new OptionalType(IntList)),
        ["hamiltonianPath"] = new("hamiltonianPath(graph g): int[]?", [MoiType.Graph], new OptionalType(IntList)),
        ["maxFlow"] = new("maxFlow(graph g, int source, int sink): int", [MoiType.Graph, MoiType.Int, MoiType.Int], MoiType.Int),
        ["minCostMaxFlow"] =
            new("minCostMaxFlow(graph g, int[] capacities, int source, int sink): int[], with [flow, cost]",
                [MoiType.Graph, IntList, MoiType.Int, MoiType.Int], IntList),
        ["maxMatching"] = new("maxMatching(graph g): int[][], with pairs of nodes", [MoiType.Graph], IntRows),
        ["lee"] =
            new("lee(int[][] maze, int startRow, int startColumn, int endRow, int endColumn): int[][]?, with [row, column] pairs",
                [IntRows, MoiType.Int, MoiType.Int, MoiType.Int, MoiType.Int], new OptionalType(IntRows)),

        // Geometry
        ["point"] = new("point(rational x, rational y): point", [MoiType.Rational, MoiType.Rational], MoiType.Point),
        ["getX"] = new("getX(point p): rational", [MoiType.Point], MoiType.Rational),
        ["getY"] = new("getY(point p): rational", [MoiType.Point], MoiType.Rational),
        ["squaredDistance"] = new("squaredDistance(point a, point b): rational", TwoPoints, MoiType.Rational),
        ["orientation"] =
            new("orientation(point a, point b, point c): int, 1 for a left turn, -1 for a right turn", [.. TwoPoints, MoiType.Point], MoiType.Int),
        ["slope"] = new("slope(point a, point b): rational?", TwoPoints, new OptionalType(MoiType.Rational)),
        ["lineEquation"] = new("lineEquation(point a, point b): int[], with [a, b, c] from ax + by + c = 0", TwoPoints, IntList),
        ["lineIntersection"] =
            new("lineIntersection(point a, point b, point c, point d): point?", FourPoints, new OptionalType(MoiType.Point)),
        ["segmentsIntersect"] = new("segmentsIntersect(point a, point b, point c, point d): bool", FourPoints, MoiType.Bool),
        ["segmentIntersection"] =
            new("segmentIntersection(point a, point b, point c, point d): point?", FourPoints, new OptionalType(MoiType.Point)),
        ["polygonArea"] = new("polygonArea(point[] corners): rational", [PointList], MoiType.Rational),
        ["convexHull"] = new("convexHull(point[] points): point[]", [PointList], PointList),
        ["graham"] = new("graham(point[] points): point[]", [PointList], PointList),
        ["jarvis"] = new("jarvis(point[] points): point[]", [PointList], PointList)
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
        ["maxSubarray"] = ("maxSubarray(T[] v): T[]", 1, 1),
        ["permutations"] = ("permutations(T[] v): T[][]", 1, 1),
        ["arrangements"] = ("arrangements(T[] v, int k): T[][]", 2, 2),
        ["combinations"] = ("combinations(T[] v, int k): T[][]", 2, 2),
        ["subsets"] = ("subsets(T[] v): T[][]", 1, 1),
        ["setPartitions"] = ("setPartitions(T[] v): T[][][]", 1, 1),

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

            case "maxSubarray":
                var summed = CheckListArgument(args[0]);
                return summed.Element.IsRealNumber
                    ? summed
                    : throw Error(args[0], Messages.ExpectedNumber(call.Function, summed));

            case "permutations" or "arrangements" or "combinations" or "subsets" or "setPartitions":
                var chosen = new ArrayType(CheckListArgument(args[0]));
                if (args.Count == 2) Expect(args[1], MoiType.Int);
                return call.Function == "setPartitions" ? new ArrayType(chosen) : chosen;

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
