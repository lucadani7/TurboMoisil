namespace TurboMoisil.Language;

public static partial class FunctionHelp
{
    /// <summary>What the pages on GitHub say about something that no release has yet.</summary>
    public const string InProgress = "Work in progress...";

    // The first version with each function. The pages on GitHub follow the source code, which changes between two releases,
    // so a function that is not here is in progress. Before a release, the new ones are added with its number.
    private static readonly Dictionary<string, string> FirstVersions = Collect(
        ("0.1.0", """
            activitySelection add addEdge append arccos arcsin arctan arrangements bellmanFord besselJ besselY bfs binarySearch binomial bipartition bitset
            bubbleSort caesar cardinality char characteristicPolynomial chineseRemainder code coefficients coinChange columns combinations combineLog commonFactor
            compare complex components concat conditions contains containsKey convexHull copyOf copyOfRange cos count countingSort countPartitions countPrefix
            criticalEdges criticalNodes degree dequeue determinant dfs diagonalize diff digraph dijkstra distance div double eigenvalues eigenvectors endsWith
            enqueue equals eulerianCycle eulerianPath exp expand expandLog expr extendedGcd factor factorize fenwickTree fft fibonacci fill flip floydWarshall
            fourierCoefficients fourierSeries fromBase gamma gauss gcd getX getY graham graph hamiltonianCycle hamiltonianPath hanoi heapSort hideSteps horner
            huffman identity increase indexOf insertionSort int intdiv integral inverse inverseFft inverseLaplace inverseZTransform isAnagram isBipartite isDigit
            isEmpty isLetter isPalindrome isPrime isSpace jarvis join keys kmp knapsack knightTour kruskal laplace lastIndexOf laurent lcm lee legendre len
            levenshtein limit limitLeft limitRight lineEquation lineIntersection ln log longestCommonSubsequence longestIncreasingSubsequence longestPalindrome
            lowestCommonAncestor map matrix matrixChain matrixChainOrder maxFlow maxMatching maxSubarray maxTree mergeSort minCostMaxFlow minTree mismatch
            modInverse nextClearBit nextSetBit orientation parseDouble parseInt partitions peek permutations point polygonArea pop powMod prim primes print
            priorityQueue push queens query queue quickSort quotient radixSort range rank rational remainder remove repeat replace residue reverse rowEchelon rows
            runLength segmentIntersection segmentsIntersect selectionSort set setPartitions shortestPath showSteps simplify sin slope solve solveMatrix solveOde
            solveRecurrence solveSystem sort split sqrt squaredDistance stack startsWith strongComponents subsets subsetSum substitute substring sumTree tan
            taylor toBase toList toLower topologicalSort totalCost totient toUpper trace transpose trie trim update values wordsWithPrefix zTransform
            """),
        ("0.2.0", """
            abs assert bell binomialMod binomialTerms cartesianProduct catalan ceil choose combinationsWithRepetition convertBase countArrangements countDivisible
            countParenthesizations cycles decimals degrees derangements dial distinctPermutations divisorCount divisors divisorSum eulerian evaluate exactCover
            factorial findCycle floor fractionFromBase geneticSearch grayCode hasInput help insert inversions isAcyclic josephus lowerBound max min multinomial
            nextPermutation parentheses permutationAt permutationRank permutationSign pickFromEnds postfix previousPermutation product random randomSeed readDocs
            readDouble readInt readInts readLine readRational readWord removeAll removeAt rotate round shuffle sortBy stirling1 stirling2 sum treeDiameter
            trianglePath unique upperBound
            """),
        ("0.4.0", """
            addDays addMonths calendar clearScreen date dayOfWeek daysBetween daysInMonth getDay getMonth getYear inCalendar isLeapYear padLeft padRight readKey
            today
            """),
        ("0.5.0", """
            clear makeList mod
            """),
        ("0.6.0", """
            fileExists primesRange printTable printTo readFrom readLines showFactors timeInSeconds
            """),
        ("0.7.0", """
            bayes binomialDistribution correlation covariance distribution exponentialDistribution frequencies geometricDistribution geometricMean harmonicMean
            hypergeometricDistribution implies isCertain isPossible linearRegression mean median modes normalDistribution percent poissonDistribution probability
            quantile quartiles randomFrom sampleStandardDeviation sampleVariance standardDeviation uniformDistribution variance weightedMean
            """),
        ("0.8.0", """
            areEquivalent checkProof clauses complement findModel formulaHeight formulaSize iff isConsequence isContingent isContradiction
            isSatisfiable isTautology lukamoiTable resolution subformulas syntaxTree toCnf toDnf truthTable
            """),
        ("0.8.5", """
            lg
            """));

    // Functions that changed after their first version. A change that no release has yet ends with InProgress.
    private static readonly Dictionary<string, string> Changes = new()
    {
        ["factorize"] = "Until 0.5.1, it gave a list, like [2, 2, 3] for 12",
        ["implies"] = "In 0.7.0, only for lukamoi values",
        ["substitute"] = "For formulas of logic, since 0.8.0"
    };

    /// <summary>All the functions named here, for the tests.</summary>
    public static IEnumerable<string> WithVersions => FirstVersions.Keys.Concat(Changes.Keys);

    private static string VersionOf(string name)
    {
        if (!FirstVersions.TryGetValue(name, out var version)) return InProgress;
        return Changes.TryGetValue(name, out var change) ? $"Since {version}. {change}" : $"Since {version}";
    }

    private static Dictionary<string, string> Collect(params (string Version, string Functions)[] rows) =>
        rows.SelectMany(row => row.Functions.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Select(name => (name, row.Version)))
            .ToDictionary(pair => pair.name, pair => pair.Version);
}
