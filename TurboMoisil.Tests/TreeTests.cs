using TurboMoisil.Language;

namespace TurboMoisil.Tests;

public class TreeTests
{
    private const int Rounds = 50;

    private readonly Random _random = new(1906);

    [Theory]
    [InlineData("var t = minTree([5, 2, 9, 1]); print(query(t, 0, 3)); update(t, 1, 8); print(query(t, 0, 3), t);", "2\n5 [5, 8, 9, 1]")]
    [InlineData("segmentTree<double> t = sumTree([1, div(1, 2)]); increase(t, 0, 2); print(query(t, 0, 2));", "3.5")]
    [InlineData("fenwickTree<rational> t = fenwickTree([div(1, 2), 1]); print(query(t, 0, 2));", "1.5")]
    [InlineData("print(equals(minTree([1]), maxTree([1])), equals(minTree([1]), minTree([1])), len(sumTree([1, 2])));", "false true 2")]
    [InlineData("var t = fenwickTree([1, 2]); var u = copyOf(t); update(u, 0, 5); print(t, query(u, 0, 2));", "[1, 2] 7")]
    [InlineData("var t = trie([\"mare\", \"mar\", \"munte\"]); print(t, contains(t, \"ma\"), countPrefix(t, \"ma\"), wordsWithPrefix(t, \"ma\"));", "{\"mar\", \"mare\", \"munte\"} false 2 [\"mar\", \"mare\"]")]
    [InlineData("var t = trie(); print(add(t, \"a\"), add(t, \"a\"), remove(t, \"a\"), remove(t, \"a\"), isEmpty(t));", "true false true false true")]
    [InlineData("var t = trie([\"\", \"b\", \"ab\"]); for (w in t) { print(concat(\"-\", w)); }", "-\n-ab\n-b")]
    [InlineData("trie? u = null; trie[] v = [trie()]; trie w; w = v[0]; print(u, w);", "null {}")]
    [InlineData("var trie = [1]; trie[0] = 5; print(trie);", "[5]")]
    public void Gives_known_results(string statements, string expected) => Assert.Equal(expected, Moi.Run(statements));

    [Theory]
    [InlineData("minTree([\"a\"]);", "Trees work on int, rational and double, not on string")]
    [InlineData("segmentTree<string> s = minTree([\"a\"]);", "Trees work on int, rational and double, not on string")]
    [InlineData("segmentTree<int> s = fenwickTree([1]);", "Expected segmentTree<int>, but this is fenwickTree<int>")]
    [InlineData("add(trie(), 5);", "Expected string, but this is int")]
    [InlineData("trie([1]);", "Expected string, but this is int")]
    [InlineData("if (trie() == trie()) { }", "Use equals() to compare lists, bitsets and other collections")]
    [InlineData("var t = minTree([]);", "The type of this segmentTree is not clear, write it: segmentTree<int> t = ...")]
    public void Explains_errors_before_running(string statements, string expected) =>
        Assert.Equal(expected, Assert.Throws<LanguageException>(() => Moi.Check(Moi.InMain(statements))).Message);

    [Theory]
    [InlineData("query(minTree([1, 2]), 1, 1);", "The range from 1 to 1 is empty, because the end is not included")]
    [InlineData("query(minTree([1, 2]), 0, 3);", "The range from 0 to 3 does not fit in a list with 2 elements")]
    [InlineData("update(minTree([1]), 1, 5);", "Index 1 does not exist: there are 1 elements, numbered from 0")]
    [InlineData("lowestCommonAncestor(graph(2), 0, 0, 1);", "The graph is not a tree: it must be connected and have no cycles")]
    [InlineData("var g = graph(3); addEdge(g, 0, 1); addEdge(g, 0, 1); lowestCommonAncestor(g, 0, 0, 1);", "The graph is not a tree: it must be connected and have no cycles")]
    [InlineData("lowestCommonAncestor(digraph(1), 0, 0, 0);", "lowestCommonAncestor needs an undirected graph: graph(n)")]
    public void Explains_errors_at_run_time(string statements, string expected) =>
        Assert.Equal(expected, Assert.Throws<LanguageException>(() => Moi.Run(statements)).Message);

