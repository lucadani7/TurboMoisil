using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using TurboMoisil.Algorithms;
using TurboMoisil.Language;
using TurboMoisil.Logic;
using TurboMoisil.Symbolic;

namespace TurboMoisil.Runtime;

/// <summary>The built-in functions, except print, showSteps and hideSteps. The type checker has already checked the arguments.</summary>
public static class Builtins
{
    private const int MaxListSize = 100_000_000;
    private const int MaxGraphSize = 10_000_000;
    private const int MaxDerivatives = 100;
    private const int MaxPlace = 1000;

    /// <summary>Calls a function. Step receives a description of each step of an algorithm, or is null when nobody listens.</summary>
    public static object? Call(string function, object?[] args, Action<string>? step)
    {
        switch (function)
        {
            case "concat": return string.Concat(args.Select(Values.Format));

            // Texts
            case "decimals": return Decimals(args[0]!, Int(args[1]));
            case "join": return string.Join(Text(args[1]), List(args[0]).Select(Values.Format));
            case "substring": return TextFunctions.Substring(Text(args[0]), Int(args[1]), args.Length == 3 ? Int(args[2]) : Text(args[0]).Length);
            case "split": return new List<object?>(TextFunctions.Split(Text(args[0]), Text(args[1])));
            case "trim": return Text(args[0]).Trim();
            case "indexOf" when args[0] is List<object?> list: return Index(Position(list.FindIndex(item => Values.AreEqual(item, args[1]))));
            case "lastIndexOf" when args[0] is List<object?> list: return Index(Position(list.FindLastIndex(item => Values.AreEqual(item, args[1]))));
            case "count" when args[0] is List<object?> list: return (BigInteger)list.Count(item => Values.AreEqual(item, args[1]));
            case "reverse" when args[0] is List<object?> list:
                list.Reverse();
                return null;
            case "indexOf": return Index(TextFunctions.IndexOf(Text(args[0]), Text(args[1])));
            case "lastIndexOf": return Index(TextFunctions.LastIndexOf(Text(args[0]), Text(args[1])));
            case "count": return (BigInteger)TextFunctions.Count(Text(args[0]), Text(args[1]));
            case "startsWith": return Text(args[0]).StartsWith(Text(args[1]), StringComparison.Ordinal);
            case "endsWith": return Text(args[0]).EndsWith(Text(args[1]), StringComparison.Ordinal);
            case "replace": return TextFunctions.Replace(Text(args[0]), Text(args[1]), Text(args[2]));
            case "toUpper": return Text(args[0]).ToUpperInvariant();
            case "toLower": return Text(args[0]).ToLowerInvariant();
            case "reverse": return TextFunctions.Reverse(Text(args[0]));
            case "repeat": return TextFunctions.Repeat(Text(args[0]), Int(args[1]));
            case "padLeft": return TextFunctions.PadLeft(Values.Format(args[0]), Int(args[1]));
            case "padRight": return TextFunctions.PadRight(Values.Format(args[0]), Int(args[1]));
            case "isLetter": return TextFunctions.IsLetter(Text(args[0]));
            case "isDigit": return TextFunctions.IsDigit(Text(args[0]));
            case "isSpace": return TextFunctions.IsSpace(Text(args[0]));
            case "code": return (BigInteger)TextFunctions.Code(Text(args[0]));
            case "char": return TextFunctions.Char(Int(args[0]));
            case "parseInt": return TextFunctions.ParseInt(Text(args[0]));
            case "parseDouble": return TextFunctions.ParseDouble(Text(args[0]));
            case "toBase" when args[0] is BigInteger whole: return NumeralSystems.ToBase(whole, Int(args[1]), step);
            case "toBase":
                // 0.1 is taken as it looks, and not as the nearest double
                var fraction = args[0] is double shown ? Rational.FromDecimal(shown) : (Rational)args[0]!;
                return NumeralSystems.ToBase(fraction, Int(args[1]), step);
            case "fractionFromBase": return NumeralSystems.FractionFromBase(Text(args[0]), Int(args[1]), step);
            case "fromBase": return NumeralSystems.FromBase(Text(args[0]), Int(args[1]), step);
            case "convertBase": return NumeralSystems.ConvertBase(Text(args[0]), Int(args[1]), Int(args[2]), step);

            // Lists
            case "len": return (BigInteger)Count(args[0]);
            case "isEmpty": return Count(args[0]) == 0;
            case "insert": List(args[0]).Insert(PlaceIn(List(args[0]), args[1], extra: 1), args[2]); return null;
            case "removeAt":
                var removedPlace = PlaceIn(List(args[0]), args[1], extra: 0);
                var removed = List(args[0])[removedPlace];
                List(args[0]).RemoveAt(removedPlace);
                return removed;
            case "removeAll": return (BigInteger)List(args[0]).RemoveAll(item => Values.AreEqual(item, args[1]));
            case "assert":
                if ((bool)args[0]!) return null;
                throw new RuntimeException(args.Length == 2 ? Messages.AssertionFailedBecause(Text(args[1])) : Messages.AssertionFailed);
            case "append": List(args[0]).Add(args[1]); return null;
            case "makeList": return MakeList(args);
            case "range": return Range(Int(args[0]), Int(args[1]), args.Length == 3 ? Int(args[2]) : 1);
            case "equals": return Values.AreEqual(args[0], args[1]);
            case "compare": return (BigInteger)Values.Compare(args[0], args[1]);
            case "mismatch": return Index(Values.FirstDifference(List(args[0]), List(args[1])));
            case "fill": Fill(List(args[0]), args[1]); return null;
            case "copyOf": return Copy(args[0]);
            case "copyOfRange": return CopyOfRange(List(args[0]), Int(args[1]), Int(args[2]));
            case "sort": List(args[0]).Sort(Values.Compare); return null;
            case "sortBy": SortBy(List(args[0]), Text(args[1])); return null;
            case "bubbleSort": Sorting.BubbleSort(List(args[0]), step); return null;
            case "insertionSort": Sorting.InsertionSort(List(args[0]), step); return null;
            case "selectionSort": Sorting.SelectionSort(List(args[0]), step); return null;
            case "mergeSort": Sorting.MergeSort(List(args[0]), step); return null;
            case "quickSort": Sorting.QuickSort(List(args[0]), step); return null;
            case "heapSort": Sorting.HeapSort(List(args[0]), step); return null;
            case "lowerBound" or "upperBound":
                return (BigInteger)ListOrder.Bound(List(args[0]), args[1], function == "upperBound", step);
            case "min" or "max":
                var candidates = args.Length == 1 ? List(args[0]) : [.. args];
                if (candidates.Count == 0) throw new RuntimeException(Messages.NeedsElements(function));
                return candidates[ListOrder.IndexOfExtreme(candidates, function == "max")];
            case "rotate":
                ListOrder.Rotate(List(args[0]), Int(args[1]));
                return null;
            case "unique": return ListOrder.Unique(List(args[0]));
            case "nextPermutation" or "previousPermutation":
                return ListOrder.MovePermutation(List(args[0]), function == "nextPermutation", step);
            case "binarySearch": return Index(Searching.BinarySearch(List(args[0]), args[1], step));

            case "countingSort": Sorting.CountingSort(List(args[0]), step); return null;
            case "radixSort": Sorting.RadixSort(List(args[0]), step); return null;
            case "maxSubarray": return DynamicProgramming.MaxSubarray(List(args[0]), step);
            case "longestIncreasingSubsequence": return DynamicProgramming.LongestIncreasingSubsequence(List(args[0]), step);

            // Collections
            case "stack" or "queue" or "priorityQueue" or "set":
                return NewCollection(function, args.Length == 0 ? [] : List(args[0]));
            case "map": return new SortedDictionary<object, object?>(Values.Order);
            case "push": ((Stack<object?>)args[0]!).Push(args[1]); return null;
            case "enqueue": Enqueue(args[0]!, args[1]); return null;
            case "pop" or "dequeue": return TakeNext(args[0]!);
            case "peek": return PeekNext(args[0]!);
            case "add": return args[0] is Trie words ? words.Add(Text(args[1]), step) : ((SortedSet<object?>)args[0]!).Add(args[1]);
            case "remove":
                return args[0] switch
                {
                    List<object?> list => RemoveFirst(list, args[1]),
                    SortedSet<object?> set => set.Remove(args[1]),
                    Trie trie => trie.Remove(Text(args[1])),
                    _ => Map(args[0]).Remove(args[1]!)
                };
            case "clear": Clear(args[0]!); return null;
            case "contains":
                return args[0] switch
                {
                    string text => text.Contains(Text(args[1]), StringComparison.Ordinal),
                    SortedSet<object?> set => set.Contains(args[1]),
                    Trie trie => trie.Contains(Text(args[1]), step),
                    _ => List(args[0]).Exists(item => Values.AreEqual(item, args[1]))
                };
            case "containsKey": return Map(args[0]).ContainsKey(args[1]!);
            case "keys": return Map(args[0]).Keys.ToList<object?>();
            case "values": return Map(args[0]).Values.ToList();
            case "toList": return Values.Items(args[0]);

            // Trees
            case "sumTree" or "minTree" or "maxTree": return new SegmentTree(function[..3], List(args[0])!);
            case "fenwickTree": return new FenwickTree(List(args[0])!);
            case "query": return Tree(args[0]).Query(Int(args[1]), Int(args[2]), step);
            case "update": Tree(args[0]).Update(Int(args[1]), args[2]!, step); return null;
            case "increase": Tree(args[0]).Increase(Int(args[1]), args[2]!, step); return null;
            case "trie": return new Trie(args.Length == 0 ? [] : List(args[0]).Select(Text));
            case "countPrefix": return (BigInteger)((Trie)args[0]!).CountPrefix(Text(args[1]), step);
            case "wordsWithPrefix": return new List<object?>(((Trie)args[0]!).WordsWithPrefix(Text(args[1]), step));

            // Bitsets
            case "bitset": return new BitSet(args.Length == 0 ? 0 : BitIndex(args[0]));
            case "cardinality": return (BigInteger)Bits(args[0]).Cardinality();
            case "nextSetBit": return Index(Bits(args[0]).NextSetBit(BitIndex(args[1])));
            case "nextClearBit": return (BigInteger)Bits(args[0]).NextClearBit(BitIndex(args[1]));
            case "flip": Bits(args[0]).Flip(BitIndex(args[1]), BitIndex(args[2])); return null;

            // Numbers
            case "div": return Arithmetic.Divide(args[0]!, args[1]!, step);
            case "percent": return Arithmetic.Divide(args[0]!, (BigInteger)100);
            case "intdiv": return Arithmetic.DivideIntegers(Int(args[0]), Int(args[1]));
            case "mod": return NumberTheory.Mod(Int(args[0]), Int(args[1]));
            case "gcd": return NumberTheory.Gcd(Int(args[0]), Int(args[1]), step);
            case "lcm": return NumberTheory.Lcm(Int(args[0]), Int(args[1]), step);
            case "primes": return ToList(NumberTheory.Primes(Int(args[0]), step));
            case "primesRange": return ToList(NumberTheory.PrimesRange(Int(args[0]), Int(args[1]), step));
            case "isPrime": return NumberTheory.IsPrime(Int(args[0]), step);
            case "factorize":
                return new SortedDictionary<object, object?>(
                    NumberTheory.FactorizeToPowers(Int(args[0]), step).ToDictionary(power => (object)power.Prime, power => (object?)(BigInteger)power.Exponent),
                    Values.Order);
            case "powMod": return NumberTheory.PowMod(Int(args[0]), Int(args[1]), Int(args[2]), step);
            case "fibonacci": return NumberTheory.Fibonacci(Int(args[0]), step);
            case "abs": return Arithmetic.Absolute(args[0]!);
            case "round" when args.Length == 2: return Round(args[0]!, Int(args[1]));
            case "floor" or "ceil" or "round": return Arithmetic.ToInteger(function, args[0]!);
            case "sum": return Arithmetic.Combine(TokenType.Plus, List(args[0]), 0);
            case "isPossible": return (Lukamoi)args[0]! != Lukamoi.False;
            case "isCertain": return (Lukamoi)args[0]! == Lukamoi.True;
            case "implies" or "iff": return Connect(function == "iff" ? Connective.Iff : Connective.Implies, args[0]!, args[1]!);
            case "isTautology": return PropositionalLogic.IsTautology((Proposition)args[0]!, step);
            case "isSatisfiable": return PropositionalLogic.IsSatisfiable((Proposition)args[0]!, step);
            case "isContradiction": return !PropositionalLogic.IsSatisfiable((Proposition)args[0]!, step);
            case "isContingent": return PropositionalLogic.IsContingent((Proposition)args[0]!, step);
            case "areEquivalent": return PropositionalLogic.AreEquivalent((Proposition)args[0]!, (Proposition)args[1]!, step);
            case "isConsequence": return PropositionalLogic.IsConsequence([.. List(args[0]).Select(premise => Proposition.From(premise!))], (Proposition)args[1]!, step);
            case "toCnf": return NormalForms.Normalize((Proposition)args[0]!, Connective.And, step);
            case "toDnf": return NormalForms.Normalize((Proposition)args[0]!, Connective.Or, step);
            case "clauses":
                return new List<object?>(NormalForms.Groups((Proposition)args[0]!, Connective.And, step)
                    .Select(object? (clause) => new List<object?>(clause.Select(literal => literal.ToProposition()))));
            case "resolution": return Resolution.Prove([.. List(args[0]).Select(premise => Proposition.From(premise!))], (Proposition)args[1]!, step);
            case "subformulas": return new List<object?>(FormulaStructure.Subformulas((Proposition)args[0]!));
            case "formulaHeight": return (BigInteger)FormulaStructure.Height((Proposition)args[0]!);
            case "formulaSize": return (BigInteger)FormulaStructure.Size((Proposition)args[0]!);
            case "complement": return FormulaStructure.Complement((Proposition)args[0]!);
            case "checkProof":
                var task = args.Length == 1 ? null : new ProofReader.Task([.. List(args[1]).Select(premise => Proposition.From(premise!))], (Proposition)args[2]!);
                return ProofReader.Check(List(args[0]).Select(line => Text(line)), task, step);
            case "findModel": return TruthSearch.FindModel((Proposition)args[0]!);
            case "substitute" when args[0] is Proposition formula: return formula.Substitute(Text(args[1]!.ToString()), (Proposition)args[2]!);
            case "bayes": return Distribution.Bayes(List(args[0]), List(args[1]), step);
            case "distribution": return FiniteDistribution.Of(List(args[0]), List(args[1]));
            case "uniformDistribution": return FiniteDistribution.Uniform(Int(args[0]), Int(args[1]));
            case "binomialDistribution": return FiniteDistribution.Binomial(Int(args[0]), Distribution.Chance(args[1]!));
            case "geometricDistribution": return new GeometricDistribution(Distribution.Chance(args[0]!));
            case "hypergeometricDistribution": return FiniteDistribution.Hypergeometric(Int(args[0]), Int(args[1]), Int(args[2]));
            case "poissonDistribution": return new PoissonDistribution(Distribution.Exact(args[0]!));
            case "normalDistribution": return NormalDistribution.Of(Distribution.Exact(args[0]!), Distribution.Exact(args[1]!));
            case "exponentialDistribution": return new ExponentialDistribution(Distribution.Exact(args[0]!));
            case "probability" when args.Length == 2: return ((Distribution)args[0]!).Probability(Distribution.Exact(args[1]!));
            case "probability": return ProbabilityBetween((Distribution)args[0]!, args[1]!, args[2]!);
            case "mean" when args[0] is Distribution variable: return variable.Mean(step);
            case "variance" when args[0] is Distribution variable: return variable.Variance(step);
            case "standardDeviation" when args[0] is Distribution variable: return variable.StandardDeviation(step);
            case "mean": return Statistics.Mean(List(args[0]), step);
            case "weightedMean":
                var (weighted, weights) = SameNumbers(args[0], args[1]);
                return Statistics.WeightedMean(weighted, weights, step);
            case "geometricMean": return Statistics.GeometricMean(List(args[0]), step);
            case "harmonicMean": return Statistics.HarmonicMean(List(args[0]), step);
            case "median": return Statistics.Median(List(args[0]), step);
            case "quartiles": return Statistics.Quartiles(List(args[0]), step);
            case "quantile": return Statistics.Quantile(List(args[0]), args[1]!, step);
            case "modes": return Statistics.Modes(List(args[0]));
            case "frequencies": return Statistics.Frequencies(List(args[0]));
            case "variance" or "sampleVariance": return Statistics.Variance(function, List(args[0]), function == "sampleVariance", step);
            case "standardDeviation" or "sampleStandardDeviation":
                return Statistics.StandardDeviation(function, List(args[0]), function == "sampleStandardDeviation", step);
            case "covariance":
                var (covariedX, covariedY) = SameNumbers(args[0], args[1]);
                return Statistics.Covariance(covariedX, covariedY);
            case "correlation":
                var (correlatedX, correlatedY) = SameNumbers(args[0], args[1]);
                return Statistics.Correlation(correlatedX, correlatedY, step);
            case "linearRegression":
                var (xs, ys) = SameNumbers(args[0], args[1]);
                return Statistics.LinearRegression(xs, ys, FormulaOf(args[2]), step);
            case "product": return Arithmetic.Combine(TokenType.Star, List(args[0]), 1);
            case "sqrt": return Arithmetic.SquareRoot(args[0]!, step);
            case "complex" when args.Length == 2: return new Complex((double)args[0]!, (double)args[1]!);
            case "int" or "rational" or "double" or "complex" or "expr": return Arithmetic.Convert(args[0]!, function);

            case "exp" when args[0] is Matrix power: return Eigen.Exponential(power, step);
            case "exp" or "ln" or "sin" or "cos" or "tan" or "arcsin" or "arccos" or "arctan":
                return Arithmetic.Function(function, args[0]!);
            case "matrix": return args[0];
            case "identity": return Matrix.Identity(Int(args[0]));
            case "rows": return (BigInteger)MatrixOf(args[0]).RowCount;
            case "columns": return (BigInteger)MatrixOf(args[0]).ColumnCount;
            case "transpose": return MatrixOf(args[0]).Transpose();
            case "trace": return MatrixOf(args[0]).Trace();
            case "determinant": return LinearSolver.Determinant(MatrixOf(args[0]), step);
            case "inverse": return LinearSolver.Inverse(MatrixOf(args[0]), step);
            case "rank": return (BigInteger)LinearSolver.Rank(MatrixOf(args[0]), step);
            case "rowEchelon": return LinearSolver.RowEchelon(MatrixOf(args[0]), step);
            case "solveMatrix":
                return args.Length == 2
                    ? LinearSolver.Solve(MatrixOf(args[0]), MatrixOf(args[1]), step)
                    : LinearSolver.Solve(MatrixOf(args[0]), MatrixOf(args[1]), MatrixOf(args[2]), step);
            case "solveSystem":
                if (args.Length == 4)
                {
                    return LinearSolver.SolveSystem(FormulasOf(args[0]), FormulasOf(args[1]), FormulasOf(args[2]), (NumberSet)args[3]!, step)
                        .ConvertAll(solution => (object?)ToFormulas(solution));
                }
                return ToFormulas(LinearSolver.SolveSystem(FormulasOf(args[0]), FormulasOf(args[1]), FormulasOf(args[2]), step));
            case "characteristicPolynomial": return Eigen.CharacteristicPolynomial(MatrixOf(args[0]), FormulaOf(args[1]), step);
            case "eigenvalues": return ToFormulas(Eigen.Values(MatrixOf(args[0]), step));
            case "eigenvectors": return Eigen.Vectors(MatrixOf(args[0]), FormulaOf(args[1]), step).ConvertAll(vector => (object?)ToFormulas(vector));
            case "diagonalize":
                var (p, d) = Eigen.Diagonalize(MatrixOf(args[0]), step);
                return new List<object?> { p, d };
            case "gamma":
                return args[0] switch
                {
                    double real => SpecialFunctions.Gamma(real),
                    Complex z => SpecialFunctions.Gamma(z),
                    _ => Expression.Gamma(Expression.From(args[0]!), step)
                };
            case "legendre":
                var polynomialDegree = Int(args[0]);
                if (polynomialDegree.Sign < 0 || polynomialDegree > MaxPlace) throw new RuntimeException(Messages.MustBeBetween("n", 0, 200));
                return Expression.Legendre((int)polynomialDegree, FormulaOf(args[1]), step);
            case "besselJ": return SpecialFunctions.BesselJ((double)args[0]!, (double)args[1]!);
            case "besselY": return SpecialFunctions.BesselY(Int(args[0]), (double)args[1]!);
            case "lg": return Arithmetic.Logarithm(args[0]!, new BigInteger(10), step);
            case "log": return Arithmetic.Logarithm(args[0]!, args[1]!, step);

            // Each element of a matrix
            case "simplify" when args[0] is Matrix matrix: return matrix.Map(element => element.Simplify(null));
            case "expand" when args[0] is Matrix matrix: return matrix.Map(element => element.Expand());
            case "substitute" when args[0] is Matrix matrix: return matrix.Map(element => element.Substitute(FormulaOf(args[1]), FormulaOf(args[2])));
            case "diff" when args[0] is Matrix matrix:
                var derivatives = args.Length == 3 ? Int(args[2]) : 1;
                if (derivatives.Sign < 0 || derivatives > MaxDerivatives) throw new RuntimeException(Messages.MustBeBetween("times", 0, MaxDerivatives));
                return matrix.Map(element => element.Differentiate(FormulaOf(args[1]), (int)derivatives, null));

            // Formulas
            case "diff":
                var times = args.Length == 3 ? Int(args[2]) : 1;
                if (times.Sign < 0 || times > MaxDerivatives) throw new RuntimeException(Messages.MustBeBetween("times", 0, MaxDerivatives));
                return FormulaOf(args[0]).Differentiate(FormulaOf(args[1]), (int)times, step);
            case "solve":
                var numbers = args[^1] as NumberSet;
                var unknown = args.Length - (numbers is null ? 3 : 2);
                var other = unknown == 2 ? FormulaOf(args[1]) : Expression.From(BigInteger.Zero);
                (Expression, Expression)? interval = numbers is null ? (FormulaOf(args[^2]), FormulaOf(args[^1])) : null;
                return ToFormulas(FormulaOf(args[0]).Solve(other, FormulaOf(args[unknown]), numbers ?? NumberSet.Real, interval, step));
            case "fourierSeries" or "fourierCoefficients":
                List<Expression> pieces = args.Length == 4 ? ((List<object?>)args[0]!).ConvertAll(FormulaOf) : [FormulaOf(args[0])];
                List<Expression> ends = args.Length switch
                {
                    3 => [-Expression.ConstantNamed("pi"), Expression.ConstantNamed("pi")],
                    4 => ((List<object?>)args[2]!).ConvertAll(FormulaOf),
                    _ => [FormulaOf(args[2]), FormulaOf(args[3])]
                };
                if (function == "fourierCoefficients") return ToFormulas(Expression.FourierCoefficients(pieces, FormulaOf(args[1]), ends, FormulaOf(args[^1]), step));
                var count = Int(args[^1]);
                if (count.Sign < 0 || count > MaxDerivatives) throw new RuntimeException(Messages.MustBeBetween("n", 0, MaxDerivatives));
                return Expression.FourierSeries(pieces, FormulaOf(args[1]), ends, (int)count, step);
            case "fft" or "inverseFft":
                var samples = ((List<object?>)args[0]!).ConvertAll(value => (Complex)Arithmetic.Convert(value!, "complex"));
                var transformed = function == "fft" ? FourierTransform.Transform(samples, step) : FourierTransform.Inverse(samples, step);
                return transformed.ConvertAll(value => (object?)value);
            case "zTransform": return FormulaOf(args[0]).ZTransform(FormulaOf(args[1]), FormulaOf(args[2]), step);
            case "inverseZTransform": return FormulaOf(args[0]).InverseZTransform(FormulaOf(args[1]), FormulaOf(args[2]), step);
            case "solveRecurrence":
                var place = args.Length == 6 ? Int(args[4]) : 0;
                if (BigInteger.Abs(place) > MaxPlace) throw new RuntimeException(Messages.MustBeBetween("start", -MaxPlace, MaxPlace));
                (int, List<Expression>)? firstValues = args.Length == 4 ? null : ((int)place, ((List<object?>)args[^1]!).ConvertAll(FormulaOf));
                return FormulaOf(args[0]).SolveRecurrence(FormulaOf(args[1]), FormulaOf(args[2]), FormulaOf(args[3]), firstValues, step);
            case "solveOde":
                (Expression, List<Expression>)? start = args.Length == 4
                    ? null
                    : (args.Length == 6 ? FormulaOf(args[4]) : Expression.From(BigInteger.Zero), ((List<object?>)args[^1]!).ConvertAll(FormulaOf));
                return FormulaOf(args[0]).SolveOde(FormulaOf(args[1]), FormulaOf(args[2]), FormulaOf(args[3]), start, step);
            case "factor": return FormulaOf(args[0]).Factor();
            case "degree": return (BigInteger)FormulaOf(args[0]).Coefficients(FormulaOf(args[1])).Count - 1;
            case "coefficients": return ToFormulas(FormulaOf(args[0]).Coefficients(FormulaOf(args[1])));
            case "horner": return ToFormulas(FormulaOf(args[0]).Horner(FormulaOf(args[1]), FormulaOf(args[2]), step));
            case "quotient": return FormulaOf(args[0]).DivideAsPolynomials(FormulaOf(args[1]), FormulaOf(args[2]), step).Quotient;
            case "remainder": return FormulaOf(args[0]).DivideAsPolynomials(FormulaOf(args[1]), FormulaOf(args[2]), step).Remainder;
            case "commonFactor": return FormulaOf(args[0]).CommonFactor(FormulaOf(args[1]));
            case "limit" or "limitLeft" or "limitRight":
                var side = function switch { "limit" => Side.Both, "limitLeft" => Side.Left, _ => Side.Right };
                return FormulaOf(args[0]).Limit(FormulaOf(args[1]), FormulaOf(args[2]), side, step);
            case "taylor" or "laurent":
                var degree = Int(args[3]);
                if (degree.Sign < 0 || degree > MaxDerivatives) throw new RuntimeException(Messages.MustBeBetween("degree", 0, MaxDerivatives));
                return function == "taylor"
                    ? FormulaOf(args[0]).Taylor(FormulaOf(args[1]), FormulaOf(args[2]), (int)degree, step)
                    : FormulaOf(args[0]).Laurent(FormulaOf(args[1]), FormulaOf(args[2]), (int)degree, step);
            case "residue": return FormulaOf(args[0]).Residue(FormulaOf(args[1]), FormulaOf(args[2]), step);
            case "laplace": return FormulaOf(args[0]).Laplace(FormulaOf(args[1]), FormulaOf(args[2]), step);
            case "inverseLaplace": return FormulaOf(args[0]).InverseLaplace(FormulaOf(args[1]), FormulaOf(args[2]), step);
            case "integral":
                return args.Length == 2
                    ? FormulaOf(args[0]).Integrate(FormulaOf(args[1]), step)
                    : FormulaOf(args[0]).Integrate(FormulaOf(args[1]), FormulaOf(args[2]), FormulaOf(args[3]), step);
            case "expandLog": return FormulaOf(args[0]).ExpandLogarithms(step);
            case "combineLog": return FormulaOf(args[0]).CombineLogarithms(step);
            case "simplify": return FormulaOf(args[0]).Simplify(step);
            case "expand": return FormulaOf(args[0]).Expand();
            case "substitute": return FormulaOf(args[0]).Substitute(FormulaOf(args[1]), FormulaOf(args[2]));
            case "conditions": return FormulaOf(args[0]).Conditions().ToList<object?>();

            case "extendedGcd":
                var (gcd, x, y) = NumberTheory.ExtendedGcd(Int(args[0]), Int(args[1]), step);
                return ToList([gcd, x, y]);
            case "modInverse": return NumberTheory.ModInverse(Int(args[0]), Int(args[1]), step);
            case "totient": return NumberTheory.Totient(Int(args[0]), step);
            case "chineseRemainder": return NumberTheory.ChineseRemainder(Ints(args[0]), Ints(args[1]), step);
            case "gauss":
                var system = List(args[0]).Select(Rationals).ToList();
                return LinearAlgebra.Gauss(system, Rationals(args[1]), step)?.Select(value => (object?)value).ToList();

            // Counting and backtracking
            case "binomial": return Combinatorics.Binomial(Int(args[0]), Int(args[1]));
            case "permutations": return ToRows(Combinatorics.Permutations(List(args[0])));
            case "arrangements": return ToRows(Combinatorics.Arrangements(List(args[0]), Int(args[1])));
            case "combinations": return ToRows(Combinatorics.Combinations(List(args[0]), Int(args[1])));
            case "subsets": return ToRows(Combinatorics.Subsets(List(args[0])));
            case "setPartitions": return ToRows(Combinatorics.SetPartitions(List(args[0])).Select(ToRows));
            case "partitions": return ToRows(Combinatorics.Partitions(Int(args[0])).Select(parts => ToList(parts)));
            case "factorial": return Combinatorics.Factorial(Int(args[0]), step);
            case "bell": return Combinatorics.Bell(Int(args[0]), step);
            case "catalan": return Combinatorics.Catalan(Int(args[0]), step);
            case "binomialTerms": return ToFormulas(Combinatorics.BinomialTerms(FormulaOf(args[0]), FormulaOf(args[1]), Int(args[2]), step));
            case "countArrangements": return Counting.Arrangements(Int(args[0]), Int(args[1]), step);
            case "multinomial": return Counting.Multinomial(Ints(args[0]), step);
            case "derangements": return Counting.Derangements(Int(args[0]), step);
            case "eulerian": return Counting.Eulerian(Int(args[0]), Int(args[1]), step);
            case "binomialMod": return Counting.BinomialMod(Int(args[0]), Int(args[1]), Int(args[2]), step);
            case "josephus": return Counting.Josephus(Int(args[0]), Int(args[1]), step);
            case "countDivisible": return Counting.CountDivisible(Int(args[0]), Ints(args[1]), step);
            case "inversions": return PermutationTheory.CountInversions(List(args[0]), step);
            case "cycles": return ToRows(PermutationTheory.Cycles(Ints(args[0]), step));
            case "permutationSign": return (BigInteger)PermutationTheory.Sign(Ints(args[0]), step);
            case "permutationRank": return PermutationTheory.Rank(Ints(args[0]), step);
            case "permutationAt": return ToList(PermutationTheory.At(Int(args[0]), Int(args[1]), step));
            case "distinctPermutations": return ToRows(Combinatorics.DistinctPermutations(List(args[0])));
            case "combinationsWithRepetition": return ToRows(Combinatorics.CombinationsWithRepetition(List(args[0]), Int(args[1])));
            case "cartesianProduct": return ToRows(Combinatorics.CartesianProduct(List(args[0]).ConvertAll(List)));
            case "parentheses": return new List<object?>(Combinatorics.Parentheses(Int(args[0])));
            case "grayCode": return new List<object?>(Combinatorics.GrayCode(Int(args[0])));
            case "stirling1": return Combinatorics.StirlingFirst(Int(args[0]), Int(args[1]), step);
            case "stirling2": return Combinatorics.StirlingSecond(Int(args[0]), Int(args[1]), step);
            case "countPartitions": return Combinatorics.CountPartitions(Int(args[0]));
            case "hanoi": return ToRows(Puzzles.Hanoi(Int(args[0]), step).Select(move => ToList([move.From, move.To])));
            case "queens": return ToRows(Puzzles.Queens(Int(args[0]), step).Select(columns => ToList(columns)));
            case "knightTour": return ToRows(Puzzles.KnightTour(Int(args[0]), step));

            // Texts
            case "kmp": return ToList(TextAlgorithms.Kmp(Text(args[0]), Text(args[1]), step));
            case "levenshtein": return (BigInteger)TextAlgorithms.Levenshtein(Text(args[0]), Text(args[1]), step);
            case "longestCommonSubsequence": return TextAlgorithms.LongestCommonSubsequence(Text(args[0]), Text(args[1]), step);
            case "isPalindrome": return TextAlgorithms.IsPalindrome(Text(args[0]), step);
            case "longestPalindrome": return TextAlgorithms.LongestPalindrome(Text(args[0]), step);
            case "isAnagram": return TextAlgorithms.IsAnagram(Text(args[0]), Text(args[1]), step);
            case "caesar": return TextAlgorithms.Caesar(Text(args[0]), Int(args[1]), step);
            case "runLength": return TextAlgorithms.RunLength(Text(args[0]), step);
            case "huffman":
                return new SortedDictionary<object, object?>(
                    Huffman.Codes(Text(args[0]), step).ToDictionary(pair => (object)pair.Key, object? (pair) => pair.Value), Values.Order);

            // Dynamic programming
            case "divisors": return ToList(NumberTheory.Divisors(Int(args[0]), step));
            case "divisorCount": return NumberTheory.DivisorCount(Int(args[0]), step);
            case "divisorSum": return NumberTheory.DivisorSum(Int(args[0]), step);
            case "trianglePath": return ToList(DynamicProgramming.TrianglePath(IntRows(args[0]), step));
            case "pickFromEnds": return DynamicProgramming.PickFromEnds(Ints(args[0]), step);
            case "countParenthesizations": return DynamicProgramming.CountParenthesizations(Text(args[0]), step);
            case "exactCover": return ToList(ExactCover.Solve(IntRows(args[0]), step));
            case "evaluate": return Calculator.Evaluate(Text(args[0]), step);
            case "postfix": return string.Join(" ", Calculator.ToPostfix(Text(args[0])));
            case "knapsack": return ToList(DynamicProgramming.Knapsack(Ints(args[0]), Ints(args[1]), Int(args[2]), step));

            case "subsetSum": return ToList(DynamicProgramming.SubsetSum(Ints(args[0]), Int(args[1]), step));
            case "coinChange": return ToList(DynamicProgramming.CoinChange(Ints(args[0]), Int(args[1]), step));
            case "matrixChain": return DynamicProgramming.MatrixChain(Ints(args[0]), step).Cost;
            case "matrixChainOrder": return DynamicProgramming.MatrixChain(Ints(args[0]), step).Order;
            case "activitySelection": return ToList(Greedy.ActivitySelection(Ints(args[0]), Ints(args[1]), step));

            // Graphs
            case "graph" or "digraph": return NewGraph(Int(args[0]), function == "digraph");
            case "addEdge":
                GraphOf(args[0]).AddEdge(Node(args[0], args[1]), Node(args[0], args[2]), args.Length == 4 ? Int(args[3]) : 1);
                return null;
            case "totalCost":
                return GraphOf(args[0]).Edges.Aggregate(BigInteger.Zero, (sum, edge) => sum + edge.Cost);
            case "bfs": return ToList(GraphAlgorithms.BreadthFirst(GraphOf(args[0]), Node(args[0], args[1]), step));
            case "dfs": return ToList(GraphAlgorithms.DepthFirst(GraphOf(args[0]), Node(args[0], args[1]), step));
            case "dijkstra": return ToList(GraphAlgorithms.Dijkstra(GraphOf(args[0]), Node(args[0], args[1]), step));
            case "dial": return ToList(GraphAlgorithms.Dial(GraphOf(args[0]), Node(args[0], args[1]), step));
            case "degrees": return ToList(GraphAlgorithms.Degrees(GraphOf(args[0])));
            case "isAcyclic": return GraphAlgorithms.FindCycle(GraphOf(args[0]), step) is null;
            case "findCycle": return ToList(GraphAlgorithms.FindCycle(GraphOf(args[0]), step));
            case "treeDiameter": return ToList(GraphAlgorithms.TreeDiameter(GraphOf(args[0]), step));
            case "bellmanFord": return ToList(GraphAlgorithms.BellmanFord(GraphOf(args[0]), Node(args[0], args[1]), step));
            case "floydWarshall": return ToRows(GraphAlgorithms.FloydWarshall(GraphOf(args[0]), step));
            case "shortestPath":
                return ToList(GraphAlgorithms.ShortestPath(GraphOf(args[0]), Node(args[0], args[1]), Node(args[0], args[2]), step));
            case "kruskal": return GraphAlgorithms.Kruskal(GraphOf(args[0]), step);
            case "prim": return GraphAlgorithms.Prim(GraphOf(args[0]), step);
            case "topologicalSort": return ToList(GraphAlgorithms.TopologicalSort(GraphOf(args[0]), step));

            case "lowestCommonAncestor":
                return (BigInteger)GraphAlgorithms.LowestCommonAncestor(
                    GraphOf(args[0]), Node(args[0], args[1]), Node(args[0], args[2]), Node(args[0], args[3]), step);
            case "components": return ToRows(Connectivity.Components(GraphOf(args[0]), step));
            case "strongComponents": return ToRows(Connectivity.StrongComponents(GraphOf(args[0]), step));
            case "criticalNodes": return ToList(Connectivity.CriticalNodes(GraphOf(args[0]), step));
            case "criticalEdges":
                return ToRows(Connectivity.CriticalEdges(GraphOf(args[0]), step).Select(edge => new List<int> { edge.From, edge.To }));
            case "isBipartite": return Connectivity.Bipartition(GraphOf(args[0]), step) is not null;
            case "bipartition":
                return Connectivity.Bipartition(GraphOf(args[0]), step) is var (first, second) ? ToRows([first, second]) : null;
            case "eulerianCycle": return ToList(Tours.EulerianCycle(GraphOf(args[0]), step));
            case "eulerianPath": return ToList(Tours.EulerianPath(GraphOf(args[0]), step));
            case "hamiltonianCycle": return ToList(Tours.HamiltonianCycle(GraphOf(args[0]), step));
            case "hamiltonianPath": return ToList(Tours.HamiltonianPath(GraphOf(args[0]), step));
            case "maxFlow": return Flows.MaxFlow(GraphOf(args[0]), Node(args[0], args[1]), Node(args[0], args[2]), step);
            case "minCostMaxFlow":
                var (flow, cost) = Flows.MinCostMaxFlow(
                    GraphOf(args[0]), Ints(args[1]), Node(args[0], args[2]), Node(args[0], args[3]), step);
                return ToList([flow, cost]);
            case "maxMatching":
                return ToRows(Flows.MaxMatching(GraphOf(args[0]), step).Select(pair => new List<int> { pair.Left, pair.Right }));
            case "lee":
                var maze = List(args[0]).Select(Ints).ToList();
                var way = Mazes.Lee(maze, (Int(args[1]), Int(args[2])), (Int(args[3]), Int(args[4])), step);
                return way is null ? null : ToRows(way.Select(square => new List<int> { square.Row, square.Column }));

            // Geometry
            case "date" when args.Length == 4: return OtherCalendar.Find(Text(args[3])).ToDate(Int(args[0]), Int(args[1]), Int(args[2]));
            case "date": return new Date(Int(args[0]), Int(args[1]), Int(args[2]));
            case "inCalendar": return OtherCalendar.Find(Text(args[1])).Describe(DateOf(args[0]));
            case "today": return Date.Today();
            case "timeInSeconds": return Clock.Seconds();
            case "getYear": return DateOf(args[0]).Year;
            case "getMonth": return (BigInteger)DateOf(args[0]).Month;
            case "getDay": return (BigInteger)DateOf(args[0]).Day;
            case "dayOfWeek": return (BigInteger)DateOf(args[0]).DayOfWeek;
            case "addDays": return DateOf(args[0]).AddDays(Int(args[1]));
            case "addMonths": return DateOf(args[0]).AddMonths(Int(args[1]));
            case "daysBetween": return Date.DaysBetween(DateOf(args[0]), DateOf(args[1]));
            case "daysInMonth": return (BigInteger)Date.DaysInMonth(Int(args[0]), Int(args[1]));
            case "isLeapYear": return Date.IsLeapYear(Int(args[0]));
            case "point": return new Point((Rational)args[0]!, (Rational)args[1]!);
            case "getX": return PointOf(args[0]).X;
            case "getY": return PointOf(args[0]).Y;
            case "squaredDistance": return Geometry.SquaredDistance(PointOf(args[0]), PointOf(args[1]));
            case "distance": return Arithmetic.SquareRoot(Geometry.SquaredDistance(PointOf(args[0]), PointOf(args[1])), step);
            case "orientation":
                return (BigInteger)Geometry.Orientation(PointOf(args[0]), PointOf(args[1]), PointOf(args[2]));
            case "slope": return Geometry.Slope(PointOf(args[0]), PointOf(args[1]));
            case "lineEquation": return ToList(Geometry.LineEquation(PointOf(args[0]), PointOf(args[1])));
            case "lineIntersection":
                return Geometry.LineIntersection(PointOf(args[0]), PointOf(args[1]), PointOf(args[2]), PointOf(args[3]), step);
            case "segmentsIntersect":
                return Geometry.SegmentsIntersect(PointOf(args[0]), PointOf(args[1]), PointOf(args[2]), PointOf(args[3]), step);
            case "segmentIntersection":
                return Geometry.SegmentIntersection(PointOf(args[0]), PointOf(args[1]), PointOf(args[2]), PointOf(args[3]), step);
            case "polygonArea": return Geometry.PolygonArea(Points(args[0]), step);
            case "convexHull": return new List<object?>(Geometry.ConvexHull(Points(args[0]), step));
            case "graham": return new List<object?>(Geometry.Graham(Points(args[0]), step));
            case "jarvis": return new List<object?>(Geometry.Jarvis(Points(args[0]), step));

            default: throw new ArgumentException($"Unknown function {function}");
        }
    }

