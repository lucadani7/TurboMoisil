using TurboMoisil.Language;
using TurboMoisil.Runtime;
using TurboMoisil.SecondLook;

namespace TurboMoisil.Tests;

public class OtherValuesTests
{
    private const int StackSize = 16 * 1024 * 1024;

    private const string WrongSecond = """
        function second(int[] v): int {
            int best = v[0];
            int next = v[0];
            for (x in v) { if (x > best) { next = best; best = x; } }
            return next;
        }
        """;

    private const string SortedSecond = "function second(int[] v): int { quickSort(v); reverse(v); return v[1]; }";
    private const string Largest = "function largest(int[] v): int { int best = v[0]; for (x in v) { if (x > best) { best = x; } } return best; }";
    private const string WrongPrime = "function prime(int n): bool { for (int d = 2; d * d < n; d += 1) { if (n % d == 0) { return false; } } return n > 1; }";
    private const string WrongLargest = "function largest(int[] v): int { int best = 0; for (x in v) { if (x > best) { best = x; } } return best; }";

    private static List<string> Find(string functions, string main, double seconds = 20)
    {
        var program = TypeChecker.Check(Parser.Parse($"{functions}\nfunction main(): void {{ {main} }}"));
        var notes = new CallNotes();
        Interpreter.Run(program, _ => { }, (_, _) => { }, notes: notes);
        return OtherValues.Find(program, notes, TimeSpan.FromSeconds(seconds), StackSize);
    }

    [Theory]
    [InlineData(WrongSecond, "print(second([5, 7, 10]));", "second([5, 10, 7]) gives 5|second([10, 5, 7]) gives 10")]
    [InlineData(SortedSecond, "print(second([5, 7, 10]));", "second([5, 7, 10, 10]) gives 10|second([5]) stops with an error: Index 1 does not exist: there are 1 elements, numbered from 0")]
    [InlineData(WrongPrime, "print(prime(7));", "prime(4) gives true|prime(9) gives true|prime(25) gives true")]
    [InlineData(WrongLargest, "print(largest([3, 8, 5]));", "largest([-3, -8, -5]) gives 0")]
    [InlineData("function vowels(string s): int { int n = 0; for (c in s) { if (contains(\"aeiou\", c)) { n += 1; } } return n; }",
        "print(vowels(\"ana\"));", "vowels(\"ANA\") gives 0")]
    [InlineData("function arrange(int[] v): void { for (int i = 1; i < len(v); i += 1) { if (v[i - 1] > v[i]) { int t = v[i]; v[i] = v[i - 1]; v[i - 1] = t; } } }",
        "arrange([2, 1, 3]);", "arrange([2, 3, 1]) makes it [2, 1, 3]")]
    [InlineData("function largest(int a, int b, int c): int { if (a > b && a > c) { return a; } if (b > a && b > c) { return a; } return c; }",
        "print(largest(9, 4, 2));", "largest(4, 9, 2) gives 4|largest(2, 9, 4) gives 2")]
    public void Shows_the_values_worth_seeing(string function, string main, string expected) => Assert.Equal(expected, string.Join("|", Find(function, main)));

    // For a long list, the usual result is there too, because the list is another one
    [Fact]
    public void Shortens_long_lists() => Assert.Equal(
        "second([1, 2, 3, 4]) gives 3|second([1, 2, 4, 3]) gives 2|second([1, 4, 2, 3]) gives 1",
        string.Join("|", Find(WrongSecond, "print(second([1, 2, 3, 4, 5, 6, 7, 8, 9, 10]));")));

    [Theory]
    [InlineData(Largest, "print(largest([3, 8, 5]));")]
    [InlineData("function sumOf(int[] v): int { int s = 0; for (x in v) { s += x; } return s; }", "print(sumOf([1, 2, 3]));")]
    [InlineData("function odd(int n): bool { return n % 2 == 1; }", "print(odd(3));")]
    [InlineData("function common(int a, int b): int { while (b != 0) { int r = a % b; a = b; b = r; } return a; }", "print(common(12, 18));")]
    [InlineData("function power(int a, int b): int { return a ** b; }", "print(power(2, 5));")]
    [InlineData("function roll(int n): int { return random(1, n); }", "print(roll(6));")] // cannot be called once more
    [InlineData("function save(int n): int { printTo(\"other-values.txt\", n); return n; }", "")]
    [InlineData("", "print(1);")]
    public void Says_nothing_without_a_reason(string function, string main) => Assert.Equal("", string.Join("|", Find(function, main)));

