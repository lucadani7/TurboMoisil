namespace TurboMoisil.Language;

/// <summary>[p, q] |- p &amp;&amp; q by andI(1, 2); The place is that of the rule, because there the mistakes are explained.</summary>
public sealed record ProofLineNode(IReadOnlyList<Expr> Premises, Expr Conclusion, string Rule, IReadOnlyList<int> Uses, int Line, int Column);

/// <summary>proof { ... }. It is checked together with the types, so it does nothing when the program runs.</summary>
public sealed record ProofStmt(IReadOnlyList<ProofLineNode> Lines, int Line, int Column) : Stmt(Line, Column);
