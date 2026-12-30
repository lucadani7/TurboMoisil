namespace TurboMoisil.Language;

public sealed partial class TypeChecker
{
    // ---------- Requirements ----------

    // Checks that a value fits the expected type, and returns its own type
    private MoiType Expect(Expr expr, MoiType expected)
    {
        // The rows of a matrix can mix numbers and symbols: [[m, 1], [0, 2]]
        var actual = CheckValue(expr, expected.WithoutNull == MoiType.Matrix ? MatrixRows : expected);
        RequireConversion(actual, expected, expr);
        Widen(expr, actual, expected);
        return actual;
    }

    // Remembers that a number must change its type when the program runs
    private void Widen(Expr expr, MoiType actual, MoiType expected)
    {
        var (from, to) = (actual.WithoutNull, expected.WithoutNull);
        if (from != to && (from.IsNumber && (to.IsNumber || to == MoiType.Expr) || from is ArrayType && to == MoiType.Matrix || to == MoiType.Lukamoi || to == MoiType.Formula)) _conversions[expr] = to;
    }

    private void RequireConversion(MoiType actual, MoiType expected, Expr expr)
    {
        if (actual.ConvertsTo(expected)) return;
        if (actual is OptionalType && actual != MoiType.Null && actual.WithoutNull.ConvertsTo(expected))
        {
            throw Error(expr, MayBeNull(expr));
        }
        if (actual == MoiType.Expr && expr is NameExpr { Name: "i" } && FindVariable("i") is null) throw Error(expr, Messages.ImaginaryUnitHere(expected));
        if (actual == MoiType.Lukamoi && expected == MoiType.Bool) throw Error(expr, Messages.MayBePossible);
        if (actual == MoiType.Lukamoi && expected == MoiType.Formula) throw Error(expr, Messages.PossibleInFormula);
        if (IsFormula(actual) && expected.WithoutNull is var logic && (logic == MoiType.Bool || logic == MoiType.Lukamoi)) throw Error(expr, Messages.FormulaIsNotAnswer);
        var canConvertByHand = expected.IsRealNumber && actual.IsRealNumber || expected.IsNumber && actual == MoiType.Expr;
        throw Error(expr, canConvertByHand ? Messages.NeedsConversion(expected, actual) : Messages.WrongType(expected, actual));
    }

    // Any type except void
    private MoiType CheckValue(Expr expr, MoiType? expected = null)
    {
        var type = CheckExpr(expr, expected);
        return type == MoiType.Void ? throw Error(expr, Messages.NoValue(expr switch
        {
            MethodCallExpr call => call.Function,
            HelpExpr => "help",
            _ => ((CallExpr)expr).Function
        })) : type;
    }

    private MoiType CheckNotNull(Expr expr)
    {
        var type = CheckValue(expr);
        return type is OptionalType ? throw Error(expr, MayBeNull(expr)) : type;
    }

    private string MayBeNull(Expr expr) => expr switch
    {
        NullExpr => Messages.NothingWithNull,
        FieldExpr field => Messages.FieldMayBeNull(field.Name),
        NameExpr name when FindVariable(name.Name) is { IsField: true } => Messages.FieldMayBeNull(name.Name),
        NameExpr name => Messages.MayBeNull(name.Name),
        _ => Messages.MayBeNull("This value")
    };

    // ---------- Expressions ----------

    // Also remembers the integers
    private MoiType CheckExpr(Expr expr, MoiType? expected = null)
    {
        var type = FindType(expr, expected);
        if (type == MoiType.Int) _integers.Add(expr);
        return type;
    }

    // The expected type only helps lists, conditionals and new sets: double[] v = [1, 2];
    private MoiType FindType(Expr expr, MoiType? expected) => expr switch
    {
        ImaginaryExpr => MoiType.Expr,
        IntegerExpr => MoiType.Int,
        DoubleExpr => MoiType.Double,
        StringExpr => MoiType.String,
        BoolExpr => MoiType.Bool,
        NullExpr => MoiType.Null,
        ListExpr e => CheckList(e, expected),
        ListRuleExpr e => CheckListRule(e, expected),
        NameExpr e => CheckName(e),
        CallExpr e => CheckCall(e, expected),
        IndexExpr e => CheckIndex(e),
        HelpExpr e => CheckHelp(e),
        FieldExpr e => CheckField(e),
        MethodCallExpr e => CheckMethodCall(e),
        UnaryExpr e => CheckUnary(e),
        BinaryExpr e => CheckBinary(e),
        ConditionalExpr e => CheckConditional(e, expected),
        _ => throw new ArgumentException($"Unknown expression {expr.GetType().Name}")
    };

