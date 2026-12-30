using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Tests;

public class InputTests
{
    [Theory]
    [InlineData("print(readInt(), readInt());", " 5\n\n  -7 ", "5 -7")]
    [InlineData("print(readInt() + 1);", "+99999999999999999999", "100000000000000000000")]
    [InlineData("print(readRational(), readRational(), readRational());", "2.5 -1/3 .5", "2.5 -1/3 0.5")]
    [InlineData("print(readDouble(), readDouble());", "2.5 1e3", "2.5 1000.0")]
    [InlineData("print(readWord(), readWord());", "Ana  are\tmere", "Ana are")]
    [InlineData("print(readInts(3));", "1 2\n3 4", "[1, 2, 3]")]
    [InlineData("print(readInts(0));", "", "[]")]
    [InlineData("print(readInts(), readInts(), readInts());", "1 2\n\n3", "[1, 2] [] [3]")]
    [InlineData("print(readInts(2, \"v = \"), readInts(\"w = \"));", "1 2 3 4\n5", "[1, 2] [3, 4]")]
    [InlineData("print(parseInt(readWord()) ?? 0);", "abc", "0")]
    public void Numbers_and_words(string statements, string data, string expected) =>
        Assert.Equal(expected, Moi.Run(statements, data));

    [Theory]
    [InlineData("5\nAna are mere\n", "[Ana are mere]")]
    [InlineData("5   \r\nAna are mere\r\n", "[Ana are mere]")]
    [InlineData("5 Ana are mere", "[Ana are mere]")]
    [InlineData("5\n\nAna are mere", "[]")]
    [InlineData("5\n  Ana", "[  Ana]")]
    public void A_line_after_a_number(string data, string expected) =>
        Assert.Equal(expected, Moi.Run("int n = readInt(); print(\"[\" + readLine() + \"]\");", data));

    [Fact]
    public void Looking_for_input_uses_nothing() =>
        Assert.Equal("true true\n\n  a\nfalse",
            Moi.Run("print(hasInput(), hasInput()); print(readLine()); print(readLine()); print(hasInput());", "\n  a\n\n  \n"));

    [Fact]
    public void Reads_until_the_end() =>
        Assert.Equal("6", Moi.Run("var sum = 0; while (hasInput()) { sum += readInt(); } print(sum);", "1 2\n\n3\n\n"));

    [Theory]
    [InlineData("print(readInt());", "", "The data ended, but the program needs an integer")]
    [InlineData("print(readLine());", "", "The data ended, but the program needs a line")]
    [InlineData("print(readInts(3));", "1 2", "The data ended, but the program needs an integer")]
    [InlineData("print(readInt());", "\n 2.5", "The data has \"2.5\" at line 2, column 2, but the program needs an integer")]
    [InlineData("print(readInts());", "1 2 x3", "The data has \"x3\" at line 1, column 5, but the program needs an integer")]
    [InlineData("print(readRational());", "1/0", "The data has \"1/0\" at line 1, column 1, but the program needs a number")]
    [InlineData("print(readDouble());", "2,5",
        "The data has \"2,5\" at line 1, column 1, but the program needs a number. Decimals are written with a point, like 2.5")]
    public void Wrong_data_stops_the_program(string statements, string data, string message)
    {
        var error = Assert.Throws<LanguageException>(() => Moi.Run(statements, data));
        Assert.Equal(message, error.Message);
    }

    [Theory]
    [InlineData("print(readInt(5));")]
    [InlineData("print(readInts(\"v = \", 2));")]
    [InlineData("string s = readInt();")]
    public void Errors_before_running(string statements) =>
        Assert.Throws<LanguageException>(() => Moi.Check(Moi.InMain(statements)));

    [Fact]
    public void Questions_are_shown_only_at_the_keyboard()
    {
        var questions = new List<string>();
        var program = TypeChecker.Check(Parser.Parse(Moi.InMain("print(readInt(\"n = \"));")));
        Interpreter.Run(program, _ => { }, (_, _) => { }, new InputReader(new StringReader("5"), questions.Add));
        Assert.Equal("n = ", string.Concat(questions));
    }

    [Theory]
    [InlineData("print(readInt());", "7 * 3", "Only a number can be read here, but after 7 there is \"* 3\". To type a calculation, read it as a text: evaluate(readLine())")]
    [InlineData("print(readInt());", "2 ** 64", "Only a number can be read here, but after 2 there is \"** 64\". To type a calculation, read it as a text: evaluate(readLine())")]
    [InlineData("print(readInts(2));", "1 7 - 3", "Only a number can be read here, but after 7 there is \"- 3\". To type a calculation, read it as a text: evaluate(readLine())")]
    [InlineData("print(readDouble());", "2.5 +(1 + 2)", "Only a number can be read here, but after 2.5 there is \"+(1 + 2)\". To type a calculation, read it as a text: evaluate(readLine())")]
    [InlineData("print(readRational());", "1 / 3", "Write the fraction without spaces: 1/3")]
    public void Does_not_read_only_a_part_of_a_calculation(string statements, string data, string expected) =>
        Assert.Equal(expected, Assert.Throws<LanguageException>(() => Moi.Run(statements, data)).Message);

    [Theory]
    // More numbers on a line, also with a sign
    [InlineData("print(readInt(), readInt());", "7 -3", "7 -3")]
    [InlineData("print(readInt());", "7 +3", "7")]
    [InlineData("print(readRational());", "1 -1/3", "1")]
    // The sign is read by the program
    [InlineData("int a = readInt(); string sign = readWord(); print(a, sign, readInt());", "7 * 3", "7 * 3")]
    // Notes in a file
    [InlineData("print(readInt());", "7 // how many", "7")]
    [InlineData("print(readInt());", "7 (more)", "7")]
    public void Still_reads_what_is_after_a_number(string statements, string data, string expected) =>
        Assert.Equal(expected, Moi.Run(statements, data));

    // It takes minutes if the rest of the line is looked at after each number
    [Fact]
    public void Reads_many_numbers_from_one_line()
    {
        const int count = 200_000;
        var data = $"{count}\n{string.Join(" ", Enumerable.Range(0, count).Select(number => number % 2 == 0 ? number : -number))}";
        Assert.Equal("200000 -100000", Moi.Run("var v = readInts(readInt()); print(len(v), sum(v));", data));
    }
}
