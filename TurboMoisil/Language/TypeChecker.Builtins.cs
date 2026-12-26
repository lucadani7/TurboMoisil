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

        // Formulas
        ["simplify"] = new("simplify(expr f): expr", [MoiType.Expr], MoiType.Expr),
        ["expand"] = new("expand(expr f): expr", [MoiType.Expr], MoiType.Expr),
        ["substitute"] =
            new("substitute(expr f, symbol x, expr value): expr", [MoiType.Expr, MoiType.Symbol, MoiType.Expr], MoiType.Expr),
        ["factor"] = new("factor(expr f): expr", [MoiType.Expr], MoiType.Expr),
        ["degree"] = new("degree(expr f, symbol x): int", [MoiType.Expr, MoiType.Symbol], MoiType.Int),
        ["coefficients"] =
            new("coefficients(expr f, symbol x): expr[], from the largest power", [MoiType.Expr, MoiType.Symbol], new ArrayType(MoiType.Expr)),
        ["horner"] =
            new("horner(expr f, symbol x, expr value): expr[], with the coefficients of the quotient and the remainder",
                [MoiType.Expr, MoiType.Symbol, MoiType.Expr], new ArrayType(MoiType.Expr)),
        ["quotient"] = new("quotient(expr f, expr g, symbol x): expr", [MoiType.Expr, MoiType.Expr, MoiType.Symbol], MoiType.Expr),
        ["remainder"] = new("remainder(expr f, expr g, symbol x): expr", [MoiType.Expr, MoiType.Expr, MoiType.Symbol], MoiType.Expr),
        ["commonFactor"] = new("commonFactor(expr f, expr g): expr", [MoiType.Expr, MoiType.Expr], MoiType.Expr),
        ["limit"] = new("limit(expr f, symbol x, expr point): expr", [MoiType.Expr, MoiType.Symbol, MoiType.Expr], MoiType.Expr),
        ["limitLeft"] = new("limitLeft(expr f, symbol x, expr point): expr", [MoiType.Expr, MoiType.Symbol, MoiType.Expr], MoiType.Expr),
        ["limitRight"] = new("limitRight(expr f, symbol x, expr point): expr", [MoiType.Expr, MoiType.Symbol, MoiType.Expr], MoiType.Expr),
        ["taylor"] =
            new("taylor(expr f, symbol x, expr point, int degree): expr", [MoiType.Expr, MoiType.Symbol, MoiType.Expr, MoiType.Int], MoiType.Expr),
        ["laurent"] =
            new("laurent(expr f, symbol x, expr point, int degree): expr", [MoiType.Expr, MoiType.Symbol, MoiType.Expr, MoiType.Int], MoiType.Expr),
        ["residue"] = new("residue(expr f, symbol x, expr point): expr", [MoiType.Expr, MoiType.Symbol, MoiType.Expr], MoiType.Expr),
        ["laplace"] = new("laplace(expr f, symbol t, symbol s): expr", [MoiType.Expr, MoiType.Symbol, MoiType.Symbol], MoiType.Expr),
        ["inverseLaplace"] =
            new("inverseLaplace(expr f, symbol s, symbol t): expr", [MoiType.Expr, MoiType.Symbol, MoiType.Symbol], MoiType.Expr),
        ["zTransform"] = new("zTransform(expr f, symbol n, symbol z): expr", [MoiType.Expr, MoiType.Symbol, MoiType.Symbol], MoiType.Expr),
        ["inverseZTransform"] =
            new("inverseZTransform(expr f, symbol z, symbol n): expr", [MoiType.Expr, MoiType.Symbol, MoiType.Symbol], MoiType.Expr),
        ["legendre"] = new("legendre(int n, expr x): expr", [MoiType.Int, MoiType.Expr], MoiType.Expr),
        ["besselJ"] = new("besselJ(double order, double x): double", [MoiType.Double, MoiType.Double], MoiType.Double),
        ["besselY"] = new("besselY(int order, double x): double", [MoiType.Int, MoiType.Double], MoiType.Double),
        // Matrices
        ["identity"] = new("identity(int n): matrix", [MoiType.Int], MoiType.Matrix),
        ["rows"] = new("rows(matrix A): int", [MoiType.Matrix], MoiType.Int),
        ["columns"] = new("columns(matrix A): int", [MoiType.Matrix], MoiType.Int),
        ["transpose"] = new("transpose(matrix A): matrix", [MoiType.Matrix], MoiType.Matrix),
        ["trace"] = new("trace(matrix A): expr", [MoiType.Matrix], MoiType.Expr),
        ["determinant"] = new("determinant(matrix A): expr", [MoiType.Matrix], MoiType.Expr),
        ["inverse"] = new("inverse(matrix A): matrix", [MoiType.Matrix], MoiType.Matrix),
        ["rank"] = new("rank(matrix A): int", [MoiType.Matrix], MoiType.Int),
        ["rowEchelon"] = new("rowEchelon(matrix A): matrix", [MoiType.Matrix], MoiType.Matrix),
        ["characteristicPolynomial"] =
            new("characteristicPolynomial(matrix A, symbol x): expr", [MoiType.Matrix, MoiType.Symbol], MoiType.Expr),
        ["eigenvalues"] = new("eigenvalues(matrix A): expr[]", [MoiType.Matrix], new ArrayType(MoiType.Expr)),
        ["eigenvectors"] =
            new("eigenvectors(matrix A, expr value): expr[][]", [MoiType.Matrix, MoiType.Expr], new ArrayType(new ArrayType(MoiType.Expr))),
        ["diagonalize"] = new("diagonalize(matrix A): matrix[], with P and D, where A = P*D*P**-1", [MoiType.Matrix], new ArrayType(MoiType.Matrix)),

        ["expandLog"] = new("expandLog(expr f): expr", [MoiType.Expr], MoiType.Expr),
        ["combineLog"] = new("combineLog(expr f): expr", [MoiType.Expr], MoiType.Expr),
        ["conditions"] = new("conditions(expr f): string[]", [MoiType.Expr], new ArrayType(MoiType.String)),

        // Counting and backtracking
        ["binomial"] = new("binomial(int n, int k): int", [MoiType.Int, MoiType.Int], MoiType.Int),
        ["partitions"] = new("partitions(int n): int[][]", [MoiType.Int], IntRows),
        ["countPartitions"] = new("countPartitions(int n): int", [MoiType.Int], MoiType.Int),
        ["hanoi"] = new("hanoi(int disks): int[][], with [from, to] pairs", [MoiType.Int], IntRows),
        ["queens"] = new("queens(int n): int[][]", [MoiType.Int], IntRows),
        ["knightTour"] = new("knightTour(int n): int[][]?", [MoiType.Int], new OptionalType(IntRows)),

        // Texts
        ["split"] = new("split(string s, string separator): string[]", [MoiType.String, MoiType.String], new ArrayType(MoiType.String)),
        ["trim"] = new("trim(string s): string", [MoiType.String], MoiType.String),
        ["indexOf"] = new("indexOf(string s, string pattern): int?", [MoiType.String, MoiType.String], new OptionalType(MoiType.Int)),
        ["lastIndexOf"] = new("lastIndexOf(string s, string pattern): int?", [MoiType.String, MoiType.String], new OptionalType(MoiType.Int)),
        ["count"] = new("count(string s, string pattern): int", [MoiType.String, MoiType.String], MoiType.Int),
        ["startsWith"] = new("startsWith(string s, string prefix): bool", [MoiType.String, MoiType.String], MoiType.Bool),
        ["endsWith"] = new("endsWith(string s, string suffix): bool", [MoiType.String, MoiType.String], MoiType.Bool),
        ["replace"] = new("replace(string s, string pattern, string replacement): string", [MoiType.String, MoiType.String, MoiType.String], MoiType.String),
        ["toUpper"] = new("toUpper(string s): string", [MoiType.String], MoiType.String),
        ["toLower"] = new("toLower(string s): string", [MoiType.String], MoiType.String),
        ["reverse"] = new("reverse(string s): string", [MoiType.String], MoiType.String),
        ["repeat"] = new("repeat(string s, int times): string", [MoiType.String, MoiType.Int], MoiType.String),
        ["isLetter"] = new("isLetter(string character): bool", [MoiType.String], MoiType.Bool),
        ["isDigit"] = new("isDigit(string character): bool", [MoiType.String], MoiType.Bool),
        ["isSpace"] = new("isSpace(string character): bool", [MoiType.String], MoiType.Bool),
        ["code"] = new("code(string character): int", [MoiType.String], MoiType.Int),
        ["char"] = new("char(int code): string", [MoiType.Int], MoiType.String),
        ["parseInt"] = new("parseInt(string s): int?", [MoiType.String], new OptionalType(MoiType.Int)),
        ["parseDouble"] = new("parseDouble(string s): double?", [MoiType.String], new OptionalType(MoiType.Double)),
        ["toBase"] = new("toBase(int n, int base): string, with a base from 2 to 36", [MoiType.Int, MoiType.Int], MoiType.String),
        ["fromBase"] = new("fromBase(string digits, int base): int, with a base from 2 to 36", [MoiType.String, MoiType.Int], MoiType.Int),
        ["isPalindrome"] = new("isPalindrome(string s): bool", [MoiType.String], MoiType.Bool),
        ["longestPalindrome"] = new("longestPalindrome(string s): string", [MoiType.String], MoiType.String),
        ["isAnagram"] = new("isAnagram(string a, string b): bool", [MoiType.String, MoiType.String], MoiType.Bool),
        ["caesar"] = new("caesar(string s, int shift): string", [MoiType.String, MoiType.Int], MoiType.String),
        ["huffman"] = new("huffman(string s): map<string, string>", [MoiType.String], new MapType(MoiType.String, MoiType.String)),
        ["runLength"] = new("runLength(string s): string", [MoiType.String], MoiType.String),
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
        ["lowestCommonAncestor"] =
            new("lowestCommonAncestor(graph tree, int root, int a, int b): int",
                [MoiType.Graph, MoiType.Int, MoiType.Int, MoiType.Int], MoiType.Int),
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
        ["distance"] = new("distance(point a, point b): expr", TwoPoints, MoiType.Expr),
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
        ["join"] = ("join(T[] v, string separator): string", 2, 2),
        ["substring"] = ("substring(string s, int from, int to): string, where to is optional", 2, 3),

        // Lists
        ["len"] = ("len(c): int, for a list, a string or another collection", 1, 1),
        ["append"] = ("append(T[] v, T value): void", 2, 2),
        ["range"] = ("range(int from, int to, int step): int[], where step is optional", 2, 3),
        ["equals"] = ("equals(a, b): bool, for two collections of the same type", 2, 2),
        ["compare"] = ("compare(T[] a, T[] b): int", 2, 2),
        ["mismatch"] = ("mismatch(T[] a, T[] b): int?", 2, 2),
        ["fill"] = ("fill(T[] v, T value): void", 2, 2),
        ["copyOf"] = ("copyOf(c), for any collection", 1, 1),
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

        // Collections
        ["stack"] = ("stack(T[] v): stack<T>, where v is optional", 0, 1),
        ["queue"] = ("queue(T[] v): queue<T>, where v is optional", 0, 1),
        ["priorityQueue"] = ("priorityQueue(T[] v): priorityQueue<T>, where v is optional", 0, 1),
        ["set"] = ("set(T[] v): set<T>, where v is optional", 0, 1),
        ["map"] = ("map(): map<K, V>", 0, 0),
        ["push"] = ("push(stack<T> s, T value): void", 2, 2),
        ["pop"] = ("pop(stack<T> s): T", 1, 1),
        ["enqueue"] = ("enqueue(q, T value): void, for a queue or a priorityQueue", 2, 2),
        ["dequeue"] = ("dequeue(q): T, for a queue or a priorityQueue", 1, 1),
        ["peek"] = ("peek(c): T, for a stack, a queue or a priorityQueue", 1, 1),
        ["isEmpty"] = ("isEmpty(c): bool", 1, 1),
        ["add"] = ("add(c, T value): bool, for a set or a trie, true if it was not there", 2, 2),
        ["remove"] = ("remove(c, value): bool, for a set, a trie or a key of a map, true if it was there", 2, 2),
        ["contains"] = ("contains(c, T value): bool, for a string, a list, a set or a trie", 2, 2),
        ["containsKey"] = ("containsKey(map<K, V> m, K key): bool", 2, 2),
        ["keys"] = ("keys(map<K, V> m): K[]", 1, 1),
        ["values"] = ("values(map<K, V> m): V[]", 1, 1),
        ["toList"] = ("toList(c): T[], for any collection except bitset and map", 1, 1),

        // Trees
        ["sumTree"] = ("sumTree(T[] v): segmentTree<T>", 1, 1),
        ["minTree"] = ("minTree(T[] v): segmentTree<T>", 1, 1),
        ["maxTree"] = ("maxTree(T[] v): segmentTree<T>", 1, 1),
        ["fenwickTree"] = ("fenwickTree(T[] v): fenwickTree<T>", 1, 1),
        ["query"] = ("query(tree, int from, int to): T, for positions from..to-1", 3, 3),
        ["update"] = ("update(tree, int position, T value): void", 3, 3),
        ["increase"] = ("increase(tree, int position, T amount): void", 3, 3),
        ["trie"] = ("trie(string[] words): trie, where words is optional", 0, 1),
        ["countPrefix"] = ("countPrefix(trie t, string prefix): int", 2, 2),
        ["wordsWithPrefix"] = ("wordsWithPrefix(trie t, string prefix): string[]", 2, 2),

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
        ["exp"] = ("exp(x): expr, or double for a double", 1, 1),
        ["ln"] = ("ln(x): expr, or double for a double", 1, 1),
        ["log"] = ("log(x, base): expr, or double for a double", 1, 2),
        ["sin"] = ("sin(x): expr, or double for a double", 1, 1),
        ["cos"] = ("cos(x): expr, or double for a double", 1, 1),
        ["gamma"] = ("gamma(x): expr, or double for a double", 1, 1),
        ["tan"] = ("tan(x): expr, or double for a double", 1, 1),
        ["solve"] =
            ("solve(expr f, expr g, symbol x, set): expr[], where g is optional and set is N, Z, Q, R or C, or the two ends of an interval", 2, 5),
        ["arcsin"] = ("arcsin(x): expr, or double for a double", 1, 1),
        ["arccos"] = ("arccos(x): expr, or double for a double", 1, 1),
        ["arctan"] = ("arctan(x): expr, or double for a double", 1, 1),
        ["integral"] = ("integral(expr f, symbol x, expr from, expr to): expr, where from and to are optional together", 2, 4),
        ["fourierSeries"] =
            ("fourierSeries(expr f, symbol x, expr from, expr to, int n): expr, where the interval is -pi, pi if missing; for several pieces: fourierSeries(expr[] pieces, symbol x, expr[] ends, int n)", 3, 5),
        ["fourierCoefficients"] =
            ("fourierCoefficients(expr f, symbol x, expr from, expr to, symbol k): expr[], with a0, ak and bk, where the interval is -pi, pi if missing; for several pieces: fourierCoefficients(expr[] pieces, symbol x, expr[] ends, symbol k)", 3, 5),
        ["fft"] = ("fft(complex[] v): complex[], where the list can have any numbers", 1, 1),
        ["inverseFft"] = ("inverseFft(complex[] v): complex[], where the list can have any numbers", 1, 1),
        ["solveSystem"] =
            ("solveSystem(expr[] left, expr[] right, symbol[] unknowns): expr[], for linear systems, or solveSystem(expr[] left, expr[] right, symbol[] unknowns, set): expr[][], for all systems, where set is N, Z, Q, R or C", 3, 4),
        ["matrix"] = ("matrix(expr[][] rows): matrix", 1, 1),
        ["solveMatrix"] =
            ("solveMatrix(matrix A, matrix B): matrix, for A*X = B, or solveMatrix(matrix A, matrix B, matrix C), for A*X*B = C; the result is empty if there are no solutions", 2, 3),
        ["solveRecurrence"] =
            ("solveRecurrence(expr left, expr right, expr f, symbol n, int start, expr[] values): expr, where the values are f(start), f(start + 1) and so on; the start is 0 if missing, and without values all solutions are given", 4, 6),
        ["solveOde"] =
            ("solveOde(expr left, expr right, expr y, symbol t, expr point, expr[] values): expr, where the values are y, y', y'' and so on at the point; the point is 0 if missing, and without values all solutions are given", 4, 6),
        ["diff"] = ("diff(expr f, symbol x, int times): expr, where times is optional", 2, 3),

        // Conversions
        ["int"] = ("int(x): int", 1, 1),
        ["rational"] = ("rational(x): rational", 1, 1),
        ["double"] = ("double(x): double", 1, 1),
        ["complex"] = ("complex(real, imaginary): complex, where imaginary is optional", 1, 2),
        ["expr"] = ("expr(x): expr", 1, 1)
    };

    /// <summary>The name and the signature of each built-in function.</summary>
    public static IEnumerable<(string Name, string Signature)> Signatures =>
    [
        .. FixedFunctions.Select(pair => (pair.Key, pair.Value.Signature)),
        .. Builtins.Select(pair => (pair.Key, pair.Value.Signature))
    ];

    private MoiType CheckBuiltin(CallExpr call, MoiType? expected)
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

            case "join":
                CheckListArgument(args[0]);
                Expect(args[1], MoiType.String);
                return MoiType.String;

            case "substring":
                Expect(args[0], MoiType.String);
                foreach (var position in args.Skip(1)) Expect(position, MoiType.Int);
                return MoiType.String;

            case "len" or "isEmpty":
                var measured = CheckNotNull(args[0]);
                if (measured == MoiType.BitSet && call.Function == "len") throw Error(args[0], Messages.UseCardinality);
                if (!IsCollection(measured) && measured != MoiType.String)
                {
                    throw Error(args[0], Messages.ExpectedCollection(measured));
                }
                return call.Function == "len" ? MoiType.Int : MoiType.Bool;

            case "stack" or "queue" or "priorityQueue" or "set":
                return CheckNewCollection(call, expected);

            case "map":
                return new MapType(MoiType.Unknown, MoiType.Unknown);

            case "push":
                ExpectElement(args[1], CheckCollection(args[0], "stack"));
                return MoiType.Void;

            case "pop":
                return CheckCollection(args[0], "stack");

            case "enqueue":
                ExpectElement(args[1], CheckCollection(args[0], "queue", "priorityQueue"));
                return MoiType.Void;

            case "dequeue":
                return CheckCollection(args[0], "queue", "priorityQueue");

            case "peek":
                return CheckCollection(args[0], "stack", "queue", "priorityQueue");

            case "add":
                ExpectElement(args[1], CheckCollection(args[0], "set", "trie"));
                return MoiType.Bool;

            case "remove":
                ExpectElement(args[1], CheckNotNull(args[0]) is MapType removed ? removed.Key : CheckCollection(args[0], "set", "trie"));
                return MoiType.Bool;

            case "contains" when CheckNotNull(args[0]) == MoiType.String:
                Expect(args[1], MoiType.String);
                return MoiType.Bool;

            case "contains":
                ExpectElement(args[1], CheckNotNull(args[0]) is ArrayType list ? list.Element : CheckCollection(args[0], "set", "trie"));
                return MoiType.Bool;

            case "containsKey":
                ExpectElement(args[1], CheckMap(args[0]).Key);
                return MoiType.Bool;

            case "keys":
                return ListOf(CheckMap(args[0]).Key, call);

            case "values":
                return ListOf(CheckMap(args[0]).Value, call);

            case "toList":
                return ListOf(
                    CheckCollection(args[0], "stack", "queue", "priorityQueue", "set", "trie", "segmentTree", "fenwickTree"), call);

            case "sumTree" or "minTree" or "maxTree":
                return CheckNewTree("segmentTree", args[0], expected);

            case "fenwickTree":
                return CheckNewTree("fenwickTree", args[0], expected);

            case "query":
                Expect(args[1], MoiType.Int);
                Expect(args[2], MoiType.Int);
                return CheckCollection(args[0], "segmentTree", "fenwickTree");

            case "update" or "increase":
                Expect(args[1], MoiType.Int);
                Expect(args[2], CheckCollection(args[0], "segmentTree", "fenwickTree"));
                return MoiType.Void;

            case "trie":
                if (args.Count == 1) Expect(args[0], new ArrayType(MoiType.String));
                return MoiType.Trie;

            case "countPrefix" or "wordsWithPrefix":
                CheckCollection(args[0], "trie");
                Expect(args[1], MoiType.String);
                return call.Function == "countPrefix" ? MoiType.Int : new ArrayType(MoiType.String);

            case "append" or "fill":
                ExpectElement(args[1], CheckListArgument(args[0]).Element);
                return MoiType.Void;

            case "range":
                foreach (var argument in args) Expect(argument, MoiType.Int);
                if (args.Count == 3) RequireNotZeroStep(args[2]);
                return new ArrayType(MoiType.Int);

            case "equals":
                var compared = CheckAnyCollection(args[0]);
                if (compared is ArrayType) CheckSameLists(args);
                else Expect(args[1], compared);
                return MoiType.Bool;

            case "compare":
                RequireOrdered(CheckSameLists(args), args[0]);
                return MoiType.Int;

            case "mismatch":
                CheckSameLists(args);
                return new OptionalType(MoiType.Int);

            case "copyOf":
                return CheckAnyCollection(args[0]);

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

            case "solveSystem":
                Expect(args[0], new ArrayType(MoiType.Expr));
                Expect(args[1], new ArrayType(MoiType.Expr));
                Expect(args[2], new ArrayType(MoiType.Symbol));
                if (args.Count == 3) return new ArrayType(MoiType.Expr);
                Expect(args[3], MoiType.NumberSet);
                return new ArrayType(new ArrayType(MoiType.Expr));

            case "matrix" or "solveMatrix":
                foreach (var argument in args) Expect(argument, MoiType.Matrix);
                return MoiType.Matrix;

            case "exp" when IsRows(args[0]) || CheckNotNull(args[0]) is var power && (power == MoiType.Matrix || power is ArrayType && power.ConvertsTo(MoiType.Matrix)):
                return RequireMatrix(args[0]);

            case "diff" when IsRows(args[0]) || CheckNotNull(args[0]) == MoiType.Matrix:
                Expect(args[0], MoiType.Matrix);
                Expect(args[1], MoiType.Symbol);
                if (args.Count == 3) Expect(args[2], MoiType.Int);
                return MoiType.Matrix;

            case "div":
                return CheckDivision(call);

            case "intdiv":
                Expect(args[0], MoiType.Int);
                Expect(args[1], MoiType.Int);
                RequireNotZero(args[1]);
                return MoiType.Int;

            // Exact until a double appears
            case "sqrt" or "gamma" or "exp" or "ln" or "sin" or "cos" or "tan" or "arcsin" or "arccos" or "arctan":
                return ExactOrDecimal(CheckNumeric(args[0], call));

            case "log":
                if (args.Count == 1) throw Error(call, Messages.LogNeedsBase);
                return ExactOrDecimal(ArithmeticType(CheckNumeric(args[0], call), CheckNumeric(args[1], call))!);

            case "solve":
                // solve(f, x, R), solve(f, g, x, R), solve(f, x, from, to) or solve(f, g, x, from, to)
                var hasSet = CheckNotNull(args[^1]) == MoiType.NumberSet;
                if (args.Count == 2 || args.Count == 3 && !hasSet) throw Error(args[^1], Messages.SolveNeedsSet);
                var unknown = args.Count - (hasSet ? 2 : 3);
                if (unknown > 2 || CheckNotNull(args[unknown]) != MoiType.Symbol) throw Error(args[^1], Messages.SolveNeedsSet);
                for (var i = 0; i < args.Count - (hasSet ? 1 : 0); i++)
                {
                    if (i != unknown) Expect(args[i], MoiType.Expr);
                }
                return new ArrayType(MoiType.Expr);

            case "integral":
                if (args.Count == 3) throw Error(call, Messages.Usage(builtin.Signature));
                Expect(args[1], MoiType.Symbol);
                foreach (var argument in args.Where((_, i) => i != 1)) Expect(argument, MoiType.Expr);
                return MoiType.Expr;

            case "fourierSeries" or "fourierCoefficients":
                // Three or five arguments for one formula, and four for several pieces
                var isInPieces = args.Count == 4;
                var formulas = isInPieces ? new ArrayType(MoiType.Expr) : MoiType.Expr;
                Expect(args[0], formulas);
                Expect(args[1], MoiType.Symbol);
                for (var i = 2; i < args.Count - 1; i++) Expect(args[i], formulas);
                Expect(args[^1], call.Function == "fourierSeries" ? MoiType.Int : MoiType.Symbol);
                return call.Function == "fourierSeries" ? MoiType.Expr : new ArrayType(MoiType.Expr);

            case "fft" or "inverseFft":
                if (CheckListArgument(args[0]).Element is not { } sample || !sample.IsNumber && sample != MoiType.Expr) throw Error(args[0], Messages.TransformNeedsNumbers);
                return new ArrayType(MoiType.Complex);

            case "solveRecurrence":
                for (var i = 0; i < args.Count; i++)
                {
                    if (i == 3) Expect(args[i], MoiType.Symbol);
                    else if (i > 3) Expect(args[i], i == args.Count - 1 ? new ArrayType(MoiType.Expr) : MoiType.Int);
                    else Expect(args[i], MoiType.Expr);
                }
                return MoiType.Expr;

            case "solveOde":
                for (var i = 0; i < args.Count; i++)
                {
                    if (i == 3) Expect(args[i], MoiType.Symbol);
                    else Expect(args[i], i > 3 && i == args.Count - 1 ? new ArrayType(MoiType.Expr) : MoiType.Expr);
                }
                return MoiType.Expr;

            case "diff":
                Expect(args[0], MoiType.Expr);
                Expect(args[1], MoiType.Symbol);
                if (args.Count == 3) Expect(args[2], MoiType.Int);
                return MoiType.Expr;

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

    private static MoiType ExactOrDecimal(MoiType type) =>
        type == MoiType.Double || type == MoiType.Complex ? type : MoiType.Expr;

    private MoiType CheckFixedFunction(CallExpr call, FixedFunction function)
    {
        if (call.Arguments.Count != function.Parameters.Length) throw Error(call, Messages.Usage(function.Signature));

        // These also work on each element of a matrix
        var isForMatrix = call.Function is "simplify" or "expand" or "substitute" && (IsRows(call.Arguments[0]) || CheckNotNull(call.Arguments[0]) == MoiType.Matrix);
        if (isForMatrix) Expect(call.Arguments[0], MoiType.Matrix);
        for (var i = isForMatrix ? 1 : 0; i < function.Parameters.Length; i++) Expect(call.Arguments[i], function.Parameters[i]);
        return isForMatrix ? MoiType.Matrix : function.Result;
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

    // Anything can go into a new collection like [] or stack(), whose type is not known yet
    private void ExpectElement(Expr argument, MoiType element)
    {
        if (element.HasUnknown) CheckValue(argument);
        else Expect(argument, element);
    }

    // stack() is empty, and set([1, 2]) contains the elements of a list
    private CollectionType CheckNewCollection(CallExpr call, MoiType? expected)
    {
        var kind = call.Function;
        if (call.Arguments.Count == 0) return new CollectionType(kind, MoiType.Unknown);

        var source = call.Arguments[0];
        if (expected?.WithoutNull is CollectionType { HasUnknown: false } wanted && wanted.Kind == kind)
        {
            Expect(source, new ArrayType(wanted.Element));
            return wanted;
        }
        var element = CheckListArgument(source).Element;
        if (kind == "set" && !element.IsKey) throw Error(source, Messages.InvalidKey(element));
        if (kind == "priorityQueue" && !element.HasPriority) throw Error(source, Messages.NoPriority(element));
        return new CollectionType(kind, element);
    }

    // Returns the type of the elements
    private MoiType CheckCollection(Expr argument, params string[] kinds)
    {
        var type = CheckNotNull(argument);
        if (type == MoiType.Trie && kinds.Contains("trie")) return MoiType.String;
        return type is CollectionType collection && kinds.Contains(collection.Kind)
            ? collection.Element
            : throw Error(argument, Messages.ExpectedKind(string.Join(" or ", kinds), type));
    }

    private CollectionType CheckNewTree(string kind, Expr source, MoiType? expected)
    {
        if (expected?.WithoutNull is CollectionType { HasUnknown: false } wanted && wanted.Kind == kind)
        {
            Expect(source, new ArrayType(wanted.Element));
            return wanted;
        }
        var element = CheckListArgument(source).Element;
        return element.IsRealNumber || element == MoiType.Unknown
            ? new CollectionType(kind, element)
            : throw Error(source, Messages.TreeNeedsNumbers(element));
    }

    private MapType CheckMap(Expr argument)
    {
        var type = CheckNotNull(argument);
        return type as MapType ?? throw Error(argument, Messages.ExpectedKind("map", type));
    }

    private static ArrayType ListOf(MoiType element, CallExpr call) =>
        element.WithoutNull == MoiType.Bool ? throw Error(call, Messages.NoBoolList) : new ArrayType(element);

    private MoiType CheckAnyCollection(Expr argument)
    {
        var type = CheckNotNull(argument);
        return IsCollection(type) ? type : throw Error(argument, Messages.ExpectedCollection(type));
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
