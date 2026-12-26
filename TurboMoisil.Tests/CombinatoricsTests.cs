using TurboMoisil.Language;

namespace TurboMoisil.Tests;

public class CombinatoricsTests
{
    [Theory]
    [InlineData("countArrangements(5, 2)", "20")]
    [InlineData("countArrangements(2, 5)", "0")]
    [InlineData("multinomial([5, 2, 2, 1, 1])", "83160")]
    [InlineData("multinomial([])", "1")]
    [InlineData("derangements(0)", "1")]
    [InlineData("derangements(1)", "0")]
    [InlineData("derangements(5)", "44")]
    [InlineData("eulerian(4, 1)", "11")]
    [InlineData("eulerian(3, 3)", "0")]
    [InlineData("josephus(41, 3)", "31")]
    [InlineData("josephus(1, 5)", "1")]
    [InlineData("binomialMod(1000, 300, 13)", "10")]
    [InlineData("binomialMod(5, 7, 13)", "0")]
    [InlineData("countDivisible(100, [2, 3, 5])", "74")]
    [InlineData("countDivisible(100, [2, 4, 2])", "50")]
    [InlineData("countDivisible(100, [])", "0")]
    public void Counting(string expression, string expected) => Assert.Equal(expected, Moi.Eval(expression));

    [Theory]
    [InlineData("distinctPermutations([2, 1, 1])", "[[1, 1, 2], [1, 2, 1], [2, 1, 1]]")]
    [InlineData("distinctPermutations([])", "[[]]")]
    [InlineData("combinationsWithRepetition([\"a\", \"b\"], 2)", "[[\"a\", \"a\"], [\"a\", \"b\"], [\"b\", \"b\"]]")]
    [InlineData("combinationsWithRepetition([1, 2], 0)", "[[]]")]
    [InlineData("cartesianProduct([[1, 2], [3], [4, 5]])", "[[1, 3, 4], [1, 3, 5], [2, 3, 4], [2, 3, 5]]")]
    [InlineData("cartesianProduct([[1], []])", "[]")]
    [InlineData("parentheses(3)", "[\"((()))\", \"(()())\", \"(())()\", \"()(())\", \"()()()\"]")]
    [InlineData("parentheses(0)", "[\"\"]")]
    [InlineData("grayCode(2)", "[\"00\", \"01\", \"11\", \"10\"]")]
    [InlineData("grayCode(0)", "[\"\"]")]
    public void All_the_choices(string expression, string expected) => Assert.Equal(expected, Moi.Eval(expression));

    [Theory]
    [InlineData("cycles([2, 0, 1, 3])", "[[0, 2, 1], [3]]")]
    [InlineData("cycles([3, 1, 2])", "[[1, 3, 2]]")]
    [InlineData("permutationSign([1, 0])", "-1")]
    [InlineData("permutationSign([])", "1")]
    [InlineData("inversions([3, 1, 2])", "2")]
    [InlineData("inversions([\"b\", \"a\"])", "1")]
    [InlineData("permutationRank([2, 0, 1])", "4")]
    [InlineData("permutationAt(3, 4)", "[2, 0, 1]")]
    [InlineData("permutationRank(permutationAt(30, 10 ** 30))", "1000000000000000000000000000000")]
    public void One_permutation(string expression, string expected) => Assert.Equal(expected, Moi.Eval(expression));

    [Fact]
    public void The_position_is_the_one_in_the_list_of_all_permutations() =>
        Assert.Equal("true", Moi.Run(
            "var good = true; var all = permutations(range(0, 5)); for (var i = 0; i < len(all); i += 1) { "
            + "if (permutationRank(all[i]) != i || !equals(permutationAt(5, i), all[i])) { good = false; } } print(good);"));

    [Fact]
    public void Cycles_are_counted_by_the_numbers_of_Stirling() =>
        Assert.Equal("[24, 50, 35, 10, 1]", Moi.Run(
            "var v = [0, 0, 0, 0, 0]; for (p in permutations(range(0, 5))) { v[len(cycles(p)) - 1] += 1; } print(v);"));

    [Theory]
    [InlineData("cycles([1, 1])", "A permutation of 2 elements has each of the numbers 0..1, or 1..2, exactly once")]
    [InlineData("permutationAt(3, 6)", "There is no permutation of 3 elements at position 6: the positions are from 0 to 3! - 1")]
    [InlineData("binomialMod(5, 2, 4)", "The modulus must be a prime, not 4")]
    [InlineData("josephus(0, 2)", "n must be positive")]
    [InlineData("countDivisible(10, [0])", "Each divisor must be positive")]
    [InlineData("grayCode(40)", "The result is too large")]
    public void Errors(string expression, string message)
    {
        var error = Assert.Throws<LanguageException>(() => Moi.Eval(expression));
        Assert.Equal(message, error.Message);
    }

    [Theory]
    [InlineData("josephus(4, 2);", "josephus: 2 leaves: [1, 3, 4]\njosephus: 4 leaves: [1, 3]\njosephus: 3 leaves: [1]")]
    [InlineData("countDivisible(10, [2, 3]);",
        "countDivisible: add the 5 numbers divisible by 2\ncountDivisible: subtract the 1 numbers divisible by 2 and 3\ncountDivisible: add the 3 numbers divisible by 3")]
    [InlineData("permutationSign([1, 2, 0]);", "permutationSign: 3 elements in 1 cycles need 3 - 1 = 2 swaps, which is even")]
    public void Steps(string statements, string expected) => Assert.Equal(expected, Moi.Steps(statements));
}
