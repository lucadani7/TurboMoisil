using System.Globalization;
using System.Text;

namespace TurboMoisil.Language;

/// <summary>Draws a syntax tree as text, to see how an expression was understood.</summary>
public static class TreePrinter
{
    public static string Print(Expr root)
    {
        var output = new StringBuilder();
        output.AppendLine(Label(root));
        PrintChildren(root, "", output);
        return output.ToString();
    }

    private static void PrintChildren(Expr parent, string indent, StringBuilder output)
    {
        var children = Children(parent);
        for (var i = 0; i < children.Count; i++)
        {
            var isLast = i == children.Count - 1;
            output.AppendLine($"{indent}+-- {Label(children[i])}");
            PrintChildren(children[i], indent + (isLast ? "    " : "|   "), output);
        }
    }

    private static string Label(Expr expr) => expr switch
    {
        IntegerExpr e => e.Value.ToString(CultureInfo.InvariantCulture),
        DoubleExpr e => e.Value.ToString(CultureInfo.InvariantCulture) + " (double)",
        StringExpr e => $"\"{e.Value}\"",
        BoolExpr e => e.Value ? "true" : "false",
        ListExpr => "list",
        NameExpr e => e.Name,
        CallExpr e => $"call {e.Function}",
        IndexExpr => "index",
        UnaryExpr e => $"unary {e.Operator.Text}",
        BinaryExpr e => e.Operator.Text,
        _ => throw new ArgumentException($"Unknown expression {expr.GetType().Name}")
    };

    private static IReadOnlyList<Expr> Children(Expr expr) => expr switch
    {
        ListExpr e => e.Items,
        CallExpr e => e.Arguments,
        IndexExpr e => [e.Target, e.Index],
        UnaryExpr e => [e.Operand],
        BinaryExpr e => [e.Left, e.Right],
        _ => []
    };
}
