using TurboMoisil.Language;

namespace TurboMoisil.Tests;

public class TextTests
{
    [Theory]
    [InlineData("substring(\"Moisil\", 0, 3)", "Moi")]
    [InlineData("substring(\"Moisil\", 3)", "sil")]
    [InlineData("substring(\"Moisil\", 6)", "")]
    [InlineData("split(\"a  b\", \" \")", "[\"a\", \"\", \"b\"]")]
    [InlineData("split(\"\", \" \")", "[\"\"]")]
    [InlineData("join([\"a\", \"b\"], \", \")", "a, b")]
    [InlineData("join([1, 2, 3], \"-\")", "1-2-3")]
    [InlineData("trim(\"  a b \")", "a b")]
    [InlineData("replace(\"banana\", \"an\", \"\")", "ba")]
    [InlineData("toUpper(\"ștrudel ăîâț\")", "ȘTRUDEL ĂÎÂȚ")]
    [InlineData("toLower(\"ȘȚĂÎÂ\")", "șțăîâ")]
    [InlineData("reverse(\"a😀ș\")", "ș😀a")]
    [InlineData("repeat(\"ab\", 3)", "ababab")]
    [InlineData("repeat(\"\", 10**12)", "")]
    public void New_texts(string expression, string expected) => Assert.Equal(expected, Moi.Eval(expression));

    [Theory]
    [InlineData("contains(\"Moisil\", \"is\")", "true")]
    [InlineData("contains(\"Moisil\", \"IS\")", "false")]
    [InlineData("indexOf(\"banana\", \"an\")", "1")]
    [InlineData("lastIndexOf(\"banana\", \"an\")", "3")]
    [InlineData("indexOf(\"banana\", \"x\")", "null")]
    [InlineData("indexOf(\"banana\", \"x\") ?? 6", "6")]
    [InlineData("count(\"aaaa\", \"aa\")", "2")]
    [InlineData("startsWith(\"Moisil\", \"Moi\")", "true")]
    [InlineData("endsWith(\"Moisil\", \"Moi\")", "false")]
    public void Searching(string expression, string expected) => Assert.Equal(expected, Moi.Eval(expression));

    [Theory]
    [InlineData("isLetter(\"ț\")", "true")]
    [InlineData("isLetter(\"7\")", "false")]
    [InlineData("isDigit(\"7\")", "true")]
    [InlineData("isSpace(\" \")", "true")]
    [InlineData("code(\"A\")", "65")]
    [InlineData("code(\"😀\")", "128512")]
    [InlineData("char(537)", "ș")]
    public void Characters(string expression, string expected) => Assert.Equal(expected, Moi.Eval(expression));

    [Theory]
    [InlineData("parseInt(\" -7 \")", "-7")]
    [InlineData("parseInt(\"2.5\")", "null")]
    [InlineData("parseInt(\"1,000\")", "null")]
    [InlineData("parseInt(\"abc\") ?? 0", "0")]
    [InlineData("parseDouble(\"2.5\")", "2.5")]
    [InlineData("parseDouble(\"2,5\")", "null")]
    [InlineData("parseDouble(\"NaN\")", "null")]
    [InlineData("toBase(10, 2)", "1010")]
    [InlineData("toBase(-255, 16)", "-FF")]
    [InlineData("toBase(0, 7)", "0")]
    [InlineData("fromBase(\"-ff\", 16)", "-255")]
    [InlineData("fromBase(toBase(3**100, 36), 36) == 3**100", "true")]
    public void Numbers_from_texts_and_back(string expression, string expected) => Assert.Equal(expected, Moi.Eval(expression));

    [Theory]
    [InlineData("\"s\" < \"ș\"", "true")]
    [InlineData("\"sz\" < \"șa\"", "true")]
    [InlineData("\"șz\" < \"ta\"", "true")]
    [InlineData("\"az\" < \"ăa\"", "true")]
    [InlineData("\"ăz\" < \"âa\"", "true")]
    [InlineData("\"a\" < \"Z\"", "true")]
    [InlineData("\"Z\" < \"a\"", "false")]
    [InlineData("\"mar\" < \"Mar\"", "true")]
    [InlineData("\"Mar\" < \"mare\"", "true")]
    [InlineData("\"élan\" < \"fard\"", "true")]
    [InlineData("\"a1\" < \"ab\"", "true")]
    [InlineData("\"\" < \"a\"", "true")]
    [InlineData("\"a\" <= \"a\"", "true")]
    [InlineData("\"a\" > \"a\"", "false")]
    public void Dictionary_order(string expression, string expected) => Assert.Equal(expected, Moi.Eval(expression));

