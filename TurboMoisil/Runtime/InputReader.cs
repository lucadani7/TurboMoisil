using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;
using TurboMoisil.Language;

namespace TurboMoisil.Runtime;

/// <summary>
/// Reads the data of a program, by words or by lines. What it reads is only a text or a number, and it never runs.
/// </summary>
/// <param name="reader">Where the data comes from.</param>
/// <param name="readKey">Waits for a key and returns its name, or null when the data comes from a file.</param>
/// <param name="source">How the messages call the place where the data comes from: the name of a file, for example.</param>
/// <param name="ask">Shows a question to somebody at the keyboard, or null when the data comes from a file.</param>
public sealed partial class InputReader(TextReader reader, Action<string>? ask = null, Func<string>? readKey = null, string source = "The data")
{
    // Lines seen by HasInput, but not used yet
    private readonly Queue<string> _next = new();

    // The line in work, or null when all of it was used
    private string? _line;
    private int _position;
    private int _lineNumber;

    /// <summary>
    /// Whether the program can read only numbers. Then nothing can read the rest of 7 * 3, so it is an error.
    /// Other programs may read the 7, the sign, and then the 3.
    /// </summary>
    public bool OnlyNumbers { get; set; }

    /// <summary>For programs that have no data.</summary>
    public static InputReader Empty => new(TextReader.Null);

    public void Ask(string question) => ask?.Invoke(question);

    /// <summary>Whether there is anything else than spaces left. It does not use any of the data.</summary>
    public bool HasInput()
    {
        if (_line is not null && !IsBlank(_line.AsSpan(_position))) return true;
        if (_next.Any(line => !IsBlank(line))) return true;
        while (reader.ReadLine() is { } line)
        {
            _next.Enqueue(line);
            if (!IsBlank(line)) return true;
        }
        return false;
    }

    /// <summary>The next word, on this line or on one of the next.</summary>
    public string ReadWord(string expected = "a word")
    {
        while (_line is null || IsBlank(_line.AsSpan(_position))) NextLine(expected);
        return TakeWord();
    }

    /// <summary>At the keyboard, there is always another key to wait for.</summary>
    public bool HasKey() => readKey is not null || HasInput();

    /// <summary>A key, without waiting for Enter. In a file, each character that is not a space is a key.</summary>
    public string ReadKey()
    {
        if (readKey is not null && (_line is null || IsBlank(_line.AsSpan(_position)))) return readKey();
        while (_line is null || IsBlank(_line.AsSpan(_position))) NextLine("a key");
        while (char.IsWhiteSpace(_line[_position])) _position++;
        return _line[_position++].ToString();
    }

    public BigInteger ReadInt()
    {
        var word = ReadWord("an integer");
        var number = ToInt(word) ?? throw new RuntimeException(Unexpected("an integer", word));
        CheckRest(word);
        return number;
    }

    public Rational ReadRational()
    {
        var word = ReadWord("a number");
        var number = ToRational(word) ?? throw NotNumber(word);
        CheckRest(word, isRational: true);
        return number;
    }

    public double ReadDouble()
    {
        var word = ReadWord("a number");
        var number = TextFunctions.ParseDouble(word) ?? throw NotNumber(word);
        CheckRest(word);
        return number;
    }

    /// <summary>The rest of the line. After a word, a rest made only of spaces does not count, and the next line is read.</summary>
    public string ReadLine()
    {
        StartLine("a line");
        var rest = _line![_position..];
        _line = null;
        return rest;
    }

    /// <summary>All the integers on a line, chosen as in ReadLine.</summary>
    public List<object?> ReadInts()
    {
        StartLine("a line with integers");
        var numbers = new List<object?>();
        while (!IsBlank(_line.AsSpan(_position))) numbers.Add(ReadInt());
        _line = null;
        return numbers;
    }

    /// <summary>A number of integers, on any lines.</summary>
    public List<object?> ReadInts(BigInteger count)
    {
        if (count < 0) throw new RuntimeException(Messages.CannotBeNegative("The number of integers"));
        var numbers = new List<object?>();
        while (numbers.Count < count) numbers.Add(ReadInt());
        return numbers;
    }

    // 7 * 3 is not a number, and reading only the 7 would be a guess
    private void CheckRest(string number, bool isRational = false)
    {
        if (!OnlyNumbers) return;

        // Only the next word is looked at, because a line can have a million numbers
        var start = _position;
        while (start < _line!.Length && char.IsWhiteSpace(_line[start])) start++;
        if (start == _line.Length || char.IsAsciiDigit(_line[start])) return;
        var end = start;
        while (end < _line.Length && !char.IsWhiteSpace(_line[end])) end++;
        var next = _line[start..end];
        if (!CalculationStart().IsMatch(next) || TextFunctions.ParseDouble(next) is not null || ToRational(next) is not null) return;

        var rest = _line[start..].Trim();
        var words = rest.Split(null as char[], StringSplitOptions.RemoveEmptyEntries);
        throw new RuntimeException(isRational && next == "/" && words.Length > 1
            ? Messages.FractionWithSpaces($"{number}/{words[1]}")
            : Messages.CalculationInInput(number, rest));
    }

    // A sign, or a parenthesis, followed by a number or by nothing
    [GeneratedRegex(@"^(?=[-+*/^%(])(\*\*?|[-+/^%])?\(*(\d.*)?$")]
    private static partial Regex CalculationStart();

    private void StartLine(string expected)
    {
        if (_line is null || IsBlank(_line.AsSpan(_position)))
        {
            NextLine(expected);
        }
        else
        {
            // The spaces after the last word only separate it from the rest
            while (char.IsWhiteSpace(_line[_position])) _position++;
        }
    }

    private void NextLine(string expected)
    {
        _line = _next.TryDequeue(out var line) ? line : reader.ReadLine();
        if (_line is null) throw new RuntimeException(Messages.EndOfInput(source, expected));
        _position = 0;
        _lineNumber++;
    }

    private string TakeWord()
    {
        while (char.IsWhiteSpace(_line![_position])) _position++;
        var start = _position;
        while (_position < _line.Length && !char.IsWhiteSpace(_line[_position])) _position++;
        return _line[start.._position];
    }

    private string Unexpected(string expected, string word) =>
        Messages.UnexpectedInput(source, _lineNumber, _position - word.Length + 1, expected, word);

    private RuntimeException NotNumber(string word)
    {
        // Some countries write 2,5 for 2.5
        var isDecimalComma = word.Count(c => c == ',') == 1 && ToRational(word.Replace(',', '.')) is not null;
        var message = Unexpected("a number", word);
        return new RuntimeException(isDecimalComma ? message + Messages.DecimalPoint : message);
    }

    private static bool IsBlank(ReadOnlySpan<char> text) => text.IsWhiteSpace();

    private static BigInteger? ToInt(string word) =>
        BigInteger.TryParse(word, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number) ? number : null;

    /// <summary>An exact number: 5, 2.5, .5 or 5/2.</summary>
    internal static Rational? ToRational(string word)
    {
        if (word.Split('/') is [var top, var bottom])
        {
            return ToInt(top) is { } a && ToInt(bottom) is { } b && !b.IsZero ? new Rational(a, b) : null;
        }
        if (word.Split('.') is [var whole, var decimals])
        {
            return decimals.All(char.IsAsciiDigit) && ToInt(whole + decimals) is { } digits
                ? new Rational(digits, BigInteger.Pow(10, decimals.Length))
                : null;
        }
        return ToInt(word) is { } number ? new Rational(number, 1) : null;
    }
}