    private static List<object?> List(object? value) => (List<object?>)value!;
    private static SortedDictionary<object, object?> Map(object? value) => (SortedDictionary<object, object?>)value!;
    private static RangeTree Tree(object? value) => (RangeTree)value!;
    private static string Text(object? value) => (string)value!;
    private static Graph GraphOf(object? value) => (Graph)value!;
    // The type checker has given both sides the same type
    private static object Connect(Connective connective, object a, object b) => a switch
    {
        bool known => LukamoiLogic.Combine(connective, LukamoiLogic.From(known), LukamoiLogic.From(b)) == Lukamoi.True,
        Lukamoi value => LukamoiLogic.Combine(connective, value, (Lukamoi)b),
        _ => new Proposition.Pair(connective, (Proposition)a, (Proposition)b)
    };

    private static Expression ProbabilityBetween(Distribution distribution, object from, object to)
    {
        Rational? least = from is Expression { IsNegativeInfinity: true } ? null : Distribution.Exact(from);
        Rational? most = to is Expression { IsPositiveInfinity: true } ? null : Distribution.Exact(to);
        if (least is { } a && most is { } b && a.CompareTo(b) > 0) throw new RuntimeException(Messages.NothingBetween(Values.Format(a), Values.Format(b)));
        return distribution.Probability(least, most);
    }

