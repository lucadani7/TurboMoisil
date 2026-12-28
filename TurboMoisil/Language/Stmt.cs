namespace TurboMoisil.Language;

/// <summary>A node in the syntax tree that does something.</summary>
public abstract record Stmt(int Line, int Column);

public sealed record BlockStmt(IReadOnlyList<Stmt> Statements, int Line, int Column) : Stmt(Line, Column);

// Variables: var a = 5; int b; const int c = 7; a += 1; swap(a, b);
/// <summary>The type is null when declared with var.</summary>
public sealed record VariableStmt(TypeNode? Type, string Name, Expr? Value, int Line, int Column) : Stmt(Line, Column)
{
    /// <summary>For symbol y(t) it is t, and for other declarations it is null.</summary>
    public NameExpr? Argument { get; init; }

    /// <summary>For const int a = 5; the value cannot be changed later.</summary>
    public bool IsConstant { get; init; }
}
/// <summary>The target is a name, an indexed element or a field.</summary>
public sealed record AssignStmt(Expr Target, Token Operator, Expr Value, int Line, int Column) : Stmt(Line, Column);
public sealed record SwapStmt(Expr Left, Expr Right, int Line, int Column) : Stmt(Line, Column);
public sealed record ExpressionStmt(Expr Expression, int Line, int Column) : Stmt(Line, Column);

// Choices
/// <summary>Else is a block, another if, or null.</summary>
public sealed record IfStmt(Expr Condition, BlockStmt Then, Stmt? Else, int Line, int Column) : Stmt(Line, Column);
public sealed record SwitchStmt(Expr Value, IReadOnlyList<CaseNode> Cases, BlockStmt? Default, int Line, int Column) : Stmt(Line, Column);
public sealed record CaseNode(IReadOnlyList<Expr> Values, BlockStmt Body, int Line, int Column);

// Nondeterministic algorithms
/// <summary>Looks for choices that lead to success. With all, it goes through every solution.</summary>
public sealed record SearchStmt(bool IsAll, BlockStmt Body, BlockStmt? Else, int Line, int Column) : Stmt(Line, Column);
public sealed record SuccessStmt(int Line, int Column) : Stmt(Line, Column);
public sealed record FailureStmt(int Line, int Column) : Stmt(Line, Column);

// Loops
public sealed record WhileStmt(Expr Condition, BlockStmt Body, int Line, int Column) : Stmt(Line, Column);

/// <summary>The test comes after the body, so the body runs at least once.</summary>
public sealed record DoWhileStmt(BlockStmt Body, Expr Condition, int Line, int Column) : Stmt(Line, Column);
public sealed record ForStmt(Stmt Initializer, Expr Condition, Stmt Step, BlockStmt Body, int Line, int Column) : Stmt(Line, Column);
public sealed record ForEachStmt(string Name, Expr Source, BlockStmt Body, int Line, int Column) : Stmt(Line, Column);

// Jumps
public sealed record BreakStmt(int Line, int Column) : Stmt(Line, Column);
public sealed record ContinueStmt(int Line, int Column) : Stmt(Line, Column);
public sealed record ReturnStmt(Expr? Value, int Line, int Column) : Stmt(Line, Column);
