using System.Globalization;
using TurboMoisil.Logic;

namespace TurboMoisil.Language;

/// <summary>The own members are names and calls that belong to the object whose function runs. The conversions are expressions whose number must be widened, for example the 5 in double x = 5; The integers are the expressions of type int, and the integer names are what declares a variable of this type. The three-valued ones are ! && || with a lukamoi, and the formulas are the same operators with symbols.</summary>
public sealed record CheckedProgram(ProgramNode Program, IReadOnlyDictionary<Expr, MoiType> Conversions, IReadOnlySet<Expr> Constants, IReadOnlyDictionary<Expr, string> Applications, IReadOnlySet<Expr> OwnMembers, IReadOnlySet<Expr> Integers, IReadOnlySet<object> IntegerNames, IReadOnlySet<Expr> ThreeValued, IReadOnlySet<Expr> Formulas, bool ReadsTexts);

/// <summary>Finds type errors before the program runs. Stops at the first error.</summary>
public sealed partial class TypeChecker
{
    private sealed class Loop
    {
        public FlowState AfterBreak { get; set; } = FlowState.Unreachable;
        public FlowState AfterContinue { get; set; } = FlowState.Unreachable;
    }

    private readonly Dictionary<string, FunctionNode> _functions = [];
    private readonly Dictionary<string, ClassNode> _classes = [];
    private readonly Dictionary<Expr, MoiType> _conversions = new(ReferenceEqualityComparer.Instance);

    // Names like pi and i, when they are not variables
    private readonly HashSet<Expr> _constants = new(ReferenceEqualityComparer.Instance);

    // Calls like f(n + 1), where f is an unknown function of n. The value is the name n.
    private readonly Dictionary<Expr, string> _applications = new(ReferenceEqualityComparer.Instance);

    // In a function of a class, its fields and its other functions, used without an object in front
    private bool _readsTexts; // besides numbers
    private readonly HashSet<Expr> _ownMembers = new(ReferenceEqualityComparer.Instance);
    private readonly HashSet<Expr> _integers = new(ReferenceEqualityComparer.Instance);
    private readonly HashSet<object> _integerNames = new(ReferenceEqualityComparer.Instance); // statements, rules of lists and parameters
    private readonly HashSet<Expr> _threeValued = new(ReferenceEqualityComparer.Instance);
    private readonly HashSet<Expr> _formulas = new(ReferenceEqualityComparer.Instance);
    private readonly Stack<Dictionary<string, Variable>> _scopes = new();
    private readonly Stack<Loop> _loops = new();

    // For each search around the current statement, what is known after its success statements
    private readonly Stack<FlowState> _successes = new();
    private FlowState _state = FlowState.Start;
    private FunctionNode _function = null!; // set before any statement is checked
    private ClassNode? _class; // the class of that function, or null outside classes
    private bool _isInField; // in the value of a field
    private bool _isOutsideFunctions; // in the value of a constant that the whole program sees

    private TypeChecker() { }

    public static CheckedProgram Check(ProgramNode program)
    {
        var checker = new TypeChecker();
        checker.CheckProgram(program);
        if (checker._problems.Find(problem => !problem.IsWarning) is { } first) throw Error(first.Line, first.Column, first.Message);
        return new CheckedProgram(program, checker._conversions, checker._constants, checker._applications, checker._ownMembers, checker._integers, checker._integerNames, checker._threeValued, checker._formulas, checker._readsTexts);
    }

    // ---------- Functions and classes ----------

    private void CheckProgram(ProgramNode program)
    {
        // Collect all names first, so that functions and classes can be used before they are declared
        foreach (var type in program.Classes)
        {
            if (!_classes.TryAdd(type.Name, type)) throw Error(type.Line, type.Column, Messages.DuplicateClass(type.Name));
        }
        foreach (var function in program.Functions)
        {
            if (_classes.ContainsKey(function.Name)) throw Error(function.Line, function.Column, Messages.DuplicateClass(function.Name));
            if (!_functions.TryAdd(function.Name, function))
            {
                throw Error(function.Line, function.Column, Messages.DuplicateFunction(function.Name));
            }
            if (IsBuiltin(function.Name)) Warn(function.Line, function.Column, Messages.AlsoBuiltIn(function.Name));
        }

        _scopes.Push([]);
        _isOutsideFunctions = true;
        CheckStatements(program.Constants);
        _isOutsideFunctions = false;
        foreach (var type in program.Classes) Attempt(() => CheckClass(type));
        _class = null;
        foreach (var function in program.Functions) Attempt(() => CheckFunction(function));
        CloseScope();
    }

