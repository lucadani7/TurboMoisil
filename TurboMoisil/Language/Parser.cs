using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;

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
        [TokenType.In] = ComparisonPrecedence,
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
    private bool _isInClass;
    private int _loopDepth;
    private int _searchDepth;
    private int _searchAllDepth;
    private string _end = "the end of the file";

    // The names after class, found before parsing, so that a class can be used before it is declared
    private readonly HashSet<string> _classes;

    private Parser(IEnumerable<Token> tokens)
    {
        _tokens = [.. tokens];
        _classes = [.. _tokens.Zip(_tokens.Skip(1))
            .Where(pair => pair is { First.Type: TokenType.Class, Second.Type: TokenType.Identifier })
            .Select(pair => pair.Second.Text)];
    }

    public static ProgramNode Parse(string source) => new Parser(Lexer.Tokenize(source)).ParseProgram();

    // ---------- Functions and classes ----------

    private ProgramNode ParseProgram()
    {
        var constants = new List<VariableStmt>();
        var classes = new List<ClassNode>();
        var functions = new List<FunctionNode>();
        while (Current.Type != TokenType.EndOfFile)
        {
            var summary = ParseSummary();
            RefuseWordsOfCpp();
            if (Current.Type == TokenType.Const)
            {
                constants.Add(ParseConstant());
                Expect(TokenType.Semicolon, ";");
            }
            else if (Current.Type == TokenType.Function) functions.Add(ParseFunction() with { Summary = summary });
            else if (IsClassStart) classes.Add(ParseClass() with { Summary = summary });
            else throw ErrorHere(Current.Type == TokenType.Class ? Messages.OpenOrFinal : Messages.OnlyDeclarationsAllowed);
        }

        var main = functions.Find(function => function.Name == "main") ?? throw ErrorHere(Messages.MissingMain);
        if (main.Parameters.Count > 0 || main.ResultType is not NamedType { Name: "void" })
        {
            throw new LanguageException(Messages.InvalidMain, main.Line, main.Column);
        }
        return new ProgramNode(constants, classes, functions);
    }

    // They are not reserved, so a variable can still be called inline
    private void RefuseWordsOfCpp()
    {
        if (Current is not { Type: TokenType.Identifier, Text: "inline" or "constexpr" }) return;
        if (Next.Type is not (TokenType.Function or TokenType.Void or TokenType.Const or TokenType.Identifier) && !IsTypeName(Next.Type)) return;
        if (IsClassName(Current)) return;
        throw ErrorHere(Current.Text == "inline" ? Messages.NoInline : Messages.UseConst);
    }

    // It is only for the function or the class right after it
    private string? ParseSummary()
    {
        if (Current.Type != TokenType.Summary) return null;
        var token = Current;
        Advance();
        if (Current.Type != TokenType.Function && !IsClassStart && Current.Type != TokenType.Class) throw new LanguageException(Messages.SummaryPlace, token.Line, token.Column);
        return token.Text == "" ? null : token.Text;
    }

    // Like main, they cannot be in a class. They also cannot be declared again.
    private static bool IsOnlyOutsideClasses(Token token) => token is { Type: TokenType.Identifier, Text: "help" or "readDocs" };

    // open and final are not reserved, so a variable can still be called open
    private bool IsClassStart => Current is { Type: TokenType.Identifier, Text: "open" or "final" } && Next.Type == TokenType.Class;

    // open class Student { string name; int mark; }
    private ClassNode ParseClass()
    {
        var start = Advance();
        Advance(); // class
        if (IsGenericName(Current) || IsTypeWord(Current) || IsTypeName(Current.Type)) throw ErrorHere(Messages.ReservedClassName(Current.Text));
        var name = ExpectName();
        Expect(TokenType.LeftBrace, "{");

        _isInClass = true;
        var fields = new List<ParameterNode>();
        var functions = new List<FunctionNode>();
        while (Current.Type != TokenType.RightBrace)
        {
            var summary = ParseSummary();
            RefuseWordsOfCpp();
            if (Current.Type == TokenType.Function)
            {
                if (Next is { Type: TokenType.Identifier, Text: "main" }) throw ErrorHere(Messages.MainOutsideClass);
                if (Next.Type == TokenType.Identifier && Next.Text == name.Text) throw ErrorHere(Messages.NoConstructor(name.Text));
                if (IsOnlyOutsideClasses(Next)) throw ErrorHere(Messages.OutsideClass(Next.Text));
                functions.Add(ParseFunction() with { Summary = summary });
            }
            else
            {
                fields.Add(ParseField(name.Text));
            }
        }
        Advance();
        _isInClass = false;
        return new ClassNode(name.Text, start.Text == "open", fields, functions, name.Line, name.Column);
    }

    private ParameterNode ParseField(string type)
    {
        if (Current is { Type: TokenType.Identifier } start && start.Text == type && Next.Type == TokenType.LeftParen) throw ErrorHere(Messages.NoConstructor(type));
        if (IsClassStart || Current.Type == TokenType.Class) throw ErrorHere(Messages.NestedClass);
        if (Current.Type == TokenType.Const) throw ErrorHere(Messages.ConstantInClass);
        if (!IsType(Current) && Current.Type != TokenType.Void) throw ErrorHere(Messages.OnlyMembersAllowed(Describe(Current)));
        var field = ParseParameter();
        if (Current.Type == TokenType.Equal)
        {
            Advance();
            field = field with { Default = ParseExpression() };
        }
        Expect(TokenType.Semicolon, ";");
        return field;
    }

    private FunctionNode ParseFunction()
    {
        var start = Advance();
        if (IsOnlyOutsideClasses(Current)) throw ErrorHere(Messages.BelongsToLanguage(Current.Text));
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
        if (!IsType(Current)) throw ErrorHere(Messages.ExpectedType(Describe(Current)));

        var token = Advance();
        TypeNode type = IsGenericName(token)
            ? ParseGenericType(token)
            : IsClassName(token) ? new ClassTypeNode(token.Text, token.Line, token.Column)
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
                if (Current.Type != TokenType.RightBracket) throw ErrorHere(Messages.SizeOfList); // int[5] v;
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

    private bool IsType(Token token) => IsTypeName(token.Type) || IsGenericName(token) || IsTypeWord(token) || IsClassName(token);

    private bool IsClassName(Token token) => token.Type == TokenType.Identifier && _classes.Contains(token.Text);

    private static bool IsTypeWord(Token token) => token is { Type: TokenType.Identifier, Text: "trie" or "matrix" or "date" or "distribution" or "lukamoi" or "formula" };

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
        if (IsClassStart) throw ErrorHere(Messages.NestedClass);
        if (Current.Type == TokenType.Summary) throw ErrorHere(Messages.SummaryPlace);
        RefuseWordsOfCpp();
        if (IsSearchStart) return ParseSearch();
        if (Current is { Type: TokenType.Identifier, Text: "proof" } && Next.Type == TokenType.LeftBrace) return ParseProof();
        switch (Current.Type)
        {
            case TokenType.If: return ParseIf();
            case TokenType.While: return ParseWhile();
            case TokenType.For: return ParseFor();
            case TokenType.Identifier when Current.Text == "foreach" && Next.Type == TokenType.LeftParen: throw ErrorHere(Messages.NoForeach);
            case TokenType.Switch: return ParseSwitch();
            case TokenType.Function: throw ErrorHere(Messages.NestedFunction);
            case TokenType.Class: throw ErrorHere(Messages.NestedClass);
        }

        var statement = Current.Type switch
        {
            TokenType.Do => ParseDoWhile(),
            TokenType.Const => ParseConstant(),
            TokenType.Return => ParseReturn(),
            TokenType.Break or TokenType.Continue => ParseBreakOrContinue(),
            TokenType.Identifier when Next.Type == TokenType.Semicolon && Current.Text is "success" or "failure" => ParseSuccessOrFailure(),
            _ => ParseSimpleStatement()
        };
        Expect(TokenType.Semicolon, ";");
        return statement;
    }

    // search, all, success and failure are not reserved, so a variable can still be called success
    private bool IsSearchStart => Current is { Type: TokenType.Identifier, Text: "search" }
        && (Next.Type == TokenType.LeftBrace || (Next is { Type: TokenType.Identifier, Text: "all" } && _tokens[_position + 2].Type == TokenType.LeftBrace));

    // search { ... } else { ... }, or search all { ... } else { ... }
    private SearchStmt ParseSearch()
    {
        var start = Advance();
        var isAll = Current.Type != TokenType.LeftBrace;
        if (isAll) Advance();

        // break and continue cannot leave the search
        var loopDepth = _loopDepth;
        _loopDepth = 0;
        _searchDepth++;
        if (isAll) _searchAllDepth++;
        var body = ParseBlock();
        if (isAll) _searchAllDepth--;
        _searchDepth--;
        _loopDepth = loopDepth;

        BlockStmt? otherwise = null;
        if (Current.Type == TokenType.Else)
        {
            Advance();
            otherwise = ParseBlock();
        }
        return new SearchStmt(isAll, body, otherwise, start.Line, start.Column);
    }

    // proof and by are not reserved either
    private ProofStmt ParseProof()
    {
        var start = Advance();
        Expect(TokenType.LeftBrace, "{");
        var lines = new List<ProofLineNode>();
        while (Current.Type is not (TokenType.RightBrace or TokenType.EndOfFile))
        {
            lines.Add(ParseProofLine());
            Expect(TokenType.Semicolon, ";");
        }
        Expect(TokenType.RightBrace, "}");
        return new ProofStmt(lines, start.Line, start.Column);
    }

    /// <summary>A line of a proof from a text, or null if there is nothing in it. The ; at the end may be missing.</summary>
    public static ProofLineNode? ParseProofLine(string text)
    {
        var parser = new Parser(Lexer.Tokenize(text)) { _end = "the end of the line" };
        if (parser.Current.Type == TokenType.EndOfFile) return null;

        var line = parser.ParseProofLine();
        if (parser.Current.Type == TokenType.Semicolon) parser.Advance();
        return parser.Current.Type == TokenType.EndOfFile ? line : throw parser.WrongProofLine();
    }

    // [p, implies(p, q)] |- q by impliesE(2, 1)
    private ProofLineNode ParseProofLine()
    {
        if (Current.Type != TokenType.LeftBracket) throw WrongProofLine();
        Advance();
        var premises = ParseItemsUntil(TokenType.RightBracket, "]", ParseExpression);

        // |- is two tokens, because x |-1 is an operation between two numbers
        if (Current.Type != TokenType.Pipe || Next.Type != TokenType.Minus) throw WrongProofLine();
        Advance();
        Advance();
        var conclusion = ParseExpression();

        if (Current is not { Type: TokenType.Identifier, Text: "by" }) throw WrongProofLine();
        Advance();
        var rule = Current.Type == TokenType.Identifier ? Advance() : throw WrongProofLine();
        List<int> uses = [];
        if (Current.Type == TokenType.LeftParen)
        {
            Advance();
            uses = ParseItemsUntil(TokenType.RightParen, ")", ParseLineNumber);
        }
        return new ProofLineNode(premises, conclusion, rule.Text, uses, rule.Line, rule.Column);
    }

    // A number that is too large is of a line that does not exist
    private int ParseLineNumber()
    {
        if (Current.Type != TokenType.IntegerLiteral) throw WrongProofLine();
        var token = Advance();
        return (int)BigInteger.Min(ParseInteger(token.Text, token).Value, int.MaxValue);
    }

    private LanguageException WrongProofLine() => ErrorHere(Messages.WrongProofLine(Describe(Current)));

    private Stmt ParseSuccessOrFailure()
    {
        if (Current.Text == "success" && _searchDepth == 0) throw ErrorHere(Messages.SuccessOutsideSearch);
        var token = Advance();
        return token.Text == "success" ? new SuccessStmt(token.Line, token.Column) : new FailureStmt(token.Line, token.Column);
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

    // do { ... } while (condition); where the semicolon is read by the caller
    private DoWhileStmt ParseDoWhile()
    {
        var start = Advance();
        var body = ParseLoopBody();
        if (Current.Type != TokenType.While) throw ErrorHere(Messages.DoNeedsWhile);
        Advance();
        return new DoWhileStmt(body, ParseCondition(), start.Line, start.Column);
    }

    private Expr ParseCondition()
    {
        Expect(TokenType.LeftParen, "(");
        var condition = ParseExpression();
        Expect(TokenType.RightParen, ")");
        return condition;
    }

    // for (int x in v) and for (int x : v), as in other languages
    private void CheckLoopVariable()
    {
        for (var i = _position; _tokens[i].Type is not (TokenType.Semicolon or TokenType.Equal or TokenType.LeftParen or TokenType.RightParen or TokenType.EndOfFile); i++)
        {
            if (_tokens[i].Type == TokenType.Identifier && _tokens[i + 1].Type is TokenType.In or TokenType.Colon)
            {
                if (i > _position || _tokens[i + 1].Type == TokenType.Colon) throw ErrorHere(Messages.LoopVariable(_tokens[i].Text));
                return;
            }
        }
    }

    private Stmt ParseFor()
    {
        var start = Advance();
        Expect(TokenType.LeftParen, "(");

        CheckLoopVariable();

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
            if (Current.Type == TokenType.Colon) throw ErrorHere(Messages.UseArrowInCase);
            Expect(TokenType.Arrow, "->");
            otherwise = ParseCaseBody();
            if (Current.Type is TokenType.Case or TokenType.Default) throw ErrorHere(Messages.DefaultMustBeLast);
        }

        Expect(TokenType.RightBrace, "}");
        return new SwitchStmt(value, cases, otherwise, start.Line, start.Column);
    }

    // case 6, 7 -> { ... }, or case 6, 7 -> print("weekend");
    private CaseNode ParseCase()
    {
        var start = Advance();
        var values = ParseItemsUntil(TokenType.Arrow, "->", ParseCaseValue, allowEmpty: false);
        return new CaseNode(values, ParseCaseBody(), start.Line, start.Column);
    }

    private Expr ParseCaseValue()
    {
        var value = ParseExpression();
        return Current.Type == TokenType.Colon ? throw ErrorHere(Messages.UseArrowInCase) : value;
    }

    // One statement does not need braces: case 5 -> fives += 1;
    private BlockStmt ParseCaseBody()
    {
        if (Current.Type == TokenType.LeftBrace) return ParseBlock();

        var start = Current;
        var statement = ParseStatement();
        if (statement is VariableStmt) throw new LanguageException(Messages.DeclarationInCase, start.Line, start.Column);
        if (Current.Type is not (TokenType.Case or TokenType.Default or TokenType.RightBrace)) throw ErrorHere(Messages.CaseNeedsBraces);
        return new BlockStmt([statement], start.Line, start.Column);
    }

    private ReturnStmt ParseReturn()
    {
        if (_searchAllDepth > 0) throw ErrorHere(Messages.ReturnInSearchAll);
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

        // Nor with Student name, trie name, matrix name, trie? or trie[], while trie[0] = 1 changes a variable
        var isTypeWord = (IsTypeWord(Current) || IsClassName(Current)) && (Next.Type is TokenType.Identifier or TokenType.Question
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

    // const int limit = 1000; where the semicolon is read by the caller
    private VariableStmt ParseConstant()
    {
        Advance();
        if (Current.Type == TokenType.Var || Next.Type == TokenType.Equal) throw ErrorHere(Messages.ConstantNeedsType);
        if (Current.Type == TokenType.Symbol) throw ErrorHere(Messages.SymbolIsNoConstant);
        var constant = ParseTypedVariable();
        return constant.Value is null
            ? throw new LanguageException(Messages.ConstantNeedsValue(constant.Type!.ToString()!, constant.Name), constant.Line, constant.Column)
            : constant with { IsConstant = true };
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
        if (Current.Type == TokenType.LeftBracket) throw ErrorHere(Messages.SizeOfList); // int v[5];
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
        target is NameExpr or IndexExpr or FieldExpr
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

        if (target is CallExpr or MethodCallExpr or HelpExpr) return new ExpressionStmt(target, start.Line, start.Column);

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
        // Everything that can be inside something else passes through here
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack()) throw ErrorHere(Messages.ExpressionTooDeep);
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

    // Indexing, fields and calls can repeat: m[0][1], students[0].name, account.owner().name
    private Expr ParsePostfix()
    {
        var target = ParsePrimary();
        while (true)
        {
            if (Current.Type == TokenType.LeftBracket)
            {
                var bracket = Advance();
                var index = ParseExpression();
                Expect(TokenType.RightBracket, "]");
                target = new IndexExpr(target, index, bracket.Line, bracket.Column);
            }
            else if (Current.Type == TokenType.Dot)
            {
                if (target is NameExpr { Name: "this" }) throw ErrorHere(Messages.NoThis);
                Advance();
                target = ParseMember(target);
            }
            else
            {
                return target;
            }
        }
    }

    private Expr ParseMember(Expr target)
    {
        var name = ExpectName();
        if (Current.Type != TokenType.LeftParen) return new FieldExpr(target, name.Text, name.Line, name.Column);
        var call = ParseCall(name);
        return new MethodCallExpr(target, call.Function, call.Arguments, call.Line, call.Column);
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
                if (token.Text == "new" && IsType(Next) && _tokens[_position + 2].Type == TokenType.LeftBracket) throw ErrorHere(Messages.SizeOfList);
                if (token.Text == "new" && IsClassName(Next)) throw ErrorHere(Messages.NoNew(Next.Text));
                if (_isInClass && Next.Type == TokenType.LeftParen && IsOnlyOutsideClasses(token)) throw ErrorHere(Messages.OutsideClass(token.Text));
                if (token.Text == "help" && Next.Type == TokenType.LeftParen) return ParseHelp();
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
                return ParseList(token);

            default:
                throw ErrorHere(IncrementHint() ?? Messages.ExpectedExpression(Describe(token)));
        }
    }

    // help(gcd). Types like int are functions too, and any other word is explained as an unknown function.
    private HelpExpr ParseHelp()
    {
        Advance();
        Expect(TokenType.LeftParen, "(");
        var name = Current;
        var isWord = name.Type is not (TokenType.StringLiteral or TokenType.EndOfFile) && (char.IsLetter(name.Text[0]) || name.Text[0] == '_');
        if (!isWord || Next.Type != TokenType.RightParen) throw ErrorHere(Messages.HelpNeedsName);
        Advance();
        Advance(); // )
        return new HelpExpr(name.Text, name.Line, name.Column);
    }

    // [1, 2, 3] or [x ** 2 for (x in v) if (x > 0)]
    private Expr ParseList(Token start)
    {
        var items = new List<Expr>();
        if (Current.Type != TokenType.RightBracket)
        {
            items.Add(ParseExpression());
            while (Current.Type == TokenType.Comma)
            {
                Advance();
                items.Add(ParseExpression());
            }
        }
        if (Current.Type == TokenType.If) throw ErrorHere(Messages.IfAfterFor);
        if (Current.Type == TokenType.For && items.Count > 0)
        {
            return items.Count == 1 ? ParseListRule(items[0], start) : throw ErrorHere(Messages.OneValueBeforeFor);
        }
        Expect(TokenType.RightBracket, "]");
        return new ListExpr(items, start.Line, start.Column);
    }

    private ListRuleExpr ParseListRule(Expr value, Token start)
    {
        Advance(); // for
        Expect(TokenType.LeftParen, "(");
        CheckLoopVariable();
        if (Current.Type != TokenType.Identifier || Next.Type != TokenType.In) throw ErrorHere(Messages.ForInList);
        var name = Advance().Text;
        Advance(); // in
        var source = ParseExpression();
        Expect(TokenType.RightParen, ")");

        Expr? condition = null;
        if (Current.Type == TokenType.If)
        {
            Advance();
            condition = ParseCondition();
        }
        if (Current.Type == TokenType.For) throw ErrorHere(Messages.OneFor);
        Expect(TokenType.RightBracket, "]");
        return new ListRuleExpr(value, name, source, condition, start.Line, start.Column);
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

        // Habits from other languages: 7 // 2, if (a = b), 10 div 3, a and b
        if (Current.CommentBefore is { } comment && LooksLikeDivision(comment.Text))
        {
            throw new LanguageException(Messages.CommentInsteadOfDivision, comment.Line, comment.Column);
        }
        if (type == TokenType.RightParen && Current.Type == TokenType.Equal) throw ErrorHere(Messages.UseEqualEqual);
        var hint = Current is { Type: TokenType.Identifier, Text: var word } ? Messages.HintForWord(word) : null;
        if (hint is null && _position > 0 && type is TokenType.Semicolon or TokenType.RightParen or TokenType.LeftBrace)
        {
            // What was found on the next line is correct: the sign was forgotten before it
            var last = _tokens[_position - 1];
            if (last.EndLine < Current.Line) throw new LanguageException(Messages.MissingAtEnd(text), last.EndLine, last.EndColumn);
        }
        throw ErrorHere(hint ?? Messages.Expected(text, Describe(Current)));
    }

    // In print(7 // 2); the comment is " 2);", which starts like a value and ends like a line of code
    private static bool LooksLikeDivision(string comment)
    {
        var text = comment.Trim();
        if (text.Length < 2) return false;
        var startsLikeValue = char.IsLetterOrDigit(text[0]) || text[0] is '(' or '-' or '_';
        return startsLikeValue && text[^1] is (';' or ')' or '{' or ',' or ']');
    }

    private Token ExpectName() =>
        Current.Type == TokenType.Identifier
            ? Advance()
            : throw ErrorHere(Messages.ExpectedName(Describe(Current)));

    private string Describe(Token token) => token.Type switch
    {
        TokenType.EndOfFile => _end,
        TokenType.StringLiteral => $"\"{token.Text}\"",
        _ => $"'{token.Text}'"
    };

    private LanguageException ErrorHere(string message) => new(message, Current.Line, Current.Column);
}
