using System.Text;
using TurboMoisil.Runtime;

namespace TurboMoisil.Algorithms;

/// <summary>Huffman codes: frequent characters get short codes, and no code is the beginning of another.</summary>
public static class Huffman
{
    private sealed record Node(string Characters, long Count, Node? Left = null, Node? Right = null);

    /// <summary>The code of each character of a text, made of 0 and 1.</summary>
    public static Dictionary<string, string> Codes(string text, Action<string>? step)
    {
        var codes = new Dictionary<string, string>();
        var counts = text.EnumerateRunes().CountBy(rune => rune.ToString()).ToList();
        if (counts.Count == 0) return codes;

        // Among equal counts, the older node goes first, so the result is always the same
        var queue = new PriorityQueue<Node, (long Count, int Age)>();
        var age = 0;
        foreach (var (character, count) in counts.OrderBy(pair => pair.Key, Comparer<string>.Create(TextOrder.Compare)))
        {
            queue.Enqueue(new Node(character, count), (count, age++));
        }
        while (queue.Count > 1)
        {
            var (left, right) = (queue.Dequeue(), queue.Dequeue());
            var joined = new Node(left.Characters + right.Characters, left.Count + right.Count, left, right);
            step?.Invoke(Steps.HuffmanJoin(left.Characters, left.Count, right.Characters, right.Count));
            queue.Enqueue(joined, (joined.Count, age++));
        }

        var stack = new Stack<(Node Node, string Code)>([(queue.Dequeue(), "")]);
        while (stack.TryPop(out var top))
        {
            if (top.Node is { Left: { } left, Right: { } right })
            {
                stack.Push((right, top.Code + "1"));
                stack.Push((left, top.Code + "0"));
            }
            else
            {
                // A text with a single character still needs one bit for each place
                codes[top.Node.Characters] = top.Code == "" ? "0" : top.Code;
            }
        }

        var bits = counts.Sum(pair => (long)pair.Value * codes[pair.Key].Length);
        var fixedLength = 1;
        while (1 << fixedLength < counts.Count) fixedLength++;
        step?.Invoke(Steps.HuffmanSize(bits, counts.Sum(pair => (long)pair.Value) * fixedLength, fixedLength));
        return codes;
    }
}