    private void CheckClass(ClassNode type)
    {
        var names = new HashSet<string>();
        foreach (var (name, line, column) in type.Fields.Select(field => (field.Name, field.Line, field.Column))
                     .Concat(type.Functions.Select(function => (function.Name, function.Line, function.Column))))
        {
            if (!names.Add(name)) throw Error(line, column, Messages.DuplicateMember(type.Name, name));
        }

        CheckDefaults(type);
        _scopes.Push([]);
        foreach (var field in type.Fields)
        {
            var fieldType = Resolve(field.Type);
            if (fieldType is ClassType needed && Needs(needed.Name, type.Name, [])) throw Error(field.Line, field.Column, Messages.NeverCreated(type.Name, field.Name));
            Declare(field.Name, fieldType, field.Line, field.Column, isField: true);
        }
        if (type.Check is null) WarnNotSpecial("check", Messages.CheckIsNotSpecial);
        if (type.Text is null) WarnNotSpecial("toString", Messages.ToStringIsNotSpecial);
        _class = type;
        foreach (var function in type.Functions) Attempt(() => CheckFunction(function));
        _class = null;
        _scopes.Pop();

        void WarnNotSpecial(string name, string message)
        {
            if (type.Functions.FirstOrDefault(function => function.Name == name) is { } similar) Warn(similar.Line, similar.Column, message);
        }
    }

    // The values of the fields are checked before the fields exist, because they cannot use each other
    private void CheckDefaults(ClassNode type)
    {
        _state = FlowState.Start;
        foreach (var constant in _scopes.SelectMany(scope => scope.Values)) _state = _state.Assign(constant, notNull: false);
        _isInField = true;
        var hasDefault = false;
        foreach (var field in type.Fields)
        {
            if (field.Default is not null)
            {
                hasDefault = true;
                Attempt(() =>
                {
                    var fieldType = Resolve(field.Type);
                    if (fieldType == MoiType.Symbol) throw Error(field.Default, Messages.SymbolHasNoValue(field.Name));
                    Expect(field.Default, fieldType);
                });
            }
            else if (hasDefault)
            {
                Report(Error(field.Line, field.Column, Messages.DefaultsComeLast(field.Name)));
            }
        }
        _isInField = false;
    }

    // Whether an object of one class can only be created after an object of the other
    private bool Needs(string name, string other, HashSet<string> visited) =>
        name == other || visited.Add(name) && _classes[name].Fields.Any(field => field.Type is ClassTypeNode type && Needs(type.Name, other, visited));