    private MoiType CheckList(ListExpr list, MoiType? expected)
    {
        if (expected?.WithoutNull is ArrayType { HasUnknown: false } wanted)
        {
            foreach (var item in list.Items) Expect(item, wanted.Element);
            return wanted;
        }

        var element = MoiType.Unknown;
        var types = new List<MoiType>();
        foreach (var item in list.Items)
        {
            var type = CheckValue(item);
            element = MoiType.Common(element, type) ?? throw Error(item, Messages.MixedList(element, type));
            types.Add(type);
        }
        if (element.WithoutNull == MoiType.Bool) throw Error(list, Messages.UseBitSet);
        for (var i = 0; i < types.Count; i++) Widen(list.Items[i], types[i], element);
        return new ArrayType(element);
    }

    private ArrayType CheckListRule(ListRuleExpr e, MoiType? expected)
    {
        var element = CheckLoopSource(e.Source);
        var before = _state;
        _scopes.Push([]); // the name exists only in the rule
        _state = _state.Assign(Declare(e.Name, element, e.Line, e.Column), notNull: false);
        if (element == MoiType.Int) _integerNames.Add(e);
        if (e.Condition is not null) (_state, _) = CheckCondition(e.Condition);

        var wanted = expected?.WithoutNull as ArrayType;
        if (wanted is { HasUnknown: false }) Expect(e.Value, wanted.Element);
        else wanted = new ArrayType(CheckValue(e.Value));

        _scopes.Pop();
        _state = before;
        return wanted.Element.WithoutNull == MoiType.Bool ? throw Error(e, Messages.NoBoolList) : wanted;
    }

    private MoiType CheckName(NameExpr name)
    {
        if (FindVariable(name.Name) is not { } variable)
        {
            // Constants give way to variables. In a loop with the counter i, the imaginary unit is 1i.
            // N, Z, Q, R and C are the sets of numbers.
            _constants.Add(name);
            return name.Name switch
            {
                "pi" or "e" or "i" or "infinity" => MoiType.Expr,
                Words.Possible => MoiType.Lukamoi,
                "N" or "Z" or "Q" or "R" or "C" => MoiType.NumberSet,
                "I" => throw Error(name, Messages.UseSmallI),
                _ => throw Error(name, Messages.UnknownName(name.Name))
            };
        }
        variable.IsUsed = true;
        if (variable.IsBroken) throw new ConsequenceException();
        if (variable.IsField) _ownMembers.Add(name);
        if (!_state.HasValue(variable)) throw Error(name, Messages.UsedBeforeValue(name.Name));
        return _state.IsNotNull(variable) ? variable.Type.WithoutNull : variable.Type;
    }

    private MoiType CheckIndex(IndexExpr e)
    {
        var target = CheckNotNull(e.Target);
        if (target is MapType { HasUnknown: false } map)
        {
            Expect(e.Index, map.Key);
            return map.Value.WithNull; // the key may be missing
        }
        Expect(e.Index, MoiType.Int);
        return target switch
        {
            ArrayType { HasUnknown: false } list => list.Element,
            _ when target == MoiType.String => MoiType.String,
            _ when target == MoiType.BitSet => MoiType.Bool,
            _ when target == MoiType.Matrix => new ArrayType(MoiType.Expr),
            _ => throw Error(e.Target, Messages.CannotIndex(target))
        };
    }

    private MoiType CheckCall(CallExpr call, MoiType? expected)
    {
        if (_classes.TryGetValue(call.Function, out var type))
        {
            // Student("Ana", 10), or Student("Ana") if the mark has a value in the class
            var least = type.Fields.Count(field => field.Default is null);
            if (least < type.Fields.Count && (call.Arguments.Count < least || call.Arguments.Count > type.Fields.Count))
            {
                throw Error(call, Messages.WrongFieldCount(type.Name, least, type.Fields.Count, call.Arguments.Count));
            }
            CheckArguments(call, call.Function, call.Arguments, least == type.Fields.Count ? type.Fields : [.. type.Fields.Take(call.Arguments.Count)]);
            return new ClassType(type.Name);
        }
        if (OwnFunction(call) is { } own)
        {
            _ownMembers.Add(call);
            CheckArguments(call, own.Name, call.Arguments, own.Parameters);
            return MoiType.From(own.ResultType);
        }

        // Functions of the program come first, so any built-in one can be rewritten
        if (!_functions.TryGetValue(call.Function, out var function))
        {
            if (FindVariable(call.Function) is not { Argument: { } argument }) return CheckBuiltin(call, expected);
            if (call.Arguments.Count != 1) throw Error(call, Messages.WrongArgumentCount(call.Function, 1, call.Arguments.Count));
            Expect(call.Arguments[0], MoiType.Expr);
            _applications[call] = argument;
            FindVariable(call.Function)!.IsUsed = true;
            return MoiType.Expr;
        }

        if (_isOutsideFunctions) throw Error(call, Messages.ConstantCallsFunction(call.Function));
        CheckArguments(call, call.Function, call.Arguments, function.Parameters);
        return MoiType.From(function.ResultType);
    }

