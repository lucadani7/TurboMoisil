using System.Numerics;

namespace TurboMoisil.Language;

/// <summary>All messages shown to the user, kept together so they can be translated later.</summary>
public static class Messages
{
    public const string UseDivisionFunctions = "Use div() for a fraction or intdiv() for an integer quotient";
    public const string UseBangEqual = "Use != instead of <>";
    public const string UseLineComments = "Block comments are not supported, use // instead";
    public const string UnterminatedString = "The string is missing its closing quote";
    public const string DigitExpectedAfterPoint = "Expected a digit after the decimal point";
    public const string DigitExpectedInExponent = "Expected a digit in the exponent";

    public const string ChainedComparison = "Comparisons cannot be chained, use && between them or add parentheses";

    public const string NestedConditional = "Add parentheses around the inner ? : expression";
    public const string UseEqualEqual = "Use == to compare, = only assigns";
    public const string UsePlusEqual = "Use += 1 instead of ++";
    public const string UseMinusEqual = "Use -= 1 instead of --";
    public const string ExpressionHasNoEffect = "This expression has no effect, only calls can stand alone";
    public const string InvalidTarget = "Only variables and list elements can be changed";
    public const string ForNeedsAllParts = "A for loop needs all three parts, use while (true) for an endless loop";
    public const string ForStepDeclaresVariable = "The last part of a for loop cannot declare a variable";
    public const string EmptySwitch = "A switch needs at least one case before default";
    public const string DefaultMustBeLast = "default must be the last part of a switch";
    public const string VoidIsOnlyAResult = "void can only be the result type of a function";
    public const string NestedFunction = "Functions cannot be declared inside other functions";
    public const string OnlyFunctionsAllowed = "Only functions can appear here, put other code inside function main(): void { ... }";
    public const string MissingMain = "The program needs a main function: function main(): void { ... }";
    public const string InvalidMain = "main takes no parameters and returns void: function main(): void { ... }";

    public static string OutsideLoop(string keyword) => $"{keyword} can only be used inside a loop";
    public static string VarNeedsValue(string name) =>
        $"var needs a value: write var {name} = ..., or use a type, for example int {name};";
    public static string MissingResultType(string name) =>
        $"Write the result type of {name} after the parameters, for example : int or : void";
    public static string ExpectedType(string found) => $"Expected a type, but found {found}";
    public static string ExpectedName(string found) => $"Expected a name, but found {found}";

    public static string UnexpectedCharacter(string character) => $"Unexpected character '{character}'";
    public static string UnknownEscape(char character) => $"Unknown escape sequence '\\{character}'";
    public static string InvalidNumber(string text) => $"'{text}' is not a number, and names cannot start with a digit";

    public static string DoubleTooLarge(string text) => $"{text} is too large for a double";
    public static string ExpectedExpression(string found) => $"Expected an expression, but found {found}";
    public static string Expected(string expected, string found) => $"Expected '{expected}', but found {found}";

    /// <summary>Help for operators written as words, or null if the word is not one of them.</summary>
    public static string? HintForWord(string word) => word switch
    {
        "div" => "div is a function: write div(a, b) for a fraction or intdiv(a, b) for an integer quotient",
        "mod" => "Use % instead of mod",
        "and" => "Use && instead of and",
        "or" => "Use || instead of or",
        _ => null
    };

    // Type errors
    public const string UseConcat = "Use concat() to join text with other values";
    public const string UseEquals = "Use equals() to compare lists, bitsets and other collections";
    public const string UseCardinality = "A bitset has no length, use cardinality() to count the bits that are set";
    public const string CannotSwapInMap = "swap does not work on the values of a map, because a key may be missing";
    public const string NoBoolList =
        "This would give a bool[], which does not exist: loop over the collection instead";
    public const string GraphsNotComparable = "Graphs cannot be compared";
    public const string UseBitSet = "Use bitset instead of bool[]";
    public const string DivisionByZero = "Division by zero";
    public const string ZeroStep = "The step of a range cannot be 0";
    public const string StringsCannotChange = "The characters of a string cannot be changed";