    private void CheckFunction(FunctionNode function)
    {
        _function = function;
        var errorsBefore = _errorCount;
        Resolve(function.ResultType);
        _state = FlowState.Start;
        foreach (var known in _scopes.SelectMany(scope => scope.Values)) _state = _state.Assign(known, notNull: false); // constants and fields
        _scopes.Push([]);
        foreach (var parameter in function.Parameters)
        {
            var variable = Declare(parameter.Name, Resolve(parameter.Type), parameter.Line, parameter.Column);
            if (variable.Type == MoiType.Int) _integerNames.Add(parameter);
            _state = _state.Assign(variable, notNull: false);
        }
        CheckBlock(function.Body);
        _scopes.Pop();

        if (_state.IsReachable && _errorCount == errorsBefore && MoiType.From(function.ResultType) != MoiType.Void)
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

    private Variable Declare(string name, MoiType type, int line, int column, string? argument = null, bool isField = false, bool isConstant = false, bool warnIfUnused = false)
    {
        if (_classes.ContainsKey(name)) throw Error(line, column, Messages.DuplicateClass(name));
        if (FindVariable(name) is not null) throw Error(line, column, Messages.DuplicateVariable(name));
        var variable = new Variable(name, type) { Argument = argument, IsField = isField, IsConstant = isConstant, Line = warnIfUnused ? line : 0, Column = column };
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
        CheckStatements(block.Statements);
        CloseScope();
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
            case DoWhileStmt s: CheckDoWhile(s); break;
            case ForStmt s: CheckFor(s); break;
            case ForEachStmt s: CheckForEach(s); break;
            case SearchStmt s: CheckSearch(s); break;
            case ProofStmt s: CheckProof(s); break;
            case SuccessStmt:
                _successes.Push(_successes.Pop().Join(_state));
                _state = FlowState.Unreachable;
                break;
            case FailureStmt:
                RequireSearch(stmt.Line, stmt.Column, Messages.FailureOutsideSearch);
                _state = FlowState.Unreachable;
                break;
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
            _state = _state.Assign(Declare(s.Name, type, s.Line, s.Column, warnIfUnused: true), type is not OptionalType);
            if (type == MoiType.Int) _integerNames.Add(s);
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
            _state = _state.Assign(Declare(s.Name, declared, s.Line, s.Column, s.Argument?.Name, warnIfUnused: true), notNull: true);
            return;
        }

        // Check the value first, so that int x = x; does not find the new x
        var actual = s.Value is null ? null : Expect(s.Value, declared);
        var variable = Declare(s.Name, declared, s.Line, s.Column, isConstant: s.IsConstant, warnIfUnused: true);
        if (actual is not null) _state = _state.Assign(variable, actual is not OptionalType);
        if (declared == MoiType.Int) _integerNames.Add(s);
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
        RequireChangeable(target);
        if (target is NameExpr name)
        {
            var variable = FindVariable(name.Name) ?? throw Error(name, Messages.UnknownName(name.Name));
            if (variable.IsBroken) throw new ConsequenceException();
            if (variable.Type == MoiType.Symbol) throw Error(name, Messages.SymbolHasNoValue(name.Name));
            if (variable.IsField) _ownMembers.Add(name);
            return variable.Type;
        }

        if (target is FieldExpr field)
        {
            var type = CheckField(field);
            return type == MoiType.Symbol ? throw Error(field, Messages.SymbolHasNoValue(field.Name)) : type;
        }

        var index = (IndexExpr)target; // the parser allows nothing else
        for (var inner = index; inner is not null; inner = inner.Target as IndexExpr)
        {
            if (CheckExpr(inner.Target) == MoiType.Matrix) throw Error(index, Messages.MatrixCannotChange);
        }
        var element = CheckExpr(index);
        var container = CheckExpr(index.Target);
        if (container == MoiType.String) throw Error(index, Messages.StringsCannotChange);

        // Reading a missing key gives null, but only real values can be stored
        return container is MapType map ? map.Value : element;
    }

