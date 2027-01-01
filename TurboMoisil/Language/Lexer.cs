using System.Text;

namespace TurboMoisil.Language;

/// <summary>Turns source text into tokens. Stops at the first error.</summary>
public sealed class Lexer
{
    private const char EndOfText = '\0';
    private const string SummaryStart = "<summary>";
    private const string SummaryEnd = "</summary>";

    private static readonly Dictionary<string, TokenType> Keywords = new()
    {
        ["var"] = TokenType.Var,
        ["const"] = TokenType.Const,
        ["function"] = TokenType.Function,
        ["class"] = TokenType.Class,
        ["int"] = TokenType.Int,
        ["rational"] = TokenType.Rational,
        ["double"] = TokenType.Double,
        ["complex"] = TokenType.Complex,
        ["expr"] = TokenType.Expr,
        ["bool"] = TokenType.Bool,
        ["bitset"] = TokenType.BitSet,
        ["graph"] = TokenType.Graph,
        ["point"] = TokenType.Point,
        ["string"] = TokenType.String,
        ["symbol"] = TokenType.Symbol,
        ["void"] = TokenType.Void,
        ["if"] = TokenType.If,
        ["else"] = TokenType.Else,
        ["while"] = TokenType.While,
        ["do"] = TokenType.Do,
        ["for"] = TokenType.For,
        ["in"] = TokenType.In,
        ["break"] = TokenType.Break,
        ["continue"] = TokenType.Continue,
        ["switch"] = TokenType.Switch,
        ["case"] = TokenType.Case,
        ["default"] = TokenType.Default,
        ["return"] = TokenType.Return,
        ["swap"] = TokenType.Swap,
        ["true"] = TokenType.True,
        ["false"] = TokenType.False,
        ["null"] = TokenType.Null
    };

    public static IEnumerable<string> ReservedWords => Keywords.Keys;

    private readonly string _source;
    private readonly List<Token> _tokens = [];

    private int _position;
    private int _line = 1;
    private int _column = 1;
    private Comment? _comment;

    // Where the current token starts
    private int _start;
    private int _startLine;
    private int _startColumn;

    private Lexer(string source) => _source = source;

    public static IReadOnlyList<Token> Tokenize(string source) => new Lexer(source).Run();

    private List<Token> Run()
    {
        while (true)
        {
            SkipWhitespaceAndComments();
            MarkStart();
            if (IsAtEnd)
            {
                Add(TokenType.EndOfFile);
                return _tokens;
            }
            ReadToken();
        }
    }

    private void SkipWhitespaceAndComments()
    {
        while (!IsAtEnd)
        {
            if (char.IsWhiteSpace(Current))
            {
                Advance();
            }
            else if (Current == '/' && Next == '/')
            {
                SkipComment();
            }
            else
            {
                return;
            }
        }
    }

    private void SkipComment()
    {
        var (start, line, column) = (_position, _line, _column);
        while (!IsAtEnd && Current != '\n') Advance();
        if (_tokens.Count > 0 && _tokens[^1].Line == line) _comment = new Comment(_source[(start + 2).._position], line, column);
    }

    private void ReadToken()
    {
        if (char.IsAsciiDigit(Current))
        {
            ReadNumber();
        }
        else if (IsIdentifierStart(Current))
        {
            ReadIdentifierOrKeyword();
        }
        else if (Current == '"')
        {
            ReadString();
        }
        else if (IsDeclarationStart && IsHere(SummaryStart))
        {
            ReadSummary();
        }
        else
        {
            ReadOperator();
        }
    }

