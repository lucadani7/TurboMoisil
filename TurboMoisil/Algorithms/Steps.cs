using System.Numerics;
using TurboMoisil.Logic;
using TurboMoisil.Runtime;
using TurboMoisil.Symbolic;

namespace TurboMoisil.Algorithms;

/// <summary>
/// The texts that explain what an algorithm does, kept together so they can be translated later.
/// Algorithms call these only when someone listens, so they cost nothing otherwise.
/// </summary>
internal static class Steps
{
    private static string List<T>(IEnumerable<T> items) =>
        $"[{string.Join(", ", items.Select(item => Values.Format(item)))}]";

    // Sorting and searching
    public static string Swap(List<object?> v, int i, int j) =>
        $"swap {Values.Format(v[j])} and {Values.Format(v[i])}: {Values.Format(v)}";
    public static string Insert(List<object?> v, int position) =>
        $"insert {Values.Format(v[position])} at position {position}: {Values.Format(v)}";
    public static string Select(List<object?> v, int position) =>
        $"smallest of the rest is {Values.Format(v[position])}, put it at position {position}: {Values.Format(v)}";
    public static string Merge(List<object?> left, List<object?> right, List<object?> result) =>
        $"merge {Values.Format(left)} and {Values.Format(right)}: {Values.Format(result)}";
    public static string Partition(List<object?> v, object? pivot, int low, int high) =>
        $"split positions {low} to {high} around {Values.Format(pivot)}: {Values.Format(v)}";
    public static string HeapBuilt(List<object?> v) => $"build a heap, largest first: {Values.Format(v)}";
    public static string HeapRemove(List<object?> v, int position) =>
        $"move the largest, {Values.Format(v[position])}, to position {position}: {Values.Format(v)}";
    public static string Search(int low, int high, int middle, object? value) =>
        $"look between positions {low} and {high}: the middle one, {middle}, holds {Values.Format(value)}";

    public static string Count(BigInteger value, int count) => $"{value} appears {count} times";
    public static string Radix(BigInteger unit, BigInteger smallest, IEnumerable<BigInteger> v) => smallest.IsZero
        ? $"sort by the digit for {unit}: {List(v)}"
        : $"after subtracting {smallest}, sort by the digit for {unit}: {List(v)}";

    // Logic
    public static string TrueFor(SortedDictionary<object, object?> values) => $"it is true for {Assignment(values)}";
    public const string NeverTrue = "it is false for all the values of its symbols";
    public static string FalseFor(SortedDictionary<object, object?> values) => $"it is false for {Assignment(values)}";
    public const string NeverFalse = "it is true for all the values of its symbols";
    public static string DifferentFor(SortedDictionary<object, object?> values) => $"they have different values for {Assignment(values)}";
    public const string AlwaysTheSame = "they have the same value for all the values of the symbols";
    public static string DoesNotFollow(SortedDictionary<object, object?> values) => $"all the premises are true, but the conclusion is false, for {Assignment(values)}";
    public const string Follows = "each time when all the premises are true, the conclusion is true too";

    public const string WithoutIff = "iff(a, b) is implies(a, b) && implies(b, a)";
    public const string WithoutImplies = "implies(a, b) is !a || b";
    public const string NegationsInside = "! goes inside, next to the symbols";
    public static string Distributed(Connective outside) => outside == Connective.And ? "a || b && c is (a || b) && (a || c)" : "a && (b || c) is a && b || a && c";
    public static string WithoutRepetitions(Connective outside) => outside == Connective.And
        ? "without repetitions, and without the clauses that are always true"
        : "without repetitions, and without the parts that are always false";
    public static string NormalForm(string description, Proposition formula) => $"{description}: {formula}";
    public const string Premise = "premise";
    public const string OppositeOfConclusion = "from the opposite of the conclusion";
    public static string Resolved(int positive, int negative, string letter) => $"resolution of {positive} and {negative}, for {letter}";
    public static string Clause(int number, List<NormalForms.Literal> literals, string source) => $"{number}. {{{string.Join(", ", literals)}}}  {source}";
    public const string EmptyClause = "the empty clause {} is always false, so the conclusion follows";
    public const string NoEmptyClause = "no new clause can be made, and none is empty, so the conclusion does not follow";

    public static string ProofMistake(int line, string message) => $"line {line}: {message}";
    public static string CorrectProof(IEnumerable<Proposition> premises, Proposition conclusion) =>
        $"every line follows from those before it, so the proof of {Sequent(premises, conclusion)} is correct";
    public static string OtherTask(IEnumerable<Proposition> premises, Proposition conclusion, IEnumerable<Proposition> taskPremises, Proposition taskConclusion) =>
        $"the last line is {Sequent(premises, conclusion)}, but it had to be {Sequent(taskPremises, taskConclusion)}";
    private static string Sequent(IEnumerable<Proposition> premises, Proposition conclusion) => $"[{string.Join(", ", premises)}] |- {conclusion}";

    internal static string Assignment(SortedDictionary<object, object?> values) => values.Count == 0
        ? "no symbols at all"
        : string.Join(", ", values.Select(pair => $"{pair.Key} = {Values.Format(pair.Value)}"));

    // Statistics
    public static string Mean(int count, object sum, object mean) =>
        $"the sum is {Values.Format(sum)}, and there are {count} values, so the mean is {Values.Format(mean)}";
    public static string WeightedMean(object sum, object weights, object mean) =>
        $"the sum of the values multiplied by their weights is {Values.Format(sum)}, and the sum of the weights is {Values.Format(weights)}, so the mean is {Values.Format(mean)}";
    public static string GeometricMean(int count, object product, object mean) =>
        $"the product is {Values.Format(product)}, and its root of order {count} is {Values.Format(mean)}";
    public static string HarmonicMean(int count, object sum, object mean) =>
        $"the sum of 1 divided by each value is {Values.Format(sum)}, and {count} divided by it is {Values.Format(mean)}";
    public static string InOrder(List<object?> sorted) => $"in order: {Values.Format(sorted)}";
    public static string Middle(object? median) => $"the one in the middle is {Values.Format(median)}";
    public static string TwoInMiddle(object left, object right, object median) =>
        $"the two in the middle are {Values.Format(left)} and {Values.Format(right)}, and their mean is {Values.Format(median)}";
    public static string ExactPlace(Rational part, int count, int position, object value) =>
        $"{Values.Format(part)} of the way from position 0 to {count - 1} is position {position}, which has {Values.Format(value)}";
    public static string BetweenPlaces(Rational part, int count, Rational place, object left, object right, Rational rest, object result) =>
        $"{Values.Format(part)} of the way from position 0 to {count - 1} is {Values.Format(place)}, between {Values.Format(left)} and {Values.Format(right)}: {Part(left)} + {Part(rest)} * ({Values.Format(right)} - {Part(left)}) = {Values.Format(result)}";
    public static string SquaredDifferences(List<object?> squares) => $"the squares of the differences from the mean are {Values.Format(squares)}";
    public static string Variance(object sum, int count, bool isSample, object variance) =>
        $"their sum is {Values.Format(sum)}, and divided by {(isSample ? $"{count} - 1" : count)} it is {Values.Format(variance)}";
    public static string DeviationFromVariance(object variance, object deviation) =>
        $"the square root of {Values.Format(variance)} is {Values.Format(deviation)}";
    public static string Correlation(object covariance, object varianceX, object varianceY, object correlation) =>
        $"the covariance is {Values.Format(covariance)}, and the variances are {Values.Format(varianceX)} and {Values.Format(varianceY)}, so {Part(covariance)} / sqrt({Part(varianceX)} * {Part(varianceY)}) = {Values.Format(correlation)}";
    public static string TwoMeans(object x, object y) => $"the means are {Values.Format(x)} and {Values.Format(y)}";
    public static string Slope(object covariance, object variance, object slope) =>
        $"the slope is the covariance divided by the variance of x: {Part(covariance)} / {Part(variance)} = {Values.Format(slope)}";
    public static string PassesThroughMeans(object x, object y, object slope, object constant) =>
        $"the line passes through the means, so the constant is {Part(y)} - {Part(slope)} * {Part(x)} = {Values.Format(constant)}";

