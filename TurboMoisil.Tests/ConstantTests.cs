using TurboMoisil.Language;

namespace TurboMoisil.Tests;

public class ConstantTests
{
    [Theory]
    [InlineData("const int M = 7;", "print(M);", "7")]
    [InlineData("const int M = 7; const int HALF = intdiv(M, 2); const double D = M;", "print(HALF, D);", "3 7.0")]
    [InlineData("const int[] P = primes(20);", "print(P, len(P), sum(P));", "[2, 3, 5, 7, 11, 13, 17, 19] 8 77")]
    [InlineData("function twice(): int { return 2 * M; } const int M = 7;", "print(twice());", "14")]
    [InlineData("const int M = 7; final class Box { int size; function isFull(): bool { return size >= M; } }", "print(Box(7).isFull(), Box(6).isFull());", "true false")]
    [InlineData("open class Box { int size; } const Box B = Box(3);", "print(B.size);", "3")]
    [InlineData("const map<string, int> M = map();", "print(len(M), M[\"a\"]);", "0 null")]
    [InlineData("const int[] V = [3, 1];", "var w = copyOf(V); sort(w); append(w, 5); print(V, w, V + [2]);", "[3, 1] [1, 3, 5] [3, 1, 2]")]
    // The name N hides the set of numbers, as a variable does
    [InlineData("const int N = 3; const int[] V = [x ** 2 for (x in range(0, N))];", "print(V);", "[0, 1, 4]")]
    [InlineData("const int M = 7;", "search { var k = choose([1, 7]); if (k != M) { failure; } print(k); }", "7")]
    public void Constants_can_be_used_everywhere(string declarations, string statements, string expected) =>
        Assert.Equal(expected, Moi.RunProgram($"{declarations} {Moi.InMain(statements)}"));

    [Theory]
    [InlineData("const int k = 5; print(k);", "5")]
    [InlineData("for (x in [1, 2]) { const int twice = 2 * x; print(twice); }", "2\n4")]
    // A constant list is a copy, so the first one can still change
    [InlineData("int[] v = [1]; const int[] w = v; append(v, 2); print(v, w);", "[1, 2] [1]")]
    public void Constants_can_be_in_functions(string statements, string expected) => Assert.Equal(expected, Moi.Run(statements));

    [Theory]
    [InlineData("const int k = 5; k = 6;", "k is a constant, so it cannot be changed")]
    [InlineData("const int k = 5; k += 6;", "k is a constant, so it cannot be changed")]
    [InlineData("const int k = 5; int n = 6; swap(n, k);", "k is a constant, so it cannot be changed")]
    [InlineData("const int[][] v = [[5]]; v[0][0] = 6;", "v is a constant, so it cannot be changed")]
    [InlineData("const int[] v = [5]; append(v, 6);", "v is a constant, so it cannot be changed")]
    [InlineData("const int[][] v = [[5, 4]]; sort(v[0]);", "v is a constant, so it cannot be changed")]
    [InlineData("const int[] v = [5]; var w = v; w[0] = 6;", "This belongs to the constant v, so it cannot be changed: use copyOf() to change a copy")]
    [InlineData("const int[] v = [5]; var w = v; clear(w);", "This belongs to the constant v, so it cannot be changed: use copyOf() to change a copy")]
    [InlineData("const int[][] v = [[5]]; for (row in v) { append(row, 1); }", "This belongs to the constant v, so it cannot be changed: use copyOf() to change a copy")]
    [InlineData("const v = 5;", "Write the type of the constant, for example const int limit = 1000;")]
    [InlineData("const var v = 5;", "Write the type of the constant, for example const int limit = 1000;")]
    [InlineData("const int[] v;", "A constant gets its value when it is declared: const int[] v = ...;")]
    [InlineData("const symbol t;", "A symbol has no value, so it cannot be a constant")]
    [InlineData("const int k = \"a\";", "Expected int, but this is string")]
    public void Explains_errors(string statements, string expected) =>
        Assert.Equal(expected, Assert.Throws<LanguageException>(() => Moi.Run(statements)).Message);

