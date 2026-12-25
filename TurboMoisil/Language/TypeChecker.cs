namespace TurboMoisil.Language;

/// <summary>The conversions are expressions whose number must be widened, for example the 5 in double x = 5;</summary>
public sealed record CheckedProgram(ProgramNode Program, IReadOnlyDictionary<Expr, MoiType> Conversions, IReadOnlySet<Expr> Constants, IReadOnlyDictionary<Expr, string> Applications);

/// <summary>Finds type errors before the program runs. Stops at the first error.</summary>
public sealed partial class TypeChecker
{
    private sealed class Loop
    {
        public FlowState AfterBreak { get; set; } = FlowState.Unreachable;
        public FlowState AfterContinue { get; set; } = FlowState.Unreachable;
    }

    private readonly Dictionary<string, FunctionNode> _functions = [];
    private readonly Dictionary<Expr, MoiType> _conversions = new(ReferenceEqualityComparer.Instance);

    // Names like pi and i, when they are not variables
    private readonly HashSet<Expr> _constants = new(ReferenceEqualityComparer.Instance);

    // Calls like f(n + 1), where f is an unknown function of n. The value is the name n.
    private readonly Dictionary<Expr, string> _applications = new(ReferenceEqualityComparer.Instance);
    private readonly Stack<Dictionary<string, Variable>> _scopes = new();
    private readonly Stack<Loop> _loops = new();
    private FlowState _state = FlowState.Start;
    private FunctionNode _function = null!; // set before any statement is checked

    private TypeChecker() { }

    public static CheckedProgram Check(ProgramNode program)
    {
        var checker = new TypeChecker();
        checker.CheckProgram(program);
        return new CheckedProgram(program, checker._conversions, checker._constants, checker._applications);
    }

    // ---------- Functions ----------

    private void CheckProgram(ProgramNode program)
    {
        // Collect all names first, so that functions can be called before they are declared
        foreach (var function in program.Functions)
        {
            if (!_functions.TryAdd(function.Name, function))
            {
                throw Error(function.Line, function.Column, Messages.DuplicateFunction(function.Name));
            }
        }
        foreach (var function in program.Functions) CheckFunction(function);
    }

    private void CheckFunction(FunctionNode function)
    {
        _function = function;
        Resolve(function.ResultType);
        _state = FlowState.Start;
        _scopes.Push([]);
        foreach (var parameter in function.Parameters)
        {
            var variable = Declare(parameter.Name, Resolve(parameter.Type), parameter.Line, parameter.Column);
            _state = _state.Assign(variable, notNull: false);
        }
        CheckBlock(function.Body);
        _scopes.Pop();

        if (_state.IsReachable && MoiType.From(function.ResultType) != MoiType.Void)
        {
            throw Error(function.Line, function.Column, Messages.MissingReturn(function.Name, function.ResultType));
        }
    }

    // Also checks that sets, maps and priority queues contain something they can order
    private static MoiType Resolve(TypeNode node)
    {
        switch (node)
        {
            case ListType list:
                Resolve(list.Element);
                break;
            case NullableType nullable:
                Resolve(nullable.Inner);
                break;
            case GenericType generic:
                var types = generic.Arguments.Select(Resolve).ToList();
                var place = generic.Arguments[0];
                if (generic.Name is "set" or "map" && !types[0].IsKey)
                {
                    throw Error(place.Line, place.Column, Messages.InvalidKey(types[0]));
                }
                if (generic.Name is "segmentTree" or "fenwickTree" && !types[0].IsRealNumber)
                {
                    throw Error(place.Line, place.Column, Messages.TreeNeedsNumbers(types[0]));
                }
                if (generic.Name == "priorityQueue" && !types[0].HasPriority)
                {
                    throw Error(place.Line, place.Column, Messages.NoPriority(types[0]));
                }
                break;
        }
        return MoiType.From(node);
    }

    // ---------- Variables ----------

    private Variable Declare(string name, MoiType type, int line, int column, string? argument = null)
    {
        if (FindVariable(name) is not null) throw Error(line, column, Messages.DuplicateVariable(name));
        var variable = new Variable(name, type) { Argument = argument };
        _scopes.Peek().Add(name, variable);
        return variable;
    }

    private Variable? FindVariable(string name)
    {
        foreach (var scope in _scopes)
        {
            if (scope.TryGetValue(name, out var variable)) return variable;
        }
        return null;
    }

    // ---------- Statements ----------