    public static string MeanOfValues(string terms, Rational mean) => $"each value multiplied by its chance: {terms} = {Values.Format(mean)}";
    public static string MeanOfSquares(string terms, Rational mean) => $"the same with the squares of the values: {terms} = {Values.Format(mean)}";
    public static string VarianceFromSquares(Rational squares, Rational mean, Rational variance) =>
        $"without the square of the mean: {Part(squares)} - {Part(mean)} ** 2 = {Values.Format(variance)}";
    public static string GeometricMeanValue(Rational chance, Rational mean) => $"1 divided by the chance: 1 / {Part(chance)} = {Values.Format(mean)}";
    public static string GeometricVariance(Rational chance, Rational variance) =>
        $"the chance of a failure divided by the square of the chance: (1 - {Part(chance)}) / {Part(chance)} ** 2 = {Values.Format(variance)}";
    public static string CausesAndObservation(List<object?> both) => $"the chance of each cause together with what was observed: {Values.Format(both)}";
    public static string TotalChance(Rational total) => $"their sum, the chance of what was observed, is {Values.Format(total)}";
    public static string DividedByTotal(List<object?> after) => $"each of them divided by the sum: {Values.Format(after)}";

    // Without parentheses, 1 / 2/3 could be read in two ways
    internal static string Part(object number)
    {
        var text = Values.Format(number);
        return text.Contains('/') || text.StartsWith('-') ? $"({text})" : text;
    }

    // Numbers
    public static string Remainder(BigInteger a, BigInteger b) => $"{a} % {b} = {a % b}";
    public static string LcmFromGcd(BigInteger a, BigInteger b, BigInteger gcd, BigInteger lcm) =>
        $"the gcd is {gcd}, so the lcm is {BigInteger.Abs(a)} * {BigInteger.Abs(b)} / {gcd} = {lcm}";
    public static string CrossOut(int prime, long start) => $"{prime} is prime, cross out its multiples from {start}";
    public static string RestIsPrime(long prime, long limit) => $"{prime} * {prime} is over {limit}, so everything left is prime";
    public static string DivisibleBy(BigInteger n, int prime) => $"{n} is divisible by {prime}";
    public static string Witness(BigInteger n, int witness, bool passes) =>
        passes ? $"{n} passes the Miller-Rabin test for {witness}" : $"{n} fails the Miller-Rabin test for {witness}, so it is not prime";
    public static string Factor(BigInteger n, BigInteger divisor) => $"{n} = {divisor} * {n / divisor}";
    /// <summary>As on paper, but with parentheses, so that * and ** are not confused: 360 = (2 ** 3) * (3 ** 2) * 5.</summary>
    public static string Factors(BigInteger n, List<(BigInteger Prime, int Exponent)> powers) => powers switch
    {
        [] => $"{n} has no prime factors",
        [(_, 1)] => LastFactor(n),
        [var (prime, exponent)] => $"{n} = {prime} ** {exponent}",
        _ => $"{n} = {string.Join(" * ", powers.Select(power => power.Exponent == 1 ? $"{power.Prime}" : $"({power.Prime} ** {power.Exponent})"))}"
    };
    public static string LastFactor(BigInteger n) => $"{n} is prime";
    public static string PowerBit(
        BigInteger value, BigInteger power, BigInteger modulus, BigInteger square, bool used, BigInteger result) =>
        $"{value} ** {power} % {modulus} = {square}, {(used ? "multiply by it" : "not needed")}: the result is {result}";
    public static string FibonacciAt(BigInteger index, BigInteger value) => $"fibonacci({index}) = {value}";

    public static string Bezout(BigInteger a, BigInteger x, BigInteger b, BigInteger y, BigInteger r) =>
        $"{a} * {x} + {b} * {y} = {r}";
    public static string TotientFactor(BigInteger prime, BigInteger result) =>
        $"remove the multiples of {prime}, {result} numbers are left";
    public static string RemainderAdded(BigInteger remainder, BigInteger modulus, BigInteger result, BigInteger period) =>
        $"with x % {modulus} = {remainder}, the solutions are {result} and then every {period}";
    public static string RemainderConflict(BigInteger remainder, BigInteger modulus) =>
        $"x % {modulus} = {remainder} contradicts the others";
    public static string NoPivot(int column) => $"nothing determines x{column + 1}, so there is no single solution";
    public static string Contradiction => "an equation became 0 = something else, so there is no solution";
    public static string Eliminated(int column, IEnumerable<IEnumerable<Rational>> rows) =>
        $"x{column + 1} stays only in equation {column + 1}: [{string.Join(", ", rows.Select(List))}]";

