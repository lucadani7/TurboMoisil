using System.Numerics;
using TurboMoisil.Language;
using TurboMoisil.Runtime;

namespace TurboMoisil.Algorithms;

public static class NumberTheory
{
    private const int MaxSieve = 100_000_000;
    private const int TrialLimit = 10_000;

    private static readonly int[] SmallPrimes = [2, 3, 5, 7, 11, 13, 17, 19, 23, 29, 31, 37, 41];

    /// <summary>Euclid's algorithm.</summary>
    public static BigInteger Gcd(BigInteger a, BigInteger b, Action<string>? step)
    {
        // .NET is faster for very large numbers, but it cannot show its steps
        if (step is null) return BigInteger.GreatestCommonDivisor(a, b);

        (a, b) = (BigInteger.Abs(a), BigInteger.Abs(b));
        while (!b.IsZero)
        {
            step(Steps.Remainder(a, b));
            (a, b) = (b, a % b);
        }
        return a;
    }

    public static BigInteger Lcm(BigInteger a, BigInteger b, Action<string>? step)
    {
        if (a.IsZero || b.IsZero) return 0;
        var gcd = Gcd(a, b, step);
        var lcm = BigInteger.Abs(a / gcd * b);
        step?.Invoke(Steps.LcmFromGcd(a, b, gcd, lcm));
        return lcm;
    }

    /// <summary>The sieve of Eratosthenes: all primes up to n, including n.</summary>
    public static List<int> Primes(BigInteger n, Action<string>? step)
    {
        if (n > MaxSieve) throw new RuntimeException(Messages.NumberTooLarge);
        var limit = (int)BigInteger.Max(n, 0);
        var composite = new bool[limit + 1];
        var primes = new List<int>();
        var done = false;
        for (var i = 2; i <= limit; i++)
        {
            if (composite[i]) continue;
            primes.Add(i);
            var square = (long)i * i;
            if (square <= limit)
            {
                step?.Invoke(Steps.CrossOut(i, square));
                for (var j = square; j <= limit; j += i) composite[j] = true;
            }
            else if (!done)
            {
                done = true;
                step?.Invoke(Steps.RestIsPrime(i, limit));
            }
        }
        return primes;
    }

    /// <summary>
    /// All the primes between two numbers, including both, in the order from the first to the second.
    /// It keeps only the numbers between them, so they can be much larger than for a sieve from 2.
    /// </summary>
    public static List<BigInteger> PrimesRange(BigInteger from, BigInteger to, Action<string>? step)
    {
        if (from > to)
        {
            var descending = PrimesRange(to, from, step);
            descending.Reverse();
            return descending;
        }

        var (low, high) = (BigInteger.Max(from, 2), to);
        if (high < low) return [];
        if (high - low >= MaxSieve || high > (BigInteger)MaxSieve * MaxSieve) throw new RuntimeException(Messages.NumberTooLarge);

        var (first, last) = ((long)low, (long)high);
        var root = (long)Math.Sqrt(last);
        while (root * root > last) root--;
        while ((root + 1) * (root + 1) <= last) root++;

        var composite = new bool[last - first + 1];
        foreach (var prime in Primes(root, null))
        {
            var start = Math.Max((long)prime * prime, (first + prime - 1) / prime * prime);
            if (start > last) continue;
            step?.Invoke(Steps.CrossOut(prime, start));
            for (var j = start; j <= last; j += prime) composite[j - first] = true;
        }
        if (step != null)
        {
            var next = root + 1;
            while (!IsPrime(next)) next++;
            step(Steps.RestIsPrime(next, last));
        }

        var primes = new List<BigInteger>();
        for (var i = 0; i < composite.Length; i++)
        {
            if (!composite[i]) primes.Add(first + i);
        }
        return primes;
    }