    public static string WrongType(MoiType expected, MoiType actual) => $"Expected {expected}, but this is {actual}";
    public static string NeedsConversion(MoiType expected, MoiType actual) =>
        $"Expected {expected}, but this is {actual}: write {expected}(...) to convert it";
    public static string MayBeNull(string what) => $"{what} may be null: check it with != null, or use ??";
    public static string NeverNull(MoiType type) => $"A value of type {type} is never null";
    public static string NoValue(string function) => $"{function} does not return a value";
    public static string CannotInferType(string name, MoiType type) =>
        type is ArrayType
            ? $"The type of this list is not clear, write it: int[] {name} = ..."
            : type is CollectionType collection
                ? $"The type of this {collection.Kind} is not clear, write it: {collection.Kind}<int> {name} = ..."
                : type is MapType
                    ? $"The type of this map is not clear, write it: map<string, int> {name} = map()"
                    : $"The type of null is not clear, write it: int? {name} = null";
    public static string SymbolHasNoValue(string name) => $"{name} is a symbol, so it cannot have a value";

    public static string ImaginaryUnitHere(MoiType expected) =>
        $"Expected {expected}, but there is no variable i here, so i is the imaginary unit";
    public const string UseSmallI = "The imaginary unit is i, and numbers can be written like 2i";
    public static string UnknownName(string name) => $"Unknown variable {name}";
    public static string UnknownFunction(string name) => $"Unknown function {name}";
    public static string UsedBeforeValue(string name) => $"{name} is used before it has a value";
    public static string DuplicateVariable(string name) => $"There is already a variable named {name}";
    public static string DuplicateFunction(string name) => $"There is already a function named {name}";

    public static string WrongOperand(string op, MoiType type) => $"{op} does not work on {type}";
    public static string WrongOperands(string op, MoiType left, MoiType right) =>
        $"{op} does not work between {left} and {right}";
    public static string NotComparable(MoiType left, MoiType right) => $"{left} and {right} can never be equal";
    public static string NotOrdered(MoiType type) => $"Values of type {type} have no order";
    public static string MixedList(MoiType first, MoiType second) => $"A list cannot contain both {first} and {second}";
    public static string MixedConditional(MoiType first, MoiType second) =>
        $"Both results must have the same type, but they are {first} and {second}";
    public static string SwapNeedsSameType(MoiType left, MoiType right) =>
        $"swap needs two values of the same type, but they are {left} and {right}";

    public static string CannotIndex(MoiType type) => $"Only lists, strings, bitsets and maps have elements, but this is {type}";
    public static string CannotLoopOver(MoiType type) => $"for (x in ...) needs a list, a string, a set, a map or a trie, but this is {type}";
    public static string MissingElementType(string kind) => kind == "map"
        ? "Write the types of the keys and values, for example map<string, int>"
        : $"Write the type of the elements, for example {kind}<int>";
    public static string InvalidKey(MoiType type) =>
        $"{type} cannot be in a set or be a key: only int, rational, double, string, bool and point can";
    public static string TreeNeedsNumbers(MoiType type) =>
        $"Trees work on int, rational and double, not on {type}";
    public static string NoPriority(MoiType type) =>
        $"A priority queue cannot order values of type {type}: use numbers, strings, or lists of them";
    public static string ExpectedKind(string kind, MoiType type) => $"Expected a {kind}, but this is {type}";
    public static string ExpectedCollection(MoiType type) => $"Expected a collection, but this is {type}";
    public static string ExpectedList(MoiType type) => $"Expected a list, but this is {type}";
    public static string ExpectedNumber(string function, MoiType type) => $"{function} needs a number, but this is {type}";
    public static string CannotConvert(MoiType from, string to) => $"{from} cannot be converted to {to}";

    public static string Usage(string signature) => $"Usage: {signature}";
    public static string WrongArgumentCount(string function, int expected, int actual) =>
        $"{function} needs {expected} arguments, but it got {actual}";
    public static string MissingReturn(string function, TypeNode type) =>
        $"{function} must return {type}, but it can end without a return";
    public static string ReturnNeedsValue(string function, MoiType type) => $"{function} must return {type}";
    public static string VoidReturnsValue(string function) => $"{function} is void, so it cannot return a value";

    // Errors found while running
    public const string NegativeExponent = "An int cannot be raised to a negative power, use a rational: div(1, 2) ** 3";
    public const string NegativeShift = "Bits cannot be shifted by a negative number";
    public const string NumberTooLarge = "The result is too large";
    public const string DoubleOverflow = "The result is too large for a double";
    public const string NotRealPower = "This power is not a real number, use complex(...)";
    public const string NegativeSquareRoot = "The square root of a negative double is not real, use sqrt(complex(x, 0))";
    public const string TooManyCalls = "Too many nested calls, is there a recursion that never stops?";

