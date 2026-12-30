using System.Globalization;
using System.Text;

namespace TurboMoisil.Language;

/// <summary>Draws a syntax tree as text, to see how a program was understood.</summary>
public static class TreePrinter
{
    private sealed record Node(string Label, params IReadOnlyList<Node> Children);

    public static string Print(ProgramNode program)
    {
        var output = new StringBuilder();
        foreach (var root in program.Constants.Select(Describe).Concat(program.Classes.Select(Describe)).Concat(program.Functions.Select(Describe)))
        {
            output.AppendLine(root.Label);
            PrintChildren(root, "", output);
            output.AppendLine();
        }
        return output.ToString();
    }

    private static void PrintChildren(Node parent, string indent, StringBuilder output)
    {
        for (var i = 0; i < parent.Children.Count; i++)
        {
            var child = parent.Children[i];
            var isLast = i == parent.Children.Count - 1;
            output.AppendLine($"{indent}+-- {child.Label}");
            PrintChildren(child, indent + (isLast ? "    " : "|   "), output);
        }
    }

    private static Node Describe(ClassNode type) => new(
        $"{(type.IsOpen ? "open" : "final")} class {type.Name}",
        [.. type.Fields.Select(Describe), .. type.Functions.Select(Describe)]);

    private static Node Describe(ParameterNode field) => field.Default is null
        ? new Node($"{field.Type} {field.Name}")
        : new Node($"{field.Type} {field.Name} =", Describe(field.Default));

    private static Node Describe(FunctionNode function)
    {
        var parameters = string.Join(", ", function.Parameters.Select(p => $"{p.Type} {p.Name}"));
        return new Node($"function {function.Name}({parameters}): {function.ResultType}", Body(function.Body));
    }

    private static Node[] Body(BlockStmt block) => [.. block.Statements.Select(Describe)];

    private static Node Describe(Stmt stmt) => stmt switch
    {
        BlockStmt s => new Node("block", Body(s)),
        VariableStmt { Argument: { } argument } s => new Node($"{s.Type} {s.Name}({argument.Name})"),
        VariableStmt { Value: null } s => new Node($"{s.Type} {s.Name}"),
        VariableStmt { IsConstant: true, Value: { } value } s => new Node($"const {s.Type} {s.Name} =", Describe(value)),
        VariableStmt { Value: { } value } s => new Node($"{s.Type?.ToString() ?? "var"} {s.Name} =", Describe(value)),
        AssignStmt s => new Node(s.Operator.Text, Describe(s.Target), Describe(s.Value)),
        SwapStmt s => new Node("swap", Describe(s.Left), Describe(s.Right)),
        ExpressionStmt s => Describe(s.Expression),
        IfStmt s => DescribeIf(s),
        SwitchStmt s => DescribeSwitch(s),
        SearchStmt { Else: { } otherwise } s =>
            new Node(s.IsAll ? "search all" : "search", new Node("do", Body(s.Body)), new Node("else", Body(otherwise))),
        SearchStmt s => new Node(s.IsAll ? "search all" : "search", new Node("do", Body(s.Body))),
        ProofStmt s => new Node("proof", [.. s.Lines.Select(Describe)]),
        SuccessStmt => new Node("success"),
        FailureStmt => new Node("failure"),
        WhileStmt s => new Node("while", Describe(s.Condition), new Node("do", Body(s.Body))),
        DoWhileStmt s => new Node("do while", new Node("do", Body(s.Body)), Describe(s.Condition)),
        ForStmt s => new Node("for", Describe(s.Initializer), Describe(s.Condition), Describe(s.Step), new Node("do", Body(s.Body))),
        ForEachStmt s => new Node($"for {s.Name} in", Describe(s.Source), new Node("do", Body(s.Body))),
        BreakStmt => new Node("break"),
        ContinueStmt => new Node("continue"),
        ReturnStmt { Value: { } value } => new Node("return", Describe(value)),
        ReturnStmt => new Node("return"),
        _ => throw new ArgumentException($"Unknown statement {stmt.GetType().Name}")
    };

    private static Node Describe(ProofLineNode line) => new(
        line.Uses.Count == 0 ? line.Rule : $"{line.Rule}({string.Join(", ", line.Uses)})",
        new Node("premises", [.. line.Premises.Select(Describe)]), Describe(line.Conclusion));

    private static Node DescribeIf(IfStmt s)
    {
        List<Node> children = [Describe(s.Condition), new Node("then", Body(s.Then))];
        if (s.Else is BlockStmt block) children.Add(new Node("else", Body(block)));
        else if (s.Else is not null) children.Add(new Node("else", Describe(s.Else)));
        return new Node("if", children);
    }

    private static Node DescribeSwitch(SwitchStmt s)
    {
        List<Node> children = [Describe(s.Value)];
        foreach (var item in s.Cases)
        {
            children.Add(new Node("case", [.. item.Values.Select(Describe), new Node("do", Body(item.Body))]));
        }
        if (s.Default is not null) children.Add(new Node("default", Body(s.Default)));
        return new Node("switch", children);
    }

    private static Node Describe(Expr expr) => expr switch
    {
        ImaginaryExpr e => new Node("* i", Describe(e.Value)),
        IntegerExpr e => new Node(e.Value.ToString(CultureInfo.InvariantCulture)),
        DoubleExpr e => new Node(e.Value.ToString(CultureInfo.InvariantCulture) + " (double)"),
        StringExpr e => new Node($"\"{e.Value}\""),
        BoolExpr e => new Node(e.Value ? "true" : "false"),
        NullExpr => new Node("null"),
        ListExpr e => new Node("list", [.. e.Items.Select(Describe)]),
        ListRuleExpr { Condition: { } condition } e =>
            new Node($"list for {e.Name} in", Describe(e.Source), new Node("if", Describe(condition)), new Node("value", Describe(e.Value))),
        ListRuleExpr e => new Node($"list for {e.Name} in", Describe(e.Source), new Node("value", Describe(e.Value))),
        NameExpr e => new Node(e.Name),
        CallExpr e => new Node($"call {e.Function}", [.. e.Arguments.Select(Describe)]),
        IndexExpr e => new Node("index", Describe(e.Target), Describe(e.Index)),
        HelpExpr e => new Node($"help {e.Function}"),
        FieldExpr e => new Node($"field {e.Name}", Describe(e.Target)),
        MethodCallExpr e => new Node($"call .{e.Function}", [Describe(e.Target), .. e.Arguments.Select(Describe)]),
        UnaryExpr e => new Node($"unary {e.Operator.Text}", Describe(e.Operand)),
        BinaryExpr e => new Node(e.Operator.Text, Describe(e.Left), Describe(e.Right)),
        ConditionalExpr e => new Node("? :", Describe(e.Condition), Describe(e.Then), Describe(e.Else)),
        _ => throw new ArgumentException($"Unknown expression {expr.GetType().Name}")
    };
}
