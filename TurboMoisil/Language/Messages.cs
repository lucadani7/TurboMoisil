using System.Numerics;
using TurboMoisil.Algorithms;

namespace TurboMoisil.Language;

/// <summary>All messages shown to the user, kept together so they can be translated later.</summary>
public static class Messages
{
    public const string UseDivisionFunctions =
        "There is no operator /: write div(7, 2) for the exact quotient 3.5, or intdiv(7, 2) for the integer quotient 3";
    public const string CommentInsteadOfDivision =
        "// starts a comment, so the rest of this line is ignored. If you want the integer quotient, write intdiv(7, 2)";
    public const string UseBangEqual = "Use != instead of <>";
    public const string UseLineComments = "Comments start with // on each line. To explain a function or a class, write <summary> and </summary> above it";
    public const string NoMacros = "There are no macros. For a constant write const int N = 10; and for a macro with parameters write a function";
    public const string NothingToInclude = "There is nothing to include: the built-in functions are always available, and a program is a single file";
    public const string NoInline = "The word inline is not needed: write only the function, and how it is called is the work of the language";
    public const string UseConst = "Write const instead of constexpr. Its value is calculated once, when the program starts";
    public const string UnterminatedSummary = "This <summary> does not end: write </summary> after its text";
    public const string SummaryNotStarted = "There is no <summary> for this </summary>";
    public const string SummaryPlace = "A <summary> explains the function or the class that follows right after it. For other comments, use //";
    public const string UnterminatedString = "The string is missing its closing quote";
    public const string DigitExpectedAfterPoint = "Expected a digit after the decimal point";
    public const string DigitExpectedInExponent = "Expected a digit in the exponent";

    public const string ChainedComparison = "Comparisons cannot be chained, use && between them or add parentheses";

    public const string NestedConditional = "Add parentheses around the inner ? : expression";
    public const string UseEqualEqual = "Use == to compare, = only assigns";
    public const string UsePlusEqual = "Use += 1 instead of ++";
    public const string UseMinusEqual = "Use -= 1 instead of --";
    public const string ExpressionHasNoEffect = "This expression has no effect, only calls can stand alone";
    public const string InvalidTarget = "Only variables, list elements and fields can be changed";
    public const string NoForeach = "There is no foreach. Write for (x in v), without the type of x, which is known from v";
    public static string LoopVariable(string name) =>
        $"Write for ({name} in ...), with in and without a type. This for creates the variable {name}, and its type is known from the values";
    public const string ForNeedsAllParts = "A for loop needs all three parts, use while (true) for an endless loop";
    public const string ForStepDeclaresVariable = "The last part of a for loop cannot declare a variable";
    public const string OneFor = "A list can have only one for: put a list inside another, or write a loop";
    public const string ForInList = "Inside a list, for has only this form: for (x in v)";
    public const string IfAfterFor = "Inside a list, if comes last: [x for (x in v) if (x > 0)]";
    public const string OneValueBeforeFor = "Only one value can come before for: [x ** 2 for (x in v)]";
    public const string EmptySwitch = "A switch needs at least one case before default";
    public const string UseArrowInCase = "Write -> instead of ':' in a switch, as in case 5 -> print(\"five\"); and no break is needed after it";
    public const string CaseNeedsBraces = "Only one statement can follow -> without braces. For more, write them between { and }";
    public const string DeclarationInCase = "A variable declared here could not be used by anything. Put all the statements of the case between { and }";
    public const string DefaultMustBeLast = "default must be the last part of a switch";
    public static string SecondCase(string value, int line) =>
        $"{value} already has a case, on line {line}, so this one can never run. If you typed it in a hurry, write here the value that you wanted. If you could not decide between the two, keep only one";
    public static string TwiceInCase(string value) => $"{value} is written twice in the same case. Write another value, or remove one of them";
    public const string VoidIsOnlyAResult = "void can only be the result type of a function";
    public const string NestedFunction = "Functions cannot be declared inside other functions";
    public const string OnlyDeclarationsAllowed = "Only functions, classes and constants can appear here, put other code inside function main(): void { ... }";
    public const string ConstantNeedsType = "Write the type of the constant, for example const int limit = 1000;";
    public const string ConstantInClass = "Constants cannot be in a class: write them outside it, and its functions can use them";
    public const string SymbolIsNoConstant = "A symbol has no value, so it cannot be a constant";
    public static string ConstantNeedsValue(string type, string name) => $"A constant gets its value when it is declared: const {type} {name} = ...;";
    public static string ConstantCannotChange(string name) => $"{name} is a constant, so it cannot be changed";
    public static string ConstantContents(string name) => $"This belongs to the constant {name}, so it cannot be changed: use copyOf() to change a copy";
    public static string ConstantCallsFunction(string name) => $"A constant outside functions can only use built-in functions, and {name} belongs to this program";
    public const string RemoveAllNeedsValue = "removeAll(v, x) takes out all the elements equal to x. To empty the list, use clear(v)";
    public const string MissingMain = "Every program must have a main function, and you have to write it, outside any class: function main(): void { ... }";
    public const string InvalidMain = "main takes no parameters and returns void: function main(): void { ... }";