    // Errors found in formulas
    public const string TooManyTerms = "The result has too many terms";
    public const string LogNeedsBase = "Write the base: log(x, 10), or use ln(x) for the natural logarithm";
    public const string LogBaseOne = "The base of a logarithm cannot be 1";

    public const string TooHardToFactor = "This polynomial has too many possible factors";
    public const string SolveNeedsSet =
        "Write the set of numbers, solve(f, x, R), where the set is N, Z, Q, R or C, or the ends of an interval: solve(f, x, 0, 10)";
    public const string ComplexNeedsPolynomial = "Only equations with polynomials and fractions can be solved in C";

    public static string DegreeTooLarge(int max) => $"Only polynomials of degree at most {max} can be split into factors";
    public static string NotPolynomial(string formula, string symbol) => $"{formula} is not a polynomial in {symbol}";
    public static string EveryValueIsSolution(string symbol) => $"Every {symbol} is a solution";
    public const string TooManyTurns = "The conditions of this equation are too complicated";

    public static string TooManySolutions(int max) => $"There are more than {max} solutions in this interval";
    public static string CannotDecideInterval(string value) => $"It is not clear which values of {value} are in the interval";
    public static string EndNotReal(string value) => $"The ends of an interval must be real numbers, not {value}";
    public static string IntervalBackwards(string from, string to) => $"The interval starts at {from}, so it cannot end at {to}";
    public const string InfinityNotNumber = "infinity is not a number, so it cannot be used in calculations: use limit(f, x, infinity)";
    public const string NoSeries = "This function has no power series here";

    public static string UseLimit(string formula, string symbol, string value) =>
        $"{symbol} cannot be {value}, because infinity is not a number: use limit({formula}, {symbol}, {value})";
    public static string PointNotReal(string point) => $"The point must be a real number or infinity, not {point}";
    public static string SignNotKnown(string formula) => $"It is not clear whether {formula} is positive or negative";
    public static string NotDefinedNear(string formula, string symbol, string point) => $"{formula} is not defined near {symbol} = {point}";
    public static string SidesDiffer(string symbol, string point, string left, string right) =>
        $"The limit does not exist: from the left of {symbol} = {point} it is {left}, and from the right it is {right}";
    public static string NoLimit(string formula) => $"The limit does not exist: {formula} does not get close to any value";
    public static string LimitNotFound(string formula) => $"I did not find the limit of {formula}";
    public static string NoTaylorSeries(string formula, string symbol, string point) =>
        $"{formula} has no Taylor series at {symbol} = {point}, because it does not have all derivatives there";
    public static string NoLaurentSeries(string formula, string symbol, string point) =>
        $"I did not find a Laurent series of {formula} at {symbol} = {point}: the function jumps there, or has too many singularities nearby";
    public static string LaurentAtInfinity(string symbol) => $"For a series at infinity, replace {symbol} with 1/{symbol} and use the point 0";
    public static string PointDepends(string point, string symbol) => $"The point cannot depend on {symbol}, but it is {point}";
    public static string NeedsNewSymbol(string symbol) => $"The result needs another symbol, because {symbol} is already used in the function";
    public static string NoLaplace(string formula) => $"I did not find the Laplace transform of {formula}";
    public static string LaplaceDiverges(string formula, string symbol) =>
        $"{formula} has no Laplace transform, because it is too large near {symbol} = 0";
    public static string NoInverseLaplace(string formula) => $"I did not find a function whose Laplace transform is {formula}";
    public static string NeedsImpulse(string formula) =>
        $"No ordinary function has the Laplace transform {formula}, because it does not go to 0 at infinity";
    public static string PolesNotFound(string formula) => $"The poles of {formula} cannot be written exactly: for approximate ones, write a number as a double, like 1.0";
    public static string GammaPole(string value) => $"gamma({value}) does not exist: gamma has no value for 0, -1, -2 and so on";
    public static string GammaNotExact(string value) =>
        $"gamma({value}) cannot be written simply: gamma is exact for whole numbers and halves, and approximate for a double, like 1.0";
    public static string BesselNeedsPositive(string function, string value) => $"This value of {function} needs a positive x, not {value}";
    public const string MatrixRows = "A matrix needs rows of the same length, with at least one element";
    public const string MatrixCannotChange = "The elements of a matrix cannot be changed: make a new matrix from a list";
    public const string NoInverse = "This matrix has no inverse, because its determinant is 0";
    public const string ManySolutions = "The system has infinitely many solutions";
    public const string SystemTooComplicated = "This system is too complicated";
    public const string CannotSolveSystem = "I do not know how to solve this system";
    public static string ManyRealSolutions(string set) => $"The system has infinitely many real solutions, and I do not know how to choose those in {set}";
    public const string ManyMatrices = "The equation has infinitely many solutions";
    public const string EmptySystem = "A system needs at least one equation and one unknown";
    public const string SameUnknown = "Each unknown can appear only once in the list";

