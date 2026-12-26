using System.Numerics;
using TurboMoisil.Language;
using TurboMoisil.Runtime;
using TurboMoisil.Symbolic;

namespace TurboMoisil.Algorithms;

/// <summary>
/// Looks for integers that make a formula as small as possible, the way evolution does. Each generation keeps the best
/// candidates, and the others are their children: each child joins two parents, and sometimes changes by chance.
/// The result is the best one found, which may not be the best one possible.
/// </summary>
public sealed class GeneticSearch
{
    private const int PopulationSize = 200;
    private const int EliteCount = 40;
    private const int NewcomerCount = 20; // completely random, so that the search does not stay in one place
    private const int MaxGenerations = 2000;
    private const int PatienceInGenerations = 200;
    private const double MutationChance = 0.6; // and then again, so that more values can change at once
    private const long MaxEnd = 1L << 53; // larger integers do not fit in a double

    private sealed record Candidate(long[] Values, double Result);

    private readonly Func<double[], double> _function;
    private readonly int _count;
    private readonly long _from;
    private readonly long _to;
    private readonly RandomNumbers _random;

    private GeneticSearch(Func<double[], double> function, int count, long from, long to, RandomNumbers random)
    {
        (_function, _count, _from, _to, _random) = (function, count, from, to, random);
    }

    public static List<BigInteger> Run(
        Formula formula, IReadOnlyList<Formula> unknowns, BigInteger from, BigInteger to, RandomNumbers random, Action<string>? step)
    {
        if (from > to) throw new RuntimeException(Messages.RandomBackwards(from, to));
        if (BigInteger.Abs(from) > MaxEnd || BigInteger.Abs(to) > MaxEnd) throw new RuntimeException(Messages.SearchTooWide(MaxEnd));
        if (unknowns.Count == 0 || unknowns.Distinct().Count() < unknowns.Count) throw new RuntimeException(Messages.DifferentUnknowns);
        var symbols = unknowns.Cast<Symbol>().ToList();
        if (Univariate.SymbolsIn(formula).Find(symbol => !symbols.Contains(symbol)) is { } other)
        {
            throw new RuntimeException(Messages.NotAnUnknown(other.Name));
        }

        var search = new GeneticSearch(CompiledFormula.Compile(formula, symbols), symbols.Count, (long)from, (long)to, random);
        var best = search.Evolve(step);
        return double.IsPositiveInfinity(best.Result)
            ? throw new RuntimeException(Messages.NoRealValues(formula.ToString()))
            : [.. best.Values.Select(value => (BigInteger)value)];
    }

    private Candidate Evolve(Action<string>? step)
    {
        var population = Enumerable.Range(0, PopulationSize).Select(_ => CreateRandom()).OrderBy(candidate => candidate.Result).ToList();
        var best = population[0];
        step?.Invoke(Steps.Generation(0, best.Values, best.Result));
        var lastChange = 0;
        for (var generation = 1; generation <= MaxGenerations && generation - lastChange <= PatienceInGenerations; generation++)
        {
            var next = population.Take(EliteCount).ToList();
            while (next.Count < PopulationSize - NewcomerCount) next.Add(CreateChild(Choose(population), Choose(population)));
            while (next.Count < PopulationSize) next.Add(CreateRandom());

            // The same candidate twice would only slow down the search
            population = [.. next.DistinctBy(candidate => string.Join(' ', candidate.Values)).OrderBy(candidate => candidate.Result)];
            if (population[0].Result >= best.Result) continue;
            best = population[0];
            lastChange = generation;
            step?.Invoke(Steps.Generation(generation, best.Values, best.Result));
        }
        step?.Invoke(Steps.EndOfEvolution(lastChange));
        return best;
    }

    private Candidate Choose(List<Candidate> population) => population[NextIndex(Math.Min(EliteCount, population.Count))];

    private Candidate CreateRandom() => Evaluate([.. Enumerable.Range(0, _count).Select(_ => NextValue())]);

    // The first values come from one parent and the rest from the other
    private Candidate CreateChild(Candidate first, Candidate second)
    {
        var cut = NextIndex(_count + 1);
        long[] values = [.. first.Values[..cut], .. second.Values[cut..]];
        while (_random.NextDouble() < MutationChance)
        {
            var place = NextIndex(_count);
            values[place] = Mutate(values[place]);
        }
        return Evaluate(values);
    }

    // Either any value, or a step of 1, 2, 4, 8... at most, because good values are often close to each other
    private long Mutate(long value)
    {
        if (NextIndex(4) == 0) return NextValue();
        var width = _to - _from;
        var steps = 1;
        while (steps < 62 && 1L << steps <= width) steps++;
        var reach = 1L << NextIndex(steps);
        return Math.Clamp(value + (long)_random.Next(-reach, reach), _from, _to);
    }

    private Candidate Evaluate(long[] values)
    {
        var result = _function([.. values.Select(value => (double)value)]);
        return new Candidate(values, double.IsFinite(result) ? result : double.PositiveInfinity);
    }

    private long NextValue() => (long)_random.Next(_from, _to);

    private int NextIndex(int count) => (int)_random.Next(0, count - 1);
}
