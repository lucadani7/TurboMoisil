namespace TurboMoisil.Language;

/// <summary>The root of the syntax tree: a whole source file.</summary>
public sealed record ProgramNode(IReadOnlyList<VariableStmt> Constants, IReadOnlyList<ClassNode> Classes, IReadOnlyList<FunctionNode> Functions);

public sealed record FunctionNode(
    string Name, IReadOnlyList<ParameterNode> Parameters, TypeNode ResultType, BlockStmt Body, int Line, int Column);

public sealed record ParameterNode(TypeNode Type, string Name, int Line, int Column);

/// <summary>The fields of an open class can be used from everywhere, and those of a final class only by its functions.</summary>
public sealed record ClassNode(
    string Name, bool IsOpen, IReadOnlyList<ParameterNode> Fields, IReadOnlyList<FunctionNode> Functions, int Line, int Column);