    // If one of the lists has doubles, both do
    private static (List<object?>, List<object?>) SameNumbers(object? a, object? b)
    {
        var (first, second) = (List(a), List(b));
        var hasDoubles = first is [double, ..] || second is [double, ..];
        return hasDoubles ? (ToDoubles(first), ToDoubles(second)) : (first, second);

        static List<object?> ToDoubles(List<object?> list) => [.. list.Select(number => Arithmetic.Convert(number!, "double"))];
    }

    private static List<BigInteger> Ints(object? value) => [.. List(value).Select(Int)];
    private static List<Rational> Rationals(object? value) => [.. List(value).Select(item => (Rational)item!)];
    private static Date DateOf(object? value) => (Date)value!;
    private static Point PointOf(object? value) => (Point)value!;
    private static Matrix MatrixOf(object? value) => (Matrix)value!;
    private static List<Expression> FormulasOf(object? value) => ((List<object?>)value!).ConvertAll(FormulaOf);
    private static Expression FormulaOf(object? value) => (Expression)value!;
    private static List<object?> ToFormulas(List<Expression> formulas) => [.. formulas];
    private static List<Point> Points(object? value) => [.. List(value).Select(PointOf)];
    private static BitSet Bits(object? value) => (BitSet)value!;
    private static BigInteger Int(object? value) => (BigInteger)value!;
    private static List<List<BigInteger>> IntRows(object? value) => [.. List(value).Select(Ints)];

