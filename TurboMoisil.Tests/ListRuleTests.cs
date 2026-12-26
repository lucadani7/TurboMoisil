using TurboMoisil.Language;

namespace TurboMoisil.Tests;

public class ListRuleTests
{
    [Theory]
    [InlineData("var v = [3, -1, 4]; print([x ** 2 for (x in v)], [x ** 2 for (x in v) if (x > 0)], v);", "[9, 1, 16] [9, 16] [3, -1, 4]")]
    [InlineData("int[] v = []; print([x + 1 for (x in v)], [x for (x in [1, 2]) if (x > 5)]);", "[] []")]
    [InlineData("print([x for (x in \"abc\")], [x for (x in set([2, 1, 2]))], [x for (x in trie([\"b\", \"a\"]))]);", "[\"a\", \"b\", \"c\"] [1, 2] [\"a\", \"b\"]")]
    [InlineData("map<string, int> m = map(); m[\"b\"] = 2; m[\"a\"] = 1; print([m[k] ?? 0 for (k in m)]);", "[1, 2]")]
    [InlineData("print([[a * b for (b in range(1, 4))] for (a in range(1, 3))]);", "[[1, 2, 3], [2, 4, 6]]")]
    [InlineData("double[] v = [x for (x in [1, 2])]; print(v);", "[1.0, 2.0]")]
    [InlineData("matrix a = [[p + q for (p in [1, 2])] for (q in [0, 1])]; print(determinant(a));", "-1")]
    [InlineData("int[] v = [x for (x in [1, null, 3]) if (x != null)]; print(v);", "[1, 3]")]
    [InlineData("print(3 in [x for (x in [1, 3])], [x in [1] ? \"yes\" : \"no\" for (x in [1, 2])]);", "true [\"yes\", \"no\"]")]
    // The name exists only in the rule, so it can be used again
    [InlineData("var a = [x for (x in [1])]; var b = [x for (x in [\"q\"])]; var x = 5; print(a, b, x);", "[1] [\"q\"] 5")]
    [InlineData("print([i for (i in [1, 2])], i ** 2);", "[1, 2] -1")]
    // The new list shares nothing with the old one
    [InlineData("var v = [1, 2]; var w = [x for (x in v)]; append(w, 3); print(v, w);", "[1, 2] [1, 2, 3]")]
    public void Builds_lists(string statements, string expected) => Assert.Equal(expected, Moi.Run(statements));

    [Theory]
    [InlineData("var v = [x for (x in [1])]; print(x);", "Unknown variable x")]
    [InlineData("var x = 1; print([x for (x in [2])]);", "There is already a variable named x")]
    [InlineData("print([x for (x in 5)]);", "for (x in ...) needs a list, a string, a set, a map or a trie, but this is int")]
    [InlineData("print([x > 1 for (x in [1, 2])]);", Messages.NoBoolList)]
    [InlineData("print([x for (x in [1, 2]) if (x)]);", "Expected bool, but this is int")]
    [InlineData("string[] v = [x for (x in [1, 2])];", "Expected string, but this is int")]
    [InlineData("int[] v = [x for (x in [1, null])];", "x may be null: check it with != null, or use ??")]
    [InlineData("print([x for x in [1, 2]]);", "Expected '(', but found 'x'")]
    [InlineData("print([x for (x in [1, 2]) if x > 1]);", "Expected '(', but found 'x'")]
    [InlineData("print([x * y for (x in [1]) for (y in [2])]);", Messages.OneFor)]
    [InlineData("print([x for (var x = 0; x < 3; x += 1)]);", Messages.ForInList)]
    [InlineData("print([x if (x > 1) for (x in [1, 2])]);", Messages.IfAfterFor)]
    [InlineData("print([1, x for (x in [1, 2])]);", Messages.OneValueBeforeFor)]
    [InlineData("print([x for (x in [1, 2]), 3]);", "Expected ']', but found ','")]
    [InlineData("print([intdiv(1, x) for (x in [1, 0])]);", "Division by zero")]
    public void Explains_errors(string statements, string expected) =>
        Assert.Equal(expected, Assert.Throws<LanguageException>(() => Moi.Run(statements)).Message);
}