    private void CheckArguments(Expr call, string name, IReadOnlyList<Expr> arguments, IReadOnlyList<ParameterNode> parameters)
    {
        if (arguments.Count != parameters.Count) throw Error(call, Messages.WrongArgumentCount(name, parameters.Count, arguments.Count));
        for (var i = 0; i < arguments.Count; i++) Expect(arguments[i], MoiType.From(parameters[i].Type));
    }

    // ---------- Classes ----------

    // Inside a class, its own functions come first. A class can have a function print() and still
    // use print(name) in it: with another number of arguments, the function from outside is meant.
    private FunctionNode? OwnFunction(CallExpr call)
    {
        var own = _class?.Functions.FirstOrDefault(function => function.Name == call.Function);
        if (own is null || own.Parameters.Count == call.Arguments.Count) return own;
        return _functions.ContainsKey(call.Function) || IsBuiltin(call.Function) ? null : own;
    }

    private MoiType CheckField(FieldExpr e)
    {
        var target = CheckNotNull(e.Target);
        return target is ClassType type
            ? FieldType(type, e.Name, e)
            : throw NotAnObject(e, e.Name, target, Messages.NoFields(target));
    }

    // Also checks that the field can be used here
    private MoiType FieldType(ClassType target, string field, Expr place)
    {
        var type = _classes[target.Name];
        if (type.Fields.FirstOrDefault(candidate => candidate.Name == field) is not { } found)
        {
            throw Error(place, type.Functions.Any(function => function.Name == field) ? Messages.FieldIsFunction(field) : Messages.NoSuchField(type.Name, field));
        }
        if (!type.IsOpen && _class != type) throw Error(place, Messages.HiddenField(type.Name, field));
        return MoiType.From(found.Type);
    }

    private MoiType CheckMethodCall(MethodCallExpr e)
    {
        var target = CheckNotNull(e.Target);
        if (target is not ClassType { Name: var name }) throw NotAnObject(e, e.Function, target, Messages.NoFunctions(target));

        var type = _classes[name];
        if (type.Functions.FirstOrDefault(function => function.Name == e.Function) is not { } found)
        {
            throw Error(e, type.Fields.Any(field => field.Name == e.Function) ? Messages.FunctionIsField(e.Function) : Messages.NoSuchFunction(name, e.Function));
        }
        if (_isOutsideFunctions) throw Error(e, Messages.ConstantCallsFunction(e.Function));
        CheckArguments(e, e.Function, e.Arguments, found.Parameters);
        return MoiType.From(found.ResultType);
    }

    private MoiType CheckHelp(HelpExpr e) =>
        IsFunction(e.Function) || _classes.ContainsKey(e.Function) ? MoiType.Void : throw UnknownFunction(e, e.Function);

    // Also asks if a similar name was meant
    private LanguageException UnknownFunction(Expr place, string name)
    {
        // A mistake in a name from this program is more likely than a function from another language
        string[] own = [.. _functions.Keys, .. _classes.Keys];
        if (OtherNames.Find(name) is { } equivalent && SimilarNames.Find(name, own).Count == 0)
        {
            return Error(place, Messages.KnownElsewhere(name, equivalent));
        }
        return Error(place, Messages.UnknownFunction(name, SimilarNames.Find(name, [.. own, .. Signatures.Select(function => function.Name)])));
    }

    // For v.name or v.name(...), where v is not an object
    private LanguageException NotAnObject(Expr place, string name, MoiType target, string otherwise)
    {
        if (target is ArrayType && OtherNames.ForLists.TryGetValue(name, out var forList)) return Error(place, Messages.NotForLists(name, forList));
        if (IsFunction(name)) return Error(place, Messages.WriteAsFunction(name));
        var isKnown = OtherNames.Find(name) is not null && (target == MoiType.String || IsCollection(target));
        return isKnown ? UnknownFunction(place, name) : Error(place, otherwise);
    }

