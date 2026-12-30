using System.Runtime.CompilerServices;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Logic;

/// <summary>
/// Looks for values that make a formula true. The letters without a value are possible, so often the formula is known
/// to be true or false before all of them have one.
/// </summary>
public sealed class TruthSearch
{
    private enum Kind { Constant, Letter, Not, And, Or, Implies, Iff }

    // The parts of the formula, each after those inside it, so that no recursion is needed to calculate them
    private readonly List<(Kind Kind, int Left, int Right)> _parts = [];
    private readonly List<string> _letters;
    private readonly Lukamoi[] _values; // of the letters
    private readonly Lukamoi[] _results; // of the parts

    private TruthSearch(Proposition formula)
    {
        _letters = Proposition.LettersOf(formula);
        _values = new Lukamoi[_letters.Count];
        Array.Fill(_values, Lukamoi.Possible);
        Add(formula, _letters.Select((name, index) => (name, index)).ToDictionary(pair => pair.name, pair => pair.index), []);
        _results = new Lukamoi[_parts.Count];
    }

    /// <summary>Values that make the formula true, for all its letters, or null if there are none.</summary>
    public static SortedDictionary<object, object?>? FindModel(Proposition formula)
    {
        var search = new TruthSearch(formula);
        if (!search.CanBeTrue()) return null;

        // The formula is already true, so the other letters can have any value
        var model = new SortedDictionary<object, object?>(Values.Order);
        for (var i = 0; i < search._letters.Count; i++) model[search._letters[i]] = search._values[i] == Lukamoi.True;
        return model;
    }

    // The same formula inside itself is calculated only once
    private int Add(Proposition formula, Dictionary<string, int> letters, Dictionary<Proposition, int> known)
    {
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack()) throw new RuntimeException(Messages.FormulaTooDeep);
        if (formula is Proposition.Letter or Proposition.Constant && known.TryGetValue(formula, out var place)) return place;
        _parts.Add(formula switch
        {
            Proposition.Constant constant => (Kind.Constant, constant.Value ? 1 : 0, 0),
            Proposition.Letter letter => (Kind.Letter, letters[letter.Name], 0),
            Proposition.Not not => (Kind.Not, Add(not.Operand, letters, known), 0),
            Proposition.Pair pair => (KindOf(pair.Kind), Add(pair.Left, letters, known), Add(pair.Right, letters, known)),
            _ => throw new ArgumentException($"Unknown formula {formula.GetType().Name}")
        });
        if (formula is Proposition.Letter or Proposition.Constant) known[formula] = _parts.Count - 1;
        return _parts.Count - 1;
    }

    private static Kind KindOf(Connective connective) => connective switch
    {
        Connective.And => Kind.And,
        Connective.Or => Kind.Or,
        Connective.Implies => Kind.Implies,
        _ => Kind.Iff
    };

    private bool CanBeTrue()
    {
        var result = Calculate();
        if (result != Lukamoi.Possible) return result == Lukamoi.True;

        // Nothing is certain, so a letter that matters gets a value
        if (!RuntimeHelpers.TryEnsureSufficientExecutionStack()) throw new RuntimeException(Messages.FormulaTooDeep);
        var (letter, wanted) = Undecided();
        foreach (var value in new[] { wanted, LukamoiLogic.Not(wanted) })
        {
            _values[letter] = value;
            if (CanBeTrue()) return true;
        }
        _values[letter] = Lukamoi.Possible;
        return false;
    }

    // Here possible means "not known yet", so p implies q is only !p || q. By the rule of Lukasiewicz it would already be
    // true while both are possible, although p can still become true and q false.
    private Lukamoi Calculate()
    {
        for (var i = 0; i < _parts.Count; i++)
        {
            var (kind, left, right) = _parts[i];
            _results[i] = kind switch
            {
                Kind.Constant => left == 1 ? Lukamoi.True : Lukamoi.False,
                Kind.Letter => _values[left],
                Kind.Not => LukamoiLogic.Not(_results[left]),
                Kind.And => LukamoiLogic.And(_results[left], _results[right]),
                Kind.Or => LukamoiLogic.Or(_results[left], _results[right]),
                Kind.Implies => LukamoiLogic.Or(LukamoiLogic.Not(_results[left]), _results[right]),
                _ when _results[left] == Lukamoi.Possible || _results[right] == Lukamoi.Possible => Lukamoi.Possible,
                _ => _results[left] == _results[right] ? Lukamoi.True : Lukamoi.False
            };
        }
        return _results[^1];
    }

    // Goes down from the whole formula through the parts that are not known, to a letter and the value that could help
    private (int Letter, Lukamoi Wanted) Undecided()
    {
        var (place, wanted) = (_parts.Count - 1, Lukamoi.True);
        while (true)
        {
            var (kind, left, right) = _parts[place];
            if (kind == Kind.Letter) return (left, wanted);
            var goesLeft = kind == Kind.Not || _results[left] == Lukamoi.Possible;
            if (kind == Kind.Not || kind == Kind.Implies && goesLeft) wanted = LukamoiLogic.Not(wanted);
            place = goesLeft ? left : right;
        }
    }
}