    private void ReadNumber()
    {
        var type = TokenType.IntegerLiteral;
        SkipDigits();

        if (Current == '.')
        {
            type = TokenType.DoubleLiteral;
            Advance();
            if (!char.IsAsciiDigit(Current)) throw ErrorHere(Messages.DigitExpectedAfterPoint);
            SkipDigits();
        }

        if (Current is 'e' or 'E' && (char.IsAsciiDigit(Next) || Next is '+' or '-'))
        {
            type = TokenType.DoubleLiteral;
            Advance();
            if (Current is '+' or '-') Advance();
            if (!char.IsAsciiDigit(Current)) throw ErrorHere(Messages.DigitExpectedInExponent);
            SkipDigits();
        }

        // 2i and 0.5i
        if (Current == 'i' && !IsIdentifierPart(Next))
        {
            type = TokenType.ImaginaryLiteral;
            Advance();
        }

        if (IsIdentifierPart(Current))
        {
            while (IsIdentifierPart(Current)) Advance();
            throw ErrorAtStart(Messages.InvalidNumber(CurrentText));
        }

        Add(type, CurrentText.Replace("_", ""));
    }

    // An underscore can separate digits, as in 1_000_000
    private void SkipDigits()
    {
        while (char.IsAsciiDigit(Current) || (Current == '_' && char.IsAsciiDigit(Next))) Advance();
    }

    private void ReadIdentifierOrKeyword()
    {
        while (IsIdentifierPart(Current)) Advance();
        Add(Keywords.GetValueOrDefault(CurrentText, TokenType.Identifier));
    }

    private void ReadString()
    {
        var value = new StringBuilder();
        Advance(); // opening quote

        while (Current != '"')
        {
            if (IsAtEnd || Current is '\n' or '\r') throw ErrorAtStart(Messages.UnterminatedString);

            if (Current == '\\')
            {
                value.Append(ReadEscape());
            }
            else
            {
                value.Append(Current);
                Advance();
            }
        }

        Advance(); // closing quote
        Add(TokenType.StringLiteral, value.ToString());
    }

    // In stack<summary>, where summary is a class, the same signs mean something else
    private bool IsDeclarationStart => _tokens.Count == 0
        || _tokens[^1].Type is TokenType.Semicolon or TokenType.LeftBrace or TokenType.RightBrace or TokenType.Summary;

    private bool IsHere(string text) => string.CompareOrdinal(_source, _position, text, 0, text.Length) == 0;

    private void ReadSummary()
    {
        Advance(SummaryStart.Length);
        var start = _position;
        while (!IsHere(SummaryEnd))
        {
            if (IsAtEnd) throw ErrorAtStart(Messages.UnterminatedSummary);
            Advance();
        }
        var text = _source[start.._position];
        Advance(SummaryEnd.Length);
        Add(TokenType.Summary, WithoutIndentation(text));
    }

    // The text can be indented together with the function
    private static string WithoutIndentation(string text)
    {
        var lines = text.ReplaceLineEndings("\n").Split('\n').Select(line => line.TrimEnd()).ToList();
        lines[0] = lines[0].TrimStart(); // right after the tag
        var common = lines.Skip(1).Where(line => line != "").Select(line => line.Length - line.TrimStart().Length).DefaultIfEmpty(0).Min();
        return string.Join("\n", lines.Select((line, i) => i == 0 || line == "" ? line : line[common..])).Trim('\n');
    }

    private char ReadEscape()
    {
        if (_position + 1 >= _source.Length || Next is '\n' or '\r') throw ErrorAtStart(Messages.UnterminatedString);

        var value = Next switch
        {
            'n' => '\n',
            't' => '\t',
            '"' => '"',
            '\\' => '\\',
            _ => throw ErrorHere(Messages.UnknownEscape(Next))
        };
        Advance();
        Advance();
        return value;
    }

