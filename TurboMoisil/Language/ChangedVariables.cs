namespace TurboMoisil.Language;

/// <summary>Finds the variables that some statements may change.</summary>
public static class ChangedVariables
{
    public static IReadOnlySet<string> In(params IEnumerable<Stmt> statements)
    {
        var names = new HashSet<string>();
        foreach (var statement in statements) Collect(statement, names);
        return names;
    }

    private static void Collect(Stmt? stmt, HashSet<string> names)
    {
        while (true)
        {
            switch (stmt)
            {
                case AssignStmt { Target: NameExpr target }:
                    names.Add(target.Name);
                    break;
                case SwapStmt s:
                    if (s.Left is NameExpr left) names.Add(left.Name);
                    if (s.Right is NameExpr right) names.Add(right.Name);
                    break;
                case BlockStmt s:
                    foreach (var statement in s.Statements) Collect(statement, names);
                    break;
                case IfStmt s:
                    Collect(s.Then, names);
                    stmt = s.Else;
                    continue;
                case SwitchStmt s:
                    foreach (var item in s.Cases) Collect(item.Body, names);
                    stmt = s.Default;
                    continue;
                case SearchStmt s:
                    Collect(s.Body, names);
                    stmt = s.Else;
                    continue;
                case WhileStmt s:
                    stmt = s.Body;
                    continue;
                case DoWhileStmt s:
                    stmt = s.Body;
                    continue;
                case ForStmt s:
                    Collect(s.Initializer, names);
                    Collect(s.Step, names);
                    stmt = s.Body;
                    continue;
                case ForEachStmt s:
                    stmt = s.Body;
                    continue;
            }

            break;
        }
    }
}
