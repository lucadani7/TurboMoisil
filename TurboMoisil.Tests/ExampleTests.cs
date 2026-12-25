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
        [2, 2, 2, 3, 3, 5]
        3
        [0, 2]
        [0, 3, 1, 8, null]
        [0, 2, 1, 3]
        """)]
    [InlineData("calculus",
        """
        3 3 2
        2*ln(x) + ln(y), for x > 0
        ln(x*y), for x > 0, y > 0
        1/2 sqrt(2)/2 sqrt(3)
        1 true
        3*x**2 - 5 60*x**2
        1/x, for x > 0 -2*x*e**(-x**2) (ln(x) + 1)*x**x
        3*x**2*cos(3*x) + 2*x*sin(3*x)
        """)]
    [InlineData("classics",
        """
        [4/5, 7/5]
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
        [0, 1] [2] [3]
        [1.1673039782614187]
        (x - 1)*(x + 1)*(x**2 + 1)
        [1, -5, 6, 0]
        x**2 + x + 1 0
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
        2*sin(x) - sin(2*x) + 2*sin(3*x)/3 - sin(4*x)/2
        [0, 0, (-2*(-1)**k/k, for k in Z)]
        [2*pi**2/3, (4*(-1)**k/k**2, for k in Z), 0]
        4*sin(x)/pi + 4*sin(3*x)/(3*pi) + 4*sin(5*x)/(5*pi)
        [0, 0, (-2*((-1)**k - 1)/(pi*k), for k in Z)]
        -sin(2*pi*x)/pi - sin(4*pi*x)/(2*pi) + 1/2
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
        x**3 + x**2
        x*e**x - e**x
        arctan(x)
        ln(x - 1)/2 - ln(x + 1)/2
        x/2 - sin(2*x)/4
        1/3
        2
        pi/2
        true
        -x**2*cos(x) + 2*x*sin(x) + 2*cos(x)
        -1/2 + e/2
        """)]
    [InlineData("laplace",
        """
        2/s**3, for s > 0
        1/(s - 2), for s > 2
        3/(s**2 + 9), for s > 0
        -arctan(s) + pi/2, for s > 0
        -e**(-t) + 1
        -t*cos(t)/2 + sin(t)/2
        -cos(t) + 1
        2*(s - 2)/((s - 2)**2 + 1)**2, for s > 2
        -(3*cos(2*t) - sin(2*t))*e**(-t)/5 + 3/5
        """)]
    [InlineData("laurent",
        """
        x**2/120 + x/24 + 1/6 + 1/(2*x) + 1/x**2 + 1/x**3
        i*(x - i)/8 + 1/4 - i/(2*(x - i))
        1 + 1/x + 1/(2*x**2) + 1/(6*x**3)
        -1
        1/(a - b)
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
        x**4/24 + x**3/6 + x**2/2 + x + 1
        (x - 1)**3/3 - (x - 1)**2/2 + x - 1
        """)]
    [InlineData("matrices",
        """
        [[m, 5], [3*m, 11]] [[m + 1, 3], [3, 6]] [[2, 4], [6, 8]]
        [[37, 54], [81, 118]] [[-2, 1], [3/2, -1/2]]
        2*m [[m, 0], [1, 2]]
        [[1/m, -1/(2*m)], [0, 1/2]], for m ≠ 0
        [2, 1]
        [(1/(m + 1), for m ≠ -1, m ≠ 1), (1/(m + 1), for m ≠ -1, m ≠ 1)]
        []
        [[-4], [9/2]]
        [[-2/m, 1/2 + 1/m], [3/(2*m), -1/4 - 3/(4*m)]], for m ≠ 0
        [1, 3] [[1, 1]]
        [[[-1, 1], [1, 1]], [[1, 0], [0, 3]]]
        [[cos(t), sin(t)], [-sin(t), cos(t)]]
        [-4, 9/2]
        -43
        """)]
    [InlineData("ode",
        """
        C1*cos(t) + C2*sin(t) + 1
        -cos(t) + 1
        5*e**(a*t)
        t**3 + 3*t**2
        1/(e**(-t) + 1)
        tan(C + t)
        C1*cos(t) + C2*sin(t) + t*sin(t) + cos(t)*ln(cos(t))
        e**(3*t)/2 - e**(2*t) + e**t/2
        """)]
    [InlineData("quicksort",
        """
        [1, 2, 5, 7, 9]
        """)]
    [InlineData("recurrences",
        """
        -sqrt(5)*(1/2 - sqrt(5)/2)**n/5 + sqrt(5)*(1/2 + sqrt(5)/2)**n/5
        832040
        C1*cos(pi*n/2) + C2*sin(pi*n/2)
        2**n - 1
        z/(z - 2), for |z| > 2
        -z/(a - z), for |z| > |a|
        z*(2*z - 1)/(2*(z**2 - z + 1)), for |z| > 1
        n
        2**n/2, for n ≠ 0
        -2**n + 3**n
        """)]
    [InlineData("sieve",
        """
        [2, 3, 5, 7, 11, 13, 17, 19, 23, 29, 31, 37, 41, 43, 47]
        """)]
    [InlineData("special",
        """
        24 sqrt(pi) 15*sqrt(pi)/8
        24.0
        3*x**2/2 - 1/2
        0 2/5
        true true
        35*x**4/8 - 15*x**2/4 + 3/8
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
        2*sqrt(2) sqrt(6) 2*i
        -1 + sqrt(2) 5 + i
        3.141592653589793 1.4142135623730951
        2*sqrt(5)
        x**2 + 3*x - 10 0
        x**3 + 3*x**2*y + 3*x*y**2 + y**3
        x + 1, for x ≠ 1
        ["x ≠ 0", "x ≠ 2"]
        true
        6*sqrt(2)
        2/(x**2 - 1)
        """)]
    [InlineData("trigonometry",
        """
        [(pi/2 + 2*k*pi, for k in Z)]
        [(-pi/3 + 2*k*pi, for k in Z), (pi/3 + 2*k*pi, for k in Z)]
        [pi/2, 5*pi/2]
        [pi/6, pi/2, 5*pi/6, 3*pi/2]
        [2]
        pi/2 5*pi/2
        pi/6 pi/2 pi/4 sqrt(-x**2 + 1), for x ≥ -1, x ≤ 1
        1/(x**2 + 1)
        [(2*k*pi, for k in Z), (pi/2 + 2*k*pi, for k in Z)]
        """)]
    [InlineData("systems",
        """
        [[-4, -3], [-3, -4], [3, 4], [4, 3]]
        [[3, 4], [4, 3]]
        [[-2, 1, 3], [-2, 3, 1], [1, -2, 3], [1, 3, -2], [3, -2, 1], [3, 1, -2]]
        [[s/2 + sqrt(s**2 - 4*p)/2, s/2 - sqrt(s**2 - 4*p)/2], [s/2 - sqrt(s**2 - 4*p)/2, s/2 + sqrt(s**2 - 4*p)/2]]
        [[2, 1]]
        []
        [[5/2 - sqrt(23)*i/2, 5/2 + sqrt(23)*i/2], [5/2 + sqrt(23)*i/2, 5/2 - sqrt(23)*i/2]]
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
        Assert.Equal(expected, Moi.RunProgram(File.ReadAllText(Path.Combine(Folder, $"{name}.moi"))), ignoreLineEndingDifferences: true);

    [Fact]
    public void Every_example_runs()
    {
        var files = Directory.GetFiles(Folder, "*.moi");
        Assert.NotEmpty(files);
        foreach (var file in files) Moi.RunProgram(File.ReadAllText(file));
    }
}