    private void ReadOperator()
    {
        // Two-character operators first, so that "**" is not read as two "*"
        TokenType? longOperator = (Current, Next) switch
        {
            ('*', '*') => TokenType.StarStar,
            ('=', '=') => TokenType.EqualEqual,
            ('!', '=') => TokenType.BangEqual,
            ('<', '=') => TokenType.LessEqual,
            ('>', '=') => TokenType.GreaterEqual,
            ('<', '<') => TokenType.LessLess,
            ('>', '>') => TokenType.GreaterGreater,
            ('&', '&') => TokenType.AmpersandAmpersand,
            ('|', '|') => TokenType.PipePipe,
            ('?', '?') => TokenType.QuestionQuestion,
            ('+', '=') => TokenType.PlusEqual,
            ('-', '=') => TokenType.MinusEqual,
            ('*', '=') => TokenType.StarEqual,
            ('%', '=') => TokenType.PercentEqual,
            ('-', '>') => TokenType.Arrow,
            ('<', '>') => throw ErrorAtStart(Messages.UseBangEqual),
            ('<', '/') when IsHere(SummaryEnd) => throw ErrorAtStart(Messages.SummaryNotStarted),
            ('/', '*') => throw ErrorAtStart(Messages.UseLineComments),
            _ => null
        };

        if (longOperator is { } found)
        {
            Advance();
            Advance();
            Add(found);
            return;
        }

        var type = Current switch
        {
            '+' => TokenType.Plus,
            '-' => TokenType.Minus,
            '*' => TokenType.Star,
            '%' => TokenType.Percent,
            '<' => TokenType.Less,
            '>' => TokenType.Greater,
            '!' => TokenType.Bang,
            '&' => TokenType.Ampersand,
            '|' => TokenType.Pipe,
            '^' => TokenType.Caret,
            '~' => TokenType.Tilde,
            '?' => TokenType.Question,
            '=' => TokenType.Equal,
            '(' => TokenType.LeftParen,
            ')' => TokenType.RightParen,
            '{' => TokenType.LeftBrace,
            '}' => TokenType.RightBrace,
            '[' => TokenType.LeftBracket,
            ']' => TokenType.RightBracket,
            ',' => TokenType.Comma,
            '.' => TokenType.Dot,
            ':' => TokenType.Colon,
            ';' => TokenType.Semicolon,
            '/' => throw ErrorAtStart(Messages.UseDivisionFunctions),
            '#' when IsDirective("define") => throw ErrorAtStart(Messages.NoMacros),
            '#' when IsDirective("include") => throw ErrorAtStart(Messages.NothingToInclude),
            _ => throw ErrorAtStart(Messages.UnexpectedCharacter(CurrentSymbol()))
        };
        Advance();
        Add(type);
    }

    // #define from C and C++, where there can be spaces after the #
    private bool IsDirective(string word)
    {
        var place = _position + 1;
        while (place < _source.Length && _source[place] is ' ' or '\t') place++;
        var end = place + word.Length;
        return string.CompareOrdinal(_source, place, word, 0, word.Length) == 0 && (end >= _source.Length || !IsIdentifierPart(_source[end]));
    }

    // An emoji takes two chars, so show both
    private string CurrentSymbol() =>
        char.IsSurrogatePair(Current, Next) ? _source.Substring(_position, 2) : Current.ToString();

    private static bool IsIdentifierStart(char c) => char.IsLetter(c) || c == '_';
    private static bool IsIdentifierPart(char c) => IsIdentifierStart(c) || char.IsAsciiDigit(c);

    private bool IsAtEnd => _position >= _source.Length;
    private char Current => IsAtEnd ? EndOfText : _source[_position];
    private char Next => _position + 1 < _source.Length ? _source[_position + 1] : EndOfText;
    private string CurrentText => _source[_start.._position];

    private void MarkStart()
    {
        _start = _position;
        _startLine = _line;
        _startColumn = _column;
    }

    private void Advance(int count)
    {
        for (var i = 0; i < count; i++) Advance();
    }

    private void Advance()
    {
        if (Current == '\n')
        {
            _line++;
            _column = 1;
        }
        else
        {
            _column++;
        }
        _position++;
    }

    private void Add(TokenType type) => Add(type, CurrentText);

    private void Add(TokenType type, string text)
    {
        _tokens.Add(new Token(type, text, _startLine, _startColumn) { CommentBefore = _comment, EndLine = _line, EndColumn = _column });
        _comment = null;
    }

    private LanguageException ErrorAtStart(string message) => new(message, _startLine, _startColumn);
    private LanguageException ErrorHere(string message) => new(message, _line, _column);
}
