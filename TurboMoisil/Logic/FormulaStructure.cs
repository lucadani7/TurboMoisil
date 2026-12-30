using TurboMoisil.Language;
using TurboMoisil.Runtime;
using static TurboMoisil.Logic.Proposition;

namespace TurboMoisil.Logic;

/// <summary>How a formula is made from smaller ones. What it means does not matter here.</summary>
public static class FormulaStructure
{
    /// <summary>The number of levels of the syntax tree: 1 for a letter.</summary>
    public static int Height(Proposition formula)
    {
        RequireStack();
        return formula switch
        {
            Not not => 1 + Height(not.Operand),
            Pair pair => 1 + Math.Max(Height(pair.Left), Height(pair.Right)),
            _ => 1
        };
    }

    /// <summary>The number of nodes of the syntax tree: the letters, the constants and the connectives, but not the parentheses.</summary>
    public static int Size(Proposition formula)
    {
        RequireStack();
        return formula switch
        {
            Not not => 1 + Size(not.Operand),
            Pair pair => 1 + Size(pair.Left) + Size(pair.Right),
            _ => 1
        };
    }

    /// <summary>The formula itself, and then the smaller ones from left to right, each only once.</summary>
    public static List<Proposition> Subformulas(Proposition formula)
    {
        var known = new HashSet<string>();
        var all = new List<Proposition>();
        Collect(formula);
        return all;

        void Collect(Proposition part)
        {
            RequireStack();
            if (!known.Add(part.ToString()!)) return;
            all.Add(part);
            if (part is Not not) Collect(not.Operand);
            else if (part is Pair pair)
            {
                Collect(pair.Left);
                Collect(pair.Right);
            }
        }
    }

    /// <summary>Each letter becomes its opposite, &amp;&amp; becomes ||, and || becomes &amp;&amp;. The result is equivalent to the negation.</summary>
    public static Proposition Complement(Proposition formula)
    {
        RequireStack();
        return formula switch
        {
            Constant constant => new Constant(!constant.Value),
            Not not => not.Operand,
            Pair { Kind: Connective.And } pair => new Pair(Connective.Or, Complement(pair.Left), Complement(pair.Right)),
            Pair { Kind: Connective.Or } pair => new Pair(Connective.And, Complement(pair.Left), Complement(pair.Right)),
            Pair => throw new RuntimeException(Messages.NoComplement),
            _ => new Not(formula)
        };
    }

    // ---------- Drawing ----------

    /// <summary>A part of the drawing. The line from above comes to the column Middle.</summary>
    private sealed record Drawing(List<string> Lines, int Width, int Middle);

    /// <summary>The syntax tree, with the root at the top.</summary>
    public static List<string> Draw(Proposition formula) => [.. DrawPart(formula).Lines.Select(line => line.TrimEnd())];

    private static Drawing DrawPart(Proposition formula)
    {
        RequireStack();
        switch (formula)
        {
            case Not not:
                var operand = DrawPart(not.Operand);
                var before = new string(' ', operand.Middle);
                return operand with { Lines = [before + "!", before + "|", .. operand.Lines] };
            case Pair pair:
                return Join(NameOf(pair.Kind), DrawPart(pair.Left), DrawPart(pair.Right));
            default:
                var name = formula.ToString()!;
                return new Drawing([name], name.Length, (name.Length - 1) / 2);
        }
    }

    //   &&
    //  /  \
    // p    q    and with _ when the sides are far from each other
    private static Drawing Join(string name, Drawing left, Drawing right)
    {
        const int minGap = 3;
        var gap = Math.Max(minGap, name.Length + 3 - (left.Width - left.Middle) - right.Middle);
        var (from, to) = (left.Middle + 1, left.Width + gap + right.Middle - 1); // the places of / and \
        var free = to - from - 1 - name.Length;
        var start = from + 1 + free / 2;

        List<string> lines =
        [
            new string(' ', from + 1) + new string('_', free / 2) + name + new string('_', free - free / 2),
            new string(' ', from) + "/" + new string(' ', to - from - 1) + "\\"
        ];
        for (var i = 0; i < Math.Max(left.Lines.Count, right.Lines.Count); i++)
        {
            var side = i < left.Lines.Count ? left.Lines[i] : "";
            lines.Add(i < right.Lines.Count ? side.PadRight(left.Width + gap) + right.Lines[i] : side);
        }
        return new Drawing(lines, left.Width + gap + right.Width, start + (name.Length - 1) / 2);
    }

    private static string NameOf(Connective kind) => kind switch
    {
        Connective.And => "&&",
        Connective.Or => "||",
        Connective.Implies => "implies",
        _ => "iff"
    };
}