    // Texts and dynamic programming
    public static string Borders(string pattern, int[] border) => $"border lengths of \"{pattern}\": {List(border)}";
    public static string Found(int position) => $"found at position {position}";
    public static string TextRow(int[,] table, int row, char letter) => $"row for '{letter}': {List(Row(table, row))}";
    public static string Postfix(IEnumerable<string> items) => $"the postfix form is {string.Join(" ", items)}";
    public static string Operation(Rational left, string symbol, Rational right, Rational result) =>
        $"{InParentheses(left)} {symbol} {InParentheses(right)} = {result.ToShortText()}";
    private static string InParentheses(Rational value)
    {
        var text = value.ToShortText();
        return text.StartsWith('-') || text.Contains('/') ? $"({text})" : text;
    }
    public static string SwapPlaces(int i, object? a, int j, object? b) =>
        $"swap {Values.Format(a)} from position {i} with {Values.Format(b)} from position {j}";
    public static string Generation(int number, long[] values, double result) =>
        $"generation {number}: the best is [{string.Join(", ", values)}], with the value {(result % 1 == 0 && Math.Abs(result) < 1e15 ? $"{(long)result}" : Values.Format(result))}";
    public static string EndOfEvolution(int generation) => $"nothing better after generation {generation}, so stop";
    public static string Factorial(BigInteger n, BigInteger result)
    {
        const int maxShown = 10;
        var factors = n <= maxShown ? string.Join(" * ", Enumerable.Range(1, (int)n)) : $"1 * 2 * 3 * ... * {n}";
        return $"{n}! = {(n.IsZero ? "" : factors + " = ")}{result}";
    }
    public static string BellRow(int n, IEnumerable<BigInteger> row) => $"row {n} of the triangle: {List(row)}";
    public static string Catalan(BigInteger n, BigInteger choices, BigInteger result) =>
        $"binomial({2 * n}, {n}) / {n + 1} = {choices} / {n + 1} = {result}";
    public static string BinomialTerm(int number, BigInteger n, int k, Expression a, Expression b, Expression term) =>
        $"term {number}: binomial({n}, {k}) * {InPower(a.Formula)} ** {n - k} * {InPower(b.Formula)} ** {k} = {term.Formula}";
    public static string InversionsBetween(int from, int middle, int to, long count) =>
        $"{count} between positions {from}..{middle - 1} and {middle}..{to - 1}";
    public static string Cycle(List<int> cycle) => cycle.Count == 1 ? $"{cycle[0]} stays in its place" : $"{string.Join(" -> ", cycle)} -> {cycle[0]}";
    public static string PermutationSwaps(int count, int cycles, int swaps) =>
        $"{count} elements in {cycles} cycles need {count} - {cycles} = {swaps} swaps, which is {(swaps % 2 == 0 ? "even" : "odd")}";
    public static string SmallerAfter(int number, int count) => $"after {number}, there are {count} smaller numbers";
    public static string TakeFree(int position, List<int> free) => $"take the number at position {position} from {List(free)}";
    public static string CountArrangements(BigInteger n, BigInteger k, BigInteger result) => $"{n}! / {n - k}! = {result}";
    public static string Multinomial(BigInteger total, List<BigInteger> counts, BigInteger result) =>
        $"{total}! / ({string.Join(" * ", counts.Select(count => $"{count}!"))}) = {result}";
    public static string Derangements(int n, BigInteger before, BigInteger result) => $"n = {n}: {n} * {before} {(n % 2 == 0 ? "+" : "-")} 1 = {result}";
    public static string LucasDigit(BigInteger n, BigInteger k, BigInteger p, BigInteger result) =>
        $"the next digits in base {p}: binomial({n}, {k}) % {p} = {result}";
    public static string Leaves(int person, List<int> left) => $"{person} leaves: {List(left)}";
    public static string InclusionExclusion(List<BigInteger> divisors, BigInteger count) =>
        $"{(divisors.Count % 2 == 1 ? "add" : "subtract")} the {count} numbers divisible by {string.Join(" and ", divisors)}";
    public static string StirlingRow(int n, IEnumerable<BigInteger> numbers) => $"n = {n}, from k = 0: {List(numbers)}";
    public static string Shuffled(int i, int j, List<object?> v) =>
        $"{(i == j ? $"position {i} stays" : $"swap position {i} with position {j}")}: {Values.Format(v)}";
    public static string ReversedFrom(int start, List<object?> v) => $"reverse from position {start}: {Values.Format(v)}";
    public static string NoRowFor(int column) => $"no row is left for column {column}";
    public static string ChooseRow(int row, int column) => $"choose row {row} for column {column}";
    public static string GiveUpRow(int row) => $"give up row {row}";
    public static string Product(IEnumerable<string> factors, BigInteger product) =>
        $"{string.Join(" * ", factors.Select(factor => $"({factor})"))} = {product}";
    public static string TriangleSums(int row, BigInteger[] sums) => $"the best sums that end on row {row} are {List(sums)}";
    public static string Take(int player, BigInteger value) => $"player {player} takes {value}";
    public static string Parenthesizations(string expression, BigInteger isTrue, BigInteger isFalse) =>
        $"{expression}: {isTrue} true, {isFalse} false";
    public static string Farthest(int from, int to, BigInteger distance) =>
        $"the farthest node from {from} is {to}, at distance {distance}";
    public static string EdgeBack(int from, int to) => $"the edge from {from} to {to} goes back on the path, so it closes a cycle";
    public static string DifferentLetters(int i, char a, int j, char b) => $"position {i} has '{a}', but position {j} has '{b}'";
    public static string LongerPalindrome(string text, int position) => $"the longest so far is \"{text}\", at position {position}";
    public static string DifferentCounts(char letter, int a, int b) => $"'{letter}' appears {Times(a)} in the first and {Times(b)} in the second";
    public static string Alphabet(string from, string to) => $"{from} becomes {to}";
    public static string Run(string character, int count) => $"'{character}' {Times(count)}";
    public static string HuffmanJoin(string left, long leftCount, string right, long rightCount) =>
        $"join \"{left}\" ({leftCount}) and \"{right}\" ({rightCount}): {leftCount + rightCount}";
    public static string HuffmanSize(long bits, long fixedBits, int fixedLength) =>
        $"the text needs {bits} bits, and {fixedBits} with {fixedLength} for each character";
    public static string BaseDivision(BigInteger number, BigInteger divisor, BigInteger quotient, BigInteger remainder) =>
        $"{number} = {divisor} * {quotient} + {remainder}";
    public static string BaseMultiplication(Rational fraction, BigInteger multiplier, BigInteger digit, Rational rest) =>
        $"{fraction} * {multiplier} = {digit} + {rest}";
    public static string PeriodFound(Rational rest) => $"{rest} appears again, so the digits repeat from there";
    public static string BaseFraction(string digits, BigInteger number, BigInteger numberBase, Rational result) =>
        $"0.{digits} = {number} / {numberBase} ** {digits.Length} = {result}";
    public static string BasePeriod(string digits, string period, BigInteger all, BigInteger before, BigInteger numberBase, Rational result) =>
        $"0.{digits}({period}) = ({all} - {before}) / ({numberBase} ** {digits.Length} * ({numberBase} ** {period.Length} - 1)) = {result}";
    public static string BaseHorner(BigInteger number, BigInteger multiplier, int digit) =>
        $"{number} * {multiplier} + {digit} = {number * multiplier + digit}";
    private static string Times(int count) => count == 1 ? "once" : $"{count} times";
    public static string KnapsackItem(int item, BigInteger weight, BigInteger value, BigInteger[] best) =>
        $"item {item}, weight {weight}, value {value}: best values for each capacity {List(best)}";
    public static string SubsequenceEnds(object? value, IEnumerable<object?> ends) =>
        $"after {Values.Format(value)}, the smallest ends for each length are {List(ends)}";

    public static string BestSum(int position, object sum, object best) =>
        $"best sum ending at position {position} is {Values.Format(sum)}, best so far is {Values.Format(best)}";
    public static string PossibleSums(int number, IEnumerable<int> sums) => $"with {number}, possible sums are {List(sums)}";
    public static string FewestCoins(int sum, int count, int coin) =>
        count < 0 ? $"{sum} is impossible" : $"{sum} needs {count} coins, the last one is {coin}";
    public static string MatrixRange(string order, BigInteger cost) => $"{order} costs {cost} multiplications";

    private static IEnumerable<int> Row(int[,] table, int row) =>
        Enumerable.Range(0, table.GetLength(1)).Select(column => table[row, column]);

    // Greedy, recursion and backtracking
    public static string Activity(int index, BigInteger start, BigInteger end, bool fits) =>
        $"activity {index}, from {start} to {end}: {(fits ? "take it" : "it overlaps, skip it")}";
    public static string MoveDisk(int disk, int from, int to) => $"move disk {disk} from peg {from} to peg {to}";
    public static string PlaceQueen(int row, int column) => $"place a queen on row {row}, column {column}";
    public static string QueensBack(int row) => $"nothing else to try on row {row}, go back to row {row - 1}";
    public static string QueensSolution(IEnumerable<int> columns) => $"solution: {List(columns)}";
    public static string KnightMove(int move, int row, int column) => $"move {move}: row {row}, column {column}";
    public static string KnightBack(int move, int row, int column) => $"no way out of row {row}, column {column}: undo move {move}";

    // Graphs
    public static string VisitQueue(int node, IEnumerable<int> waiting) => $"visit {node}, waiting in the queue: {List(waiting)}";
    public static string VisitStack(int node, IEnumerable<int> waiting) => $"visit {node}, waiting on the stack: {List(waiting)}";
    public static string Final(int node, BigInteger?[] distance) =>
        $"node {node} is final at distance {distance[node]}: {List(distance)}";
    public static string Round(int round, BigInteger?[] distance) => $"round {round}: {List(distance)}";
    public static string Through(int node, BigInteger?[,] distance)
    {
        var size = distance.GetLength(0);
        var rows = Enumerable.Range(0, size).Select(i => List(Enumerable.Range(0, size).Select(j => distance[i, j])));
        return $"paths through node {node}: [{string.Join(", ", rows)}]";
    }
    public static string TakeEdge(Edge edge) => $"take edge {edge.From}-{edge.To}, cost {edge.Cost}";
    public static string SkipEdge(Edge edge) => $"skip edge {edge.From}-{edge.To}, cost {edge.Cost}: it would close a cycle";
    public static string TakeNode(int node, IEnumerable<int> ready) => $"take {node}, ready next: {List(ready)}";

    private static string Path(IEnumerable<int> nodes) => string.Join(" -> ", nodes);

