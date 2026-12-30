using TurboMoisil.Language;

namespace TurboMoisil.Tests;

public class CollectionTests
{
    [Theory]
    [InlineData("map<string, stack<int>> m = map(); m[\"a\"] = stack(); var s = m[\"a\"]; if (s != null) { push(s, 5); } print(m);", "{\"a\": [5]}")]
    [InlineData("var stack = 5; var set = 2; print(stack < 6, set); stack += 1; print(stack);", "true 2\n6")]
    [InlineData("stack<int>? s = null; stack<int>[] v = [stack(), stack([1])]; print(s, v);", "null [[], [1]]")]
    [InlineData("set<double> s = set([1, div(1, 2)]); add(s, 3); print(s); map<double, string> m = map(); m[1] = \"x\"; print(m[1.0], m);", "{0.5, 1.0, 3.0}\nx {1.0: \"x\"}")]
    [InlineData("var s = set([point(1, 2), point(0, 5)]); print(s, contains(s, point(1, 2)));", "{(0, 5), (1, 2)} true")]
    [InlineData("map<string, bool> m = map(); m[\"b\"] = true; for (k in m) { print(k, m[k] ?? false); } for (x in set([2, 1])) { print(x); }", "b true\n1\n2")]
    [InlineData("print(contains([1, 2], 2), isEmpty([]), isEmpty(\"a\"), len(set([1, 1])), toList(stack([1, 2])), pop(stack([1, 2])), dequeue(priorityQueue([\"b\", \"a\"])));", "true true false 1 [1, 2] 2 a")]
    [InlineData("map<int, map<int, int>> m = map(); m[1] = map(); var i = m[1]; if (i != null) { i[2] = 3; } print(m, equals(m, copyOf(m)));", "{1: {2: 3}} true")]
    [InlineData("map<string, int> m = map(); m[\"a\"] = 1; m[\"b\"] = m[\"a\"] ?? 0; print(m[\"c\"] == null, m[\"z\"]);", "true null")]
    [InlineData("set<bool> s = set(); add(s, true); add(s, false); print(stack(), set(), map(), s);", "[] {} {} {false, true}")]
    [InlineData("queue<int?> q = queue([1, null]); print(q); print(dequeue(q));", "[1, null]\n1")]
    [InlineData("var b = bitset(); print(isEmpty(b)); b[3] = true; print(isEmpty(b));", "true\nfalse")]
    [InlineData("var s = stack([1, 2, 3]); var t = copyOf(s); print(pop(t), t, s);", "3 [1, 2] [1, 2, 3]")]
    public void Gives_known_results(string statements, string expected) => Assert.Equal(expected, Moi.Run(statements));

    [Theory]
    [InlineData("stack s = stack();", "Write the type of the elements, for example stack<int>")]
    [InlineData("map m = map();", "Write the types of the keys and values, for example map<string, int>")]
    [InlineData("map<int> m = map();", "Expected ',', but found '>'")]
    public void Explains_errors_in_types(string statements, string expected) =>
        Assert.Equal(expected, Assert.Throws<LanguageException>(() => Parser.Parse(Moi.InMain(statements))).Message);

