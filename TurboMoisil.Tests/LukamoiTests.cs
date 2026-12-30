using TurboMoisil.Language;

namespace TurboMoisil.Tests;

/// <summary>The logic with three values. Without possible, everything must be as for bool.</summary>
public class LukamoiTests
{
    [Theory]
    [InlineData("!possible", "possible")]
    [InlineData("possible && true", "possible")]
    [InlineData("possible && false", "false")]
    [InlineData("possible || true", "true")]
    [InlineData("possible || false", "possible")]
    [InlineData("possible || !possible", "possible")]
    [InlineData("!(possible && false) && true", "true")]
    [InlineData("implies(possible, possible)", "true")]
    [InlineData("implies(possible, false)", "possible")]
    [InlineData("implies(true, possible)", "possible")]
    [InlineData("implies(true, false)", "false")]
    [InlineData("implies(false, false)", "true")]
    [InlineData("isPossible(possible)", "true")]
    [InlineData("isPossible(false)", "false")]
    [InlineData("isCertain(possible)", "false")]
    [InlineData("isCertain(1 < 2)", "true")]
    [InlineData("possible == possible", "true")]
    [InlineData("possible == true", "false")]
    [InlineData("[true, possible]", "[true, possible]")]
    [InlineData("possible in [possible, true]", "true")]
    [InlineData("frequencies([possible, true, possible])", "{possible: 2, true: 1}")]
    [InlineData("true ? possible : false", "possible")]
    [InlineData("concat(\"rain: \", possible)", "rain: possible")]
    [InlineData("true && false", "false")]
    public void Evaluates(string expression, string expected) => Assert.Equal(expected, Moi.Eval(expression));

    [Theory]
    [InlineData("lukamoi a = true; print(a, a == true); a = possible; print(a);", "true true\npossible")]
    [InlineData("var a = possible; a = 1 < 2; print(!a);", "false")]
    [InlineData("lukamoi[] v = [false, true]; append(v, possible); print(v);", "[false, true, possible]")]
    [InlineData("lukamoi? a = null; print(a ?? possible);", "possible")]
    [InlineData("map<string, lukamoi> m = map(); m[\"rain\"] = true; print(m);", "{\"rain\": true}")]
    [InlineData("lukamoi a = possible; switch (a) { case true -> print(1); case possible -> print(2); default -> print(3); }", "2")]
    [InlineData("lukamoi a = possible; if (isPossible(a) && !isCertain(a)) { print(\"maybe\"); }", "maybe")]
    // The right side is not calculated if it cannot change the result
    [InlineData("lukamoi a = false; var zero = 0; print(a && 1 % zero == 0); a = true; print(a || 1 % zero == 0);", "false\ntrue")]
    // What is known about null still holds
    [InlineData("int? n = null; lukamoi a = possible; print((n != null && a) && n > 2, (n == null || a) || n > 2);", "false true")]
    // The new names can also be names of variables
    [InlineData("var possible = 3; var lukamoi = possible + 1; print(lukamoi);", "4")]
    public void Programs(string body, string expected) => Assert.Equal(expected, Moi.Run(body));

    [Theory]
    [InlineData("lukamoi a = true; if (a) { print(1); }")]
    [InlineData("lukamoi a = true; while (a && true) { print(1); }")]
    [InlineData("lukamoi a = true; bool b = a;")]
    [InlineData("print(possible ? 1 : 2);")]
    [InlineData("assert(possible);")]
    public void Possible_is_not_a_yes_or_a_no(string body) => Assert.Equal(
        "This can also be possible, so it is not a yes or a no: write isPossible(...) or isCertain(...)",
        Assert.Throws<LanguageException>(() => Moi.Check(Moi.InMain(body))).Message);

    [Fact]
    public void Null_is_still_checked() => Assert.Equal("n may be null: check it with != null, or use ??", Assert.Throws<LanguageException>(
        () => Moi.Check(Moi.InMain("int? n = null; lukamoi a = possible; print((n == null && a) && n > 2);"))).Message);
}