    public const string MainOutsideClass = "main cannot be in a class, neither open nor final: write it outside, as function main(): void { ... }";
    public const string ReadDocsAlone = "readDocs takes no arguments: readDocs()";
    public const string HelpNeedsName = "help needs the name of one function, without quotes: help(gcd)";
    public const string OpenOrFinal = "Write open class, where everyone can use the fields, or final class, where only its functions can";
    public const string NestedClass = "Classes can only be declared outside functions and other classes";
    public const string NoThis = "Use the fields and the functions of the class directly by name, without this";
    public static string OutsideClass(string function) => $"{function} cannot be in a class, neither open nor final: write it outside, for example in main";
    public static string BelongsToLanguage(string function) => $"{function} belongs to the language, so it cannot be declared again";
    public static string DocumentationOpened(string address) => $"The documentation is open in the browser: {address}";
    public static string NoConnection(string address) => $"readDocs needs an Internet connection. The documentation is at {address}";
    public static string NoDocumentation(string address) => $"The documentation was not found at {address}";
    public static string NoBrowser(string address) => $"The browser could not be opened. The documentation is at {address}";
    public const string SizeOfList = "The type of a list has no size. For n elements write makeList(n, 0), and for an empty list []";
    public static string SharedElements(MoiType type) =>
        $"All the elements would be the same {type}, so a change in one would be seen in all. Create one for each: [... for (i in range(0, n))]";
    public static string NoNew(string name) => $"Write {name}(...), without new";
    public static string ReservedClassName(string name) => $"{name} is already a type, so choose another name for the class";
    public static string OnlyMembersAllowed(string found) => $"Expected a field, a function or '}}', but found {found}";
    public static string NoConstructor(string type) =>
        $"A class does not need a constructor: {type}(...) already takes a value for each field. To refuse wrong values, write function check(): void";
    public static string DefaultsComeLast(string field) => $"{field} needs a value too, because a field before it has one: the fields without a value come first";
    public static string WrongFieldCount(string type, int least, int most, int actual) => $"{type} needs from {least} to {most} values, but it got {actual}";
    public const string SuccessOutsideSearch = "success can only be used directly inside search { ... }";
    public const string FailureOutsideSearch = "failure can only be used inside search { ... }, or in a function called from it";
    public const string ChooseOutsideSearch = "choose can only be used inside search { ... }, or in a function called from it";
    public const string ReturnInSearchAll = "return would stop search all before the last solution: use search, or return after it";
    public const string NoReadingInSearch = "Read the data before search, because its branches start again and again";
    public const string ChoicesChanged =
        "What the previous solution changed has led to other choices: declare inside search all what each solution builds";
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
    public static string MissingAtEnd(string sign) => $"Missing '{sign}' at the end of this line";
    public static string Expected(string expected, string found) => $"Expected '{expected}', but found {found}";

    /// <summary>Help for operators written as words, or null if the word is not one of them.</summary>
    public static string? HintForWord(string word) => word switch
    {
        "div" => "div is a function, not an operator: write intdiv(a, b) for the integer quotient, like div in Pascal, or div(a, b) for the exact one",
        "intdiv" => "intdiv is a function, not an operator: write intdiv(a, b)",
        "mod" => "Write mod(a, b), whose result is never negative, or use %",
        "and" => "Use && instead of and",
        "or" => "Use || instead of or",
        _ => null
    };