    [Fact]
    public void Does_not_wait_for_a_function_that_never_ends() => Assert.Equal("half(1) does not end after 0.5 s",
        string.Join("|", Find("function half(int n): int { while (n != 0) { n -= 2; } return n; }", "print(half(8));", 0.5)));

    [Fact]
    public void The_lists_of_the_program_do_not_change() => Assert.Equal("[5, 7, 10] 7", Moi.RunProgram($"{SortedSecond.Replace("quickSort(v)", "v = copyOf(v); quickSort(v)")} function main(): void {{ int[] v = [5, 7, 10]; int s = second(v); print(v, s); }}"));

    [Fact]
    public void Shows_the_same_thing_only_once()
    {
        using var folder = new TemporaryFolder();
        var shown = new ShownBefore(Path.Combine(folder.Path, "inside", "shown.txt"));
        Assert.True(!shown.Contains("a.moi", "first"));
        Assert.True(shown.Add("a.moi", "first", ["n = -4: 1"]));
        Assert.True(shown.Contains("a.moi", "first")); // whatever is typed
        Assert.True(!shown.Contains("b.moi", "first"));

        // After a change, only something else appears
        Assert.True(!shown.Contains("a.moi", "second"));
        Assert.True(!shown.Add("a.moi", "second", ["n = -4: 1"]));
        Assert.True(shown.Contains("a.moi", "second"));
        Assert.True(shown.Add("a.moi", "third", ["n = 0: 2"]));
    }

    // ---------- Everything in main ----------

    // The data is typed on more lines, where / is Enter
    private static string Type(string main, string data)
    {
        var program = TypeChecker.Check(Parser.Parse($"function main(): void {{ {main} }}"));
        var typed = new TypedData(new StringReader(data.Replace('/', '\n')));
        var notes = new CallNotes { Typed = typed };
        Interpreter.Run(program, _ => { }, (_, _) => { }, new InputReader(typed, typed.Ask), notes: notes);
        return string.Join("|", OtherValues.Find(program, notes, TimeSpan.FromSeconds(20), StackSize));
    }

    private const string OddProduct = """
        var p = 1;
        var n = readInt("n = ");
        CHECK
        for (var i = 3; i < 2 * n; i += 2) { p *= i; }
        print(concat("The product of the first ", n, " odd numbers is ", p));
        """;

    private const string IsPrime = """
        int n = readInt("n = ");
        bool ok = n > 1;
        for (int d = 2; d * d OPERATOR n; d += 1) { if (n % d == 0) { ok = false; } }
        if (ok) { print(n, "is prime"); } else { print(n, "is not prime"); }
        """;

    [Fact]
    public void A_negative_number_treated_like_any_other_is_shown()
    {
        Assert.Equal("n = -4: The product of the first -4 odd numbers is 1", Type(OddProduct.Replace("CHECK", ""), "4"));
        Assert.Equal("", Type(OddProduct.Replace("CHECK", "if (n < 1) { print(\"n must be at least 1\"); return; }"), "4"));
    }

    [Fact]
    public void A_program_that_is_almost_a_known_one_shows_where_it_differs()
    {
        Assert.Equal("n = 4: 4 is prime|n = 9: 9 is prime|n = 25: 25 is prime", Type(IsPrime.Replace("OPERATOR", "<"), "7"));
    }

    [Theory]
    [InlineData("int n = readInt(); int[] v = readInts(n); int best = v[0]; int next = v[0]; for (x in v) { if (x > best) { next = best; best = x; } } print(next);",
        "3/5 7 10", "with 3 5 10 7: 5|with 3 10 5 7: 10")]
    [InlineData("int[] v = readInts(); int best = 0; for (x in v) { if (x > best) { best = x; } } print(\"Largest:\", best);", "3 8 5", "with -3 -8 -5: Largest: 0")]
    [InlineData("int a = readInt(\"a = \"); int b = readInt(\"b = \"); print(intdiv(a, b));", "8/2", "with 8 0: stops with an error: Division by zero")]
    [InlineData("int n = readInt(); int[] v = readInts(n); print(sum(v));", "3/1 2 3", "")]
    [InlineData("print(readLine());", "Ana", "")]
    [InlineData("print(readInt() + random(1, 100000));", "5", "")]
    [InlineData("print(1);", "5", "")]
    public void Looks_at_programs_with_everything_in_main(string main, string data, string expected) => Assert.Equal(expected, Type(main, data));
}
