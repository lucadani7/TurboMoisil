using TurboMoisil.Runtime;

namespace TurboMoisil.Algorithms;

/// <summary>A set of words where the words with the same beginning share their first nodes.</summary>
public sealed class Trie
{
    private sealed class Node
    {
        public Dictionary<char, Node> Next { get; } = [];
        public bool IsWord { get; set; }
        public int WordCount { get; set; } // in this node and below it
    }

    private Node _root = new();

    public Trie(IEnumerable<string> words)
    {
        foreach (var word in words) Add(word, null);
    }

    public int Count => _root.WordCount;

    public void Clear() => _root = new Node();

    /// <summary>Returns false if the word was already there.</summary>
    public bool Add(string word, Action<string>? step)
    {
        if (Contains(word, null)) return false;
        var node = _root;
        node.WordCount++;
        for (var i = 0; i < word.Length; i++)
        {
            if (node.Next.TryGetValue(word[i], out var next))
            {
                step?.Invoke(Steps.TrieFollow(word[i], word[..(i + 1)]));
            }
            else
            {
                node.Next[word[i]] = next = new Node();
                step?.Invoke(Steps.TrieCreate(word[i], word[..(i + 1)]));
            }
            node = next;
            node.WordCount++;
        }
        node.IsWord = true;
        return true;
    }

    /// <summary>Returns what brings back the words of now.</summary>
    public Action SaveWords()
    {
        var saved = WordsWithPrefix("", null).ToHashSet();
        return () =>
        {
            foreach (var word in WordsWithPrefix("", null).Where(word => !saved.Contains(word))) Remove(word);
            foreach (var word in saved) Add(word, null);
        };
    }

    /// <summary>Returns false if the word was not there.</summary>
    public bool Remove(string word)
    {
        if (!Contains(word, null)) return false;
        var node = _root;
        node.WordCount--;
        foreach (var letter in word)
        {
            var next = node.Next[letter];
            if (--next.WordCount == 0)
            {
                node.Next.Remove(letter); // nothing else goes through here
                return true;
            }
            node = next;
        }
        node.IsWord = false;
        return true;
    }

    public bool Contains(string word, Action<string>? step) => Find(word, step) is { IsWord: true };

    public int CountPrefix(string prefix, Action<string>? step) => Find(prefix, step)?.WordCount ?? 0;

    private Node? Find(string prefix, Action<string>? step)
    {
        var node = _root;
        for (var i = 0; i < prefix.Length; i++)
        {
            if (!node.Next.TryGetValue(prefix[i], out var next))
            {
                step?.Invoke(Steps.TrieMissing(prefix[i], prefix[..i]));
                return null;
            }
            node = next;
            step?.Invoke(Steps.TrieFollow(prefix[i], prefix[..(i + 1)]));
        }
        return node;
    }

    /// <summary>The words that start with a prefix, in alphabetical order.</summary>
    public List<string> WordsWithPrefix(string prefix, Action<string>? step)
    {
        var words = new List<string>();
        if (Find(prefix, step) is not { } start) return words;

        // Its own stack, so that long words do not need deep recursion
        var stack = new Stack<(Node Node, string Word)>([(start, prefix)]);
        while (stack.TryPop(out var top))
        {
            if (top.Node.IsWord) words.Add(top.Word);
            foreach (var (letter, next) in top.Node.Next) stack.Push((next, top.Word + letter));
        }
        words.Sort(TextOrder.Compare);
        return words;
    }
}