    // Type errors
    public static string CannotAddText(MoiType left, MoiType right)
    {
        var other = left == MoiType.String ? right : left;
        var number = !other.IsRealNumber ? "" : other == MoiType.Int
            ? ", or parseInt() to turn the text into a number"
            : ", or parseDouble() to turn the text into a number";
        return $"{left} and {right} cannot be added: use concat() to join them as text{number}";
    }
    public const string UseEquals = "Use equals() to compare lists, bitsets and other collections";
    public const string UseEqualsForObjects = "Use equals() to compare the fields of two objects";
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
    public const string NothingWithNull = "null means that there is no value, so operations with it are forbidden";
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
    public static string DuplicateClass(string name) => $"There is already a class named {name}";
    public static string DuplicateMember(string type, string name) => $"{type} already has a field or a function named {name}";
    public static string NeverCreated(string type, string field) =>
        $"No {type} could ever be created, because {field} needs another one first: let it be null, with ? after its type";
    public static string NoSuchField(string type, string name) => $"{type} has no field named {name}";
    public static string NoSuchFunction(string type, string name) => $"{type} has no function named {name}";
    public static string FieldIsFunction(string name) => $"{name} is a function, so write {name}(...)";
    public static string FunctionIsField(string name) => $"{name} is a field, so write it without parentheses";
    public static string HiddenField(string type, string name) => $"{name} is hidden: {type} is a final class, so only its functions can use its fields";
    public const string FieldNameInQuotes = "Write the name of the field between quotes, for example sortBy(students, \"mark\")";
    public static string SortByNeedsObjects(MoiType type) => type is OptionalType
        ? "sortBy needs a list of objects where none can be null"
        : $"sortBy needs a list of objects, but the elements are {type}: use sort(...)";
    public static string NoFields(MoiType type) => $"Only objects of a class have fields, but this is {type}";
    public static string NoFunctions(MoiType type) => $"Only objects of a class have functions, but this is {type}";
    public static string WriteAsFunction(string name) => $"{name} is not part of the value: write {name}(...), with the value between parentheses";
    public static string FieldMayBeNull(string name) => $"{name} may be null: put it in a variable and check that one with != null, or use ??";
    public static string KnownElsewhere(string name, string equivalent) => $"Unknown function {name}. In Turbo Moisil, use {equivalent}";
    public static string NotForLists(string name, string equivalent) => $"{name} does not work on a list. In Turbo Moisil, use {equivalent}";
    public static string UnknownFunction(string name, IReadOnlyList<string> similar) => similar switch
    {
        [] => $"Unknown function {name}",
        [var only] => $"Unknown function {name}. Did you mean {only}?",
        _ => $"Unknown function {name}. Did you mean {string.Join(", ", similar.SkipLast(1))} or {similar[^1]}?"
    };
    public const string NeverRuns = "The program never gets here";
    public static string AlsoBuiltIn(string name) =>
        $"{name} is also a built-in function, but this program uses yours. The built-in one is tested and faster, so writing it again is not recommended, except for learning";
    public const string CheckIsNotSpecial = "Only check(): void, without parameters, runs by itself when an object is created";
    public const string ToStringIsNotSpecial = "Only toString(): string, without parameters, is used by print";
    public static string NeverUsed(string name) => $"{name} is never used";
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
    public const string FormulaIsNotAnswer = "This is a formula, so it is not true or false until its symbols have values. To ask something about it, write isTautology(...) or isSatisfiable(...)";
    public const string PossibleInFormula = "A formula contains only symbols, true and false. To see what happens when a symbol is possible, use lukamoiTable";
    public static string NormalFormTooLong(int max) => $"This normal form has more than {max} parts. isSatisfiable and the other questions do not need it";
    public static string TooManyClauses(int max) => $"This proof needs more than {max} clauses. isConsequence can answer without a proof";
    public const string NoComplement = "The complement is only for formulas with !, && and ||. toCnf and toDnf write a formula without implies and iff";
    public const string ExpressionTooDeep = "This expression has too many others inside it";
    public static string WrongProofLine(string found) => $"A line of a proof looks like [p, q] |- p && q by andI(1, 2), so {found} does not fit here";
    public const string EmptyProof = "A proof needs at least one line, like [p] |- p by premise";
    public const string NotInProof = "The formulas of a proof are written only with symbols, true, false, !, &&, ||, implies and iff";
    public static string UnknownRule(string name, IReadOnlyList<string> similar) =>
        $"There is no rule {name}{(similar.Count == 0 ? "" : $". Did you mean {string.Join(" or ", similar)}?")}";
    public static string LineNotBefore(int number, int line) => $"Line {line} of the proof can use only the lines before it, and {number} is not one of them";
    public static string RuleNeedsLines(string rule, int count, string meaning) => count == 0
        ? $"{rule} does not use other lines: {meaning}"
        : $"{rule} needs {count} {(count == 1 ? "line" : "lines")}: {meaning}";
    public static string RuleDoesNotFit(string rule, string meaning, string advice) => $"{rule} does not fit here: {meaning}. {advice}";
    public static string RuleInOtherOrder(string rule) => $"With the lines in another order it does: {rule}";
    public const string RuleOtherPremises = "The formulas are right, but the premises before |- are not those that the rule needs. New premises can be added with extend";
    public static string OtherRuleFits(string rule) => $"Another rule gives this line: {rule}";
    public const string LineIsTrueAnyway = "The line is true, but it needs another rule, or more steps";
    public static string LineIsFalse(string values) => $"The line cannot be proved at all: for {values}, the premises are true and the conclusion is false";
    public const string UseIff = "== asks only if two formulas are written in the same way, and it comes before && and ||. In a formula, write iff(p, q)";
    public const string FormulaTooDeep = "This formula has too many parts inside each other";
    public static string TableTooLong(int letters, int max) => $"A table for {letters} symbols has more than {max} rows. isTautology and the other questions do not need a table";
    public const string MayBePossible = "This can also be possible, so it is not a yes or a no: write isPossible(...) or isCertain(...)";
    public static string InvalidKey(MoiType type) =>
        $"{type} cannot be in a set or be a key: only int, rational, double, string, bool, lukamoi and point can";
    public static string TreeNeedsNumbers(MoiType type) =>
        $"Trees work on int, rational and double, not on {type}";
    public static string NoPriority(MoiType type) =>
        $"A priority queue cannot order values of type {type}: use numbers, strings, or lists of them";
    public static string ExpectedKind(string kind, MoiType type) => $"Expected a {kind}, but this is {type}";
    public static string ExpectedCollection(MoiType type) => $"Expected a collection, but this is {type}";
    public static string ExpectedCollectionOrObject(MoiType type) => $"Expected a collection or an object, but this is {type}";
    public static string CannotClear(MoiType type) => $"clear works for lists, stacks, queues, sets, maps, tries and bitsets, not for {type}";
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
    public static string NoSuchMonth(BigInteger month, int last) => $"There is no month {month}: months go from 1 to {last}";
    public static string NoSuchCalendar(string name, IReadOnlyList<string> names) =>
        $"There is no calendar named {name}. The calendars are {string.Join(", ", names.SkipLast(1))} and {names[^1]}";
    public static string OutsideCalendar(string name, Date first, Date? last) =>
        last is null ? $"The {name} calendar starts on {first}" : $"The {name} calendar goes only from {first} to {last}";
    public static string NoSuchDay(BigInteger year, BigInteger month, BigInteger day, int last) =>
        $"There is no day {day} in month {month} of the year {year}: it has {last} days";
    public const string UseAddDays = "Use addDays(d, n) or addMonths(d, n) to move a date";
    public const string UseDaysBetween = "Use daysBetween(from, to) for the days between two dates";
    public const string NumberTooLarge = "The result is too large";
    public const string DoubleOverflow = "The result is too large for a double";
    public const string NotRealPower = "This power is not a real number, use complex(...)";
    public const string NegativeSquareRoot = "The square root of a negative double is not real, use sqrt(complex(x, 0))";
    public const string TooManyCalls = "Too many nested calls, is there a recursion that never stops?";

