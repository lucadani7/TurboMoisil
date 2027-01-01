namespace TurboMoisil.Language;

public enum TokenType
{
    // Values
    Identifier,
    IntegerLiteral,
    ImaginaryLiteral,
    DoubleLiteral,
    StringLiteral,
    True,
    False,
    Null,

    // Declarations
    Var,
    Const,
    Function,
    Class,
    Summary,

    // Types
    Int,
    Rational,
    Double,
    Complex,
    Expr,
    Bool,
    BitSet,
    Graph,
    Point,
    String,
    Symbol,
    Void,

    // Control flow
    If,
    Else,
    While,
    Do,
    For,
    In,
    Break,
    Continue,
    Switch,
    Case,
    Default,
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

    // Choosing between values
    Question,
    QuestionQuestion,

    // Changing variables
    Equal,
    PlusEqual,
    MinusEqual,
    StarEqual,
    PercentEqual,
    Swap,

    // Punctuation
    LeftParen,
    RightParen,
    LeftBrace,
    RightBrace,
    LeftBracket,
    RightBracket,
    Comma,
    Colon,
    Semicolon,
    Arrow,
    Dot,

    EndOfFile
}
