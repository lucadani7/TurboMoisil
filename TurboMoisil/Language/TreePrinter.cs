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
        foreach (var function in program.Functions)
        {
            var root = Describe(function);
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
        VariableStmt { Value: { } value } s => new Node($"{s.Type?.ToString() ?? "var"} {s.Name} =", Describe(value)),
        AssignStmt s => new Node(s.Operator.Text, Describe(s.Target), Describe(s.Value)),
        SwapStmt s => new Node("swap", Describe(s.Left), Describe(s.Right)),
        ExpressionStmt s => Describe(s.Expression),
        IfStmt s => DescribeIf(s),
        SwitchStmt s => DescribeSwitch(s),
        WhileStmt s => new Node("while", Describe(s.Condition), new Node("do", Body(s.Body))),
        ForStmt s => new Node("for", Describe(s.Initializer), Describe(s.Condition), Describe(s.Step), new Node("do", Body(s.Body))),
        ForEachStmt s => new Node($"for {s.Name} in", Describe(s.Source), new Node("do", Body(s.Body))),
        BreakStmt => new Node("break"),
        ContinueStmt => new Node("continue"),
        ReturnStmt { Value: { } value } => new Node("return", Describe(value)),
        ReturnStmt => new Node("return"),
        _ => throw new ArgumentException($"Unknown statement {stmt.GetType().Name}")
    };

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
        NameExpr e => new Node(e.Name),
        CallExpr e => new Node($"call {e.Function}", [.. e.Arguments.Select(Describe)]),
        IndexExpr e => new Node("index", Describe(e.Target), Describe(e.Index)),
        UnaryExpr e => new Node($"unary {e.Operator.Text}", Describe(e.Operand)),
        BinaryExpr e => new Node(e.Operator.Text, Describe(e.Left), Describe(e.Right)),
        ConditionalExpr e => new Node("? :", Describe(e.Condition), Describe(e.Then), Describe(e.Else)),
        _ => throw new ArgumentException($"Unknown expression {expr.GetType().Name}")
    };
}