    public static string MatrixTooLarge(int max) => $"A matrix can have at most {max} rows and {max} columns";
    public static string MatrixTooLargeWithSymbols(int max) => $"A determinant with symbols can have at most {max} rows";
    public static string SizesDoNotFit(string operation, string left, string right) => $"The sizes do not fit: {left} {operation} {right}";
    public static string MatrixEquationSizes(string a, string b, string c) => $"The sizes do not fit: {a} * X * {b} = {c}";
    public static string NeedsSquare(string operation, string size) => $"{operation} needs a square matrix, but this one is {size}";
    public static string RankDepends(int rank, string conditions) =>
        $"The rank depends on the symbols: it is {rank} for {conditions}, so give them values with substitute";
    public static string SystemSides(int left, int right) => $"There are {left} left sides, but {right} right sides";
    public static string NotLinear(string equation) => $"The equation {equation} is not linear in these unknowns, so add a set of numbers: solveSystem(..., R)";
    public const string DependsOnSymbols = "It depends on the symbols: ";
    public static string SystemDepends(string value) => $"{DependsOnSymbols}there are solutions only if {value} is 0";
    public static string NotDiagonalizable(int found, int needed) =>
        $"This matrix is not diagonalizable: it has only {found} independent eigenvector{(found == 1 ? "" : "s")}, and it needs {needed}";
    public static string NoZTransform(string formula) => $"I did not find the Z transform of {formula}";
    public static string NoInverseZTransform(string formula) => $"I did not find a sequence whose Z transform is {formula}";
    public static string NeedsNegativePlaces(string formula) =>
        $"No sequence that starts at n = 0 has the Z transform {formula}, because it grows without end when z does";
    public static string OnlyNearPlaces(string name, string index, string found) =>
        $"A recurrence can have only values like {name}({index} + 1) or {name}({index} - 2), not {found}";
    public static string NotRecurrence(string name, string index) => $"A recurrence needs at least two different values, like {name}({index} + 1) and {name}({index})";
    public static string WrongFirstValues(int needed, int given) =>
        $"This recurrence needs {needed} first value{(needed == 1 ? "" : "s")}, but there {(given == 1 ? "is" : "are")} {given}";
    public static string ValuesDepend(string index) => $"The first values cannot depend on {index}";
    public static string CannotSolveRecurrence(string equation) => $"I do not know how to solve the recurrence {equation}";
    public static string WrongEndCount(int pieces, int ends) =>
        $"A function with {pieces} piece{(pieces == 1 ? "" : "s")} needs {pieces + 1} ends, but there {(ends == 1 ? "is" : "are")} {ends}";
    public static string EndsNotInOrder(string first, string second) => $"The ends must grow, but {second} comes after {first}";
    public static string NoGeneralCoefficient(string formula) =>
        $"I did not find a general formula for the integral of {formula}. The first coefficients may still be found with fourierSeries";
    public const string TransformNeedsNumbers = "This function needs a list of numbers";