    private void CheckBlock(BlockStmt block)
    {
        _scopes.Push([]);
        foreach (var statement in block.Statements) CheckStatement(statement);
        _scopes.Pop();
    }

    private void CheckStatement(Stmt stmt)
    {
        switch (stmt)
        {
            case BlockStmt s: CheckBlock(s); break;
            case VariableStmt s: CheckVariable(s); break;
            case AssignStmt s: CheckAssign(s); break;
            case SwapStmt s: CheckSwap(s); break;
            case ExpressionStmt s: CheckExpr(s.Expression); break;
            case IfStmt s: CheckIf(s); break;
            case SwitchStmt s: CheckSwitch(s); break;
            case WhileStmt s: CheckWhile(s); break;
            case ForStmt s: CheckFor(s); break;
            case ForEachStmt s: CheckForEach(s); break;
            case ReturnStmt s: CheckReturn(s); break;
            case BreakStmt:
                _loops.Peek().AfterBreak = _loops.Peek().AfterBreak.Join(_state);
                _state = FlowState.Unreachable;
                break;
            case ContinueStmt:
                _loops.Peek().AfterContinue = _loops.Peek().AfterContinue.Join(_state);
                _state = FlowState.Unreachable;
                break;
            default: throw new ArgumentException($"Unknown statement {stmt.GetType().Name}");
        }
    }

    private void CheckVariable(VariableStmt s)
    {
        if (s.Type is null)
        {
            var value = s.Value!; // the parser does not allow var without a value
            var type = CheckValue(value);
            if (type.HasUnknown) throw Error(value, Messages.CannotInferType(s.Name, type));
            _state = _state.Assign(Declare(s.Name, type, s.Line, s.Column), type is not OptionalType);
            return;
        }

        var declared = Resolve(s.Type);
        if (declared == MoiType.Symbol)
        {
            if (s.Value is not null) throw Error(s.Value, Messages.SymbolHasNoValue(s.Name));
            if (s.Argument is not null)
            {
                // y(t) is not a simple symbol: it cannot be the variable of a derivative or of an integral
                if (CheckExpr(s.Argument) != MoiType.Symbol) throw Error(s.Argument, Messages.NotSymbol(s.Argument.Name));
                declared = MoiType.Expr;
            }
            _state = _state.Assign(Declare(s.Name, declared, s.Line, s.Column, s.Argument?.Name), notNull: true);
            return;
        }

        // Check the value first, so that int x = x; does not find the new x
        var actual = s.Value is null ? null : Expect(s.Value, declared);
        var variable = Declare(s.Name, declared, s.Line, s.Column);
        if (actual is not null) _state = _state.Assign(variable, actual is not OptionalType);
    }

    private void CheckAssign(AssignStmt s)
    {
        var targetType = CheckTarget(s.Target);
        MoiType actual;
        if (s.Operator.Type == TokenType.Equal)
        {
            actual = Expect(s.Value, targetType);
        }
        else
        {
            // a += b means a = a + b
            var (type, text) = s.Operator.Type switch
            {
                TokenType.PlusEqual => (TokenType.Plus, "+"),
                TokenType.MinusEqual => (TokenType.Minus, "-"),
                TokenType.StarEqual => (TokenType.Star, "*"),
                TokenType.PercentEqual => (TokenType.Percent, "%"),
                _ => throw new ArgumentException($"Unknown operator {s.Operator.Text}")
            };
            actual = CheckBinary(new BinaryExpr(s.Target, s.Operator with { Type = type, Text = text }, s.Value));
            RequireConversion(actual, targetType, s.Value);
        }

        if (s.Target is NameExpr name)
        {
            _state = _state.Assign(FindVariable(name.Name)!, actual is not OptionalType);
        }
    }

    // The full type of something that can be changed, ignoring null checks
    private MoiType CheckTarget(Expr target)
    {
        if (target is NameExpr name)
        {
            var variable = FindVariable(name.Name) ?? throw Error(name, Messages.UnknownName(name.Name));
            if (variable.Type == MoiType.Symbol) throw Error(name, Messages.SymbolHasNoValue(name.Name));
            return variable.Type;
        }

        var index = (IndexExpr)target; // the parser allows nothing else
        for (var inner = index; inner is not null; inner = inner.Target as IndexExpr)
        {
            if (CheckExpr(inner.Target) == MoiType.Matrix) throw Error(index, Messages.MatrixCannotChange);
        }
        var type = CheckExpr(index);
        var container = CheckExpr(index.Target);
        if (container == MoiType.String) throw Error(index, Messages.StringsCannotChange);

        // Reading a missing key gives null, but only real values can be stored
        return container is MapType map ? map.Value : type;
    }