    /// <summary>Apart from Call, because it needs the random numbers of the program.</summary>
    public static List<object?> GeneticSearch(object?[] args, RandomNumbers random, Action<string>? step) =>
        ToList(Algorithms.GeneticSearch.Run(FormulaOf(args[0]).Formula, FormulasOf(args[1]).ConvertAll(unknown => unknown.Formula), Int(args[2]), Int(args[3]), random, step));

    private static string Decimals(object number, BigInteger count) => ToRational(number, count).ToDecimals((int)count);

    private static Rational Round(object number, BigInteger count) => ToRational(number, count).Round((int)count);

    // Close enough to be rounded to a number of decimals
    private static Rational ToRational(object number, BigInteger count)
    {
        const int maxCount = 100_000;
        if (count < 0) throw new RuntimeException(Messages.CannotBeNegative("The number of decimals"));
        if (count > maxCount) throw new RuntimeException(Messages.TooManyDecimals(maxCount));
        return number switch
        {
            Expression formula => formula.ToRational((int)count),
            double d => Rational.FromDecimal(d), // 2.675 is rounded as it looks, to 2.68
            _ => (Rational)Arithmetic.Convert(number, "rational")
        };
    }

    // The positions of a list, and one more when something can be put at the end
    private static int PlaceIn(List<object?> list, object? value, int extra)
    {
        var position = Int(value);
        var last = list.Count - 1 + extra;
        return position.Sign >= 0 && position <= last ? (int)position : throw new RuntimeException(Messages.NoSuchPlace(position, last));
    }