    public static string Component(int start, IEnumerable<int> nodes) => $"starting from {start}: {List(nodes)}";
    public static string FinishedLast(IEnumerable<int> order) => $"nodes by when a traversal leaves them, last first: {List(order)}";
    public static string Lowest(int node, int number, int lowest) =>
        $"node {node} was visited as number {number}, the lowest number reached from below is {lowest}";
    public static string Group(int node, int group) => $"node {node} goes to group {group}";
    public static string SameGroup(int a, int b, int group) => $"edge {a}-{b} is inside group {group}, so it is impossible";
    public static string WrongDegrees => "the degrees of the nodes make it impossible";
    public static string WalkFromTheEnd(int node, IEnumerable<int> walk) =>
        $"no edges left at {node}, the walk from its end: {List(walk)}";
    public static string NoTour => "no path goes through all nodes as needed";
    public static string Tour(IEnumerable<int> path, BigInteger cost) => $"the cheapest is {Path(path)}, cost {cost}";
    public static string SendFlow(BigInteger amount, IEnumerable<int> path, BigInteger flow) =>
        $"send {amount} along {Path(path)}, the flow is {flow}";
    public static string SendFlowAtCost(
        BigInteger amount, IEnumerable<int> path, BigInteger pathCost, BigInteger flow, BigInteger cost) =>
        $"send {amount} along {Path(path)} at cost {pathCost} each, the flow is {flow} and costs {cost}";
    public static string Augment(IEnumerable<int> path) => $"switch the edges along {Path(path)}";
    public static string Wave(int distance, IEnumerable<(int Row, int Column)> squares) =>
        $"at distance {distance}: {string.Join(", ", squares)}";

    // Geometry
    public static string Line(Point a, Point b, List<BigInteger> equation) =>
        $"the line through {a} and {b} is {equation[0]} * x + {equation[1]} * y + {equation[2]} = 0";
    public static string SameDirection => "the lines have the same direction, so they do not meet in one point";
    public static string Sides(Point a, Point b, Point c, Point d, int sideOfC, int sideOfD) =>
        $"from {a} to {b}, {c} is {Side(sideOfC)} and {d} is {Side(sideOfD)}";
    private static string Side(int orientation) => orientation switch
    {
        > 0 => "on the left",
        < 0 => "on the right",
        _ => "on the line"
    };
    public static string Shoelace(Point a, Point b, Rational doubled) =>
        $"side {a} to {b}: twice the area so far is {doubled.ToShortText()}";
    public static string ByAngle(Point start, IEnumerable<Point> others) => $"seen from {start}, by angle: {List(others)}";
    public static string AddPoint(Point point, IEnumerable<Point> kept) => $"add {point}: {List(kept)}";
    public static string DropPoint(Point dropped, Point next) => $"drop {dropped}, the way to {next} does not turn left there";
    public static string NextCorner(Point current, Point next) => $"from {current}, nothing is to the right of {next}";

    // Trees
    private static string Range((int From, int To, object? Answer) node) =>
        $"positions {node.From} to {node.To} give {Values.Format(node.Answer)}";
    public static string TreeQuery(IEnumerable<(int From, int To, object? Answer)> nodes, object answer) =>
        $"{string.Join("; ", nodes.OrderBy(node => node.From).Select(Range))}. Together: {Values.Format(answer)}";
    public static string TreeUpdate((int From, int To, object? Answer) node) => $"now {Range(node)}";
    public static string FenwickSum(int count, IEnumerable<int> cells, object sum) =>
        $"the first {count} elements are in cells {List(cells)}, their sum is {Values.Format(sum)}";
    public static string FenwickChange(int cell, object value) => $"cell {cell} becomes {Values.Format(value)}";
    public static string TrieFollow(char letter, string prefix) => $"follow '{letter}' to \"{prefix}\"";
    public static string TrieCreate(char letter, string prefix) => $"create '{letter}' for \"{prefix}\"";
    public static string TrieMissing(char letter, string prefix) => $"nothing continues \"{prefix}\" with '{letter}'";
    public static string Climb(int a, int depthA, int b, int depthB) =>
        $"{a} is at depth {depthA} and {b} at depth {depthB}: go up from {(depthA >= depthB ? a : b)}";

    // Formulas
    public static string TakeOutOfRoot(Formula value, Formula outside, Formula inside, Formula root) =>
        $"{value} = {outside} ** 2 * {inside}, so the root is {root}";
    public static string CommonDenominator(Formula fraction) => $"over a common denominator: {fraction}";
    public static string Equality(Formula before, Formula after) => $"{before} = {after}";
    public static string Simplified(Formula formula) => $"simplify: {formula}";
    public static string Derivative(string rule, Formula formula, Formula derivative) =>
        $"{rule} rule: ({formula})' = {derivative}";
    public static string AbsoluteDerivative(Formula function, Formula inside, Formula derivative) =>
        $"{function} is {inside} where this is positive, and {Negative(inside)} where it is negative, so ({function})' = {derivative}";
    public static string Corner(Formula function, Formula symbol, Formula point) =>
        $"{function} has a corner at {symbol} = {point}, so there is no derivative there";
    public static string NoCorner(Formula function, Formula symbol, Formula point, Formula whole, Formula value) =>
        $"{function} has a corner at {symbol} = {point}, but {whole} does not: its derivative there is {value}";
    private static string Negative(Formula formula) => formula is Symbolic.Sum ? $"-({formula})" : $"{Algebra.Negate(formula)}";
    // Limits
    public const string NeverSettles = "L'Hopital does not work with functions that go up and down forever";