    // Finds the changes of a constant that can be seen in the source. The others are found when the program runs.
    private void RequireChangeable(Expr target)
    {
        while (target is IndexExpr or FieldExpr) target = target is IndexExpr index ? index.Target : ((FieldExpr)target).Target;
        if (target is NameExpr name && FindVariable(name.Name) is { IsConstant: true }) throw Error(name, Messages.ConstantCannotChange(name.Name));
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
        CheckRepeatedCases(s);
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

    private void CheckRepeatedCases(SwitchStmt s)
    {
        var known = new Dictionary<string, (CaseNode Case, Expr Value)>();
        foreach (var item in s.Cases)
        {
            foreach (var value in item.Values)
            {
                if (WrittenValue(value) is not { } text || known.TryAdd(text, (item, value))) continue;
                var (firstCase, first) = known[text];
                var message = ReferenceEquals(firstCase, item) ? Messages.TwiceInCase(text) : Messages.SecondCase(text, first.Line);
                Report(new LanguageException(message, value.Line, value.Column) { Earlier = (first.Line, first.Column) });
            }
        }
    }

    // The same text for equal values, as 2 and 2.0, or null if the value is known only when the program runs
    private static string? WrittenValue(Expr value) => value switch
    {
        IntegerExpr e => e.Value.ToString(),
        DoubleExpr e => e.Value.ToString(CultureInfo.InvariantCulture),
        StringExpr e => $"\"{e.Value.Replace("\\", "\\\\").Replace("\n", "\\n")}\"",
        BoolExpr e => e.Value ? "true" : "false",
        NullExpr => "null",
        NameExpr e => e.Name,
        UnaryExpr { Operator.Type: TokenType.Minus, Operand: IntegerExpr or DoubleExpr } e => WrittenValue(e.Operand) is "0" ? "0" : $"-{WrittenValue(e.Operand)}",
        _ => null
    };

    // All the wrong lines are reported, each at its rule
    private void CheckProof(ProofStmt s)
    {
        if (s.Lines.Count == 0) throw new LanguageException(Messages.EmptyProof, s.Line, s.Column);

        var lines = new List<NaturalDeduction.Line>();
        foreach (var node in s.Lines)
        {
            Attempt(() =>
            {
                foreach (var formula in node.Premises.Append(node.Conclusion)) Expect(formula, MoiType.Formula);
                lines.Add(ProofReader.ToLine(node, name => FindVariable(name)?.Type == MoiType.Symbol));
            });
        }
        if (lines.Count < s.Lines.Count) return; // the other lines would have wrong numbers

        for (var i = 0; i < lines.Count; i++)
        {
            if (NaturalDeduction.MistakeAt(lines, i) is { } message) Report(new LanguageException(message, s.Lines[i].Line, s.Lines[i].Column));
        }
    }

    private void CheckSearch(SearchStmt s)
    {
        // The next solutions start with what the previous ones have changed
        if (s.IsAll) _state = _state.ForgetNullChecks(ChangedVariables.In(s.Body));
        var before = _state;
        _successes.Push(FlowState.Unreachable);
        CheckBlock(s.Body);
        var after = _successes.Pop().Join(_state);

        // Without a solution, everything is as before
        _state = before;
        if (s.Else is not null) CheckBlock(s.Else);
        _state = _state.Join(after);
    }

    // Other functions may be called from a search, but nothing calls main
    private void RequireSearch(int line, int column, string message)
    {
        if (_isOutsideFunctions || _isInField || _class is null && _function.Name == "main" && _successes.Count == 0) throw Error(line, column, message);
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

    private void CheckDoWhile(DoWhileStmt s)
    {
        _state = _state.ForgetNullChecks(ChangedVariables.In(s.Body));
        var loop = new Loop();
        _loops.Push(loop);
        _scopes.Push([]); // the test can use the variables of the body
        CheckStatements(s.Body.Statements);
        _loops.Pop();

        // The test is reached from the end of the body, or by continue
        _state = _state.Join(loop.AfterContinue);
        var (_, whenFalse) = CheckCondition(s.Condition);
        CloseScope();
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
        var element = CheckLoopSource(s.Source);
        _state = _state.ForgetNullChecks(ChangedVariables.In(s.Body));
        var before = _state;
        _scopes.Push([]);
        _state = _state.Assign(Declare(s.Name, element, s.Line, s.Column), notNull: false);
        if (element == MoiType.Int) _integerNames.Add(s);
        var loop = CheckLoopBody(s.Body);
        _scopes.Pop();
        _state = before.Join(loop.AfterBreak);
    }

    // Returns the type of the values that a loop takes from a collection
    private MoiType CheckLoopSource(Expr source) => CheckNotNull(source) switch
    {
        ArrayType { HasUnknown: false } list => list.Element,
        CollectionType { Kind: "set", HasUnknown: false } set => set.Element,
        MapType { HasUnknown: false } map => map.Key,
        var type when type == MoiType.String || type == MoiType.Trie => MoiType.String,
        var type => throw Error(source, Messages.CannotLoopOver(type))
    };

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
