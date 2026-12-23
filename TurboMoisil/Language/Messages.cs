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
        _ => null,
    };

    public static string AtPosition(int line, int column, string message) => $"Line {line}, column {column}: {message}";
}
