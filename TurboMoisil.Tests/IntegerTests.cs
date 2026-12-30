using System.Numerics;
using TurboMoisil.Runtime;

namespace TurboMoisil.Tests;

/// <summary>Integers are kept in 64 bits while they fit, so the results are compared with BigInteger around that limit.</summary>
public class IntegerTests
{
    private static readonly BigInteger[] Values =
    [
        0, 1, -1, 2, -2, 7, -7, int.MaxValue, int.MinValue, 3037000499, 3037000500, -3037000500, 1L << 62,
        long.MaxValue, long.MinValue, (BigInteger)long.MaxValue + 1, (BigInteger)long.MinValue - 1, BigInteger.Pow(10, 30)
    ];

    [Fact]
    public void Calculates_like_a_big_integer()
    {
        foreach (var x in Values)
        {
            var a = Integer.From(x);
            Assert.Equal(-x, (-a).ToBigInteger());
            Assert.Equal(~x, (~a).ToBigInteger());
            foreach (var y in Values)
            {
                var b = Integer.From(y);
                Assert.Equal(x + y, (a + b).ToBigInteger());
                Assert.Equal(x - y, (a - b).ToBigInteger());
                Assert.Equal(x * y, (a * b).ToBigInteger());
                Assert.Equal(x & y, (a & b).ToBigInteger());
                Assert.Equal(x | y, (a | b).ToBigInteger());
                Assert.Equal(x ^ y, (a ^ b).ToBigInteger());
                Assert.Equal((x == y, x < y, x <= y, x > y, x >= y), (a == b, a < b, a <= b, a > b, a >= b));
                if (y.IsZero) continue;
                Assert.Equal(BigInteger.Divide(x, y), (a / b).ToBigInteger());
                Assert.Equal(BigInteger.Remainder(x, y), (a % b).ToBigInteger());
            }
        }
    }

    [Theory]
    [InlineData("var a = 9223372036854775807; a += 1; print(a); a -= 1; print(a, a == 9223372036854775807);", "9223372036854775808\n9223372036854775807 true")]
    [InlineData("var a = 1; for (var i = 1; i <= 25; i += 1) { a *= i; } print(a);", "15511210043330985984000000")]
    [InlineData("int[] v = [9223372036854775807]; v[0] *= 2; v[0] %= 10; print(v);", "[4]")]
    // The same name can have another type after its block ends
    [InlineData("for (var x = 0; x < 2; x += 1) { print(x); } for (x in [\"a\"]) { print(x); } for (x in [5]) { print(x + 1); }", "0\n1\na\n6")]
    [InlineData("var a = 1; int[] v = [2, 3]; swap(a, v[1]); print(a, v); var b = 7; swap(a, b); print(a, b);", "3 [2, 1]\n7 3")]
    [InlineData("int? a = 5; if (a != null) { var b = a + 1; print(b); } a = null; print(a ?? 2);", "6\n2")]
    [InlineData("var a = 1; search { a = choose([2, 3]); if (a == 2) { failure; } } print(a); search { a = 9; failure; } else { print(a); }", "3\n3")]
    [InlineData("map<rational, string> m = map(); m[2] = \"two\"; print(m[2], m[1 + 1]);", "two two")]
    [InlineData("var n = 3; double x = n; rational q = n; expr e = n; print(x, q, e, n * 0.5);", "3.0 3 3 1.5")]
    public void Programs_with_integers(string body, string expected) => Assert.Equal(expected, Moi.Run(body));

    [Fact]
    public void An_int_can_be_a_parameter_that_may_be_null() => Assert.Equal("4 0", Moi.RunProgram("""
        function next(int? n): int {
            return n == null ? 0 : n + 1;
        }

        function main(): void {
            print(next(3), next(null));
        }
        """));
}
