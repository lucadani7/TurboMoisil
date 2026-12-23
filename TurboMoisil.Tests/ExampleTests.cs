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
    [InlineData("expressions",
        """
        8
        -9
        512
        true
        2
        found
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
    [InlineData("quicksort",
        """
        [1, 2, 5, 7, 9]
        """)]
    [InlineData("sieve",
        """
        [2, 3, 5, 7, 11, 13, 17, 19, 23, 29, 31, 37, 41, 43, 47]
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
        2*sqrt(2) sqrt(6) 2*I
        -1 + sqrt(2) 5 + I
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