    private bool IsFunction(string name) => _functions.ContainsKey(name) || IsBuiltin(name);

    private MoiType CheckConditional(ConditionalExpr e, MoiType? expected)
    {
        var before = _state;
        var (whenTrue, whenFalse) = CheckCondition(e.Condition);
        _state = whenTrue;
        var then = CheckValue(e.Then, expected);
        _state = whenFalse;
        var otherwise = CheckValue(e.Else, expected);
        _state = before;
        var common = MoiType.Common(then, otherwise) ?? throw Error(e, Messages.MixedConditional(then, otherwise));
        Widen(e.Then, then, common);
        Widen(e.Else, otherwise, common);
        return common;
    }

    // ---------- Operators ----------

    private MoiType CheckUnary(UnaryExpr e)
    {
        if (e.Operator.Type == TokenType.Bang) return CheckLogical(e);

        var type = CheckNotNull(e.Operand);
        return e.Operator.Type switch
        {
            TokenType.Tilde when type == MoiType.Int => type,
            TokenType.Minus when type.IsNumber => type,
            TokenType.Minus when type.IsSymbolic => MoiType.Expr,
            TokenType.Minus when type == MoiType.Matrix => type,
            _ => throw Error(e, Messages.WrongOperand(e.Operator.Text, type))
        };
    }

    private MoiType CheckBinary(BinaryExpr e)
    {
        switch (e.Operator.Type)
        {
            case TokenType.AmpersandAmpersand or TokenType.PipePipe:
                return CheckLogical(e);
            case TokenType.QuestionQuestion:
                return CheckCoalesce(e);
            case TokenType.EqualEqual or TokenType.BangEqual:
                RequireComparable(FullType(e.Left), FullType(e.Right), e);
                return MoiType.Bool;
            case TokenType.In:
                ExpectElement(e.Left, CheckNotNull(e.Right) switch
                {
                    ArrayType list => list.Element,
                    CollectionType { Kind: "set" } set => set.Element,
                    MapType map => map.Key,
                    var type when type == MoiType.String || type == MoiType.Trie => MoiType.String,
                    var type => throw Error(e.Right, Messages.CannotSearchIn(type))
                });
                return MoiType.Bool;
        }

        // A*[[1, 2], [3, 4]], where A is a matrix
        var left = IsRows(e.Left) && !IsRows(e.Right) && CheckNotNull(e.Right) == MoiType.Matrix ? RequireMatrix(e.Left) : CheckNotNull(e.Left);
        var right = left == MoiType.Matrix && IsRows(e.Right) ? RequireMatrix(e.Right) : CheckNotNull(e.Right);
        if (left == MoiType.Matrix && right is ArrayType && right.ConvertsTo(left)) right = RequireMatrix(e.Right);
        if (right == MoiType.Matrix && left is ArrayType && left.ConvertsTo(right)) left = RequireMatrix(e.Left);
        var result = left == MoiType.Matrix || right == MoiType.Matrix ? MatrixType(e.Operator.Type, left, right) : e.Operator.Type switch
        {
            TokenType.Plus => AddType(left, right, e),
            TokenType.StarStar => PowerType(left, right),
            TokenType.Less or TokenType.LessEqual or TokenType.Greater or TokenType.GreaterEqual =>
                left.IsRealNumber && right.IsRealNumber || left == right && left.IsOrdered ? MoiType.Bool : null,
            TokenType.Ampersand or TokenType.Pipe or TokenType.Caret
                when left == MoiType.BitSet && right == MoiType.BitSet => left,
            TokenType.Ampersand or TokenType.Pipe or TokenType.Caret when IsSet(left) && IsSet(right) => MoiType.Common(left, right),
            TokenType.Minus when IsSet(left) && IsSet(right) => MoiType.Common(left, right),
            TokenType.Minus or TokenType.Star => ArithmeticType(left, right),
            // % & | ^ << >>
            _ => left == MoiType.Int && right == MoiType.Int ? MoiType.Int : null
        };
        if (result is null && left == MoiType.Date && e.Operator.Type is (TokenType.Plus or TokenType.Minus))
        {
            throw Error(e, right == MoiType.Date ? Messages.UseDaysBetween : Messages.UseAddDays);
        }
        if (result is null) throw Error(e, Messages.WrongOperands(e.Operator.Text, left, right));
        if (e.Operator.Type == TokenType.Percent) RequireNotZero(e.Right);
        return result;
    }

