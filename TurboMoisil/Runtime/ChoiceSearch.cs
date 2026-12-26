using TurboMoisil.Language;

namespace TurboMoisil.Runtime;

/// <summary>A branch of a search ends without success, somewhere inside a function.</summary>
public sealed class BranchFailedException : Exception;

/// <summary>
/// The choices of one search. A program cannot be stopped in the middle and continued twice, so each
/// branch starts from the beginning, repeats the choices of the previous one, and changes the last.
/// </summary>
public sealed class ChoiceSearch
{
    private readonly record struct Choice(int Index, int Count);

    private readonly List<Choice> _choices = [];
    private int _used;

    /// <summary>What the branch wants to print. Nothing is shown until it succeeds.</summary>
    public List<Action> Output { get; } = [];

    public void StartBranch()
    {
        _used = 0;
        Output.Clear();
    }

    /// <summary>The next value to use, from those that can be chosen.</summary>
    public object? Choose(object?[] values)
    {
        if (values.Length == 0) throw new BranchFailedException();
        if (_used == _choices.Count) _choices.Add(new Choice(0, values.Length));

        // After a solution of search all, the kept changes may lead to other choices
        var choice = _choices[_used++];
        return choice.Count == values.Length ? values[choice.Index] : throw new RuntimeException(Messages.ChoicesChanged);
    }

    /// <summary>Goes to the next branch, or returns false after the last one.</summary>
    public bool MoveNext()
    {
        _choices.RemoveRange(_used, _choices.Count - _used);
        while (_choices.Count > 0)
        {
            var last = _choices[^1];
            _choices.RemoveAt(_choices.Count - 1);
            if (last.Index + 1 == last.Count) continue;
            _choices.Add(last with { Index = last.Index + 1 });
            return true;
        }
        return false;
    }
}