    [Theory]
    [InlineData("const int M = f(); function f(): int { return 1; }", "A constant outside functions can only use built-in functions, and f belongs to this program")]
    [InlineData("const int M = choose([1, 2]);", "choose can only be used inside search { ... }, or in a function called from it")]
    [InlineData("const int A = B; const int B = 1;", "Unknown variable B")]
    [InlineData("const int A = 1; const int A = 2;", "There is already a variable named A")]
    [InlineData("const int A = 1; function f(int A): void { }", "There is already a variable named A")]
    [InlineData("open class Box { const int SIZE = 3; }", "Constants cannot be in a class: write them outside it, and its functions can use them")]
    [InlineData("int M = 5;", "Only functions, classes and constants can appear here, put other code inside function main(): void { ... }")]
    [InlineData("const int[] V = [1]; function f(int[] v): void { v[0] = 2; }", "This belongs to the constant V, so it cannot be changed: use copyOf() to change a copy")]
    [InlineData("const Box V = Box(1); open class Box { int size; function grow(): void { size += 1; } } function f(Box b): void { b.grow(); }", "This belongs to the constant V, so it cannot be changed: use copyOf() to change a copy")]
    public void Explains_errors_outside_functions(string declarations, string expected) =>
        Assert.Equal(expected, Assert.Throws<LanguageException>(() => Moi.RunProgram($"{declarations} function main(): void {{ {(declarations.Contains("f(int[]") || declarations.Contains("f(Box") ? "f(V);" : "")} }}")).Message);

    [Theory]
    [InlineData("1_000_000", "1000000")]
    [InlineData("1_000.250_5", "1000.2505")]
    [InlineData("mod(-7, 3)", "2")]
    [InlineData("mod(7, 3)", "1")]
    [InlineData("mod(-6, 3)", "0")]
    [InlineData("mod(-(10 ** 30), 7)", "6")]
    public void Calculates(string expression, string expected) => Assert.Equal(expected, Moi.Eval(expression));

    [Theory]
    [InlineData("print(1__0);", "'1__0' is not a number, and names cannot start with a digit")]
    [InlineData("print(1_);", "'1_' is not a number, and names cannot start with a digit")]
    [InlineData("print(mod(5, 0));", "b must be positive")]
    [InlineData("print(5 mod 3);", "Write mod(a, b), whose result is never negative, or use %")]
    public void Explains_errors_in_numbers(string statements, string expected) =>
        Assert.Equal(expected, Assert.Throws<LanguageException>(() => Moi.Run(statements)).Message);

    [Theory]
    [InlineData("int[] v = [5, 2, 8, 2]; print(remove(v, 2), v); print(remove(v, 7), v);", "true [5, 8, 2]\nfalse [5, 8, 2]")]
    [InlineData("int[] v = [5, 2]; var w = v; clear(v); print(v, w); append(w, 1); print(v);", "[] []\n[1]")]
    [InlineData("var s = stack([1]); var q = queue([1]); var p = priorityQueue([1]); var a = set([1]); clear(s); clear(q); clear(p); clear(a); print(s, q, p, a);", "[] [] [] {}")]
    [InlineData("map<string, int> m = map(); m[\"a\"] = 1; clear(m); var t = trie([\"a\"]); clear(t); var b = bitset(); b[5] = true; clear(b); print(m, t, b, len(t));", "{} {} {} 0")]
    [InlineData("int[][] v = [[1], [2]]; var w = copyOf(v); w[0][0] = 9; print(v, w);", "[[1], [2]] [[9], [2]]")]
    [InlineData("int[][][] v = [[[1]]]; var w = copyOf(v); append(w[0][0], 2); print(v, w);", "[[[1]]] [[[1, 2]]]")]
    [InlineData("int[][] v = [[1], [2]]; var w = copyOfRange(v, 0, 1); w[0][0] = 9; print(v, w);", "[[1], [2]] [[9]]")]
    [InlineData("map<string, int[]> m = map(); m[\"a\"] = [1]; var n = copyOf(m); append(n[\"a\"] ?? [], 2); print(m, n);", "{\"a\": [1]} {\"a\": [1, 2]}")]
    public void Changes_and_copies_collections(string statements, string expected) => Assert.Equal(expected, Moi.Run(statements));

    [Fact]
    public void A_copy_of_an_object_shares_only_its_objects()
    {
        const string source = """
            open class Team { string name; int[] marks; Team? rival; }
            function main(): void {
                var a = Team("A", [1], Team("B", [2], null));
                var b = copyOf(a);
                append(b.marks, 3);
                var rival = b.rival;
                if (rival != null) { rival.name = "C"; }
                print(a.marks, b.marks, a.rival);
            }
            """;
        Assert.Equal("[1] [1, 3] Team(name: \"C\", marks: [2], rival: null)", Moi.RunProgram(source));
    }

    [Theory]
    [InlineData("int[] v = [1]; removeAll(v);", "removeAll(v, x) takes out all the elements equal to x. To empty the list, use clear(v)")]
    [InlineData("var t = sumTree([1]); clear(t);", "clear works for lists, stacks, queues, sets, maps, tries and bitsets, not for segmentTree<int>")]
    [InlineData("int[] v = [1]; remove(v, \"a\");", "Expected int, but this is string")]
    public void Explains_errors_in_collections(string statements, string expected) =>
        Assert.Equal(expected, Assert.Throws<LanguageException>(() => Moi.Run(statements)).Message);
}
