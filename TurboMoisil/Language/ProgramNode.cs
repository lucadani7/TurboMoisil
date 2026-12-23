namespace TurboMoisil.Language;

/// <summary>The root of the syntax tree: a whole source file.</summary>
public sealed record ProgramNode(IReadOnlyList<FunctionNode> Functions);

public sealed record FunctionNode(
    string Name, IReadOnlyList<ParameterNode> Parameters, TypeNode ResultType, BlockStmt Body, int Line, int Column);

public sealed record ParameterNode(TypeNode Type, string Name, int Line, int Column);