    public static string Indeterminate(string form, Formula changed) => $"{form} says nothing yet, so write it as {changed}";
    public const string UseDerivatives = "so use L'Hopital";
    public static string LHopital(string form, Formula top, Formula bottom, Formula ratio) =>
        $"{form}, {UseDerivatives}: ({top})' / ({bottom})' = {ratio}";
    public static string AsFraction(Formula top, Formula bottom) => $"0 * infinity says nothing yet, so write it as {InProduct(top)} / {Below(bottom)}";
    public static string WriteAs(Formula product, Formula top, Formula bottom) => $"write {product} as {InProduct(top)} / {Below(bottom)}";
    public static string GrowsSlower(Symbol symbol, KnownGrowth.Speed slower, KnownGrowth.Speed faster, Formula top, Formula bottom, string limit)
    {
        return $"{Name(slower)} grow slower than {Name(faster)}, so {InProduct(top)} / {Below(bottom)} goes to {limit}";

        string Name(KnownGrowth.Speed speed) => speed switch
        {
            KnownGrowth.Speed.Logarithm => "logarithms",
            KnownGrowth.Speed.Power => $"powers of {symbol}",
            _ => "exponentials"
        };
    }
    public static string SplitLogarithm(Formula inside, Formula simple) =>
        $"so write ln({inside}) as ln({InProduct(inside)} / {Below(simple)}) + ln({simple})";
    public static string FirstPart(Formula multiplier, Formula inside, Formula simple, Formula limit)
    {
        var logarithm = $"ln({InProduct(inside)} / {Below(simple)})";
        return $"{logarithm} goes to the number ln({limit}), so {InProduct(multiplier)} * {logarithm} goes to 0";
    }
    public static string FasterToZero(Symbol symbol, Formula logarithm, Formula product) =>
        $"powers of {symbol} go to 0 faster than {logarithm} goes to -infinity, so {product} goes to 0";
    public static string AsExponential(string form, Formula power, Formula logarithm) =>
        $"{form} says nothing yet, so write {power} as e ** ({logarithm})";
    public const string OneToInfinity = "1 ** infinity says nothing yet, but (1 + u) ** v goes to e ** (the limit of u * v) when u goes to 0";
    public static string HereUAndV(Formula u, Formula v, Formula product) => $"here u = {u} and v = {v}, so u * v = {product}";
    public static string WholeLimit(Formula exponent, string result)
    {
        var text = exponent.Equals(Constant.Infinity) || exponent is Constant ? $"e ** {exponent}" : $"e ** {InPower(exponent)}";
        return $"so the whole limit is {text}{(text == result ? "" : $" = {result}")}";
    }
    public static string Conjugate(Formula conjugate, Formula product) =>
        $"infinity - infinity says nothing yet, so multiply and divide by {conjugate}: {InProduct(product)} / {Below(conjugate)}";
    public static string LargestTerm(Formula term, Formula rest, Formula limit) =>
        $"infinity - infinity says nothing yet, so take out {term}: what remains, {rest}, goes to {limit}";
    public static string MultiplyBoth(Formula conjugate, Formula changed) => $"multiply both parts by {conjugate}, and {changed} remains";
    public static string WriteTangents(Formula changed) => $"tan is sin / cos, so write it as {changed}";
    public static string SplitFraction(IEnumerable<Formula> parts, Formula bottom) =>
        $"split the fraction: {string.Join(" + ", parts.Select(part => $"{InProduct(part)} / {Below(bottom)}"))}";
    public static string LookAt(Formula part, Formula bottom) => $"look at {InProduct(part)} / {Below(bottom)}";
    public static string AddLimits(IReadOnlyList<Formula> limits, Formula result) =>
        $"add the limits: {string.Join(" + ", limits.Select(limit => $"{limit}".StartsWith('-') ? $"({limit})" : $"{limit}"))} = {result}";
    public static string ChangeVariable(Symbol symbol, Formula value, Formula point, Formula changed) =>
        $"let {symbol} = {value}, which goes to {point}: the formula becomes {changed}";
    public static string StaysBounded(Formula bounded, Formula small, bool isWave) =>
        $"{bounded} stays between {(isWave ? "-1 and 1" : "two numbers")}, and {small} goes to 0, so their product goes to 0";
    public static string TangentAtPole(Formula argument, string limit) => $"tan({argument}) is sin({argument}) / cos({argument}), and cos({argument}) goes to 0, so it goes to {limit}";
    public static string ArctanAtInfinity(Formula function, string argument, string limit) => $"{function} goes to {limit} when its argument goes to {argument}";
    public static string LogarithmAtZero(FunctionCall function) => $"{function} goes to -infinity, because {function.Argument} goes to 0";
    public static string FunctionGoesTo(FunctionCall function, Formula argument, Formula result) => $"so {function} goes to {function.Name}({argument}) = {result}";
    public static string LookInsidePower(Formula ratio, Formula coefficient, Formula inside, int power) =>
        $"{ratio} is {Before(coefficient)}({inside}) ** {power}, so look only at {inside}";
    public static string BackToPower(Formula coefficient, Formula inside, Formula value, int power, Formula result) =>
        $"{inside} goes to {value}, so the limit is {Before(coefficient)}{Parenthesized(value)} ** {power} = {result}";
    private static string Before(Formula coefficient) => coefficient is Number { IsOne: true } ? "" : $"{InProduct(coefficient)} * ";
    private static string Parenthesized(Formula value) => $"{value}" is var text && (text.StartsWith('-') || text.Contains(' ') || text.Contains('/')) ? $"({text})" : text;
    public static string BothSides(Formula symbol, Formula point, bool isLeft) => $"=== To the {(isLeft ? "left" : "right")} of {symbol} = {point} ===";
    public const string WithoutDerivatives = "=== Without L'Hopital ===";
    public static string SaysNothing(string form) => $"{form} says nothing yet";
    public static string LimitIs(string value) => $"so the limit is {value}";
    public static string KnownLimit(Formula function, Formula simple, Formula limit, Formula small) =>
        $"{InProduct(function)} / {Below(simple)} goes to {limit}, because {small} goes to 0";
    public static string WhatRemains(Formula rest, string restLimit, Formula known, string result)
    {
        if (rest is Number { IsOne: true }) return $"nothing else remains, so the limit is {result}";
        var text = rest.HasSymbols ? $"what remains is {rest}, which goes to {restLimit}" : $"what remains is {rest}";
        if (known is Number { IsOne: true }) return rest.HasSymbols ? text : $"{text}, so the limit is {result}";
        var first = restLimit.StartsWith('-') || restLimit.Contains('/') ? $"({restLimit})" : restLimit;
        return $"{text}, so the limit is {first} * {InProduct(known)} = {result}";
    }
    public const string WithDerivatives = "=== With L'Hopital, which is only for 0/0 and infinity/infinity ===";
    public static string DivideBothBy(Formula term, Formula top, Formula bottom, string limit) =>
        $"divide both parts by {term}: {(bottom is Number { IsOne: true } ? $"{top}" : $"{($"{top}".Contains(" / ") ? $"({top})" : InProduct(top))} / {InPower(bottom)}")}, which goes to {limit}";
    public static string LookAtExponent(Formula exponent) => $"look only at the exponent, {exponent}";
    public static string PowerGoesTo(Formula power, Formula @base, Formula exponent, string limit)
    {
        var last = $"{(@base is Constant ? $"{@base}" : InPower(@base))} ** {(exponent.Equals(Constant.Infinity) ? $"{exponent}" : InPower(exponent))}";
        return $"so {power} goes to {last}{(last == limit ? "" : $" = {limit}")}";
    }
    public static string DivideBySmall(string value, bool isPositive, string limit) =>
        $"{value} divided by very small {(isPositive ? "positive" : "negative")} numbers goes to {limit}";
    public static string Continuous(Formula formula, Formula symbol, Formula point, string value) =>
        $"{formula} has a value at {symbol} = {point}, and this is the limit: {value}";
    public static string OnlyOneSide(Formula formula, Formula symbol, Formula point, bool isLeft) =>
        $"{formula} exists only to the {(isLeft ? "left" : "right")} of {symbol} = {point}, so look only there";
    public static string SignNear(Formula function, Formula value, Formula symbol, Formula point, Symbolic.Side side) =>
        (point.Contains(Constant.Infinity.Equals)
            ? $"when {symbol} goes to {point}"
            : $"{(side == Symbolic.Side.Left ? ToTheLeft : ToTheRight)} of {symbol} = {point}") + $", {function} is {value}";
    public const string ToTheLeft = "to the left";
    public const string ToTheRight = "to the right";
    public static string Becomes(Formula formula, Formula changed, bool isConstant) =>
        isConstant ? $"so {formula} is always {changed} there" : $"so {formula} is {changed} there";
    public static string Growth(Formula formula, string limit) => $"comparing how fast the parts of {formula} grow gives {limit}";
    public static string TaylorTerm(int order, Formula point, Formula derivative, Formula coefficient) => order switch
    {
        0 => $"f({point}) = {derivative}",
        1 => $"f'({point}) = {derivative}",
        _ => $"derivative {order} at {point} is {derivative}, and divided by {order}! it is {coefficient}"
    };

    // Laurent series and residues
    public static string NoPole(Formula symbol, Formula point) => $"{symbol} = {point} is not a pole: there are no negative powers";
    public static string Pole(Formula symbol, Formula point, int order) => $"{symbol} = {point} is a pole of order {order}";
    public static string EssentialSingularity(Formula symbol, Formula point) =>
        $"{symbol} = {point} is an essential singularity: the negative powers never end";
    public static string ResidueAtPole(Formula symbol, Formula point, int order, Formula residue)
    {
        var product = $"{InPower(Algebra.Subtract(symbol, point))}{(order == 1 ? "" : $" ** {order}")} * f({symbol})";
        return order switch
        {
            1 => $"the residue is the limit of {product}, which is {residue}",
            2 => $"the residue is the limit of ({product})', which is {residue}",
            _ => $"the residue is the limit of derivative {order - 1} of {product}, divided by {order - 1}!, which is {residue}"
        };
    }
    public static string ResidueFromSeries(Formula symbol, Formula point, Formula residue) =>
        $"the coefficient of {Algebra.Raise(Algebra.Subtract(symbol, point), Number.MinusOne)} in the Laurent series is {residue}";
    public static string ResidueAtInfinity(Formula symbol, Formula changed) =>
        $"at infinity, replace {symbol} with 1 / {symbol} and multiply by -1 / {symbol} ** 2: the residue at 0 of {changed}";