    [Fact]
    public void Collections_use_the_dictionary_order()
    {
        Assert.Equal("[\"sa\", \"Sa\", \"sz\", \"șa\", \"t\"]",
            Moi.Run("var v = [\"t\", \"șa\", \"sz\", \"Sa\", \"sa\"]; sort(v); print(v);"));
        Assert.Equal("{\"sa\", \"Sa\", \"șa\", \"zi\"}", Moi.Eval("set([\"zi\", \"șa\", \"Sa\", \"sa\"])"));
        Assert.Equal("{\"sa\", \"Sa\", \"șa\", \"zi\"}", Moi.Eval("trie([\"zi\", \"șa\", \"Sa\", \"sa\"])"));
    }

    [Theory]
    [InlineData("isPalindrome(\"rotitor\")", "true")]
    [InlineData("isPalindrome(\"Ana\")", "false")]
    [InlineData("isPalindrome(\"\")", "true")]
    [InlineData("longestPalindrome(\"bananas\")", "anana")]
    [InlineData("longestPalindrome(\"abba\")", "abba")]
    [InlineData("longestPalindrome(\"abc\")", "a")]
    [InlineData("longestPalindrome(\"\")", "")]
    [InlineData("isAnagram(\"listen\", \"silent\")", "true")]
    [InlineData("isAnagram(\"aab\", \"abb\")", "false")]
    [InlineData("caesar(\"xyz ABC ș!\", 3)", "abc DEF ș!")]
    [InlineData("caesar(caesar(\"Moisil\", 10**20), -10**20)", "Moisil")]
    [InlineData("runLength(\"aaabcc\")", "a3b1c2")]
    [InlineData("huffman(\"abracadabra\")", "{\"a\": \"0\", \"b\": \"110\", \"c\": \"100\", \"d\": \"101\", \"r\": \"111\"}")]
    [InlineData("huffman(\"aaa\")", "{\"a\": \"0\"}")]
    [InlineData("huffman(\"\")", "{}")]
    public void Classic_algorithms(string expression, string expected) => Assert.Equal(expected, Moi.Eval(expression));

    [Fact]
    public void The_longest_palindrome_matches_a_direct_search()
    {
        var random = new Random(7);
        for (var round = 0; round < 300; round++)
        {
            var text = string.Concat(Enumerable.Range(0, random.Next(1, 15)).Select(_ => (char)('a' + random.Next(3))));
            var expected = Enumerable.Range(1, text.Length).Reverse()
                .SelectMany(length => Enumerable.Range(0, text.Length - length + 1).Select(start => text.Substring(start, length)))
                .First(part => part.SequenceEqual(part.Reverse()));
            Assert.Equal(expected, Moi.Eval($"longestPalindrome(\"{text}\")"));
        }
    }

    [Theory]
    [InlineData("toBase(5, 2);", "toBase: 5 = 2 * 2 + 1\ntoBase: 2 = 2 * 1 + 0\ntoBase: 1 = 2 * 0 + 1")]
    [InlineData("fromBase(\"11\", 2);", "fromBase: 0 * 2 + 1 = 1\nfromBase: 1 * 2 + 1 = 3")]
    [InlineData("isPalindrome(\"abca\");", "isPalindrome: position 1 has 'b', but position 2 has 'c'")]
    [InlineData("isAnagram(\"aab\", \"abb\");", "isAnagram: 'a' appears 2 times in the first and once in the second")]
    [InlineData("huffman(\"aab\");",
        "huffman: join \"b\" (1) and \"a\" (2): 3\nhuffman: the text needs 3 bits, and 3 with 1 for each character")]
    public void Steps(string statements, string expected) => Assert.Equal(expected, Moi.Steps(statements));

    [Theory]
    [InlineData("substring(\"abc\", 1, 9)")]
    [InlineData("substring(\"abc\", 2, 1)")]
    [InlineData("split(\"abc\", \"\")")]
    [InlineData("count(\"abc\", \"\")")]
    [InlineData("replace(\"abc\", \"\", \"x\")")]
    [InlineData("repeat(\"a\", -1)")]
    [InlineData("repeat(\"a\", 10**12)")]
    [InlineData("isLetter(\"ab\")")]
    [InlineData("code(\"\")")]
    [InlineData("char(-1)")]
    [InlineData("toBase(5, 1)")]
    [InlineData("fromBase(\"12\", 2)")]
    [InlineData("fromBase(\"-\", 2)")]
    public void Errors_while_running(string expression) => Assert.Throws<LanguageException>(() => Moi.Eval(expression));

    [Theory]
    [InlineData("print(\"a\" < 5);")]
    [InlineData("print(contains(\"abc\", 1));")]
    [InlineData("int n = parseInt(\"4\");")]
    [InlineData("print(reverse([1, 2]));")]
    public void Errors_before_running(string statements) =>
        Assert.Throws<LanguageException>(() => Moi.Check(Moi.InMain(statements)));
}