    public static string NotSymbol(string name) => $"{name} is not a symbol. For an unknown function write: symbol t; symbol y(t);";
    public static string FunctionNotKnown(string function) => $"{function} is an unknown function: find it first with solveOde or solveRecurrence";
    public static string NotUnknownFunction(string formula, string time) =>
        $"{formula} is not an unknown function of {time}. Declare it like this: symbol y({time});";
    public static string NoDerivative(string function) => $"The equation has no derivative of {function}, so it is not a differential equation";
    public static string TwoUnknownFunctions(string first, string second) => $"The equation can have only one unknown function, but it has {first} and {second}";
    public static string OnlyAtSameTime(string first, string second) => $"The equation can have only {first} and its derivatives, not {second}";
    public static string OrderTooLarge(int max) => $"The order of the equation can be at most {max}";
    public static string WrongValueCount(int needed, int given) =>
        $"An equation of order {needed} needs {needed} value{(needed == 1 ? "" : "s")} at the start: the function{(needed == 1 ? "" : needed == 2 ? " and its derivative" : $" and its first {needed - 1} derivatives")}, but there {(given == 1 ? "is" : "are")} {given}";
    public static string StartDepends(string time) => $"The point and the values at the start cannot depend on {time}";
    public static string BadStart(string time, string point) => $"The values at {time} = {point} do not give one solution, so use another point";
    public static string RootsNotFound(string equation) =>
        $"The roots of {equation} cannot be written exactly: for approximate ones, write a number as a double, like 1.0";
    public static string SeveralSolutions(string name) => $"There are several solutions, so give the value of {name} at a point";
    public static string CannotSolveOde(string equation) => $"I do not know how to solve the differential equation {equation}";
    public static string NoAntiderivative(string formula) =>
        $"I did not find a function whose derivative is {formula}. For an approximate integral, write a number as a double, like 1.0";
    public static string NoExactIntegral(string formula) =>
        $"I did not find the exact integral of {formula}. For an approximate one, write a number as a double, like 1.0";
    public static string NotDefinedAt(string formula, string symbol, string value) =>
        $"{formula} is not defined for {symbol} = {value}, which is between the ends of the integral";
    public static string NotRealAt(string formula, string symbol, string value) =>
        $"{formula} is not a real number for {symbol} = {value}, which is between the ends of the integral";
    public static string EndNotDefined(string formula, string symbol) =>
        $"{formula} has no limit at one of the ends in {symbol}, so this integral does not have a value";
    public static string EndsNeedValues(string formula) =>
        $"Give numbers as the ends of the integral, because {formula} is not defined everywhere";
    public static string EndsNeedValuesForLimit(string formula) =>
        $"The integral of {formula} up to infinity can be found only without other symbols";
    public static string IntegralDiverges(string formula) => $"The integral of {formula} does not have a finite value here";
    public static string CannotSolve(string formula) => $"I do not know how to solve {formula} = 0";
    public static string ArcOutside(string name, string value) => $"{name} works only for numbers between -1 and 1, not for {value}";
    public static string NoExactSolution(string formula) =>
        $"The solutions of {formula} = 0 cannot be written simply: for approximate ones, write a number as a double, like 1.0";
    public static string DecimalsNeedReal(string set) => $"With double numbers the solutions are approximate, so use R or C, not {set}";
    public static string CannotDecideSet(string value, string set) => $"It is not clear whether {value} is in {set}";

    public static string LogNeedsPositive(string value) =>
        $"Logarithms work only for positive numbers, not for {value}: use complex(...) for the others";
    public static string TanUndefined(string value) => $"tan({value}) is not defined, because cos({value}) is 0";

    public static string HasSymbols(string formula, string type) =>
        $"{formula} contains symbols, so it cannot be converted to {type}: give them values with substitute()";
    public static string NotFraction(string formula) => $"{formula} is not a fraction, use double(...) for an approximate value";
    public static string NotReal(string formula) => $"{formula} is not a real number, use complex(...)";
    public static string NoValueFound(string formula) => $"The value of {formula} cannot be worked out";
    public static string CannotDecideZero(string formula) => $"It is not clear whether {formula} is 0";
    public static string CannotDecideEqual(string a, string b) => $"It is not clear whether {a} and {b} are equal";
    public static string ExcludedValue(string symbol, string value, string condition) =>
        $"{symbol} cannot be {value}: the expression needs {condition}";

