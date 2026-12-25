using System.Globalization;
using System.Numerics;

namespace TurboMoisil.Language;

/// <summary>Turns tokens into a syntax tree. Stops at the first error.</summary>
public sealed class Parser
{
    private const int LowestPrecedence = 1;
    private const int ComparisonPrecedence = 3;

    // A higher number binds tighter. Unary operators and ** bind tighter than all of these,
    // while ?? and ? : bind looser.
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
        [TokenType.Percent] = 9
    };

    // These names are not reserved, so a variable can still be called stack
    private static readonly string[] GenericTypes = ["stack", "queue", "priorityQueue", "set", "map", "segmentTree", "fenwickTree"];

    private readonly List<Token> _tokens;
    private int _position;
    private int _loopDepth;

    private Parser(IEnumerable<Token> tokens) => _tokens = [.. tokens];

    public static ProgramNode Parse(string source) => new Parser(Lexer.Tokenize(source)).ParseProgram();

    // ---------- Functions ----------

    private ProgramNode ParseProgram()
    {
        var functions = new List<FunctionNode>();
        while (Current.Type != TokenType.EndOfFile)
        {
            if (Current.Type != TokenType.Function) throw ErrorHere(Messages.OnlyFunctionsAllowed);
            functions.Add(ParseFunction());
        }

        var main = functions.Find(function => function.Name == "main") ?? throw ErrorHere(Messages.MissingMain);
        if (main.Parameters.Count > 0 || main.ResultType is not NamedType { Name: "void" })
        {
            throw new LanguageException(Messages.InvalidMain, main.Line, main.Column);
        }
        return new ProgramNode(functions);
    }

    private FunctionNode ParseFunction()
    {
        var start = Advance();
        var name = ExpectName();
        Expect(TokenType.LeftParen, "(");
        var parameters = ParseItemsUntil(TokenType.RightParen, ")", ParseParameter);

        if (Current.Type == TokenType.LeftBrace) throw ErrorHere(Messages.MissingResultType(name.Text));
        Expect(TokenType.Colon, ":");
        var resultType = ParseResultType();

        return new FunctionNode(name.Text, parameters, resultType, ParseBlock(), start.Line, start.Column);
    }

    private ParameterNode ParseParameter()
    {
        var type = ParseType();
        return new ParameterNode(type, ExpectName().Text, type.Line, type.Column);
    }

    // ---------- Types ----------

    private TypeNode ParseResultType()
    {
        if (Current.Type != TokenType.Void) return ParseType();
        var token = Advance();
        return new NamedType(token.Text, token.Line, token.Column);
    }

    // int, int[], int?, int[][]?, stack<int>, map<string, int[]>
    private TypeNode ParseType()
    {
        if (Current.Type == TokenType.Void) throw ErrorHere(Messages.VoidIsOnlyAResult);
        if (!IsTypeName(Current.Type) && !IsGenericName(Current) && !IsTypeWord(Current)) throw ErrorHere(Messages.ExpectedType(Describe(Current)));

        var token = Advance();
        TypeNode type = IsGenericName(token)
            ? ParseGenericType(token)
            : new NamedType(token.Text, token.Line, token.Column);
        while (true)
        {
            if (Current.Type == TokenType.LeftBracket)
            {
                if (type is NamedType { Name: "bool" } or NullableType { Inner: NamedType { Name: "bool" } })
                {
                    throw new LanguageException(Messages.UseBitSet, token.Line, token.Column);
                }
                Advance();
                Expect(TokenType.RightBracket, "]");
                type = new ListType(type, token.Line, token.Column);
            }
            else if (Current.Type == TokenType.Question)
            {
                Advance();
                type = new NullableType(type, token.Line, token.Column);
            }
            else
            {
                return type;
            }
        }
    }

    private GenericType ParseGenericType(Token name)
    {
        if (Current.Type != TokenType.Less) throw ErrorHere(Messages.MissingElementType(name.Text));
        Advance();
        var arguments = new List<TypeNode> { ParseType() };
        if (name.Text == "map")
        {
            Expect(TokenType.Comma, ",");
            arguments.Add(ParseType());
        }
        ExpectClosingAngle();
        return new GenericType(name.Text, arguments, name.Line, name.Column);
    }

    // The lexer reads the end of map<string, stack<int>> as one >>, so use only half of it
    private void ExpectClosingAngle()
    {
        if (Current.Type == TokenType.GreaterGreater)
        {
            _tokens[_position] = Current with { Type = TokenType.Greater, Text = ">", Column = Current.Column + 1 };
            return;
        }
        Expect(TokenType.Greater, ">");
    }

    private static bool IsGenericName(Token token) =>
        token.Type == TokenType.Identifier && GenericTypes.Contains(token.Text);

    private static bool IsTypeWord(Token token) => token is { Type: TokenType.Identifier, Text: "trie" or "matrix" };

    private static bool IsTypeName(TokenType type) => type is
        TokenType.Int or TokenType.Rational or TokenType.Double or TokenType.Complex or
        TokenType.Expr or TokenType.Bool or TokenType.BitSet or TokenType.Graph or TokenType.Point or TokenType.String or TokenType.Symbol;

    // ---------- Statements ----------

    private BlockStmt ParseBlock()
    {
        var start = Current;
        Expect(TokenType.LeftBrace, "{");
        var statements = new List<Stmt>();
        while (Current.Type is not (TokenType.RightBrace or TokenType.EndOfFile))
        {
            statements.Add(ParseStatement());
        }
        Expect(TokenType.RightBrace, "}");
        return new BlockStmt(statements, start.Line, start.Column);
    }

    private BlockStmt ParseLoopBody()
    {
        _loopDepth++;
        var body = ParseBlock();
        _loopDepth--;
        return body;
    }

    private Stmt ParseStatement()
    {
        switch (Current.Type)
        {
            case TokenType.If: return ParseIf();
            case TokenType.While: return ParseWhile();
            case TokenType.For: return ParseFor();
            case TokenType.Switch: return ParseSwitch();
            case TokenType.Function: throw ErrorHere(Messages.NestedFunction);
        }

        var statement = Current.Type switch
        {
            TokenType.Return => ParseReturn(),
            TokenType.Break or TokenType.Continue => ParseBreakOrContinue(),
            _ => ParseSimpleStatement()
        };
        Expect(TokenType.Semicolon, ";");
        return statement;
    }

    private IfStmt ParseIf()
    {
        var start = Advance();
        var condition = ParseCondition();
        var then = ParseBlock();

        Stmt? otherwise = null;
        if (Current.Type == TokenType.Else)
        {
            Advance();
            otherwise = Current.Type == TokenType.If ? ParseIf() : ParseBlock();
        }
        return new IfStmt(condition, then, otherwise, start.Line, start.Column);
    }

    private WhileStmt ParseWhile()
    {
        var start = Advance();
        return new WhileStmt(ParseCondition(), ParseLoopBody(), start.Line, start.Column);
    }

    private Expr ParseCondition()
    {
        Expect(TokenType.LeftParen, "(");
        var condition = ParseExpression();
        Expect(TokenType.RightParen, ")");
        return condition;
    }

    private Stmt ParseFor()
    {
        var start = Advance();
        Expect(TokenType.LeftParen, "(");

        // for (x in v)
        if (Current.Type == TokenType.Identifier && Next.Type == TokenType.In)
        {
            var name = Advance().Text;
            Advance(); // in
            var source = ParseExpression();
            Expect(TokenType.RightParen, ")");
            return new ForEachStmt(name, source, ParseLoopBody(), start.Line, start.Column);
        }

        // for (var i = 0; i < n; i += 1)
        if (Current.Type == TokenType.Semicolon) throw ErrorHere(Messages.ForNeedsAllParts);
        var initializer = ParseSimpleStatement();
        Expect(TokenType.Semicolon, ";");

        if (Current.Type == TokenType.Semicolon) throw ErrorHere(Messages.ForNeedsAllParts);
        var condition = ParseExpression();
        Expect(TokenType.Semicolon, ";");

        if (Current.Type == TokenType.RightParen) throw ErrorHere(Messages.ForNeedsAllParts);
        var step = ParseSimpleStatement();
        if (step is VariableStmt) throw new LanguageException(Messages.ForStepDeclaresVariable, step.Line, step.Column);
        Expect(TokenType.RightParen, ")");

        return new ForStmt(initializer, condition, step, ParseLoopBody(), start.Line, start.Column);
    }

    private SwitchStmt ParseSwitch()
    {
        var start = Advance();
        var value = ParseCondition();
        Expect(TokenType.LeftBrace, "{");

        var cases = new List<CaseNode>();
        while (Current.Type == TokenType.Case) cases.Add(ParseCase());
        if (cases.Count == 0) throw ErrorHere(Messages.EmptySwitch);

        BlockStmt? otherwise = null;
        if (Current.Type == TokenType.Default)
        {
            Advance();
            Expect(TokenType.Arrow, "->");
            otherwise = ParseBlock();
            if (Current.Type is TokenType.Case or TokenType.Default) throw ErrorHere(Messages.DefaultMustBeLast);
        }

        Expect(TokenType.RightBrace, "}");
        return new SwitchStmt(value, cases, otherwise, start.Line, start.Column);
    }

    // case 6, 7 -> { ... }
    private CaseNode ParseCase()
    {
        var start = Advance();
        var values = ParseItemsUntil(TokenType.Arrow, "->", ParseExpression, allowEmpty: false);
        return new CaseNode(values, ParseBlock(), start.Line, start.Column);
    }

    private ReturnStmt ParseReturn()
    {
        var start = Advance();
        var value = Current.Type == TokenType.Semicolon ? null : ParseExpression();
        return new ReturnStmt(value, start.Line, start.Column);
    }

    private Stmt ParseBreakOrContinue()
    {
        if (_loopDepth == 0) throw ErrorHere(Messages.OutsideLoop(Current.Text));
        var token = Advance();
        return token.Type == TokenType.Break
            ? new BreakStmt(token.Line, token.Column)
            : new ContinueStmt(token.Line, token.Column);
    }

    // The statements that can also appear in the parts of a for loop. They do not read the semicolon.
    private Stmt ParseSimpleStatement()
    {
        if (Current.Type == TokenType.Var) return ParseVar();
        if (Current.Type == TokenType.Swap) return ParseSwap();

        // int x declares a variable, while int(x) is a conversion
        var isDeclaration = IsTypeName(Current.Type) && Next.Type != TokenType.LeftParen;
        // A statement cannot start with stack < ... or stack name in any other way
        var isGeneric = IsGenericName(Current) && Next.Type is TokenType.Less or TokenType.Identifier;

        // Nor with trie name, matrix name, trie? or trie[], while trie[0] = 1 changes a variable
        var isTypeWord = IsTypeWord(Current) && (Next.Type is TokenType.Identifier or TokenType.Question
            || (Next.Type == TokenType.LeftBracket && _tokens[_position + 2].Type == TokenType.RightBracket));
        if (isDeclaration || isGeneric || isTypeWord || Current.Type == TokenType.Void) return ParseTypedVariable();

        return ParseAssignmentOrCall();
    }

    private VariableStmt ParseVar()
    {
        var start = Advance();
        var name = ExpectName().Text;
        if (Current.Type == TokenType.Semicolon) throw ErrorHere(Messages.VarNeedsValue(name));
        Expect(TokenType.Equal, "=");
        return new VariableStmt(null, name, ParseExpression(), start.Line, start.Column);
    }

    private VariableStmt ParseTypedVariable()
    {
        var type = ParseType();
        var name = ExpectName().Text;
        if (type is NamedType { Name: "symbol" } && Current.Type == TokenType.LeftParen)
        {
            // symbol y(t) is an unknown function of t
            Advance();
            var argument = ExpectName();
            Expect(TokenType.RightParen, ")");
            return new VariableStmt(type, name, null, type.Line, type.Column) { Argument = new NameExpr(argument.Text, argument.Line, argument.Column) };
        }
        Expr? value = null;
        if (Current.Type == TokenType.Equal)
        {
            Advance();
            value = ParseExpression();
        }
        return new VariableStmt(type, name, value, type.Line, type.Column);
    }

    private SwapStmt ParseSwap()
    {
        var start = Advance();
        Expect(TokenType.LeftParen, "(");
        var left = ParseTarget();
        Expect(TokenType.Comma, ",");
        var right = ParseTarget();
        Expect(TokenType.RightParen, ")");
        return new SwapStmt(left, right, start.Line, start.Column);
    }

    private Expr ParseTarget()
    {
        var start = Current;
        return RequireTarget(ParseExpression(), start);
    }

    private static Expr RequireTarget(Expr target, Token start) =>
        target is NameExpr or IndexExpr
            ? target
            : throw new LanguageException(Messages.InvalidTarget, start.Line, start.Column);

    private Stmt ParseAssignmentOrCall()
    {
        var start = Current;
        var target = ParseExpression();

        if (Current.Type is TokenType.Equal or TokenType.PlusEqual or TokenType.MinusEqual
            or TokenType.StarEqual or TokenType.PercentEqual)
        {
            RequireTarget(target, start);
            var op = Advance();
            return new AssignStmt(target, op, ParseExpression(), start.Line, start.Column);
        }

        if (target is CallExpr) return new ExpressionStmt(target, start.Line, start.Column);

        // Not an ending we know: let the caller report the missing semicolon or parenthesis
        if (Current.Type is not (TokenType.Semicolon or TokenType.RightParen))
        {
            Expect(TokenType.Semicolon, ";");
        }
        var isDecrement = target is UnaryExpr
        {
            Operator.Type: TokenType.Minus,
            Operand: UnaryExpr { Operator.Type: TokenType.Minus }
        };
        throw new LanguageException(
            isDecrement ? Messages.UseMinusEqual : Messages.ExpressionHasNoEffect, start.Line, start.Column);
    }

    // ---------- Expressions ----------

    // a > b ? a : b
    private Expr ParseExpression()
    {
        var condition = ParseCoalesce();
        if (Current.Type != TokenType.Question) return condition;

        var question = Advance();
        var then = ParseCoalesce();
        if (Current.Type == TokenType.Question) throw ErrorHere(Messages.NestedConditional);
        Expect(TokenType.Colon, ":");
        var otherwise = ParseCoalesce();
        if (Current.Type == TokenType.Question) throw ErrorHere(Messages.NestedConditional);
        return new ConditionalExpr(condition, then, otherwise, question.Line, question.Column);
    }

    // a ?? b ?? c is a ?? (b ?? c)
    private Expr ParseCoalesce()
    {
        var left = ParseBinary(LowestPrecedence);
        if (Current.Type != TokenType.QuestionQuestion) return left;

        var op = Advance();
        return new BinaryExpr(left, op, ParseCoalesce());
    }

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

    private static IntegerExpr ParseInteger(string text, Token token) =>
        new(BigInteger.Parse(text, CultureInfo.InvariantCulture), token.Line, token.Column);

    private static DoubleExpr ParseDouble(string text, Token token)
    {
        var value = double.Parse(text, CultureInfo.InvariantCulture);
        return double.IsInfinity(value)
            ? throw new LanguageException(Messages.DoubleTooLarge(text), token.Line, token.Column)
            : new DoubleExpr(value, token.Line, token.Column);
    }

    private Expr ParsePrimary()
    {
        var token = Current;
        switch (token.Type)
        {
            case TokenType.IntegerLiteral:
                Advance();
                return ParseInteger(token.Text, token);

            case TokenType.DoubleLiteral:
                Advance();
                return ParseDouble(token.Text, token);

            case TokenType.ImaginaryLiteral:
                Advance();
                var number = token.Text[..^1]; // without i
                return new ImaginaryExpr(number.All(char.IsAsciiDigit) ? ParseInteger(number, token) : ParseDouble(number, token), token.Line, token.Column);

            case TokenType.StringLiteral:
                Advance();
                return new StringExpr(token.Text, token.Line, token.Column);

            case TokenType.True:
            case TokenType.False:
                Advance();
                return new BoolExpr(token.Type == TokenType.True, token.Line, token.Column);

            case TokenType.Null:
                Advance();
                return new NullExpr(token.Line, token.Column);

            case TokenType.Identifier:
                Advance();
                return Current.Type == TokenType.LeftParen
                    ? ParseCall(token)
                    : new NameExpr(token.Text, token.Line, token.Column);

            // Types can be used like functions: int(2.7), complex(2, 3), bitset()
            case TokenType.Int:
            case TokenType.Rational:
            case TokenType.Double:
            case TokenType.Complex:
            case TokenType.Expr:
            case TokenType.BitSet:
            case TokenType.Graph:
            case TokenType.Point:
                Advance();
                return ParseCall(token);

            case TokenType.LeftParen:
                Advance();
                var inner = ParseExpression();
                Expect(TokenType.RightParen, ")");
                return inner;

            case TokenType.LeftBracket:
                Advance();
                return new ListExpr(ParseItemsUntil(TokenType.RightBracket, "]", ParseExpression), token.Line, token.Column);

            default:
                throw ErrorHere(IncrementHint() ?? Messages.ExpectedExpression(Describe(token)));
        }
    }

    private CallExpr ParseCall(Token function)
    {
        Expect(TokenType.LeftParen, "(");
        var arguments = ParseItemsUntil(TokenType.RightParen, ")", ParseExpression);
        return new CallExpr(function.Text, arguments, function.Line, function.Column);
    }

    // Recognizes i++, ++i and i-- from the place where they stop making sense
    private string? IncrementHint()
    {
        var previous = _tokens[Math.Max(0, _position - 1)].Type;
        var beforePrevious = _tokens[Math.Max(0, _position - 2)].Type;

        if (Current.Type == TokenType.Plus && (previous == TokenType.Plus || Next.Type == TokenType.Plus))
        {
            return Messages.UsePlusEqual;
        }
        if (Current.Type is TokenType.Semicolon or TokenType.RightParen or TokenType.RightBracket
            && previous == TokenType.Minus && beforePrevious == TokenType.Minus)
        {
            return Messages.UseMinusEqual;
        }
        return null;
    }

    // ---------- Helpers ----------

    // Reads items separated by commas, then the closing token
    private List<T> ParseItemsUntil<T>(TokenType closing, string closingText, Func<T> parseItem, bool allowEmpty = true)
    {
        var items = new List<T>();
        if (!allowEmpty || Current.Type != closing)
        {
            items.Add(parseItem());
            while (Current.Type == TokenType.Comma)
            {
                Advance();
                items.Add(parseItem());
            }
        }
        Expect(closing, closingText);
        return items;
    }

    private Token Current => _tokens[_position];
    private Token Next => _tokens[Math.Min(_position + 1, _tokens.Count - 1)];

    // Callers never move past EndOfFile, which is always the last token
    private Token Advance() => _tokens[_position++];

    private void Expect(TokenType type, string text)
    {
        if (Current.Type == type)
        {
            Advance();
            return;
        }

        // Habits from other languages: if (a = b), 10 div 3, a and b
        if (type == TokenType.RightParen && Current.Type == TokenType.Equal) throw ErrorHere(Messages.UseEqualEqual);
        var hint = Current is { Type: TokenType.Identifier, Text: var word } ? Messages.HintForWord(word) : null;
        throw ErrorHere(hint ?? Messages.Expected(text, Describe(Current)));
    }

    private Token ExpectName() =>
        Current.Type == TokenType.Identifier
            ? Advance()
            : throw ErrorHere(Messages.ExpectedName(Describe(Current)));

    private static string Describe(Token token) => token.Type switch
    {
        TokenType.EndOfFile => "the end of the file",
        TokenType.StringLiteral => $"\"{token.Text}\"",
        _ => $"'{token.Text}'"
    };

    private LanguageException ErrorHere(string message) => new(message, Current.Line, Current.Column);
}
