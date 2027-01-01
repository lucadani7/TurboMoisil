using System.Numerics;
using TurboMoisil.Algorithms;

namespace TurboMoisil.SecondLook;

/// <summary>
/// Functions that people often write by themselves, and the language has too. If one of the user is almost the same as one of these,
/// the values where they differ are the ones worth seeing.
/// </summary>
public static class KnownFunctions
{
    /// <param name="Inputs">The arguments to compare for, from the simplest ones.</param>
    /// <param name="Likeness">How much of the results must be the same, so that the likeness is not by chance.</param>
    /// <param name="Run">The right result.</param>
    public sealed record Known(IReadOnlyList<BigInteger[]> Inputs, double Likeness, Func<BigInteger[], object> Run);

    public static readonly IReadOnlyList<Known> All =
    [
        new(Numbers(0, 60), 0.85, n => NumberTheory.IsPrime(n[0])),
        new([.. Numbers(1895, 1910), .. Numbers(1995, 2010), .. Numbers(2095, 2105)], 0.85, n => Date.IsLeapYear(n[0])),
        new(Numbers(0, 12), 0.75, n => Combinatorics.Factorial(n[0], null)),
        new(Numbers(0, 15), 0.75, n => NumberTheory.Fibonacci(n[0], null)),
        new(Numbers(1, 60), 0.75, n => NumberTheory.DivisorCount(n[0], null)),
        new(Numbers(1, 60), 0.75, n => NumberTheory.DivisorSum(n[0], null)),
        new(Pairs(10), 0.75, n => NumberTheory.Gcd(n[0], n[1], null)),
        new(Pairs(10), 0.75, n => NumberTheory.Lcm(n[0], n[1], null))
    ];

    private static List<BigInteger[]> Numbers(int from, int to) => [.. Enumerable.Range(from, to - from + 1).Select(n => new BigInteger[] { n })];

    private static List<BigInteger[]> Pairs(int max) =>
        [.. Enumerable.Range(1, max).SelectMany(a => Enumerable.Range(1, max).Select(b => new BigInteger[] { a, b }))];
}