    // Laplace
    public static string LaplaceOf(Formula formula, Formula result) => $"the transform of {formula} is {result}";
    public static string LaplaceShift(Formula factor, Formula transform, Formula variable, Formula moved) =>
        $"the factor {factor} changes {variable} into {moved} in {transform}";
    public static string LaplaceTimes(Formula time, int count, Formula result) =>
        $"{(count == 1 ? $"the factor {time} is a derivative with the sign changed" : $"the factor {time} ** {count} means {count} derivatives, each with the sign changed")}: {result}";
    public static string LaplaceDivided(Formula formula, Formula transform, Formula variable, Formula result) =>
        $"dividing by the time means the integral of {transform} from {variable} to infinity, so the transform of {formula} is {result}";
    public static string OnePole(Formula variable, Formula pole, int order, Formula part) =>
        $"the pole {variable} = {pole}{(order == 1 ? "" : $" of order {order}")} gives {part}";
    public static string TwoPoles(Formula variable, Formula first, Formula second, Formula part) =>
        $"the poles {variable} = {first} and {variable} = {second} give {part}";
    public static string InverseByDerivative(Formula formula, Formula derivative, Formula time) =>
        $"the derivative of {formula} is {derivative}, and its inverse transform is -{time} * f({time})";

    // Differential equations
    public static string TransformedEquation(Formula polynomial, string unknown, Formula variable, Formula right) =>
        $"with {unknown} as the Laplace transform of the solution, the equation is {InProduct(polynomial)} * {unknown}({variable}) = {right}";
    public static string CharacteristicEquation(Formula polynomial, Formula symbol, IEnumerable<Formula> roots) =>
        $"the characteristic equation {polynomial} = 0 has the roots {string.Join(", ", roots.Select(root => $"{symbol} = {root}"))}";
    public static string TryPowers(Formula time, Formula power) => $"this is Euler's equation, so look for solutions like {time} ** {power}";
    public static string ParticularSolution(Formula solution) => $"one solution of the whole equation is {solution}";
    public static string Variation(IReadOnlyList<Formula> basis, IReadOnlyList<Formula> derivatives, Formula time) =>
        $"look for {string.Join(" + ", basis.Select((function, i) => $"u{i + 1}({time}) * {InProduct(function)}"))}, where {string.Join(", ", derivatives.Select((derivative, i) => $"u{i + 1}' = {derivative}"))}";
    public static string GeneralSolution(Formula solution) => $"all solutions are {solution}";
    public static string Constants(IEnumerable<Formula> constants, IEnumerable<Formula> values) =>
        $"the values at the start give {string.Join(", ", constants.Zip(values, (constant, value) => $"{constant} = {value}"))}";
    public static string IntegratingFactor(Formula factor, Formula unknown, Formula product) =>
        $"multiply by {factor}, so that the left side is a derivative: ({Algebra.Multiply(factor, unknown)})' = {product}";
    public static string Bernoulli(Formula unknown, Formula meaning, Formula equation) =>
        $"this is Bernoulli's equation, so let {unknown} = {meaning}, which has a linear equation: {equation} = 0";
    public static string AlsoZero(Formula unknown) => $"{unknown} = 0 is also a solution, but it is lost when dividing by {unknown}";
    public static string ConstantSolution(Formula unknown, Formula value) => $"{unknown} = {value} makes the derivative 0, so the solution is constant";
    public static string Separate(Formula unknown, Formula withUnknown, Formula withTime) =>
        $"separate the variables: the derivative of {unknown} is {InProduct(withTime)} multiplied by {Solver.Replace(withUnknown, new Symbol($"{((UnknownFunction)unknown).Name}'0"), unknown)}";
    public static string Integrated(Formula left, Formula right) => $"integrate both sides: {left} = {right}";

    // Matrices
    public const string NoMorePivots = "a column has only zeros where a pivot is needed, so the determinant is 0";
    public const string FirstUnknownMatrix = "let Y = X * B, so A * Y = C:";
    public const string SecondUnknownMatrix = "now X * B = Y, which is the same as transpose(B) * transpose(X) = transpose(Y):";

    public static string SwapRows(int first, int second, string rows) => $"swap row {first + 1} and row {second + 1}: {rows}";
    public static string DivideRow(int row, Formula pivot, string rows) => $"divide row {row + 1} by {pivot}: {rows}";
    public static string SubtractRow(int row, Formula times, int pivotRow, string rows) =>
        times is Number { Sign: < 0 }
            ? $"row {row + 1} plus {Times(Algebra.Negate(times))}row {pivotRow + 1}: {rows}"
            : $"row {row + 1} minus {Times(times)}row {pivotRow + 1}: {rows}";
    private static string Times(Formula number) => number is Number { IsOne: true } ? "" : $"{InProduct(number)} * ";
    public static string SmallDeterminant(Formula a, Formula b, Formula c, Formula d, Formula result) =>
        $"{InProduct(a)} * {InProduct(d)} - {InProduct(b)} * {InProduct(c)} = {result}";
    public static string DeterminantFromPivots(Formula result) =>
        $"the determinant is the product on the diagonal, with a changed sign for each swap: {result}";
    public static string ExpandDeterminant(Formula result) => $"expanding the determinant gives {result}";
    public static string WithDeterminant(Formula determinant) => $"the determinant is {determinant}, so there is one solution when this is not 0";
    public static string FewPivots(int pivots, int unknowns) => $"there are only {pivots} pivots for {unknowns} unknowns, so there are infinitely many solutions";
    public static string CharacteristicPolynomial(Formula symbol, Formula polynomial) => $"the determinant of {symbol} * I - A is {polynomial}";
    public static string EigenvectorSystem(Formula value, string rows) => $"for the eigenvalue {value}, solve (A - {InProduct(value)} * I) * v = 0: {rows}";
    public static string EigenvaluesFor(IEnumerable<Formula> values) => $"the eigenvalues are {string.Join(", ", values)}, and e ** A is a polynomial in A that fits e ** x there";

    // Systems that are not linear
    public static string Express(Formula equation, Formula unknown, Formula value) => $"from {equation} = 0 comes {unknown} = {value}, so put it in the other equations";
    public static string RootsInSystem(Formula equation, Formula unknown, IReadOnlyCollection<Formula> roots) => roots.Count == 0
        ? $"{equation} = 0 has no solutions here"
        : $"{equation} = 0 gives {string.Join(" or ", roots.Select(root => $"{unknown} = {root}"))}";
    public static string ValuesTogether(IEnumerable<KeyValuePair<Symbol, Formula>> values) =>
        $"together: {string.Join(", ", values.Select(pair => $"{pair.Key} = {pair.Value}"))}";
    public static string Eliminate(IEnumerable<Formula> equations) =>
        $"combining the equations gives an equivalent system: {string.Join(", ", equations.Select(equation => $"{equation} = 0"))}";
    public static string Extreme(Formula formula, Formula value, bool isSmallest) => $"the {(isSmallest ? "smallest" : "largest")} value of {formula} is {value}";
    public static string DoesNotFit(string values) => $"{values} does not check in the first equations";
    public static string NotInSetTogether(string values, string set) => $"{values} is not in {set}";

    // Special functions
    public static string Gamma(Formula argument, Formula factors, Formula last, Formula value) =>
        $"gamma(x + 1) = x * gamma(x), so gamma({argument}) = {InProduct(factors)} * gamma({last}), and gamma({last}) = {value}";
    public static string Legendre(int degree, Formula polynomial) => $"P{degree} = {polynomial}";

    // The Z transform and recurrences
    public static string ZTransformOf(Formula sequence, Formula result) => $"the table gives {result} for {sequence}";
    public static string ZTransformTimes(Formula index, Formula variable, int count, Formula result) =>
        $"{(count == 1 ? $"the factor {index} means a derivative" : $"the factor {index} ** {count} means {count} derivatives, each")} multiplied by -{variable}: {result}";
    public static string FirstValue(Formula index, int place, Formula value) => $"the formula is not good for {index} = {place}, where the value is {value}";
    public static string TransformedRecurrence(Formula polynomial, string unknown, Formula variable, Formula right) =>
        $"with {unknown} as the Z transform of the solution, the recurrence is {InProduct(polynomial)} * {unknown}({variable}) = {right}";