    [Theory]
    [InlineData("query(minTree([5, 2, 9, 1, 7, 3]), 1, 6);", "query: positions 1 to 1 give 2; positions 2 to 3 give 1; positions 4 to 5 give 3. Together: 1")]
    [InlineData("query(fenwickTree([5, 2, 9, 1, 7]), 1, 5);", "query: the first 5 elements are in cells [5, 4], their sum is 24\nquery: the first 1 elements are in cells [1], their sum is 5")]
    public void Shows_steps(string statements, string expected) => Assert.Equal(expected, Moi.Steps(statements));

    [Fact]
    public void Trees_answer_like_a_simple_list()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var list = Enumerable.Range(0, _random.Next(1, 20)).Select(_ => _random.Next(-20, 21)).ToArray();
            var code = new List<string>
            {
                $"var v = {Moi.List(list)}; var a = sumTree(v); var b = minTree(v); var c = maxTree(v); var d = fenwickTree(v);"
            };
            var expected = new List<string>();
            for (var i = 0; i < 30; i++)
            {
                var (index, value) = (_random.Next(list.Length), _random.Next(-20, 21));
                switch (_random.Next(3))
                {
                    case 0:
                        list[index] = value;
                        code.AddRange("abcd".Select(tree => $"update({tree}, {index}, {value});"));
                        break;
                    case 1:
                        list[index] += value;
                        code.AddRange("abcd".Select(tree => $"increase({tree}, {index}, {value});"));
                        break;
                    default:
                        var to = _random.Next(index + 1, list.Length + 1);
                        var range = list[index..to];
                        expected.Add($"{range.Sum()} {range.Min()} {range.Max()} {range.Sum()}");
                        code.Add($"print({string.Join(", ", "abcd".Select(tree => $"query({tree}, {index}, {to})"))});");
                        break;
                }
            }
            Assert.Equal(string.Join("\n", expected), Moi.Run(string.Join(" ", code)));
        }
    }

    [Fact]
    public void Trie_behaves_like_a_set_of_words()
    {
        var model = new SortedSet<string>(StringComparer.Ordinal);
        var code = new List<string> { "var t = trie();" };
        var expected = new List<string>();
        for (var i = 0; i < 1000; i++)
        {
            var word = string.Concat(Enumerable.Range(0, _random.Next(5)).Select(_ => "ab"[_random.Next(2)]));
            switch (_random.Next(3))
            {
                case 0:
                    expected.Add(model.Add(word) ? "true" : "false");
                    code.Add($"print(add(t, \"{word}\"));");
                    break;
                case 1:
                    expected.Add(model.Remove(word) ? "true" : "false");
                    code.Add($"print(remove(t, \"{word}\"));");
                    break;
                default:
                    var found = model.Where(other => other.StartsWith(word, StringComparison.Ordinal)).Select(other => $"\"{other}\"").ToList();
                    expected.Add($"{(model.Contains(word) ? "true" : "false")} {found.Count} {Moi.List(found)}");
                    code.Add($"print(contains(t, \"{word}\"), countPrefix(t, \"{word}\"), wordsWithPrefix(t, \"{word}\"));");
                    break;
            }
        }
        Assert.Equal(string.Join("\n", expected), Moi.Run(string.Join(" ", code)));
    }

    [Fact]
    public void Finds_the_lowest_common_ancestor()
    {
        for (var round = 0; round < Rounds; round++)
        {
            // The parent of each node comes before it, and node 0 is the root
            var parent = Enumerable.Range(0, 10).Select(node => node == 0 ? -1 : _random.Next(node)).ToArray();
            var tree = "var g = graph(10); " + string.Concat(Enumerable.Range(1, 9).Select(node => $"addEdge(g, {node}, {parent[node]}); "));
            var (a, b) = (_random.Next(10), _random.Next(10));
            var expected = Ancestors(a).First(node => Ancestors(b).Contains(node));
            Assert.Equal(expected.ToString(), Moi.Run($"{tree} print(lowestCommonAncestor(g, 0, {a}, {b}));"));

            List<int> Ancestors(int node) => node < 0 ? [] : [node, .. Ancestors(parent[node])];
        }
    }
}