    private static bool IsSet(MoiType type) => type is CollectionType { Kind: "set" };

    private static MoiType? AddType(MoiType left, MoiType right, BinaryExpr e)
    {
        if (left == MoiType.String && right == MoiType.String) return left;
        if (left == MoiType.String || right == MoiType.String) throw Error(e, Messages.CannotAddText(left, right));
        if (left is ArrayType && right is ArrayType) return MoiType.Common(left, right);
        if (left == MoiType.Distribution && right == MoiType.Distribution) return left;
        return ArithmeticType(left, right);
    }

    private static readonly MoiType MatrixRows = new ArrayType(new ArrayType(MoiType.Expr));

    private static bool IsRows(Expr expr) => expr is ListExpr { Items: [ListExpr, ..] };

    private MoiType RequireMatrix(Expr expr)
    {
        Expect(expr, MoiType.Matrix);
        return MoiType.Matrix;
    }

    // A + B, A - B, A*B, 2*A, A*2 and A**3
    private static MoiType? MatrixType(TokenType op, MoiType left, MoiType right)
    {
        var isGood = op switch
        {
            TokenType.Plus or TokenType.Minus => left == right,
            TokenType.Star => new[] { left, right }.All(type => type == MoiType.Matrix || type.IsNumber || type.IsSymbolic),
            TokenType.StarStar => left == MoiType.Matrix && right == MoiType.Int,
            _ => false
        };
        return isGood ? MoiType.Matrix : null;
    }

    private static MoiType? ArithmeticType(MoiType left, MoiType right)
    {
        if (left.IsNumber && right.IsNumber) return MoiType.Common(left, right);
        return (left.IsNumber || left.IsSymbolic) && (right.IsNumber || right.IsSymbolic) ? MoiType.Expr : null;
    }

    // 2 ** 3 is int, while 2 ** div(1, 2) is the exact square root, so expr
    private static MoiType? PowerType(MoiType left, MoiType right)
    {
        var result = ArithmeticType(left, right);
        if (result != MoiType.Int && result != MoiType.Rational) return result;
        return right == MoiType.Int ? left : MoiType.Expr;
    }

    // a ?? b is a or b when a is null
    private MoiType CheckCoalesce(BinaryExpr e)
    {
        var left = FullType(e.Left);
        var right = CheckValue(e.Right);
        if (left is not OptionalType) throw Error(e, Messages.NeverNull(left));
        var common = MoiType.Common(left.WithoutNull, right)
            ?? throw Error(e, Messages.MixedConditional(left.WithoutNull, right));
        Widen(e.Left, left, common);
        Widen(e.Right, right, common);
        return common;
    }

    // Comparing with null is allowed even after a null check, so use the declared type
    private MoiType FullType(Expr expr)
    {
        var type = CheckValue(expr);
        return expr is NameExpr name && FindVariable(name.Name) is { } variable ? variable.Type : type;
    }

    private static void RequireComparable(MoiType left, MoiType right, Expr position)
    {
        if (left == MoiType.Null && right is not OptionalType) throw Error(position, Messages.NeverNull(right));
        if (right == MoiType.Null && left is not OptionalType) throw Error(position, Messages.NeverNull(left));
        if (left == MoiType.Null || right == MoiType.Null) return;
        if (IsCollection(left.WithoutNull) && IsCollection(right.WithoutNull)) throw Error(position, Messages.UseEquals);
        if (left.WithoutNull is ClassType && left.WithoutNull == right.WithoutNull) throw Error(position, Messages.UseEqualsForObjects);
        if (left.WithoutNull == MoiType.Graph && right.WithoutNull == MoiType.Graph)
        {
            throw Error(position, Messages.GraphsNotComparable);
        }
        if (MoiType.Common(left, right) is null) throw Error(position, Messages.NotComparable(left, right));
    }

    private static bool IsCollection(MoiType type) => type is ArrayType or CollectionType or MapType || type == MoiType.BitSet || type == MoiType.Trie;

    private static void RequireNotZero(Expr divisor)
    {
        if (divisor is IntegerExpr { Value.IsZero: true } or DoubleExpr { Value: 0 })
        {
            throw Error(divisor, Messages.DivisionByZero);
        }
    }

    // ---------- Conditions ----------

    private MoiType CheckLogical(Expr expr)
    {
        var before = _state;
        var (_, _, type) = CheckTruth(expr);
        _state = before;
        return type;
    }

