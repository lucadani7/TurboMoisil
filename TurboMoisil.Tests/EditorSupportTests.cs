using System.Text.Json;
using TurboMoisil.Language;

namespace TurboMoisil.Tests;

public class EditorSupportTests
{
    [Fact]
    public void A_correct_program_has_no_problems() =>
        Assert.Equal("[]", EditorSupport.Check(Moi.InMain("print(1);")));

    [Fact]
    public void A_problem_has_a_place_and_a_message() =>
        Assert.Equal("""[{"line":2,"column":11,"message":"Unknown function foo"}]""",
            EditorSupport.Check("function main(): void {\n    print(foo(1));\n}"));

    [Fact]
    public void Syntax_errors_are_problems_too() =>
        Assert.Contains("\"line\":1", EditorSupport.Check("function main(): void { var }"));

    [Fact]
    public void Each_function_is_listed_once_with_its_signature()
    {
        using var functions = JsonDocument.Parse(EditorSupport.Functions());
        var names = new List<string>();
        foreach (var function in functions.RootElement.EnumerateArray())
        {
            var name = function.GetProperty("name").GetString()!;
            names.Add(name);
            Assert.StartsWith(name + "(", function.GetProperty("signature").GetString());
            Assert.Equal(FunctionHelp.BuiltIn[name].Description, function.GetProperty("description").GetString());
        }
        Assert.Contains("substring", names);
        Assert.Contains("solveSystem", names);
        Assert.Equal(names.Count, names.Distinct().Count());
    }
}
