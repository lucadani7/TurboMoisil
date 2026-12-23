using System.Numerics;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Algorithms;

public static class NumberTheory
{
    private const int MaxSieve = 100_000_000;
    private const int TrialLimit = 10_000;

    private static readonly int[] SmallPrimes = [2, 3, 5, 7, 11, 13, 17, 19, 23, 29, 31, 37, 41];

    public static BigInteger Lcm(BigInteger a, BigInteger b) =>
        a.IsZero || b.IsZero ? 0 : BigInteger.Abs(a / BigInteger.GreatestCommonDivisor(a, b) * b);

    /// <summary>The sieve of Eratosthenes: all primes up to n, including n.</summary>
    public static List<int> Primes(BigInteger n)
    {
        if (n > MaxSieve) throw new RuntimeException(Messages.NumberTooLarge);
        var limit = (int)BigInteger.Max(n, 0);
        var composite = new bool[limit + 1];
        var primes = new List<int>();
        for (var i = 2; i <= limit; i++)
        {
            if (composite[i]) continue;
            primes.Add(i);
            for (var j = (long)i * i; j <= limit; j += i) composite[j] = true;
        }
        return primes;
    }

    /// <summary>
    /// The Miller-Rabin test. With these bases it is exact below 3.3 * 10^24,
    /// and a wrong answer above that is extremely unlikely.
    /// </summary>
    public static bool IsPrime(BigInteger n)
    {
        if (n < 2) return false;
        foreach (var prime in SmallPrimes)
        {
            if (n % prime == 0) return n == prime;
        }

        // n - 1 = odd * 2^twos
        var odd = n - 1;
        var twos = 0;
        while (odd.IsEven)
        {
            odd >>= 1;
            twos++;
        }
        return SmallPrimes.All(witness => PassesMillerRabin(n, witness, odd, twos));
    }

    private static bool PassesMillerRabin(BigInteger n, int witness, BigInteger odd, int twos)
    {
        var x = BigInteger.ModPow(witness, odd, n);
        if (x.IsOne || x == n - 1) return true;
        for (var i = 1; i < twos; i++)
        {
            x = x * x % n;
            if (x == n - 1) return true;
        }
        return false;
    }

    /// <summary>The prime factors in increasing order: 12 is 2, 2, 3.</summary>
    public static List<BigInteger> Factorize(BigInteger n)
    {
        if (n.Sign <= 0) throw new RuntimeException(Messages.MustBePositive("n"));
        var factors = new List<BigInteger>();
        for (var divisor = 2; divisor < TrialLimit && (BigInteger)divisor * divisor <= n; divisor++)
        {
            while (n % divisor == 0)
            {
                factors.Add(divisor);
                n /= divisor;
            }
        }
        if (n > 1) SplitLargeFactor(n, factors);
        factors.Sort();
        return factors;
    }

    private static void SplitLargeFactor(BigInteger n, List<BigInteger> factors)
    {
        if (IsPrime(n))
        {
            factors.Add(n);
            return;
        }
        var divisor = FindDivisor(n);
        SplitLargeFactor(divisor, factors);
        SplitLargeFactor(n / divisor, factors);
    }

    // Pollard's rho: x -> x * x + c falls into a cycle modulo a divisor long before modulo n.
    // The fast runner meets the slow one inside that cycle.
    private static BigInteger FindDivisor(BigInteger n)
    {
        for (BigInteger c = 1; ; c++)
        {
            BigInteger slow = 2, fast = 2, divisor = 1;
            while (divisor.IsOne)
            {
                slow = (slow * slow + c) % n;
                fast = (fast * fast + c) % n;
                fast = (fast * fast + c) % n;
                divisor = BigInteger.GreatestCommonDivisor(slow - fast, n);
            }
            if (divisor != n) return divisor;
        }
    }

    public static BigInteger PowMod(BigInteger value, BigInteger exponent, BigInteger modulus)
    {
        if (exponent.Sign < 0) throw new RuntimeException(Messages.CannotBeNegative("exponent"));
        if (modulus.Sign <= 0) throw new RuntimeException(Messages.MustBePositive("modulus"));
        var result = BigInteger.ModPow(value, exponent, modulus);
        return result.Sign < 0 ? result + modulus : result;
    }

    /// <summary>fibonacci(0) = 0, fibonacci(1) = 1. Doubles the index at each step.</summary>
    public static BigInteger Fibonacci(BigInteger n)
    {
        if (n.Sign < 0) throw new RuntimeException(Messages.CannotBeNegative("n"));
        if (n > MaxSieve) throw new RuntimeException(Messages.NumberTooLarge);

        // a = F(k), b = F(k + 1)
        BigInteger a = 0, b = 1;
        for (var bit = (int)n.GetBitLength() - 1; bit >= 0; bit--)
        {
            (a, b) = (a * (2 * b - a), a * a + b * b); // k becomes 2k
            if (!((n >> bit) & 1).IsZero) (a, b) = (b, a + b); // k becomes k + 1
        }
        return a;
    }
}