    // Fourier
    public static string Symmetry(Formula symbol, bool isEven) => isEven
        ? $"f(-{symbol}) = f({symbol}), so there are no sines"
        : $"f(-{symbol}) = -f({symbol}), so there are only sines";
    public static string FourierCoefficient(string name, Formula index, Formula value) => $"{name}{index} = {value}";
    public static string OtherCoefficients(Formula symbol, Formula index, Formula cosine, Formula sine) =>
        $"the formulas are not good for {symbol} = {index}, where a{index} = {cosine} and b{index} = {sine}";
    public static string SplitForFourier(IEnumerable<Complex> values, int parts) => parts == 2
        ? $"split {ListOf(values)} into the values at even places and at odd places"
        : $"split {ListOf(values)} into {parts} parts, each with every value number {parts}";
    public static string FourierOf(IEnumerable<Complex> values, IEnumerable<Complex> result) => $"the transform of {ListOf(values)} is {ListOf(result)}";
    public static string DivideByLength(int length) => $"divide everything by {length}";

    private static string ListOf(IEnumerable<Complex> values) => $"[{string.Join(", ", values.Select(value => value.Imaginary == 0 ? Values.Format(value.Real) : Values.Format(value)))}]";

    // Integrals
    public const string SwapEnds = "the ends are in reverse order, so change them and the sign";

    public static string Integral(string rule, Formula formula, Formula symbol, Formula result) =>
        $"{rule}: the integral of {formula} d{symbol} is {result}";
    public static string Substitution(Formula unknown, Formula inner, Formula derivative, Formula symbol, Formula changed) =>
        $"let {unknown} = {inner}, so d{unknown} = ({derivative}) d{symbol}: the integral of {changed} d{unknown}";
    public static string NewVariable(Formula unknown, Formula inner, Formula symbol, Formula value, Formula changed) =>
        $"let {unknown} = {inner}, so {symbol} = {value}: the integral of {changed} d{unknown}";
    public static string NewIntegral(Formula unknown, Formula inner, Formula changed) =>
        $"let {unknown} = {inner}: the integral of {changed} d{unknown}";
    public static string ByParts(Formula u, Formula derivativeOfU, Formula v, Formula derivativeOfV, Formula next, Formula symbol) =>
        $"by parts, with u = {u} and v' = {derivativeOfV}, so u' = {derivativeOfU} and v = {v}: u * v = {Algebra.Multiply(u, v)}, minus the integral of {next} d{symbol}";
    public static string SameIntegral(Formula formula, Formula symbol, Formula outside, Formula times, Formula result) =>
        $"the first integral appears again: with I = the integral of {formula} d{symbol}, I = {outside} - {Before(times)}I, so I = {result}";
    public static string AbsoluteOnParts(Formula function, IEnumerable<(Formula Value, Formula From, Formula To)> parts, Formula symbol) =>
        $"{function} is {string.Join(", and ", parts.Select(part => $"{part.Value} from {symbol} = {part.From} to {symbol} = {part.To}"))}";
    public static string PartOfIntegral(Formula from, Formula to) => $"=== From {from} to {to} ===";
    public static string AddIntegrals(IReadOnlyList<Formula> parts, Formula result) => $"{string.Join(" + ", parts.Select(Later))} = {result}";
    public static string LogarithmOfOpposite(Formula inside, Formula opposite) => $"{inside} is negative here, so use ln({opposite}), which has the same derivative as ln({inside})";
    public static string PerfectSquare(Formula formula, Formula inside, Formula rest) => $"{formula} = ({inside}) ** 2 + {rest}";
    public static string OddFunction(Formula symbol, Formula from, Formula to) =>
        $"f(-{symbol}) = -f({symbol}), so the function is odd: from {from} to {to}, the two halves have opposite signs and their sum is 0";
    public static string EvenFunction(Formula symbol, Formula from, Formula to) =>
        $"f(-{symbol}) = f({symbol}), so the function is even: from {from} to {to}, the two halves are equal, so take twice the integral from 0 to {to}";
    /// <summary>Null if there is nothing to calculate.</summary>
    public static string? TwoHalves(Formula half, Formula result) => $"2 * {half}" == $"{result}" ? null : $"2 * {Parenthesized(half)} = {result}";
    public static string OddPart(Formula odd, Formula from, Formula to, Formula rest) =>
        $"{odd} is an odd function, so its integral from {from} to {to} is 0, and only {rest} remains";
    public const string AllParts = "=== Together ===";
    public const string LimitAtInfinity = "F(infinity) is the limit of F(x)";
    public static string PartialFractions(Formula formula, Formula pieces) => $"partial fractions: {formula} = {pieces}";
    public static string Jumps(Formula value) => $"arctan jumps between the ends, which adds {value}";
    public static string Newton(Formula antiderivative, Formula symbol, Formula from, Formula to, Formula top, Formula bottom, Formula result) =>
        $"with F({symbol}) = {antiderivative}, F({to}) - F({from}) = {top} - {Later(bottom)}{($"{top} - {Later(bottom)}" == $"{result}" ? "" : $" = {result}")}";
    private static string Later(Formula value) => value is Symbolic.Sum || $"{value}".StartsWith('-') ? $"({value})" : $"{value}";

    // Equations
    public const string NegativeDiscriminant = "it is negative, so there are no real solutions";

    public const string NotAllPositive = "the logarithms do not all have a meaning for the same value, so there are no solutions";