    // What is known after a condition: x != null makes x usable where it is true
    private (FlowState WhenTrue, FlowState WhenFalse) CheckCondition(Expr condition)
    {
        var (whenTrue, whenFalse, type) = CheckTruth(condition);
        return type == MoiType.Bool ? (whenTrue, whenFalse) : throw Error(condition, type == MoiType.Formula ? Messages.FormulaIsNotAnswer : Messages.MayBePossible);
    }

    private bool ComparesFormulas(Expr expr) =>
        expr is BinaryExpr { Operator.Type: TokenType.EqualEqual or TokenType.BangEqual } e && IsFormula(CheckValue(e.Left)) && IsFormula(CheckValue(e.Right));

    private static bool IsFormula(MoiType type) => type == MoiType.Formula || type == MoiType.Symbol;

    // The type is bool, lukamoi or formula. For a lukamoi, the states are for "not false" and "not true": they decide whether the right side of && and || is calculated.
    private (FlowState WhenTrue, FlowState WhenFalse, MoiType Type) CheckTruth(Expr condition)
    {
        var before = _state;
        switch (condition)
        {
            case BoolExpr { Value: true }:
                return (_state, FlowState.Unreachable, MoiType.Bool);

            case BoolExpr { Value: false }:
                return (FlowState.Unreachable, _state, MoiType.Bool);

            case UnaryExpr { Operator.Type: TokenType.Bang } not:
                var (whenTrue, whenFalse, type) = CheckTruth(not.Operand);
                return (whenFalse, whenTrue, Remember(type, type));

            case BinaryExpr { Operator.Type: TokenType.AmpersandAmpersand } and:
                var andLeft = CheckTruth(and.Left);
                _state = andLeft.WhenTrue;
                var andRight = CheckRightSide(andLeft.Type, and.Right);
                return (andRight.WhenTrue, andLeft.WhenFalse.Join(andRight.WhenFalse), Remember(andLeft.Type, andRight.Type));

            case BinaryExpr { Operator.Type: TokenType.PipePipe } or:
                var orLeft = CheckTruth(or.Left);
                _state = orLeft.WhenFalse;
                var orRight = CheckRightSide(orLeft.Type, or.Right);
                return (orLeft.WhenTrue.Join(orRight.WhenTrue), orRight.WhenFalse, Remember(orLeft.Type, orRight.Type));
        }

        var actual = CheckValue(condition);
        if (actual == MoiType.Lukamoi) return (_state, _state, actual);
        if (IsFormula(actual)) return (_state, _state, MoiType.Formula);
        RequireConversion(actual, MoiType.Bool, condition);
        if (condition is not BinaryExpr comparison || ComparedWithNull(comparison) is not { } variable) return (_state, _state, MoiType.Bool);
        return comparison.Operator.Type switch
        {
            TokenType.BangEqual => (_state.WithNotNull(variable), _state, MoiType.Bool),
            TokenType.EqualEqual => (_state, _state.WithNotNull(variable), MoiType.Bool),
            _ => (_state, _state, MoiType.Bool)
        };

        // Both sides of a formula are always calculated, so the left one cannot protect the right one from null
        (FlowState WhenTrue, FlowState WhenFalse, MoiType Type) CheckRightSide(MoiType left, Expr right)
        {
            var result = CheckTruth(right);
            if (left != MoiType.Bool || result.Type != MoiType.Formula) return result;
            _state = before;
            return CheckTruth(right);
        }

        MoiType Remember(MoiType left, MoiType right)
        {
            if (left == MoiType.Bool && right == MoiType.Bool) return left;
            if (left == MoiType.Formula || right == MoiType.Formula)
            {
                if (left == MoiType.Lukamoi || right == MoiType.Lukamoi) throw Error(condition, Messages.PossibleInFormula);
                Expr[] parts = condition is BinaryExpr both ? [both.Left, both.Right] : [((UnaryExpr)condition).Operand];
                if (Array.Find(parts, ComparesFormulas) is { } comparison) throw Error(comparison, Messages.UseIff);
                _formulas.Add(condition);
                return MoiType.Formula;
            }
            _threeValued.Add(condition);
            return MoiType.Lukamoi;
        }
    }

    private Variable? ComparedWithNull(BinaryExpr e) => (e.Left, e.Right) switch
    {
        (NameExpr name, NullExpr) => FindVariable(name.Name),
        (NullExpr, NameExpr name) => FindVariable(name.Name),
        _ => null
    };
}
