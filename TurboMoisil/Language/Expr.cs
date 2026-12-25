using System.Numerics;

namespace TurboMoisil.Language;

/// <summary>A node in the syntax tree that produces a value.</summary>
public abstract record Expr(int Line, int Column);

// Literals
public sealed record IntegerExpr(BigInteger Value, int Line, int Column) : Expr(Line, Column);
public sealed record DoubleExpr(double Value, int Line, int Column) : Expr(Line, Column);
/// <summary>2i or 0.5i. The value is the number in front of i.</summary>
public sealed record ImaginaryExpr(Expr Value, int Line, int Column) : Expr(Line, Column);
public sealed record StringExpr(string Value, int Line, int Column) : Expr(Line, Column);
public sealed record BoolExpr(bool Value, int Line, int Column) : Expr(Line, Column);
public sealed record NullExpr(int Line, int Column) : Expr(Line, Column);
public sealed record ListExpr(IReadOnlyList<Expr> Items, int Line, int Column) : Expr(Line, Column);

// Names, calls and indexing: x, gcd(a, b), v[0]
public sealed record NameExpr(string Name, int Line, int Column) : Expr(Line, Column);
public sealed record CallExpr(string Function, IReadOnlyList<Expr> Arguments, int Line, int Column) : Expr(Line, Column);
public sealed record IndexExpr(Expr Target, Expr Index, int Line, int Column) : Expr(Line, Column);

// Operators: -x, a + b, a > b ? a : b
public sealed record UnaryExpr(Token Operator, Expr Operand) : Expr(Operator.Line, Operator.Column);
public sealed record BinaryExpr(Expr Left, Token Operator, Expr Right) : Expr(Operator.Line, Operator.Column);
public sealed record ConditionalExpr(Expr Condition, Expr Then, Expr Else, int Line, int Column) : Expr(Line, Column);