    /// <summary>Null if nothing changes, so there is nothing to explain.</summary>
    public static string? SimplerLogarithm(Formula value, Formula @base, Formula result) =>
        FormulaPrinter.PrintLogarithm(value, @base) is var text && text == $"{result}" ? null : $"{text} = {result}";
    public static string Needs(IEnumerable<string> conditions) => $"the equation needs {string.Join(", ", conditions)}";
    public static string DivideByCount(Formula left, Formula right, Formula logarithm, Formula value) => $"{left} = {right}, so {logarithm} = {value}";
    /// <summary>The number is null if it was already written as a logarithm.</summary>
    public static string JoinNumber(Formula inside, Formula value, Formula? number, Formula? @base)
    {
        var (first, second) = (Logarithm($"{inside}"), Logarithm($"{value}"));
        var product = Logarithm($"{InProduct(value)} * {InProduct(inside)}");
        return $"{(number is null ? "" : $"{number} = {second}, so ")}{first} {(number is null ? $"+ {second}" : $"{number}".StartsWith('-') ? $"- {Algebra.Negate(number)}" : $"+ {number}")} = {product}";

        string Logarithm(string text) => @base is null ? $"ln({text})" : @base.Equals(Number.Of(10)) ? $"lg({text})" : $"log({text}, {@base})";
    }
    public static string EqualLogarithms(Formula left, Formula right, Formula? @base) => @base is null
        ? $"ln({left}) = ln({right}), so {left} = {right}"
        : $"{FormulaPrinter.PrintLogarithm(left, @base)} = {FormulaPrinter.PrintLogarithm(right, @base)}, so {left} = {right}";
    public static string WithoutLogarithm(Formula inside, Formula exponent, Formula value) =>
        exponent is Number { IsOne: true } || $"e ** {InPower(exponent)}" == $"{value}"
            ? $"{inside} = {value}"
            : $"{inside} = e ** {InPower(exponent)} = {value}";
    public static string Respects(Formula symbol, Formula solution, IEnumerable<string> conditions) => $"{symbol} = {solution} respects {string.Join(", ", conditions)}";
    public static string MoveToLeft(Formula formula) => $"move everything to the left: {formula} = 0";
    public static string Equation(Formula formula) => $"{formula} = 0";
    public static string OnlyNumerator(Formula formula) => $"put everything over one line and keep the top: {formula} = 0";
    public static string MultiplyBy(Formula number, Formula formula) => $"multiply by {number}: {formula} = 0";
    public static string InInterval(Formula symbol, Formula from, Formula to, IReadOnlyList<Formula> solutions) =>
        $"between {from} and {to} there is {(solutions.Count == 0 ? "no solution" : string.Join(", ", solutions.Select(solution => $"{symbol} = {solution}")))}";
    public static string Together(Formula symbol, IEnumerable<Formula> solutions) => $"together: {string.Join(" or ", solutions.Select(solution => $"{symbol} = {solution}"))}";
    public static string WhereItHasTheValue(string function, Formula angle, Formula value, bool hasTwo, bool repeatsFaster)
    {
        var first = $"{function}({angle}) = {value}";
        var other = function == "sin" ? $"pi - {InProduct(angle)}" : $"{Algebra.Negate(angle)}";
        return repeatsFaster
            ? $"{first}, and {function} has this value again after every pi"
            : $"{first}{(hasTwo ? $", {function}({other}) has the same value," : ",")} and {function} repeats after 2 * pi";
    }
    public static string BackFromArc(Formula inside, string function, Formula value) => $"so {inside} = {function}({value})";
    public static string SomeTurnsAreNotGood(Formula symbol, Formula solution, IEnumerable<string> conditions, IReadOnlyList<Formula> good) =>
        $"from {symbol} = {solution}, the equation needs {string.Join(" and ", conditions)}, so "
        + (good.Count == 0 ? "nothing remains" : $"only {string.Join(" or ", good.Select(value => $"{symbol} = {value}"))} remains");
    public static string UseSquares(Formula removed, Formula other, Formula equation) => $"{removed} ** 2 = 1 - {other} ** 2, so {equation} = 0";
    public static string OneIsSumOfSquares(Formula sine, Formula cosine) => $"write 1 as {sine} ** 2 + {cosine} ** 2, so that all terms have the same degree";
    public static string CosineIsNotZero(Formula sine, Formula cosine) => $"{cosine} = 0 is not a solution, because then {sine} is 1 or -1, so we can divide by it";
    public static string OneSine(Formula sine, Formula cosine, Formula a, Formula b, Formula size, Formula shift) =>
        $"{Algebra.Add(Algebra.Multiply(a, sine), Algebra.Multiply(b, cosine))} = r * sin({sine.Parts.First()} + d), where r = sqrt({Parenthesized(a)} ** 2 + {Parenthesized(b)} ** 2) = {size} and tan(d) = {Algebra.Divide(b, a)}, so d = {shift}";
    public static string EachFactor(IEnumerable<Formula> factors) =>
        $"a product is 0 when a factor is 0: {string.Join(", or ", factors.Select(factor => $"{factor} = 0"))}";
    public static string NeverZero(Formula formula) => $"{formula} is never 0";
    public static string CommonUnknown(Formula symbol, Formula rest) => $"{symbol} is a common factor, so {symbol} = 0 or {rest} = 0";
    public static string Solution(Formula symbol, Formula solution) => $"{symbol} = {solution}";
    public static string Discriminant(Formula a, Formula b, Formula c, Formula value) =>
        $"the discriminant is {InPower(b)} ** 2 - 4 * {InProduct(a)} * {InProduct(c)} = {value}";
    public static string QuadraticSolution(Formula symbol, Formula minusB, Formula root, Formula twoA, string sign, Formula solution) =>
        $"{symbol} = ({minusB} {sign} {InProduct(root)}) / {InPower(twoA)} = {solution}";
    public static string WithoutSquare(Formula symbol, Formula value, Formula equation) => $"let {symbol} = {value}, so that the square disappears: {equation} = 0";
    public static string CubicDiscriminant(Formula p, Formula q, Formula value) =>
        $"with p = {p} and q = {q}, (q/2) ** 2 + (p/3) ** 3 = {value}";
    public static string Cardano(Formula symbol, Formula value) => $"it is positive, so there is one real root, from Cardano's formula: {symbol} = {value}";
    public static string ThreeRoots(Formula symbol, Formula size, Formula cosine) =>
        $"it is negative, so there are three real roots: {symbol} = {InProduct(size)} * cos(angle), where cos(3 * angle) = {cosine}";
    public static string RationalRoot(Formula symbol, Formula root) => $"{symbol} = {root} is a solution, so divide with Horner's scheme:";
    public static string Remains(Formula rest) => $"what remains is {rest} = 0";
    public static string NoRealSolutions(Formula formula) => $"{formula} = 0 has no real solutions";
    public static string EvenPower(int n) => $"a real number to the power {n} is never negative";
    public static string NewUnknown(Formula unknown, Formula meaning, Formula equation) => $"let {unknown} = {meaning}: {equation} = 0";
    public static string BackToUnknown(Formula meaning, Formula value) => $"{meaning} = {value}";
    public static string TakeLogarithm(Formula equation) => $"take the logarithm of both sides: {equation} = 0";
    public static string OnlyPositive(Formula formula) => $"{formula} cannot have this value";
    public static string RaiseBothSides(Formula left, Formula right, Formula power, Formula equation) =>
        $"raise both sides of {left} = {right} to the power {power}: {equation} = 0";
    public static string BetweenMinusOneAndOne(Formula formula, Formula value)
    {
        var size = Evaluator.ToRational(value) is { } number ? number.ToDouble() : double.NaN;
        var about = value is Number || double.IsNaN(size) ? "" : string.Create(System.Globalization.CultureInfo.InvariantCulture, $", about {size:0.###},");
        return $"{formula} is always between -1 and 1, but {value}{about} is {(size < 0 ? "smaller than -1" : "larger than 1")}, so there is no solution here";
    }
    public static string Angles(Formula angle, IEnumerable<Formula> values) =>
        string.Join(" or ", values.Select(value => $"{angle} = {value}"));
    public static string DivideByCosine(Formula cosine, int degree, Formula equation) =>
        $"divide by {cosine}{(degree == 1 ? "" : $"**{degree}")}: {equation} = 0";
    public static string AuxiliaryAngle(Formula size, Formula sine, Formula value) => $"divide by {size}: {sine} = {value}";
    public static string HalfAngle(Formula tangent, Formula equation) => $"write everything with {tangent}: {equation} = 0";
    public static string Excluded(Formula symbol, Formula value, string condition) => $"{symbol} = {value} is not good, because the equation needs {condition}";
    public static string DoesNotCheck(Formula symbol, Formula value) => $"{symbol} = {value} does not check in the first equation";
    public static string NotInSet(Formula symbol, Formula value, string set) => $"{symbol} = {value} is not in {set}";
    public static string LongDivision(Formula term, Formula rest) => $"add {term} to the quotient, and {rest} remains";

    /// <summary>The table from school: the coefficients above, and the results under them.</summary>
    public static IEnumerable<string> HornerTable(IReadOnlyList<Formula> coefficients, Formula value, IReadOnlyList<Formula> row)
    {
        var width = coefficients.Concat(row).Max(formula => $"{formula}".Length) + 2;
        var side = $"{value}";
        yield return $"{new string(' ', side.Length)} |{string.Concat(coefficients.Select(formula => $"{formula}".PadLeft(width)))}";
        yield return $"{side} |{string.Concat(row.Select(formula => $"{formula}".PadLeft(width)))}";
    }

    private static string InPower(Formula formula) => formula is Number { Sign: >= 0, Integer: not null } or Symbol ? $"{formula}" : $"({formula})";
    private static string Below(Formula formula) => formula is Symbolic.Product or Symbolic.Sum || $"{formula}".Contains(" / ") ? $"({formula})" : $"{formula}";
    private static string InProduct(Formula formula) =>
        formula is Sum || $"{formula}".StartsWith('-') || formula is Number { Integer: null } ? $"({formula})" : $"{formula}";

    public static string CommonFactor(Formula factor, Formula rest) => $"divide both parts by {factor}, and {rest} remains";
}