    [Theory]
    [InlineData("var s = stack();", "The type of this stack is not clear, write it: stack<int> s = ...")]
    [InlineData("var m = map();", "The type of this map is not clear, write it: map<string, int> m = map()")]
    [InlineData("set<int[]> s = set();", "int[] cannot be in a set or be a key: only int, rational, double, string, bool, lukamoi and point can")]
    [InlineData("map<int?, int> m = map();", "int? cannot be in a set or be a key: only int, rational, double, string, bool, lukamoi and point can")]
    [InlineData("var s = set([[1]]);", "int[] cannot be in a set or be a key: only int, rational, double, string, bool, lukamoi and point can")]
    [InlineData("priorityQueue<bool> p = priorityQueue();", "A priority queue cannot order values of type bool: use numbers, strings, or lists of them")]
    [InlineData("priorityQueue<int?[]> p = priorityQueue();", "A priority queue cannot order values of type int?[]: use numbers, strings, or lists of them")]
    [InlineData("stack<int> s = queue();", "Expected stack<int>, but this is an empty queue")]
    [InlineData("stack<int> s = stack(); push(s, \"a\");", "Expected int, but this is string")]
    [InlineData("queue<int> s = queue(); push(s, 1);", "Expected a stack, but this is queue<int>")]
    [InlineData("map<string, int> m = map(); int x = m[\"a\"];", "This value may be null: check it with != null, or use ??")]
    [InlineData("map<string, int> m = map(); m[\"a\"] += 1;", "This value may be null: check it with != null, or use ??")]
    [InlineData("map<string, int> m = map(); m[\"a\"] = null;", "Expected int, but this is null")]
    [InlineData("map<string, int> m = map(); m[1] = 1;", "Expected string, but this is int")]
    [InlineData("map<string, int> m = map(); swap(m[\"a\"], m[\"b\"]);", "swap does not work on the values of a map, because a key may be missing")]
    [InlineData("var a = set([1]); if (a == a) { }", "Use equals() to compare lists, bitsets and other collections")]
    [InlineData("var a = set([1]); var b = a | set([\"x\"]);", "| does not work between set<int> and set<string>")]
    [InlineData("map<string, bool> m = map(); values(m);", "This would give a bool[], which does not exist: loop over the collection instead")]
    [InlineData("for (x in stack([1])) { }", "for (x in ...) needs a list, a string, a set, a map or a trie, but this is stack<int>")]
    [InlineData("len(5);", "Expected a collection, but this is int")]
    [InlineData("set<int> s = set([1.5]);", "Expected int, but this is double: write int(...) to convert it")]
    [InlineData("double x = pop(stack([\"a\"]));", "Expected double, but this is string")]
    [InlineData("var s = set([1]); s[0] = 2;", "Only lists, strings, bitsets and maps have elements, but this is set<int>")]
    [InlineData("stack<int> a = stack(); stack<double> b = a;", "Expected stack<double>, but this is stack<int>")]
    [InlineData("equals(set([1]), stack([1]));", "Expected set<int>, but this is stack<int>")]
    [InlineData("enqueue(5, 1);", "Expected a queue or priorityQueue, but this is int")]
    public void Explains_errors_before_running(string statements, string expected) =>
        Assert.Equal(expected, Assert.Throws<LanguageException>(() => Moi.Check(Moi.InMain(statements))).Message);

    [Theory]
    [InlineData("stack<int> s = stack(); pop(s);", "The stack is empty")]
    [InlineData("queue<int> s = queue(); peek(s);", "The queue is empty")]
    public void Explains_errors_at_run_time(string statements, string expected) =>
        Assert.Equal(expected, Assert.Throws<LanguageException>(() => Moi.Run(statements)).Message);

    [Fact]
    public void Functions_can_use_collections() =>
        Assert.Equal("[3]", Moi.RunProgram(
            "function sums(map<string, stack<int>> m, set<int>? s): queue<int> { return queue([len(m) + len(s ?? set([1, 2]))]); }"
            + Moi.InMain("map<string, stack<int>> m = map(); m[\"a\"] = stack(); print(sums(m, null));")));

    [Fact]
    public void Keys_are_checked_in_signatures_too() => Assert.Throws<LanguageException>(
        () => Moi.Check("function f(set<graph> s): void { }" + Moi.InMain("")));

    // Does random operations on a collection and on a simple list, which must stay the same
    [Theory]
    [InlineData("stack", "push", "pop")]
    [InlineData("queue", "enqueue", "dequeue")]
    [InlineData("priorityQueue", "enqueue", "dequeue")]
    public void Behaves_like_a_simple_list(string type, string put, string take)
    {
        var random = new Random(1906);
        var model = new List<int>();
        var code = new List<string> { $"{type}<int> c = {type}();" };
        var expected = new List<string>();
        for (var i = 0; i < 500; i++)
        {
            if (model.Count == 0 || random.Next(5) < 3)
            {
                var value = random.Next(100);
                model.Add(value);
                code.Add($"{put}(c, {value});");
                continue;
            }
            var index = type switch
            {
                "stack" => model.Count - 1,
                "queue" => 0,
                _ => model.IndexOf(model.Min())
            };
            expected.Add($"{model.Count} {model[index]}");
            code.Add($"print(len(c), {take}(c));");
            model.RemoveAt(index);
        }
        Assert.Equal(string.Join("\n", expected), Moi.Run(string.Join(" ", code)));
    }

    [Fact]
    public void Sets_follow_the_operations_on_bits()
    {
        // A number is a set of the positions of its bits
        var random = new Random(1906);
        for (var round = 0; round < 200; round++)
        {
            var (a, b) = (random.Next(256), random.Next(256));
            Assert.Equal(
                $"{Set(a | b)} {Set(a & b)} {Set(a ^ b)} {Set(a & ~b)}",
                Moi.Run($"var a = {Code(a)}; var b = {Code(b)}; print(a | b, a & b, a ^ b, a - b);"));
        }

        static IEnumerable<int> Bits(int number) => Enumerable.Range(0, 8).Where(bit => (number >> bit & 1) == 1);
        static string Set(int number) => $"{{{string.Join(", ", Bits(number))}}}";

        // Start with an element and remove it, because set([]) has no type
        static string Code(int number) => $"set({Moi.List(Bits(number).Append(9))}) - set([9])";
    }
}