    private void CheckSwap(SwapStmt s)
    {
        foreach (var target in new[] { s.Left, s.Right })
        {
            if (target is IndexExpr index && CheckExpr(index.Target) is MapType) throw Error(target, Messages.CannotSwapInMap);
        }
        var left = CheckTarget(s.Left);
        var right = CheckTarget(s.Right);
        var leftNow = CheckExpr(s.Left);
        var rightNow = CheckExpr(s.Right);
        if (left != right) throw Error(s.Line, s.Column, Messages.SwapNeedsSameType(left, right));

        if (s.Left is NameExpr a) _state = _state.Assign(FindVariable(a.Name)!, rightNow is not OptionalType);
        if (s.Right is NameExpr b) _state = _state.Assign(FindVariable(b.Name)!, leftNow is not OptionalType);
    }

    private void CheckReturn(ReturnStmt s)
    {
        var resultType = MoiType.From(_function.ResultType);
        if (resultType == MoiType.Void)
        {
            if (s.Value is not null) throw Error(s.Value, Messages.VoidReturnsValue(_function.Name));
        }
        else
        {
            if (s.Value is null) throw Error(s.Line, s.Column, Messages.ReturnNeedsValue(_function.Name, resultType));
            Expect(s.Value, resultType);
        }
        _state = FlowState.Unreachable;
    }

    private void CheckIf(IfStmt s)
    {
        var (whenTrue, whenFalse) = CheckCondition(s.Condition);
        _state = whenTrue;
        CheckBlock(s.Then);
        var afterThen = _state;

        _state = whenFalse;
        if (s.Else is not null) CheckStatement(s.Else);
        _state = _state.Join(afterThen);
    }

    private void CheckSwitch(SwitchStmt s)
    {
        var type = CheckValue(s.Value);
        var before = _state;
        var after = FlowState.Unreachable;
        foreach (var item in s.Cases)
        {
            _state = before;
            foreach (var value in item.Values) RequireComparable(type, CheckValue(value), value);
            CheckBlock(item.Body);
            after = after.Join(_state);
        }

        _state = before;
        if (s.Default is not null) CheckBlock(s.Default);
        _state = _state.Join(after);
    }

    // ---------- Loops ----------

    private void CheckWhile(WhileStmt s)
    {
        _state = _state.ForgetNullChecks(ChangedVariables.In(s.Body));
        var (whenTrue, whenFalse) = CheckCondition(s.Condition);
        _state = whenTrue;
        var loop = CheckLoopBody(s.Body);
        _state = whenFalse.Join(loop.AfterBreak);
    }

    private void CheckFor(ForStmt s)
    {
        _scopes.Push([]); // the loop variable exists only in the loop
        CheckStatement(s.Initializer);
        _state = _state.ForgetNullChecks(ChangedVariables.In(s.Body, s.Step));
        var (whenTrue, whenFalse) = CheckCondition(s.Condition);

        _state = whenTrue;
        var loop = CheckLoopBody(s.Body);
        _state = _state.Join(loop.AfterContinue);
        CheckStatement(s.Step);

        _state = whenFalse.Join(loop.AfterBreak);
        _scopes.Pop();
    }

    private void CheckForEach(ForEachStmt s)
    {
        var element = CheckNotNull(s.Source) switch
        {
            ArrayType { HasUnknown: false } list => list.Element,
            CollectionType { Kind: "set", HasUnknown: false } set => set.Element,
            MapType { HasUnknown: false } map => map.Key,
            var type when type == MoiType.String || type == MoiType.Trie => MoiType.String,
            var type => throw Error(s.Source, Messages.CannotLoopOver(type))
        };

        _state = _state.ForgetNullChecks(ChangedVariables.In(s.Body));
        var before = _state;
        _scopes.Push([]);
        _state = _state.Assign(Declare(s.Name, element, s.Line, s.Column), notNull: false);
        var loop = CheckLoopBody(s.Body);
        _scopes.Pop();
        _state = before.Join(loop.AfterBreak);
    }

    private Loop CheckLoopBody(BlockStmt body)
    {
        var loop = new Loop();
        _loops.Push(loop);
        CheckBlock(body);
        _loops.Pop();
        return loop;
    }

    // ---------- Errors ----------

    private static LanguageException Error(int line, int column, string message) => new(message, line, column);
    private static LanguageException Error(Expr expr, string message) => new(message, expr.Line, expr.Column);
}
