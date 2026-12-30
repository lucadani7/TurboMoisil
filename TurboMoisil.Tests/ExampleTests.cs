namespace TurboMoisil.Tests;

/// <summary>Runs the files from Examples, which are copied next to the tests.</summary>
public class ExampleTests
{
    private static readonly string Folder = Path.Combine(AppContext.BaseDirectory, "Examples");

    [Theory]
    [InlineData("algorithms",
        """
        [1, 2, 5, 7, 9]
        [2, 3, 5, 7, 11, 13, 17, 19, 23, 29]
        {2: 3, 3: 2, 5: 1}
        3
        [0, 2]
        [0, 3, 1, 8, null]
        [0, 2, 1, 3]
        """)]
    [InlineData("calculus",
        """
        3 3 2
        2 * ln(x) + ln(y), for x > 0
        ln(x * y), for x > 0, y > 0
        1/2 sqrt(2) / 2 sqrt(3)
        1 true
        3 * x ** 2 - 5 60 * x ** 2
        1 / x, for x > 0 -2 * x * e ** (-x ** 2) (ln(x) + 1) * x ** x
        3 * x ** 2 * cos(3 * x) + 2 * x * sin(3 * x)
        """)]
    [InlineData("classics",
        """
        [0.8, 1.4]
        [[1, 2, 3], [1, 3, 2], [2, 1, 3], [2, 3, 1], [3, 1, 2], [3, 2, 1]]
        [["a", "b"], ["a", "c"], ["b", "c"]]
        92
        1023
        [7, 8, 8]
        [0, 1, 3, 4]
        [4, -1, 3]
        ((A1 * A2) * A3)
        23
        """)]
    [InlineData("collections",
        """
        true false
        {"ana": 2, "are": 1, "mere": 1}
        [1, 200]
        [2, 300]
        [3, 100]
        {1, 2, 3} {1, 2, 3, 4} {3} {1, 2}
        """)]
    [InlineData("equations",
        """
        [-5, 2]
        [] [-i, i]
        [3] [1/2, 3] [-sqrt(2), 1/2, sqrt(2), 3]
        [2 ** (2/3) + 2 ** (1/3)] [-2 * cos(pi / 9), 2 * sin(pi / 18), 2 * cos(2 * pi / 9)]
        [0, 1] [2] [3]
        [1.1673039782614187]
        (x - 1) * (x + 1) * (x ** 2 + 1)
        [1, -5, 6, 0]
        x ** 2 + x + 1 0
        [1, 2, 3]
        """)]
    [InlineData("expressions",
        """
        8
        -9
        512
        true
        2
        found
        """)]
    [InlineData("fourier",
        """
        2 * sin(x) - sin(2 * x) + 2 * sin(3 * x) / 3 - sin(4 * x) / 2
        [0, 0, (-2 * (-1) ** k / k, for k in Z)]
        [2 * pi ** 2 / 3, (4 * (-1) ** k / k ** 2, for k in Z), 0]
        4 * sin(x) / pi + 4 * sin(3 * x) / (3 * pi) + 4 * sin(5 * x) / (5 * pi)
        [0, 0, (-2 * ((-1) ** k - 1) / (pi * k), for k in Z)]
        -sin(2 * pi * x) / pi - sin(4 * pi * x) / (2 * pi) + 1/2
        [0, (0, for k ≠ 2), (0, for k ≠ 2)]
        [10+0i, -2+2i, -2+0i, -2-2i]
        [1+0i, 2+0i, 3+0i, 4+0i]
        """)]
    [InlineData("geometry",
        """
        (20/11, 35/11)
        [7, -4, 0]
        0
        false
        6
        [(0, 0), (4, 0), (4, 4), (0, 4)]
        """)]
    [InlineData("graphs",
        """
        [2, 3]
        [[2, 3]]
        [2, 1, 0, 2, 3, 4, 5, 3]
        false
        5
        [[0, 0], [1, 0], [1, 1], [1, 2], [2, 2]]
        """)]
    [InlineData("integrals",
        """
        x ** 3 + x ** 2
        x * e ** x - e ** x
        arctan(x)
        ln(x - 1) / 2 - ln(x + 1) / 2
        x / 2 - sin(2 * x) / 4
        1/3
        2
        pi / 2
        true
        -x ** 2 * cos(x) + 2 * x * sin(x) + 2 * cos(x)
        -1/2 + e / 2
        """)]
    [InlineData("laplace",
        """
        2 / s ** 3, for s > 0
        1 / (s - 2), for s > 2
        3 / (s ** 2 + 9), for s > 0
        -arctan(s) + pi / 2, for s > 0
        -e ** (-t) + 1
        -t * cos(t) / 2 + sin(t) / 2
        -cos(t) + 1
        2 * (s - 2) / ((s - 2) ** 2 + 1) ** 2, for s > 2
        -(3 * cos(2 * t) - sin(2 * t)) * e ** (-t) / 5 + 3/5
        """)]
    [InlineData("laurent",
        """
        x ** 2 / 120 + x / 24 + 1/6 + 1 / (2 * x) + 1 / x ** 2 + 1 / x ** 3
        i * (x - i) / 8 + 1/4 - i / (2 * (x - i))
        1 + 1 / x + 1 / (2 * x ** 2) + 1 / (6 * x ** 3)
        -1
        1 / (a - b)
        -1
        e
        1/6
        """)]
    [InlineData("limits",
        """
        1
        e
        -infinity infinity
        1/2
        0
        1/2
        1
        1
        -1
        x ** 4 / 24 + x ** 3 / 6 + x ** 2 / 2 + x + 1
        (x - 1) ** 3 / 3 - (x - 1) ** 2 / 2 + x - 1
        """)]
    [InlineData("matrices",
        """
        [[m, 5], [3 * m, 11]] [[m + 1, 3], [3, 6]] [[2, 4], [6, 8]]
        [[37, 54], [81, 118]] [[-2, 1], [3/2, -1/2]]
        2 * m [[m, 0], [1, 2]]
        [[1 / m, -1 / (2 * m)], [0, 1/2]], for m ≠ 0
        [2, 1]
        [(1 / (m + 1), for m ≠ -1, m ≠ 1), (1 / (m + 1), for m ≠ -1, m ≠ 1)]
        []
        [[-4], [9/2]]
        [[-2 / m, 1/2 + 1 / m], [3 / (2 * m), -1/4 - 3 / (4 * m)]], for m ≠ 0
        [1, 3] [[1, 1]]
        [[[-1, 1], [1, 1]], [[1, 0], [0, 3]]]
        [[cos(t), sin(t)], [-sin(t), cos(t)]]
        [-4, 9/2]
        -43
        """)]
    [InlineData("ode",
        """
        C1 * cos(t) + C2 * sin(t) + 1
        -cos(t) + 1
        5 * e ** (a * t)
        t ** 3 + 3 * t ** 2
        1 / (e ** (-t) + 1)
        tan(C + t)
        C1 * cos(t) + C2 * sin(t) + t * sin(t) + cos(t) * ln(cos(t))
        e ** (3 * t) / 2 - e ** (2 * t) + e ** t / 2
        """)]
    [InlineData("quicksort",
        """
        [1, 2, 5, 7, 9]
        """)]
    [InlineData("recurrences",
        """
        -sqrt(5) * (1/2 - sqrt(5) / 2) ** n / 5 + sqrt(5) * (1/2 + sqrt(5) / 2) ** n / 5
        832040
        C1 * cos(pi * n / 2) + C2 * sin(pi * n / 2)
        2 ** n - 1
        z / (z - 2), for |z| > 2
        -z / (a - z), for |z| > |a|
        z * (2 * z - 1) / (2 * (z ** 2 - z + 1)), for |z| > 1
        n
        2 ** n / 2, for n ≠ 0
        -2 ** n + 3 ** n
        """)]
    [InlineData("sieve",
        """
        [2, 3, 5, 7, 11, 13, 17, 19, 23, 29, 31, 37, 41, 43, 47]
        """)]
    [InlineData("special",
        """
        24 sqrt(pi) 15 * sqrt(pi) / 8
        24.0
        3 * x ** 2 / 2 - 1/2
        0 2/5
        true true
        35 * x ** 4 / 8 - 15 * x ** 2 / 4 + 3/8
        """)]
    [InlineData("statements",
        """
        22
        weekend
        """)]
    [InlineData("steps",
        """
        [1, 2, 5, 7, 9]
        6
        [0, 3, 1, null]
        [2, 3, 5, 7, 11, 13, 17, 19, 23, 29]
        """)]
    [InlineData("symbolic",
        """
        2 * sqrt(2) sqrt(6) 2 * i
        -1 + sqrt(2) 5 + i
        3.141592653589793 1.4142135623730951
        2 * sqrt(5)
        x ** 2 + 3 * x - 10 0
        x ** 3 + 3 * x ** 2 * y + 3 * x * y ** 2 + y ** 3
        x + 1, for x ≠ 1
        ["x ≠ 0", "x ≠ 2"]
        true
        6 * sqrt(2)
        2 / (x ** 2 - 1)
        """)]
    [InlineData("trigonometry",
        """
        [(pi / 2 + 2 * k * pi, for k in Z)]
        [(-pi / 3 + 2 * k * pi, for k in Z), (pi / 3 + 2 * k * pi, for k in Z)]
        [pi / 2, 5 * pi / 2]
        [pi / 6, pi / 2, 5 * pi / 6, 3 * pi / 2]
        [2]
        pi / 2 5 * pi / 2
        pi / 6 pi / 2 pi / 4 sqrt(-x ** 2 + 1), for x ≥ -1, x ≤ 1
        1 / (x ** 2 + 1)
        [(2 * k * pi, for k in Z), (pi / 2 + 2 * k * pi, for k in Z)]
        """)]
    [InlineData("systems",
        """
        [[-4, -3], [-3, -4], [3, 4], [4, 3]]
        [[3, 4], [4, 3]]
        [[-2, 1, 3], [-2, 3, 1], [1, -2, 3], [1, 3, -2], [3, -2, 1], [3, 1, -2]]
        [[s / 2 + sqrt(s ** 2 - 4 * p) / 2, s / 2 - sqrt(s ** 2 - 4 * p) / 2], [s / 2 - sqrt(s ** 2 - 4 * p) / 2, s / 2 + sqrt(s ** 2 - 4 * p) / 2]]
        [[2, 1]]
        []
        [[5/2 - sqrt(23) * i / 2, 5/2 + sqrt(23) * i / 2], [5/2 + sqrt(23) * i / 2, 5/2 - sqrt(23) * i / 2]]
        [[3, 4], [4, 3]]
        [[-sqrt(3), sqrt(3)], [-1, -1], [1, 1], [sqrt(3), -sqrt(3)]]
        """)]
    [InlineData("texts",
        """
        12 T Moi Moisil
        TURBO MOISIL turbo moisil lisioM obruT
        true 8 10 null
        2 bANANa
        afine, mere, pere, struguri, șofran, Zmeură
        true true
        65 B true true
        42 0 2.5
        11111101010 FF 10
        true anana
        true a3b1c2
        Yhql, ylgl, ylfl = Veni, vidi, vici
        {"a": "0", "b": "110", "c": "100", "d": "101", "r": "111"}
        1010
        """)]
    [InlineData("input",
        """
        {"Ana": 29/3, "Mihai": 7.5, "Ștefan": 9.5}
        7.05
        Turbo Moisil can read
        60
        """)]
    [InlineData("course",
        """
        23/3 7 2 * 3 / 6 + 2 1 + -
        [4, 5, 2, 20, 19]
        115
        1
        [1, 2, 4, 7, 14, 28] 24 56
        [0, 1]
        [1, 3, 2]
        [2, 1, 3]
        [2, 3, 1]
        [3, 1, 2]
        [3, 2, 1]
        1 3 [3, 1, 2] 2
        [2, 3, 1]
        [1, 3, 2]
        [4, 3, 1, 0] [1, 3, 1, 2, 1] true
        [0, 1, 3, 4, 0]
        """)]
    [InlineData("random",
        """
        4 6
        ["Ana", "Vlad", "Ioana", "Mihai"]
        [958, 997, 981, 1058, 1003, 1003]
        3.145
        """)]
    [InlineData("genetic",
        """
        [3, 4]
        [123456, -98765]
        99
        [17]
        """)]
    [InlineData("numbers",
        """
        7 3.5 5
        2 3 3
        -3 -2 -3
        26/3 8.67 8.6667
        34 5040 8.5
        2432902008176640000
        3141592653589793238462643383279
        6 * x (x - 1) * (x + 1)
        sqrt(x ** 2) [-2, 4]
        """)]
    [InlineData("stirling",
        """
        x ** 4 - 6 * x ** 3 + 11 * x ** 2 - 6 * x
        0 0
        1 -6
        2 11
        3 -6
        4 1
        11
        7
        7
        [0, 1] 1
        [0, 1, 1] 2
        [0, 1, 3, 1] 5
        [0, 1, 7, 6, 1] 15
        [0, 1, 15, 25, 10, 1] 52
        11
        """)]
    [InlineData("newton",
        """
        a ** 4 + 4 * a ** 3 * b + 6 * a ** 2 * b ** 2 + 4 * a * b ** 3 + b ** 4
        [x ** 4, 8 * x ** 3, 24 * x ** 2, 32 * x, 16]
        -1080 * x ** 2
        term 7 is 84, for x ≠ 0
        1024 1024
        120 2432902008176640000 120
        0 1 1
        1 1 1
        2 2 2
        3 5 5
        4 15 14
        5 52 42
        6 203 132
        """)]
    [InlineData("combinatorics",
        """
        83160
        720 44
        [[1, 1, 2], [1, 2, 1], [2, 1, 1]]
        [["a", "a"], ["a", "b"], ["a", "c"], ["b", "b"], ["b", "c"], ["c", "c"]]
        [[1, 3], [1, 4], [2, 3], [2, 4]]
        ["((()))", "(()())", "(())()", "()(())", "()()()"] true
        ["000", "001", "011", "010", "110", "111", "101", "100"]
        [[1, 3, 2], [4, 5]] 3 -1
        49 [2, 0, 1, 4, 3]
        31
        36 11
        74
        """)]
    [InlineData("constants",
        """
        6 690285631
        -3 21
        [[0, 0, 1], [1, 0, 1], [1, 1, 0]]
        [[7, 7, 1], [1, 7, 1], [1, 1, 0]]
        true [5, 8, 2, 9, 2]
        5 [8, 2, 9, 2]
        2 [8, 9]
        []
        """)]
    [InlineData("loops",
        """
        do ... while
        1 4
        Collatz: 111 steps
        [10, 15, 20, 30, 20]
        10 [15, 20, 30, 20]
        2 [15, 30]
        true false true true
        """)]
    [InlineData("classes",
        """
        Student(name: "Ana", mark: 10) 8
        Ana
        Dan 8
        Mia 8
        Ana 10
        9 10 false
        3 Node(value: 3, next: Node(value: 2, next: Node(value: 1, next: null)))
        true false
        30 120
        """)]
    [InlineData("lists",
        """
        [9, 1, 16, 25]
        [9, 16]
        [3, -1, 4, -5]
        [2, 3, 5, 7, 11, 13, 17, 19, 23, 29]
        11/6
        ["M", "O", "S", "L"]
        [[1, 2, 3], [2, 4, 6]]
        ["Ana", "Mia"]
        [1, 2 * t, 3 * t ** 2]
        """)]
    [InlineData("search",
        """
        [1, 3, 5, 0, 2, 4]
        queens: [1, 3, 5, 0, 2, 4]
        queens: [2, 5, 1, 4, 0, 3]
        queens: [3, 0, 4, 1, 5, 2]
        queens: [4, 2, 0, 5, 3, 1]
        4 solutions
        3 4 5
        5 12 13
        6 8 10
        8 15 17
        9 12 15
        2 colors: null
        3 colors: [0, 1, 0, 1, 2]
        """)]
    [InlineData("bases",
        """
        11111101010 3752 7EA
        2026 2026
        11111101010 65
        -20140
        ["1100100", "10201", "1210", "400", "244", "202", "144", "121", "100"]
        10000000000000000000000000
        11.1 0.0(0011) 0.(3)
        0.1 0.(3)
        37
        0.0(01)
        """)]
    [InlineData("help",
        """
        gcd(int a, int b): int
        The greatest common divisor of two integers, by Euclid's algorithm.
        Example:
            print(gcd(48, 18));
        Result:
            6

        insert(T[] v, int position, T value): void, where the elements from that position move to the right
        Puts a value at a position of a list. The elements from there on move to the right.
        Example:
            int[] v = [1, 3];
            insert(v, 1, 2);
            print(v);
        Result:
            [1, 2, 3]

        average(int[] v): rational
        A function of this program.
        """)]
    [InlineData("dates",
        """
        1867-06-19 was a Wednesday
        1867-09-27 1866-11-19
        2024-02-29
        43 days
        29 false true
        [1900-09-12, 1906-01-10, 1912-06-23] true
        [2, 3, 11]
        100000000000000000001-01-01
        gregorian  5 February 1859
        julian     24 January 1859
        hebrew     1 Adar I 5619
        coptic     29 Tobi 1575
        9 Thermidor 2 and 31 December, Juche 113
        1900    28
        2000    29
        2024    29
        """)]
    [InlineData("trees",
        """
        2
        5
        19
        false 2
        ["mar", "mare", "mere", "munte"]
        1
        """)]
    public void Prints_the_expected_output(string name, string expected) =>
        Assert.Equal(expected, RunExample(Path.Combine(Folder, $"{name}.moi")), ignoreLineEndingDifferences: true);

    [Fact]
    public void Examples_have_no_warnings()
    {
        foreach (var file in Directory.GetFiles(Folder, "*.moi")) Assert.Equal("[]", EditorSupport.Check(File.ReadAllText(file)));
    }

    [Fact]
    public void Every_example_runs()
    {
        var files = Directory.GetFiles(Folder, "*.moi");
        Assert.NotEmpty(files);
        foreach (var file in files) RunExample(file);
    }

    // Some examples have their data in a file with the same name
    private static string RunExample(string file)
    {
        var data = Path.ChangeExtension(file, ".in");
        return Moi.RunProgram(File.ReadAllText(file), File.Exists(data) ? File.ReadAllText(data) : "");
    }
}