    // Errors found in formulas
    public const string TooManyTerms = "The result has too many terms";
    public const string LogNeedsBase = "Write the base, like log(x, 2). For the base 10 there is also lg(x), and for the natural logarithm ln(x)";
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
    public static string LaurentAtInfinity(string symbol) => $"For a series at infinity, replace {symbol} with 1 / {symbol} and use the point 0";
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
    public static string TooManyDecimals(int max) => $"This number can be shown with at most {max} decimals";
    public static string RandomBackwards(BigInteger from, BigInteger to) => $"There are no numbers from {from} to {to}: write the smaller one first";
    public static string SearchTooWide(long max) => $"The search works between -{max} and {max}";
    public const string DifferentUnknowns = "Write at least one unknown, and each of them only once";
    public static string NotAnUnknown(string symbol) => $"{symbol} is in the formula, but it is not one of the unknowns";
    public static string NoRealValues(string formula) => $"{formula} has no real value for the numbers that were tried";
    public static string NotPermutation(int count) => $"A permutation of {count} elements has each of the numbers 0..{count - 1}, or 1..{count}, exactly once";
    public static string NoSuchPermutation(BigInteger n, BigInteger rank) => $"There is no permutation of {n} elements at position {rank}: the positions are from 0 to {n}! - 1";
    public static string NeedsPrime(BigInteger p) => $"The modulus must be a prime, not {p}";
    public const string TooManyDivisors = "There are too many ways to combine these divisors";
    public const string DoNeedsWhile = "do { ... } needs its test at the end: while (condition);";
    public static string CannotSearchIn(MoiType type) => $"in works for a list, a set, a map, a trie or a string, not for {type}";
    public const string AssertionFailed = "This assertion is false";
    public static string AssertionFailedBecause(string message) => $"This assertion is false: {message}";
    public static string NoSuchPlace(BigInteger position, int last) => last < 0 ? "The list is empty" : $"Position {position} is not between 0 and {last}";
    public static string NeedsElements(string function) => $"{function} needs at least one element";
    public static string NeedsTwoElements(string function) => $"{function} needs at least two elements";
    public static string NeedsPositive(string function) => $"{function} needs positive numbers";
    public static string NeedsPairs(int first, int second) => $"The two lists must have the same length, but one has {first} and the other has {second}";
    public const string PartOutside = "The part must be from 0 to 1, like 0.9 for 90%";
    public static string NotAChance(string number, bool isPercentage) =>
        $"A probability is from 0 to 1, not {number}{(isPercentage ? $". For {number}%, write percent({number})" : "")}";
    public static string ChancesDoNotAddUp(string sum) => $"The probabilities must add up to 1, but their sum is {sum}";
    public const string ImpossibleObservation = "What was observed has the probability 0 for each cause, so it cannot happen";
    public const string NeverSucceeds = "With the probability 0, no trial ever succeeds";
    public static string MoreThanTotal(int total) => $"There are only {total} items, so there cannot be more good or drawn ones";
    public const string CannotAddDistributions = "Only two distributions with a last value, two Poisson ones or two normal ones can be added";
    public static string NothingBetween(string from, string to) => $"There is nothing from {from} to {to}: write the smaller one first";
    public const string ZeroWeights = "At least one weight must be different from 0";
    public static string EqualValues(string function) => $"In {function}, each list needs at least two different values";
    public const string VerticalLine = "All the values of x are equal, so the line would be vertical";
    public static string ExpressionEnded(string expected) => $"The expression ended, but it still needs {expected}";
    public static string UnexpectedInExpression(string found, int position, string expected) =>
        $"The expression has \"{Shorten(found)}\" at position {position}, but it needs {expected} there";
    public static string ExpressionPower(string exponent) => $"Here a power needs an integer exponent, not {exponent}";
    public const string LogicExpression = "Write the expression with T and F, and with one of & | ^ between them, like T | F & F";
    public static string TooManyValues(int max) => $"This works for at most {max} values";
    public const string CoverTable = "The table needs rows of the same length, made only of 0 and 1";
    public static string TriangleRow(int row, int count) => $"Row {row} of the triangle must have {row + 1} numbers, not {count}";
    public const string DialNegativeCost = "Dial needs costs that are not negative: use bellmanFord";
    public static string DialLargeCost(int max) => $"Dial needs costs of at most {max}: use dijkstra";
    public static string EndOfInput(string source, string expected) => $"{source} ended, but the program needs {expected}";
    public static string UnexpectedInput(string source, int line, int column, string expected, string found) =>
        $"{source} has \"{Shorten(found)}\" at line {line}, column {column}, but the program needs {expected}";
    public static string CalculationInInput(string number, string rest) =>
        $"Only a number can be read here, but after {Shorten(number)} there is \"{Shorten(rest)}\". To type a calculation, read it as a text: evaluate(readLine())";
    public static string FractionWithSpaces(string fraction) => $"Write the fraction without spaces: {Shorten(fraction)}";
    public const string TableNeedsRows = "A table needs a list of rows, where each row is a list: [[1, 2], [3, 4]]";
    public static string TableRow(int row, int count, int expected) => $"Row {row} of the table has length {count}, but it needs {expected}";
    public const string NoProgramFolder = "This program was not started from a file, so it has no folder with files";
    public const string EmptyFileName = "The name of the file is empty";
    public static string NoFile(string name, string folder, IReadOnlyList<string> similar) =>
        $"There is no file {name} in the folder {folder}{(similar.Count == 0 ? "" : $". Did you mean {string.Join(" or ", similar)}?")}";
    public static string IsFolder(string name) => $"{name} is a folder, not a file";
    public static string OutsideFolder(string name) => $"A program can use only files from its own folder, and {name} is not there. Write only the name, like bac.txt";
    public static string HiddenFile(string name) => $"{name} is hidden, because it starts with a point, and a program cannot use such files";
    public static string InvalidFileName(string name) => $"{name} cannot be the name of a file";
    public static string NotTextFile(string name) => $"{name} is not a text file in UTF-8, so it cannot be read. If it is a text, save it again as UTF-8";
    public static string FileTooLarge(string name) => $"{name} is too large";
    public static string CannotRead(string name) => $"The system does not allow reading {name}. Maybe another program uses it";
    public static string CannotWrite(string name) => $"The system does not allow writing in {name}. Maybe another program uses it, or the disk is full";
    public static string NotWritable(string name, IEnumerable<string> endings) => $"printTo writes only data, and not {name}. The name must end in one of {string.Join(" ", endings)}";
    public const string DecimalPoint = ". Decimals are written with a point, like 2.5";
    private static string Shorten(string text) => text.Length <= 30 ? text : text[..30] + "...";
    public const string EmptyPattern = "The pattern cannot be empty";
    public const string EmptySeparator = "The separator cannot be empty";
    public static string InvalidTextRange(BigInteger from, BigInteger to, int length) =>
        $"The range from {from} to {to} does not fit in a string with {length} characters";
    public static string NeedsOneCharacter(string function, string text) => $"{function} needs one character, but this is \"{text}\"";
    public static string NoSuchCharacter(BigInteger code) => $"There is no character with the code {code}";
    public static string TextTooLong(int max) => $"A string can have at most {max} characters";
    public static string InvalidBase(int max) => $"The base must be between 2 and {max}";
    public static string UseFractionFromBase(string text) => $"\"{text}\" is not an integer: use fractionFromBase";
    public static string PeriodTooLong(int max) => $"There are more than {max} digits after the point before they repeat or end";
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
          moisil program.moi            runs a program, with data from the keyboard
          moisil program.moi data.in    runs a program, with data from a file
          moisil --version              tells which version this is
          moisil --check                finds the errors of the program from the standard input, as JSON
          moisil --functions            lists the built-in functions, as JSON
          moisil --docs                 writes the documentation of the functions, as in docs/functions.md
          moisil --docs keywords        writes the list of the words of the language, as in docs/keywords.md
        """;

    public const string OtherValues = "By the way, for other values:";
    public static string CalledFrom(string caller, int line) => $"called from {caller}, line {line}";
    public static string OtherCalls(int count) => count == 1 ? "and 1 more call" : $"and {count} more calls";
    public static string Version(string number) => $"Turbo Moisil {number}";
    public static string AtPosition(int line, int column, string message) => $"Line {line}, column {column}: {message}";
}