    private static int? Position(int index) => index < 0 ? null : index;

    private static object? Index(int? value) => value is { } index ? (BigInteger)index : null;

    // The results of algorithms as values of the language. Null stays null.
    [return: NotNullIfNotNull(nameof(items))]
    private static List<object?>? ToList(IEnumerable<int>? items) => items?.Select(item => (object?)(BigInteger)item).ToList();

    [return: NotNullIfNotNull(nameof(items))]
    private static List<object?>? ToList(IEnumerable<BigInteger>? items) => items?.Select(item => (object?)item).ToList();

    private static List<object?> ToList(IEnumerable<BigInteger?> items) => [.. items.Select(item => (object?)item)];

    private static List<object?> ToRows(IEnumerable<List<object?>> rows) => [.. rows];

    private static List<object?> ToRows(IEnumerable<List<int>> rows) => [.. rows.Select(row => ToList(row))];

    private static List<object?>? ToRows<T>(T[,]? table)
    {
        if (table is null) return null;
        var rows = new List<object?>();
        for (var i = 0; i < table.GetLength(0); i++)
        {
            var row = new List<object?>();
            for (var j = 0; j < table.GetLength(1); j++) row.Add(table[i, j] is int number ? (BigInteger)number : table[i, j]);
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

    // ---------- Collections ----------

    private static int Count(object? value) => value switch
    {
        string text => text.Length,
        List<object?> list => list.Count,
        Stack<object?> stack => stack.Count,
        Queue<object?> queue => queue.Count,
        PriorityQueue<object?, object?> queue => queue.Count,
        SortedSet<object?> set => set.Count,
        BitSet bits => bits.Cardinality(),
        Trie trie => trie.Count,
        RangeTree tree => tree.Items.Count,
        _ => Map(value).Count
    };

    private static object NewCollection(string kind, List<object?> items) => kind switch
    {
        "stack" => new Stack<object?>(items),
        "queue" => new Queue<object?>(items),
        "set" => new SortedSet<object?>(items, Values.Order),
        _ => new PriorityQueue<object?, object?>(items.Select(item => (item, item)), Values.Order)
    };

    // Objects with equal fields keep their order, so sorting by name and then by mark orders by both
    private static void SortBy(List<object?> list, string field)
    {
        var sorted = list.OrderBy(item => ((MoiObject)item!)[field], Values.Order).ToList();
        for (var i = 0; i < sorted.Count; i++) list[i] = sorted[i];
    }

    // The last argument is the value, and the others are the sizes
    private static List<object?> MakeList(object?[] args)
    {
        var count = BigInteger.One;
        foreach (var size in args.SkipLast(1))
        {
            if (Int(size).Sign < 0) throw new RuntimeException(Messages.CannotBeNegative("size"));
            count *= Int(size);
        }
        return count <= MaxListSize ? Level(0) : throw new RuntimeException(Messages.NumberTooLarge);

        List<object?> Level(int depth)
        {
            var size = (int)Int(args[depth]);
            var list = new List<object?>(size);
            for (var i = 0; i < size; i++) list.Add(depth == args.Length - 2 ? CopyInside(args[^1]) : Level(depth + 1));
            return list;
        }
    }

    private static bool RemoveFirst(List<object?> list, object? value)
    {
        var place = list.FindIndex(item => Values.AreEqual(item, value));
        if (place < 0) return false;
        list.RemoveAt(place);
        return true;
    }

    private static void Clear(object collection)
    {
        switch (collection)
        {
            case List<object?> list: list.Clear(); break;
            case Stack<object?> stack: stack.Clear(); break;
            case Queue<object?> queue: queue.Clear(); break;
            case PriorityQueue<object?, object?> queue: queue.Clear(); break;
            case SortedSet<object?> set: set.Clear(); break;
            case SortedDictionary<object, object?> map: map.Clear(); break;
            case Trie trie: trie.Clear(); break;
            case BitSet bits: bits.Clear(); break;
        }
    }

    /// <summary>Copies a collection and the ones inside it, but not the objects, which can contain each other.</summary>
    public static object? CopyInside(object? value) => value is
        List<object?> or Stack<object?> or Queue<object?> or PriorityQueue<object?, object?> or SortedSet<object?>
        or SortedDictionary<object, object?> or Trie or RangeTree or BitSet ? Copy(value) : value;

    private static List<object?> ItemCopies(object collection) => Values.Items(collection)!.ConvertAll(CopyInside);

    private static object? Copy(object? value) => value switch
    {
        MoiObject item => item.Copy(CopyInside),
        BitSet bits => bits.Copy(),
        Trie trie => new Trie(trie.WordsWithPrefix("", null)),
        RangeTree tree => tree.Copy(),
        List<object?> list => ItemCopies(list),
        Stack<object?> => NewCollection("stack", ItemCopies(value)),
        Queue<object?> => NewCollection("queue", ItemCopies(value)),
        SortedSet<object?> => NewCollection("set", Values.Items(value)!),
        PriorityQueue<object?, object?> => NewCollection("priorityQueue", ItemCopies(value)),
        _ => new SortedDictionary<object, object?>(Map(value).ToDictionary(pair => pair.Key, pair => CopyInside(pair.Value)), Values.Order)
    };

    private static void Enqueue(object queue, object? value)
    {
        if (queue is Queue<object?> simple) simple.Enqueue(value);
        else ((PriorityQueue<object?, object?>)queue).Enqueue(value, value);
    }

    private static object? TakeNext(object collection)
    {
        RequireNotEmpty(collection);
        return collection switch
        {
            Stack<object?> stack => stack.Pop(),
            Queue<object?> queue => queue.Dequeue(),
            _ => ((PriorityQueue<object?, object?>)collection).Dequeue()
        };
    }

    private static object? PeekNext(object collection)
    {
        RequireNotEmpty(collection);
        return collection switch
        {
            Stack<object?> stack => stack.Peek(),
            Queue<object?> queue => queue.Peek(),
            _ => ((PriorityQueue<object?, object?>)collection).Peek()
        };
    }

    private static void RequireNotEmpty(object collection)
    {
        if (Count(collection) == 0) throw new RuntimeException(Messages.IsEmpty(collection is Stack<object?> ? "stack" : "queue"));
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
        return list.GetRange((int)from, (int)(to - from)).ConvertAll(CopyInside);
    }
}