    /// <summary>
    /// The Miller-Rabin test. With these bases it is exact below 3.3 * 10^24,
    /// and a wrong answer above that is extremely unlikely.
    /// </summary>
    public static bool IsPrime(BigInteger n, Action<string>? step = null)
    {
        if (n < 2) return false;
        foreach (var prime in SmallPrimes)
        {
            if (n % prime != 0) continue;
            if (n != prime) step?.Invoke(Steps.DivisibleBy(n, prime));
            return n == prime;
        }

        // n - 1 = odd * 2^twos
        var odd = n - 1;
        var twos = 0;
        while (odd.IsEven)
        {
            odd >>= 1;
            twos++;
        }
        return SmallPrimes.All(witness =>
        {
            var passes = PassesMillerRabin(n, witness, odd, twos);
            step?.Invoke(Steps.Witness(n, witness, passes));
            return passes;
        });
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

    /// <summary>The primes in increasing order, each with its exponent: 12 is 2 with 2, and 3 with 1.</summary>
    public static List<(BigInteger Prime, int Exponent)> FactorizeToPowers(BigInteger n, Action<string>? step)
    {
        string? first = null;
        List<(BigInteger, int)> powers = [.. Factorize(n, step == null ? null : text =>
        {
            first ??= text;
            step(text);
        }).CountBy(prime => prime).Select(pair => (pair.Key, pair.Value))];
        // For a prime, or for two different primes like 34567 = 13 * 2659, the first step has already said it
        if (step != null && n > 1 && Steps.Factors(n, powers) is var line && line != first) step(line);
        return powers;
    }

    /// <summary>The prime factors in increasing order: 12 is 2, 2, 3.</summary>
    public static List<BigInteger> Factorize(BigInteger n, Action<string>? step)
    {
        if (n.Sign <= 0) throw new RuntimeException(Messages.MustBePositive("n"));
        var factors = new List<BigInteger>();
        for (var divisor = 2; divisor < TrialLimit && (BigInteger)divisor * divisor <= n; divisor++)
        {
            // The last factor is told below, as a prime, not as 2 = 2 * 1
            while (n != divisor && n % divisor == 0)
            {
                step?.Invoke(Steps.Factor(n, divisor));
                factors.Add(divisor);
                n /= divisor;
            }
        }
        if (n > 1) SplitLargeFactor(n, factors, step);
        factors.Sort();
        return factors;
    }

    private static void SplitLargeFactor(BigInteger n, List<BigInteger> factors, Action<string>? step)
    {
        while (true)
        {
            if (IsPrime(n))
            {
                step?.Invoke(Steps.LastFactor(n));
                factors.Add(n);
                return;
            }

            var divisor = FindDivisor(n);
            step?.Invoke(Steps.Factor(n, divisor));
            SplitLargeFactor(divisor, factors, step);
            n /= divisor;
        }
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

    /// <summary>The remainder from mathematics, which is never negative.</summary>
    public static BigInteger Mod(BigInteger a, BigInteger b) =>
        b.Sign > 0 ? Positive(a, b) : throw new RuntimeException(Messages.MustBePositive("b"));

    public static BigInteger PowMod(BigInteger value, BigInteger exponent, BigInteger modulus, Action<string>? step)
    {
        if (exponent.Sign < 0) throw new RuntimeException(Messages.CannotBeNegative("exponent"));
        if (modulus.Sign <= 0) throw new RuntimeException(Messages.MustBePositive("modulus"));
        value = Positive(value, modulus);
        if (step is null) return BigInteger.ModPow(value, exponent, modulus);

        // Square repeatedly, and multiply the squares that add up to the exponent
        var result = BigInteger.One % modulus;
        var square = value;
        for (var power = BigInteger.One; power <= exponent; power <<= 1)
        {
            var used = !(exponent & power).IsZero;
            if (used) result = result * square % modulus;
            step(Steps.PowerBit(value, power, modulus, square, used, result));
            square = square * square % modulus;
        }
        return result;
    }

    /// <summary>fibonacci(0) = 0, fibonacci(1) = 1. Doubles the index at each step.</summary>
    public static BigInteger Fibonacci(BigInteger n, Action<string>? step)
    {
        if (n.Sign < 0) throw new RuntimeException(Messages.CannotBeNegative("n"));
        if (n > MaxSieve) throw new RuntimeException(Messages.NumberTooLarge);

        // a = F(k), b = F(k + 1)
        BigInteger a = 0, b = 1;
        for (var bit = (int)n.GetBitLength() - 1; bit >= 0; bit--)
        {
            (a, b) = (a * (2 * b - a), a * a + b * b); // k becomes 2k
            if (!((n >> bit) & 1).IsZero) (a, b) = (b, a + b); // k becomes k + 1
            step?.Invoke(Steps.FibonacciAt(n >> bit, a));
        }
        return a;
    }

    /// <summary>The gcd of a and b, together with x and y so that a * x + b * y is the gcd.</summary>
    public static (BigInteger Gcd, BigInteger X, BigInteger Y) ExtendedGcd(BigInteger a, BigInteger b, Action<string>? step)
    {
        // Always true: a * x + b * y = r, and a * nextX + b * nextY = nextR
        var (r, nextR) = (a, b);
        var (x, nextX) = (BigInteger.One, BigInteger.Zero);
        var (y, nextY) = (BigInteger.Zero, BigInteger.One);
        while (!nextR.IsZero)
        {
            var quotient = BigInteger.Divide(r, nextR);
            (r, nextR) = (nextR, r - quotient * nextR);
            (x, nextX) = (nextX, x - quotient * nextX);
            (y, nextY) = (nextY, y - quotient * nextY);
            step?.Invoke(Steps.Bezout(a, x, b, y, r));
        }
        return r.Sign < 0 ? (-r, -x, -y) : (r, x, y);
    }

    /// <summary>The number that multiplied by value gives 1 modulo modulus, or null if there is none.</summary>
    public static BigInteger? ModInverse(BigInteger value, BigInteger modulus, Action<string>? step)
    {
        if (modulus.Sign <= 0) throw new RuntimeException(Messages.MustBePositive("modulus"));
        var (gcd, x, _) = ExtendedGcd(value, modulus, step);
        return gcd.IsOne ? Positive(x, modulus) : null;
    }

    // The remainder between 0 and modulus - 1, also for negative values
    private static BigInteger Positive(BigInteger value, BigInteger modulus)
    {
        var remainder = value % modulus;
        return remainder.Sign < 0 ? remainder + modulus : remainder;
    }

    /// <summary>Euler's totient: how many numbers from 1 to n have no common factor with n.</summary>
    public static BigInteger Totient(BigInteger n, Action<string>? step)
    {
        var result = n;
        foreach (var prime in Factorize(n, null).Distinct())
        {
            result = result / prime * (prime - 1);
            step?.Invoke(Steps.TotientFactor(prime, result));
        }
        return result;
    }

    /// <summary>The smallest number with the given remainders, or null if there is none.</summary>
    public static BigInteger? ChineseRemainder(List<BigInteger> remainders, List<BigInteger> moduli, Action<string>? step)
    {
        if (remainders.Count != moduli.Count)
        {
            throw new RuntimeException(Messages.RemainderSizes(remainders.Count, moduli.Count));
        }

        // Always true: the solutions so far are result, result + period, result + 2 * period, ...
        BigInteger result = 0, period = 1;
        for (var i = 0; i < moduli.Count; i++)
        {
            var modulus = moduli[i];
            if (modulus.Sign <= 0) throw new RuntimeException(Messages.MustBePositive("modulus"));

            var (gcd, x, _) = ExtendedGcd(period, modulus, null);
            var difference = remainders[i] - result;
            if (!(difference % gcd).IsZero)
            {
                step?.Invoke(Steps.RemainderConflict(remainders[i], modulus));
                return null;
            }
            result += Positive(difference / gcd * x, modulus / gcd) * period;
            period *= modulus / gcd;
            step?.Invoke(Steps.RemainderAdded(remainders[i], modulus, result, period));
        }
        return result;
    }

    /// <summary>All the divisors, in increasing order.</summary>
    public static List<BigInteger> Divisors(BigInteger n, Action<string>? step)
    {
        List<BigInteger> divisors = [1];
        foreach (var (prime, exponent) in PrimePowers(n, step))
        {
            if ((long)divisors.Count * (exponent + 1) > MaxDivisors) throw new RuntimeException(Messages.NumberTooLarge);
            var known = divisors.Count;
            for (var i = 0; i < known * exponent; i++) divisors.Add(divisors[^known] * prime);
        }
        divisors.Sort();
        return divisors;
    }

    /// <summary>For p**a * q**b, the number of divisors is (a + 1)*(b + 1).</summary>
    public static BigInteger DivisorCount(BigInteger n, Action<string>? step) => Multiply(
        PrimePowers(n, step).Select(power => ($"{power.Exponent} + 1", (BigInteger)power.Exponent + 1)), step);

    /// <summary>For p**a * q**b, the sum of the divisors is (p**(a + 1) - 1)/(p - 1) * (q**(b + 1) - 1)/(q - 1).</summary>
    public static BigInteger DivisorSum(BigInteger n, Action<string>? step) => Multiply(
        PrimePowers(n, step).Select(power => (
            string.Join(" + ", Enumerable.Range(0, power.Exponent + 1).Select(k => BigInteger.Pow(power.Prime, k))),
            (BigInteger.Pow(power.Prime, power.Exponent + 1) - 1) / (power.Prime - 1))), step);

    private const int MaxDivisors = 10_000_000;

    private static List<(BigInteger Prime, int Exponent)> PrimePowers(BigInteger n, Action<string>? step)
    {
        var powers = FactorizeToPowers(n, null);
        if (powers.Count > 0) step?.Invoke(Steps.Factors(n, powers));
        return powers;
    }

    private static BigInteger Multiply(IEnumerable<(string Text, BigInteger Value)> factors, Action<string>? step)
    {
        var all = factors.ToList();
        var product = all.Aggregate(BigInteger.One, (result, factor) => result * factor.Value);
        if (all.Count > 0) step?.Invoke(Steps.Product(all.Select(factor => factor.Text), product));
        return product;
    }
}
