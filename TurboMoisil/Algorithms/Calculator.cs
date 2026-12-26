using System.Numerics;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Algorithms;

/// <summary>
/// Calculates an expression written in a text, like 7*2/3+6-(2+1). It is first written in the postfix (Polish) form,
/// where each operator comes after its numbers, so no parentheses are needed.
/// </summary>
public static class Calculator
{
    private const string Negation = "neg";
    private const string OpenParenthesis = "(";

    /// <summary>The numbers and the operators, by Dijkstra's shunting-yard algorithm.</summary>
    public static List<string> ToPostfix(string text)
    {
        var output = new List<string>();
        var operators = new Stack<string>();
        var needsNumber = true; // at the start, after an operator and after (
        var i = 0;
        while (i < text.Length)
        {
            if (char.IsWhiteSpace(text[i]))
            {
                i++;
                continue;
            }
            var start = i;
            if (needsNumber)
            {
                if (IsNumberPart(text[i]))
                {
                    while (i < text.Length && IsNumberPart(text[i])) i++;
                    var number = text[start..i];
                    if (InputReader.ToRational(number) is null) throw Unexpected(number, start, "a number");
                    output.Add(number);
                    needsNumber = false;
                    continue;
                }
                i++;
                switch (text[start])
                {
                    case '(':
                        operators.Push(OpenParenthesis);
                        continue;
                    case '-':
                        operators.Push(Negation);
                        continue;
                    default:
                        throw Unexpected(text[start..i], start, "a number");
                }
            }

            i += text.AsSpan(i).StartsWith("**") ? 2 : 1;
            var symbol = text[start..i];
            if (symbol == ")")
            {
                while (operators.TryPeek(out var inside) && inside != OpenParenthesis) output.Add(operators.Pop());
                if (!operators.TryPop(out _)) throw Unexpected(symbol, start, "an operator");
                continue;
            }
            if (symbol is not ("+" or "-" or "*" or "/" or "**")) throw Unexpected(symbol, start, "an operator");

            // 2**3**2 is 2**(3**2), while 8-3-2 is (8-3)-2
            while (operators.TryPeek(out var before) && before != OpenParenthesis
                   && (Priority(before) > Priority(symbol) || Priority(before) == Priority(symbol) && symbol != "**"))
            {
                output.Add(operators.Pop());
            }
            operators.Push(symbol);
            needsNumber = true;
        }

        if (needsNumber) throw new RuntimeException(Messages.ExpressionEnded("a number"));
        while (operators.TryPop(out var last))
        {
            if (last == OpenParenthesis) throw new RuntimeException(Messages.ExpressionEnded(")"));
            output.Add(last);
        }
        return output;
    }

    public static Rational Evaluate(string text, Action<string>? step)
    {
        var postfix = ToPostfix(text);
        step?.Invoke(Steps.Postfix(postfix));
        var values = new Stack<Rational>();
        foreach (var item in postfix)
        {
            if (InputReader.ToRational(item) is { } number)
            {
                values.Push(number);
                continue;
            }
            var right = values.Pop();
            if (item == Negation)
            {
                values.Push(-right);
                continue;
            }
            var left = values.Pop();
            var result = Apply(item, left, right);
            step?.Invoke(Steps.Operation(left, item, right, result));
            values.Push(result);
        }
        return values.Pop();
    }

    private static Rational Apply(string symbol, Rational left, Rational right)
    {
        switch (symbol)
        {
            case "+": return left + right;
            case "-": return left - right;
            case "*": return left * right;
            case "/":
                if (right.Numerator.IsZero) throw new RuntimeException(Messages.DivisionByZero);
                return left / right;
            default:
                if (!right.Denominator.IsOne) throw new RuntimeException(Messages.ExpressionPower(right.ToShortText()));
                return (Rational)Arithmetic.Binary(TokenType.StarStar, left, right.Numerator)!;
        }
    }

    // -2**2 is -(2**2), and -2*3 is (-2)*3
    private static int Priority(string symbol) => symbol switch
    {
        "+" or "-" => 1,
        "*" or "/" => 2,
        Negation => 3,
        _ => 4
    };

    private static bool IsNumberPart(char c) => char.IsAsciiDigit(c) || c == '.';

    private static RuntimeException Unexpected(string found, int index, string expected) =>
        new(Messages.UnexpectedInExpression(found, index + 1, expected));
}
