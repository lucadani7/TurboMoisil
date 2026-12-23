using System.Globalization;
using System.Numerics;

namespace TurboMoisil.Language;

/// <summary>Turns tokens into a syntax tree. Stops at the first error.</summary>
public sealed class Parser
{
    private const int LowestPrecedence = 1;
    private const int ComparisonPrecedence = 3;

    // A higher number binds tighter. Unary operators and ** bind tighter than all of these.
    private static readonly Dictionary<TokenType, int> BinaryPrecedence = new()
    {
        [TokenType.PipePipe] = LowestPrecedence,
        [TokenType.AmpersandAmpersand] = 2,
        [TokenType.EqualEqual] = ComparisonPrecedence,
        [TokenType.BangEqual] = ComparisonPrecedence,
        [TokenType.Less] = ComparisonPrecedence,
        [TokenType.LessEqual] = ComparisonPrecedence,
        [TokenType.Greater] = ComparisonPrecedence,
        [TokenType.GreaterEqual] = ComparisonPrecedence,
        [TokenType.Pipe] = 4,
        [TokenType.Caret] = 5,
        [TokenType.Ampersand] = 6,
        [TokenType.LessLess] = 7,
        [TokenType.GreaterGreater] = 7,
        [TokenType.Plus] = 8,
        [TokenType.Minus] = 8,
        [TokenType.Star] = 9,
        [TokenType.Percent] = 9,
    };

    private readonly IReadOnlyList<Token> _tokens;
    private int _position;

    private Parser(IReadOnlyList<Token> tokens) => _tokens = tokens;

    /// <summary>Temporary: a program is a list of expressions until statements exist.</summary>
    public static IReadOnlyList<Expr> Parse(string source) => new Parser(Lexer.Tokenize(source)).ParseProgram();

    private List<Expr> ParseProgram()
    {
        var expressions = new List<Expr>();
        while (Current.Type != TokenType.EndOfFile)
        {
            expressions.Add(ParseExpression());
            Expect(TokenType.Semicolon, ";");
        }
        return expressions;
    }

    private Expr ParseExpression() => ParseBinary(LowestPrecedence);

    // Reads operators at minPrecedence or higher. The right side only takes tighter ones,
    // so 1 + 2 * 3 groups as 1 + (2 * 3), and 10 - 3 - 2 as (10 - 3) - 2.
    private Expr ParseBinary(int minPrecedence)
    {
        var left = ParseUnary();
        while (BinaryPrecedence.TryGetValue(Current.Type, out var precedence) && precedence >= minPrecedence)
        {
            var op = Advance();
            var right = ParseBinary(precedence + 1);
            left = new BinaryExpr(left, op, right);

            if (precedence == ComparisonPrecedence && IsComparison(Current.Type))
            {
                throw ErrorHere(Messages.ChainedComparison);
            }
        }
        return left;
    }

    private static bool IsComparison(TokenType type) =>
        BinaryPrecedence.GetValueOrDefault(type) == ComparisonPrecedence;

    private Expr ParseUnary()
    {
        if (Current.Type is TokenType.Minus or TokenType.Bang or TokenType.Tilde)
        {
            var op = Advance();
            return new UnaryExpr(op, ParseUnary());
        }
        return ParsePower();
    }

    // -3 ** 2 is -(3 ** 2), 2 ** -1 is allowed, and 2 ** 3 ** 2 is 2 ** (3 ** 2)
    private Expr ParsePower()
    {
        var left = ParsePostfix();
        if (Current.Type != TokenType.StarStar) return left;

        var op = Advance();
        return new BinaryExpr(left, op, ParseUnary());
    }

    // Indexing can repeat: m[0][1]
    private Expr ParsePostfix()
    {
        var target = ParsePrimary();
        while (Current.Type == TokenType.LeftBracket)
        {
            var bracket = Advance();
            var index = ParseExpression();
            Expect(TokenType.RightBracket, "]");
            target = new IndexExpr(target, index, bracket.Line, bracket.Column);
        }
        return target;
    }

    private Expr ParsePrimary()
    {
        var token = Current;
        switch (token.Type)
        {
            case TokenType.IntegerLiteral:
                Advance();
                return new IntegerExpr(BigInteger.Parse(token.Text, CultureInfo.InvariantCulture), token.Line, token.Column);

            case TokenType.DoubleLiteral:
                var value = double.Parse(token.Text, CultureInfo.InvariantCulture);
                if (double.IsInfinity(value)) throw ErrorHere(Messages.DoubleTooLarge(token.Text));
                Advance();
                return new DoubleExpr(value, token.Line, token.Column);

            case TokenType.StringLiteral:
                Advance();
                return new StringExpr(token.Text, token.Line, token.Column);

            case TokenType.True:
            case TokenType.False:
                Advance();
                return new BoolExpr(token.Type == TokenType.True, token.Line, token.Column);

            case TokenType.Identifier:
                Advance();
                return Current.Type == TokenType.LeftParen
                    ? ParseCall(token)
                    : new NameExpr(token.Text, token.Line, token.Column);

            // Conversions look like calls: int(2.7), complex(2, 3)
            case TokenType.Int:
            case TokenType.Rational:
            case TokenType.Double:
            case TokenType.Complex:
            case TokenType.Expr:
                Advance();
                return ParseCall(token);

            case TokenType.LeftParen:
                Advance();
                var inner = ParseExpression();
                Expect(TokenType.RightParen, ")");
                return inner;

            case TokenType.LeftBracket:
                Advance();
                return new ListExpr(ParseItemsUntil(TokenType.RightBracket, "]"), token.Line, token.Column);

            default:
                throw ErrorHere(Messages.ExpectedExpression(Describe(token)));
        }
    }

    private CallExpr ParseCall(Token function)
    {
        Expect(TokenType.LeftParen, "(");
        var arguments = ParseItemsUntil(TokenType.RightParen, ")");
        return new CallExpr(function.Text, arguments, function.Line, function.Column);
    }

    private List<Expr> ParseItemsUntil(TokenType closing, string closingText)
    {
        var items = new List<Expr>();
        if (Current.Type != closing)
        {
            items.Add(ParseExpression());
            while (Current.Type == TokenType.Comma)
            {
                Advance();
                items.Add(ParseExpression());
            }
        }
        Expect(closing, closingText);
        return items;
    }

    private Token Current => _tokens[_position];

    // Callers never move past EndOfFile, which is always the last token
    private Token Advance() => _tokens[_position++];

    private void Expect(TokenType type, string text)
    {
        if (Current.Type == type)
        {
            Advance();
            return;
        }

        // Habits from other languages: 10 div 3, a and b
        var hint = Current is { Type: TokenType.Identifier, Text: var word } ? Messages.HintForWord(word) : null;
        throw ErrorHere(hint ?? Messages.Expected(text, Describe(Current)));
    }

    private static string Describe(Token token) => token.Type switch
    {
        TokenType.EndOfFile => "the end of the file",
        TokenType.StringLiteral => $"\"{token.Text}\"",
        _ => $"'{token.Text}'",
    };

    private LanguageException ErrorHere(string message) => new(message, Current.Line, Current.Column);
}