    // Errors found by algorithms
    public const string EmptyPattern = "The pattern cannot be empty";
    public const string EmptySeparator = "The separator cannot be empty";
    public static string InvalidTextRange(BigInteger from, BigInteger to, int length) =>
        $"The range from {from} to {to} does not fit in a string with {length} characters";
    public static string NeedsOneCharacter(string function, string text) => $"{function} needs one character, but this is \"{text}\"";
    public static string NoSuchCharacter(BigInteger code) => $"There is no character with the code {code}";
    public static string TextTooLong(int max) => $"A string can have at most {max} characters";
    public static string InvalidBase(int max) => $"The base must be between 2 and {max}";
    public static string NotInBase(string text, BigInteger numberBase) => $"\"{text}\" is not a number in base {numberBase}";
    public const string DijkstraNegativeCost = "Dijkstra needs costs that are not negative, use bellmanFord or floydWarshall";
    public const string NegativeCycle = "The graph has a cycle with negative cost, so there is no shortest path";
    public const string NotConnected = "The graph is not connected, so it has no spanning tree";
    public const string HasCycle = "The graph has a cycle, so it has no topological order";

    public const string CountingRange = "The values are too far apart for countingSort, use radixSort or quickSort";
    public const string EmptyList = "The list cannot be empty";
    public const string RowsDiffer = "All rows must have the same number of coefficients";
    public const string MatrixSizes = "matrixChain needs at least two sizes: the rows and columns of a matrix";

    public static string TooManyResults(BigInteger count) => $"There are too many results to list: at least {count}";
    public static string MustBeBetween(string name, int min, int max) => $"{name} must be between {min} and {max}";
    public static string SystemSizes(int rows, int constants) =>
        $"Each equation needs a constant, but there are {rows} equations and {constants} constants";
    public static string RemainderSizes(int remainders, int moduli) =>
        $"Each remainder needs a modulus, but there are {remainders} remainders and {moduli} moduli";
    public static string ActivitySizes(int starts, int ends) =>
        $"Each activity needs a start and an end, but there are {starts} starts and {ends} ends";
    public static string ActivityBackwards(int index) => $"Activity {index} ends before it starts";
    public static string MustBePositive(string name) => $"{name} must be positive";
    public static string CannotBeNegative(string name) => $"{name} cannot be negative";
    public static string TableTooLarge(long rows, long columns) => $"This needs a table of {rows} x {columns}, which is too large";
    public static string KnapsackSizes(int weights, int values) =>
        $"Each item needs a weight and a value, but there are {weights} weights and {values} values";
    public const string UseStrongComponents = "components needs an undirected graph, use strongComponents for a directed one";
    public const string SameSourceAndSink = "The source and the sink must be different nodes";
    public const string NotBipartite = "maxMatching needs a bipartite graph";
    public const string MazeRowsDiffer = "All rows of the maze must have the same length";

    public static string SamePoints(string point) => $"A line needs two different points, but both are {point}";
    public static string TooManyNodes(int max) => $"This is only possible for graphs with at most {max} nodes";
    public static string CapacitySizes(int edges, int capacities) =>
        $"Each edge needs a capacity, but there are {edges} edges and {capacities} capacities";
    public static string OutsideMaze(BigInteger row, BigInteger column) => $"Row {row}, column {column} is outside the maze";
    public static string InsideWall(BigInteger row, BigInteger column) => $"Row {row}, column {column} is a wall";
    public static string NeedsUndirected(string function) => $"{function} needs an undirected graph: graph(n)";
    public static string NeedsDirected(string function) => $"{function} needs a directed graph: digraph(n)";
    public static string NoSuchNode(BigInteger node, int size) =>
        $"Node {node} does not exist: the graph has {size} nodes, numbered from 0";

    public const string NotATree = "The graph is not a tree: it must be connected and have no cycles";

    public static string EmptyRange(BigInteger position) =>
        $"The range from {position} to {position} is empty, because the end is not included";
    public static string IsEmpty(string kind) => $"The {kind} is empty";

    public static string NoSuchIndex(BigInteger index, int count) =>
        $"Index {index} does not exist: there are {count} elements, numbered from 0";
    public static string InvalidRange(BigInteger from, BigInteger to, int count) =>
        $"The range from {from} to {to} does not fit in a list with {count} elements";
    public static string InvalidBitIndex(BigInteger index) => $"{index} cannot be an index in a bitset";

    public const string CommandLine =
        """
        Turbo Moisil
          moisil program.moi    runs a program
          moisil --check        finds the errors of the program from the standard input, as JSON
          moisil --functions    lists the built-in functions, as JSON
        """;

    public static string AtPosition(int line, int column, string message) => $"Line {line}, column {column}: {message}";
}
