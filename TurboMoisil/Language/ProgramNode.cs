namespace TurboMoisil.Language;

/// <summary>The root of the syntax tree: a whole source file.</summary>
public sealed record ProgramNode(IReadOnlyList<VariableStmt> Constants, IReadOnlyList<ClassNode> Classes, IReadOnlyList<FunctionNode> Functions);

public sealed record FunctionNode(
    string Name, IReadOnlyList<ParameterNode> Parameters, TypeNode ResultType, BlockStmt Body, int Line, int Column)
{
    /// <summary>What is written between the tags summary above it, for help. Null if there is nothing.</summary>
    public string? Summary { get; init; }
}

public sealed record ParameterNode(TypeNode Type, string Name, int Line, int Column)
{
    /// <summary>For a field like int mark = 1; the value for objects created without it, calculated again for each of them.</summary>
    public Expr? Default { get; init; }
}

/// <summary>The fields of an open class can be used from everywhere, and those of a final class only by its functions.</summary>
public sealed record ClassNode(
    string Name, bool IsOpen, IReadOnlyList<ParameterNode> Fields, IReadOnlyList<FunctionNode> Functions, int Line, int Column)
{
    /// <summary>What is written between the tags summary above it, for help. Null if there is nothing.</summary>
    public string? Summary { get; init; }

    /// <summary>check(): void runs after each object is created, so that it can refuse wrong values. Null if the class does not have it.</summary>
    public FunctionNode? Check => Functions.FirstOrDefault(function => function is { Name: "check", Parameters.Count: 0, ResultType: NamedType { Name: "void" } });

    /// <summary>toString(): string gives the text that print shows for an object. Null if the class does not have it.</summary>
    public FunctionNode? Text => Functions.FirstOrDefault(function => function is { Name: "toString", Parameters.Count: 0, ResultType: NamedType { Name: "string" } });
}
