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

    public static string AtPosition(int line, int column, string message) => $"Line {line}, column {column}: {message}";
}
