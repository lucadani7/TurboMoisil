namespace TurboMoisil.Language;

public static partial class FunctionHelp
{
    /// <summary>All the functions by domain, in the order of the documentation.</summary>
    public static readonly IReadOnlyList<(string Title, string[] Functions)> Domains =
    [
        ("Printing, help and checks",
        [
            "print", "printTable", "help", "readDocs", "showSteps", "hideSteps", "assert", "timeInSeconds", "clearScreen"
        ]),
        ("Reading data",
        [
            "readInt", "readInts", "readRational", "readDouble", "readWord", "readLine", "readKey", "hasInput"
        ]),
        ("Files",
        [
            "readFrom", "readLines", "fileExists", "printTo"
        ]),
        ("Numbers",
        [
            "div", "percent", "intdiv", "mod", "abs", "floor", "ceil", "round", "decimals", "min", "max", "sum", "product", "int", "rational", "double",
            "complex", "expr"
        ]),
        ("Statistics",
        [
            "mean", "weightedMean", "geometricMean", "harmonicMean", "median", "quartiles", "quantile", "modes", "frequencies", "variance",
            "standardDeviation", "sampleVariance", "sampleStandardDeviation", "covariance", "correlation", "linearRegression"
        ]),
        ("Probability",
        [
            "bayes", "distribution", "uniformDistribution", "binomialDistribution", "geometricDistribution", "hypergeometricDistribution",
            "poissonDistribution", "normalDistribution", "exponentialDistribution", "probability", "randomFrom"
        ]),
        ("Logic",
        [
            "implies", "iff", "truthTable", "isTautology", "isSatisfiable", "isContradiction", "isContingent", "areEquivalent", "isConsequence", "findModel",
            "syntaxTree", "subformulas", "formulaHeight", "formulaSize", "toCnf", "toDnf", "clauses", "complement", "resolution", "checkProof",
            "isPossible", "isCertain", "lukamoiTable"
        ]),
        ("Exact functions",
        [
            "sqrt", "exp", "ln", "log", "lg", "sin", "cos", "tan", "arcsin", "arccos", "arctan"
        ]),
        ("Number theory",
        [
            "gcd", "lcm", "extendedGcd", "isPrime", "primes", "primesRange", "factorize", "showFactors", "divisors", "divisorCount", "divisorSum", "totient", "powMod",
            "modInverse", "chineseRemainder", "fibonacci"
        ]),
        ("Numeral systems",
        [
            "toBase", "fromBase", "fractionFromBase", "convertBase"
        ]),
        ("Random numbers",
        [
            "random", "randomSeed", "shuffle", "geneticSearch"
        ]),
        ("Lists",
        [
            "makeList", "len", "isEmpty", "append", "insert", "remove", "removeAt", "removeAll", "clear", "contains", "count", "indexOf", "lastIndexOf",
            "reverse", "rotate", "fill", "unique", "range", "equals", "compare", "mismatch", "copyOf", "copyOfRange", "toList"
        ]),
        ("Sorting and searching",
        [
            "sort", "sortBy", "bubbleSort", "insertionSort", "selectionSort", "mergeSort", "quickSort", "heapSort", "countingSort",
            "radixSort", "binarySearch", "lowerBound", "upperBound", "inversions"
        ]),
        ("Texts",
        [
            "concat", "substring", "split", "join", "replace", "trim", "repeat", "padLeft", "padRight", "startsWith", "endsWith", "toUpper",
            "toLower", "isLetter", "isDigit", "isSpace", "code", "char", "parseInt", "parseDouble", "isPalindrome", "isAnagram", "kmp", "levenshtein",
            "longestPalindrome", "longestCommonSubsequence", "runLength", "huffman", "caesar", "evaluate", "postfix"
        ]),
        ("Stacks, queues, sets and maps",
        [
            "stack", "push", "pop", "queue", "priorityQueue", "enqueue", "dequeue", "peek", "set", "add", "map", "containsKey", "keys",
            "values"
        ]),
        ("Bitsets",
        [
            "bitset", "cardinality", "nextSetBit", "nextClearBit", "flip"
        ]),
        ("Trees",
        [
            "sumTree", "minTree", "maxTree", "fenwickTree", "query", "update", "increase", "trie", "countPrefix", "wordsWithPrefix",
            "lowestCommonAncestor", "treeDiameter"
        ]),
        ("Graphs",
        [
            "graph", "digraph", "addEdge", "totalCost", "degrees", "bfs", "dfs", "components", "isAcyclic", "findCycle", "topologicalSort",
            "strongComponents", "criticalNodes", "criticalEdges", "isBipartite", "bipartition", "eulerianPath", "eulerianCycle",
            "hamiltonianPath", "hamiltonianCycle"
        ]),
        ("Shortest paths, trees of smallest cost and flows",
        [
            "dijkstra", "dial", "bellmanFord", "floydWarshall", "shortestPath", "kruskal", "prim", "maxFlow", "minCostMaxFlow", "maxMatching"
        ]),
        ("Dynamic programming, choices and puzzles",
        [
            "knapsack", "coinChange", "subsetSum", "activitySelection", "longestIncreasingSubsequence", "maxSubarray", "matrixChain",
            "matrixChainOrder", "trianglePath", "pickFromEnds", "countParenthesizations", "choose", "queens", "knightTour", "hanoi", "lee",
            "exactCover", "josephus"
        ]),
        ("Combinatorics",
        [
            "factorial", "permutations", "distinctPermutations", "arrangements", "countArrangements", "combinations",
            "combinationsWithRepetition", "cartesianProduct", "subsets", "partitions", "countPartitions", "setPartitions", "binomial",
            "binomialMod", "binomialTerms", "multinomial", "derangements", "eulerian", "catalan", "parentheses", "bell", "stirling1",
            "stirling2", "countDivisible", "grayCode", "nextPermutation", "previousPermutation", "permutationRank", "permutationAt",
            "permutationSign", "cycles"
        ]),
        ("Dates",
        [
            "calendar", "date", "inCalendar", "today", "getYear", "getMonth", "getDay", "dayOfWeek", "addDays", "addMonths", "daysBetween", "daysInMonth", "isLeapYear"
        ]),
        ("Geometry",
        [
            "point", "getX", "getY", "distance", "squaredDistance", "slope", "lineEquation", "lineIntersection", "orientation",
            "segmentsIntersect", "segmentIntersection", "polygonArea", "convexHull", "graham", "jarvis"
        ]),
        ("Algebra",
        [
            "solve", "solveSystem", "simplify", "expand", "factor", "substitute", "coefficients", "degree", "quotient", "remainder",
            "commonFactor", "horner", "combineLog", "expandLog", "conditions"
        ]),
        ("Matrices",
        [
            "matrix", "identity", "rows", "columns", "transpose", "determinant", "inverse", "rank", "trace", "rowEchelon", "solveMatrix",
            "gauss", "eigenvalues", "eigenvectors", "characteristicPolynomial", "diagonalize"
        ]),
        ("Limits, derivatives and integrals",
        [
            "limit", "limitLeft", "limitRight", "diff", "integral", "taylor", "laurent", "residue"
        ]),
        ("Transforms",
        [
            "laplace", "inverseLaplace", "fourierSeries", "fourierCoefficients", "fft", "inverseFft", "zTransform", "inverseZTransform"
        ]),
        ("Differential equations and recurrences",
        [
            "solveOde", "solveRecurrence"
        ]),
        ("Special functions",
        [
            "gamma", "legendre", "besselJ", "besselY"
        ])
    ];
}
