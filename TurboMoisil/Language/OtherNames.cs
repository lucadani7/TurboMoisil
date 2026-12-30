namespace TurboMoisil.Language;

/// <summary>What to use here instead of functions that people know from PHP, Python, Java, C#, C++, JavaScript or MATLAB.</summary>
public static class OtherNames
{
    /// <summary>These exist here for other collections, but in other languages they also work for lists.</summary>
    public static readonly IReadOnlyDictionary<string, string> ForLists = new Dictionary<string, string>
    {
        ["push"] = "append",
        ["add"] = "append",
        ["pop"] = "removeAt(v, len(v) - 1)"
    };

    private static readonly Dictionary<string, string> Names = Collect(
        ("print", "echo println printf puts write writeln cout"),
        ("readLine, or readInt for a number", "input scanf cin gets fgets scanner"),
        ("readInt", "nextInt"),
        ("readLine", "nextLine readln"),

        // Texts
        ("len", "strlen length size sizeof mb_strlen"),
        ("indexOf", "strpos mb_strpos find findIndex array_search"),
        ("lastIndexOf", "strrpos rfind"),
        ("contains, or the operator in", "str_contains includes has"),
        ("the operator in: x in v", "in_array"),
        ("substring, where the last number is a position and not a length", "substr mb_substr"),
        ("substring for a text, or copyOfRange for a list", "slice"),
        ("join, where the list comes first", "implode"),
        ("split, where the text comes first", "explode"),
        ("replace, where the text comes first", "str_replace"),
        ("replace", "replaceAll"),
        ("toUpper", "strtoupper upper toUpperCase"),
        ("toLower", "strtolower lower toLowerCase"),
        ("trim", "strip"),
        ("repeat", "str_repeat"),
        ("reverse", "strrev array_reverse reversed"),
        ("padLeft", "padStart rjust"),
        ("padRight", "padEnd ljust"),
        ("code", "ord charCodeAt"),
        ("char", "chr fromCharCode"),
        ("concat", "str toString to_string strval strcat"),
        ("parseInt for a text, or int for a number", "intval toInt stoi atoi"),
        ("parseDouble for a text, or double for a number", "float floatval toDouble parseFloat stod atof"),

        // Lists
        ("makeList(n, 0)", "zeros array_fill newArray"),
        ("a list between brackets: [1, 2, 3]", "listOf arrayOf asList array"),
        ("append", "push_back array_push emplace_back"),
        ("+ between the lists", "array_merge extend addAll"),
        ("insert(v, 0, x)", "array_unshift unshift push_front"),
        ("removeAt(v, 0)", "array_shift shift pop_front"),
        ("removeAt(v, len(v) - 1)", "array_pop pop_back"),
        ("removeAt", "splice erase"),
        ("copyOfRange", "array_slice subList"),
        ("copyOf", "clone deepcopy"),
        ("a list rule: [x for (x in v) if (x > 0)]", "filter array_filter"),
        ("a list rule: [x ** 2 for (x in v)]", "array_map"),
        ("unique", "array_unique distinct"),
        ("sum", "array_sum accumulate"),
        ("product", "array_product prod"),
        ("sort", "sorted asort"),
        ("sortBy", "usort orderBy"),
        ("max", "max_element"),
        ("min", "min_element"),
        ("containsKey, or the operator in", "array_key_exists has_key"),
        ("keys", "array_keys keySet"),
        ("values", "array_values"),
        ("a test with != null", "isset is_null"),

        // Statistics
        ("mean", "average avg"),
        ("modes", "mode multimode"),
        ("quantile", "percentile quantiles nanquantile"),
        ("frequencies", "Counter frequency array_count_values value_counts"),
        ("standardDeviation, or sampleStandardDeviation for a sample", "stdev std stddev pstdev sd standard_deviation"),
        ("variance, or sampleVariance for a sample", "pvariance"),
        ("covariance", "cov"),
        ("correlation", "corr corrcoef cor"),
        ("linearRegression", "linear_regression polyfit linregress"),
        ("geometricMean", "geometric_mean gmean"),
        ("harmonicMean", "harmonic_mean hmean"),

        // Numbers
        ("the operator **", "pow power"),
        ("mod", "floorMod"),
        ("arcsin", "asin"),
        ("arccos", "acos"),
        ("arctan", "atan"),
        ("log(x, 10)", "log10"),
        ("log(x, 2)", "log2"),
        ("random", "rand mt_rand randint randrange"),
        ("randomSeed", "seed srand"),
        ("printTable", "table console_table disp"),
        ("readFrom", "fopen open ifstream freopen"),
        ("readLines", "readAllLines readlines file file_get_contents readFile"),
        ("printTo", "fprintf fwrite file_put_contents writeFile writeAllText ofstream"),
        ("fileExists", "file_exists isfile exists"),
        ("timeInSeconds", "currentTimeMillis nanoTime clock time microtime hrtime perf_counter tic toc"),
        ("binomial", "nCr comb nchoosek"),

        // Exact mathematics
        ("diff", "derivative"),
        ("integral", "integrate"),
        ("substitute", "subs subst"),
        ("determinant", "det"),
        ("inverse", "inv invert"),
        ("eigenvalues", "eig"));

    /// <summary>What to use instead of a function, or null if the name is not a known one.</summary>
    public static string? Find(string name) => Names.GetValueOrDefault(name);

    public static IEnumerable<string> All => Names.Keys;

    private static Dictionary<string, string> Collect(params (string Ours, string Others)[] rows) =>
        rows.SelectMany(row => row.Others.Split(' ').Select(other => (other, row.Ours))).ToDictionary(pair => pair.other, pair => pair.Ours);
}
