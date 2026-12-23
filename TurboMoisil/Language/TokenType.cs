namespace TurboMoisil.Language;

public enum TokenType
{
    // Values
    Identifier,
    IntegerLiteral,
    DoubleLiteral,
    StringLiteral,
    True,
    False,

    // Declarations
    Var,
    Function,

    // Types
    Int,
    Rational,
    Double,
    Complex,
    Expr,
    Bool,
    String,
    Symbol,

    // Control flow
    If,
    Else,
    While,
    For,
    In,
    Return,

    // Arithmetic operators
    Plus,
    Minus,
    Star,
    Percent,
    StarStar,

    // Comparison operators
    EqualEqual,
    BangEqual,
    Less,
    LessEqual,
    Greater,
    GreaterEqual,

    // Logical operators
    AmpersandAmpersand,
    PipePipe,
    Bang,

    // Bitwise operators
    Ampersand,
    Pipe,
    Caret,
    Tilde,
    LessLess,
    GreaterGreater,

    // Assignment and punctuation
    Equal,
    LeftParen,
    RightParen,
    LeftBrace,
    RightBrace,
    LeftBracket,
    RightBracket,
    Comma,
    Colon,
    Semicolon,

    EndOfFile
}
