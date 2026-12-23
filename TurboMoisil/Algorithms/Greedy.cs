using System.Numerics;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Algorithms;

public static class Greedy
{
    /// <summary>
    /// The largest number of activities that do not overlap, as indexes in the order they take place.
    /// One may start exactly when another ends. Always takes the one that ends first.
    /// </summary>
    public static List<int> ActivitySelection(List<BigInteger> starts, List<BigInteger> ends, Action<string>? step)
    {
        if (starts.Count != ends.Count) throw new RuntimeException(Messages.ActivitySizes(starts.Count, ends.Count));
        for (var i = 0; i < starts.Count; i++)
        {
            if (starts[i] > ends[i]) throw new RuntimeException(Messages.ActivityBackwards(i));
        }

        var chosen = new List<int>();
        foreach (var i in Enumerable.Range(0, starts.Count).OrderBy(i => ends[i]).ThenBy(i => starts[i]))
        {
            var fits = chosen.Count == 0 || starts[i] >= ends[chosen[^1]];
            step?.Invoke(Steps.Activity(i, starts[i], ends[i], fits));
            if (fits) chosen.Add(i);
        }
        return chosen;
    }
}
