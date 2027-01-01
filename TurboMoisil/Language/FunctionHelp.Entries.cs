namespace TurboMoisil.Language;

public static partial class FunctionHelp
{
    // The tests run each example and compare it with its result, and check that no function is missing
    private static readonly Dictionary<string, Entry> Entries = new()
    {
        ["abs"] = new(
            "Gives a number without its sign. For a complex number, it is the distance from 0.",
            "print(abs(-3), abs(2.5));",
            "3 2.5"),
        ["activitySelection"] = new(
            "Chooses the largest number of activities that do not overlap. The result has their positions in the lists.",
            "print(activitySelection([1, 3, 0, 5], [4, 5, 6, 7]));",
            "[0, 3]"),
        ["add"] = new(
            "Puts a value in a set, or a word in a trie. The result tells if it was new.",
            """
            var s = set([1, 2]);
            print(add(s, 3), add(s, 1), s);
            """,
            "true false {1, 2, 3}"),
        ["addDays"] = new(
            "The date after a number of days, or before it for a negative number.",
            "print(addDays(date(2024, 2, 28), 2), addDays(date(2024, 1, 1), -1));",
            "2024-03-01 2023-12-31"),
        ["addEdge"] = new(
            "Adds an edge to a graph. Without a cost, the cost is 1.",
            """
            var g = graph(3);
            addEdge(g, 0, 1);
            addEdge(g, 1, 2, 5);
            print(g);
            """,
            "graph(3) {0-1: 1, 1-2: 5}"),
        ["addMonths"] = new(
            "The date after a number of months, or before it for a negative number. If the new month is too short, the result is its last day.",
            "print(addMonths(date(2024, 1, 31), 1), addMonths(date(2024, 1, 31), -2));",
            "2024-02-29 2023-11-30"),
        ["append"] = new(
            "Puts a value at the end of a list.",
            """
            int[] v = [1, 2];
            append(v, 3);
            print(v);
            """,
            "[1, 2, 3]"),
        ["arccos"] = new(
            "The angle, in radians, that has the given cosine.",
            "print(arccos(0));",
            "pi / 2"),
        ["arcsin"] = new(
            "The angle, in radians, that has the given sine.",
            "print(arcsin(1));",
            "pi / 2"),
        ["arctan"] = new(
            "The angle, in radians, that has the given tangent.",
            "print(arctan(1));",
            "pi / 4"),
        ["areEquivalent"] = new(
            "Whether two formulas have the same value for all the values of their symbols. The operator == only asks if they are written in the same way.",
            """
            symbol p;
            symbol q;
            print(areEquivalent(implies(p, q), !p || q), areEquivalent(p, q));
            """,
            "true false"),
        ["arrangements"] = new(
            "All the ordered choices of k elements from a list.",
            "print(arrangements([1, 2, 3], 2));",
            "[[1, 2], [1, 3], [2, 1], [2, 3], [3, 1], [3, 2]]"),
        ["assert"] = new(
            "Stops the program with a message if the condition is false. It is for things that must always be true.",
            """
            int mark = 9;
            assert(mark <= 10, "a mark is at most 10");
            print("fine");
            """,
            "fine"),
        ["bayes"] = new(
            "The chance of each cause, after something was observed. The first list has the chance of each cause without knowing that, and the second one how likely the observation is for each cause. In the example, 1% of the people are ill, and a test finds 99% of them, but it is also wrong for 5% of the healthy ones. After a positive test, the chance to be ill is only 1/6.",
            "print(bayes([percent(1), percent(99)], [percent(99), percent(5)]));",
            "[1/6, 5/6]"),
        ["bell"] = new(
            "The Bell number: in how many ways n elements can be put in groups.",
            "print(bell(4));",
            "15"),
        ["bellmanFord"] = new(
            "The smallest cost from a node to each of the others, or null where there is no way. Costs can be negative.",
            """
            var g = digraph(3);
            addEdge(g, 0, 1, 4);
            addEdge(g, 0, 2, 5);
            addEdge(g, 2, 1, -3);
            print(bellmanFord(g, 0));
            """,
            "[0, 2, 5]"),
        ["besselJ"] = new(
            "The Bessel function of the first kind.",
            "print(besselJ(0, 0));",
            "1.0"),
        ["besselY"] = new(
            "The Bessel function of the second kind.",
            "print(round(besselY(0, 1), 4));",
            "0.0883"),
        ["bfs"] = new(
            "Visits a graph level by level, from the nearest nodes to the farthest. The result has the nodes in the order of the visit.",
            """
            var g = graph(3);
            addEdge(g, 0, 1, 4);
            addEdge(g, 0, 2, 1);
            addEdge(g, 2, 1, 2);
            print(bfs(g, 0));
            """,
            "[0, 1, 2]"),
        ["binarySearch"] = new(
            "Finds the position of a value in a sorted list by halving it again and again, or null if it is not there.",
            "print(binarySearch([1, 3, 5, 7], 5), binarySearch([1, 3], 2));",
            "2 null"),
        ["binomial"] = new(
            "In how many ways k elements can be chosen from n, without order.",
            "print(binomial(5, 2));",
            "10"),
        ["binomialDistribution"] = new(
            "How many trials succeed, if there are some independent ones with the same chance p, like the heads in 10 throws of a coin.",
            """
            var heads = binomialDistribution(10, percent(50));
            print(probability(heads, 3), mean(heads), variance(heads));
            """,
            "15/128 5 2.5"),
        ["binomialMod"] = new(
            "The binomial coefficient modulo a prime, by the theorem of Lucas. It works even for very large n.",
            "print(binomialMod(10, 3, 7));",
            "1"),
        ["binomialTerms"] = new(
            "The terms of (a + b) ** n, by Newton's binomial theorem.",
            """
            symbol x;
            print(binomialTerms(x, 2, 3));
            """,
            "[x ** 3, 6 * x ** 2, 12 * x, 8]"),
        ["bipartition"] = new(
            "Splits the nodes of a graph in two groups, so that every edge goes from one to the other. The result is null if this is not possible.",
            """
            var g = graph(3);
            addEdge(g, 0, 1);
            addEdge(g, 1, 2);
            print(bipartition(g));
            """,
            "[[0, 2], [1]]"),
        ["bitset"] = new(
            "Creates an empty set of indexes, which works like a long row of true and false values.",
            """
            var b = bitset();
            b[3] = true;
            print(b, b[3], b[4]);
            """,
            "{3} true false"),
        ["bubbleSort"] = new(
            "Sorts a list by swapping neighbors that are in the wrong order.",
            """
            int[] v = [3, 1, 2];
            bubbleSort(v);
            print(v);
            """,
            "[1, 2, 3]"),
        ["caesar"] = new(
            "Moves each letter of a text by some places in the alphabet. A negative shift decodes it.",
            "print(caesar(\"abc xyz\", 3), caesar(\"def abc\", -3));",
            "def abc abc xyz"),
        ["calendar"] = new(
            "Opens a calendar in the terminal, at the current month or at a given one. The keys: n and p for the next and the previous month, g for a year, t for today, q to leave. The arrows also work.",
            "calendar(1867, 6);",
            """
            ==============================
                  June 1867
            ==============================
              Mo  Tu  We  Th  Fr  Sa  Su
                                   1   2
               3   4   5   6   7   8   9
              10  11  12  13  14  15  16
              17  18  19  20  21  22  23
              24  25  26  27  28  29  30

            ------------------------------
             [n] Next | [p] Prev | [g] Year
             [t] Today| [q] Exit
            ------------------------------
            """),
        ["cardinality"] = new(
            "How many bits are set in a bitset.",
            """
            var b = bitset();
            b[2] = true;
            b[7] = true;
            print(cardinality(b));
            """,
            "2"),
        ["cartesianProduct"] = new(
            "All the lists with one element from each of the given lists.",
            "print(cartesianProduct([[1, 2], [3, 4]]));",
            "[[1, 3], [1, 4], [2, 3], [2, 4]]"),
        ["catalan"] = new(
            "The Catalan number: in how many ways n pairs of parentheses can be written correctly.",
            "print(catalan(3));",
            "5"),
        ["ceil"] = new(
            "Rounds a number up to an integer.",
            "print(ceil(2.1), ceil(-2.9));",
            "3 -2"),
        ["char"] = new(
            "The character with a given Unicode code.",
            "print(char(65));",
            "A"),
        ["characteristicPolynomial"] = new(
            "The polynomial whose solutions are the eigenvalues of a matrix.",
            """
            symbol x;
            print(characteristicPolynomial([[2, 1], [1, 2]], x));
            """,
            "x ** 2 - 4 * x + 3"),
        ["checkProof"] = new(
            "Whether a proof by natural deduction from texts is correct, for example one from a file. For a proof of your own, write proof { ... } in the program, which is checked before it runs. Each text is a line, written as inside proof { ... }. After showSteps(), it explains each wrong line. With the premises and the conclusion of an exercise, the last line must be exactly that.",
            """
            symbol p;
            symbol q;
            var lines = [
                "[p && q] |- p && q by premise",
                "[p && q] |- p by andE1(1)"
            ];
            print(checkProof(lines), checkProof(lines, [p && q], q));
            """,
            "true false"),
        ["chineseRemainder"] = new(
            "The smallest number with the given remainders, or null if there is none. Here it gives 2 when divided by 3, and 3 when divided by 5.",
            "print(chineseRemainder([2, 3], [3, 5]));",
            "8"),
        ["choose"] = new(
            "Takes a value from a collection so that the search succeeds. It is used inside search, where failure goes back to the last choice.",
            """
            search {
                var x = choose(range(1, 10));
                if (x ** 2 != 49) {
                    failure;
                }
                print(x);
            }
            """,
            "7"),
        ["clauses"] = new(
            "The clauses of the conjunctive normal form of a formula, each as a list of symbols and negated symbols.",
            """
            symbol p;
            symbol q;
            symbol r;
            print(clauses(implies(p, q) && r));
            """,
            "[[!p, q], [r]]"),
        ["clear"] = new(
            "Takes everything out of a list or another collection. Other names of the same collection see it empty too.",
            """
            int[] v = [1, 2, 3];
            clear(v);
            print(v, isEmpty(v));
            """,
            "[] true"),
        ["clearScreen"] = new(
            "Clears the terminal. It does nothing when the output goes to a file.",
            """
            clearScreen();
            print("a clean screen");
            """,
            "a clean screen"),
        ["code"] = new(
            "The Unicode code of a character.",
            "print(code(\"A\"));",
            "65"),
        ["coefficients"] = new(
            "The coefficients of a polynomial, from the largest power to the smallest.",
            """
            symbol x;
            print(coefficients(x ** 3 - 2 * x + 5, x));
            """,
            "[1, 0, -2, 5]"),
        ["coinChange"] = new(
            "The fewest coins that give a sum, or null if it cannot be done. Each coin can be used many times.",
            "print(coinChange([1, 5, 10, 25], 30));",
            "[5, 25]"),
        ["columns"] = new(
            "How many columns a matrix has.",
            "print(columns([[1, 2, 3], [4, 5, 6]]));",
            "3"),
        ["combinations"] = new(
            "All the choices of k elements from a list, without order.",
            "print(combinations([1, 2, 3], 2));",
            "[[1, 2], [1, 3], [2, 3]]"),
        ["combinationsWithRepetition"] = new(
            "All the choices of k elements from a list, without order, where an element can be taken more than once.",
            "print(combinationsWithRepetition([1, 2, 3], 2));",
            "[[1, 1], [1, 2], [1, 3], [2, 2], [2, 3], [3, 3]]"),
        ["combineLog"] = new(
            "Writes a sum of logarithms as a single logarithm.",
            """
            symbol x;
            symbol y;
            print(combineLog(ln(x) + ln(y)));
            """,
            "ln(x * y), for x > 0, y > 0"),
        ["commonFactor"] = new(
            "The greatest common divisor of two polynomials.",
            """
            symbol x;
            print(commonFactor(x ** 2 - 1, x ** 2 - 3 * x + 2));
            """,
            "x - 1"),
        ["compare"] = new(
            "Compares two lists like words in a dictionary. The result is negative, 0 or positive, for before, equal or after.",
            "print(compare([1, 2], [1, 3]), compare([2], [1, 9]), compare([1], [1]));",
            "-1 1 0"),
        ["complement"] = new(
            "Changes each symbol of a formula into its opposite, and exchanges \"and\" with \"or\". It is equivalent to the negation, and it changes a CNF into a DNF, and a DNF into a CNF.",
            """
            symbol p;
            symbol q;
            symbol r;
            print(complement((p && q) && !r));
            """,
            "!p || !q || r"),
        ["complex"] = new(
            "Makes a complex number from its real and imaginary parts.",
            "print(complex(2, 3) * complex(0, 1));",
            "-3+2i"),
        ["components"] = new(
            "The connected components of a graph: groups of nodes with a way between any two.",
            """
            var g = graph(4);
            addEdge(g, 0, 1);
            addEdge(g, 2, 3);
            print(components(g));
            """,
            "[[0, 1], [2, 3]]"),
        ["concat"] = new(
            "Joins some values of any type in one text.",
            "print(concat(\"x = \", 5, \", y = \", 2.5));",
            "x = 5, y = 2.5"),
        ["conditions"] = new(
            "The conditions under which a result is true, as texts.",
            """
            symbol x;
            symbol y;
            print(conditions(combineLog(ln(x) + ln(y))));
            """,
            "[\"x > 0\", \"y > 0\"]"),
        ["contains"] = new(
            "Tells if a value is in a list, a set or a trie, or if a text contains another. The operator in does the same.",
            "print(contains([1, 2, 3], 2), contains(\"banana\", \"nan\"));",
            "true true"),
        ["containsKey"] = new(
            "Tells if a map has a value for a key.",
            """
            map<string, int> m = map();
            m["Ana"] = 10;
            print(containsKey(m, "Ana"), containsKey(m, "Dan"));
            """,
            "true false"),
        ["convertBase"] = new(
            "Writes a number from one base in another. It can have a point and a period.",
            "print(convertBase(\"7EA\", 16, 2), convertBase(\"0.1\", 3, 10));",
            "11111101010 0.(3)"),
        ["convexHull"] = new(
            "The smallest convex polygon that contains all the points. The result has its corners.",
            "print(convexHull([point(0, 0), point(4, 0), point(4, 4), point(0, 4), point(1, 2)]));",
            "[(0, 0), (4, 0), (4, 4), (0, 4)]"),
        ["copyOf"] = new(
            "Makes a new collection or object with the same contents. The lists and other collections inside are copied too, so that changing the copy does not change the original. Only the objects inside stay shared.",
            """
            int[][] v = [[1, 2], [3]];
            var w = copyOf(v);
            w[0][0] = 9;
            print(v, w);
            """,
            "[[1, 2], [3]] [[9, 2], [3]]"),
        ["copyOfRange"] = new(
            "Makes a new list from the positions from..to-1 of another.",
            "print(copyOfRange([10, 20, 30, 40], 1, 3));",
            "[20, 30]"),
        ["correlation"] = new(
            "How close the pairs from two lists are to a line, from -1 to 1. At 1 they are exactly on a line that goes up, and at -1 on one that goes down.",
            "print(correlation([1, 2, 3], [2, 4, 5]), correlation([1, 2, 3], [6, 4, 2]));",
            "3 * sqrt(21) / 14 -1"),
        ["cos"] = new(
            "The cosine of an angle in radians. The result is exact when the angle is.",
            "print(cos(pi), cos(div(pi, 4)));",
            "-1 sqrt(2) / 2"),
        ["count"] = new(
            "How many times a value appears in a list, or a text in another.",
            "print(count([1, 2, 1], 1), count(\"banana\", \"an\"));",
            "2 2"),
        ["countArrangements"] = new(
            "In how many ways k elements can be chosen from n, when the order matters.",
            "print(countArrangements(5, 2));",
            "20"),
        ["countDivisible"] = new(
            "How many numbers from 1 to n are divisible by at least one of the divisors.",
            "print(countDivisible(20, [2, 3]));",
            "13"),
        ["countParenthesizations"] = new(
            "In how many ways parentheses can be added so that a logical expression is true. T is true and F is false.",
            "print(countParenthesizations(\"T|F&T\"));",
            "2"),
        ["countPartitions"] = new(
            "In how many ways n can be written as a sum of positive integers, without order.",
            "print(countPartitions(5));",
            "7"),
        ["countPrefix"] = new(
            "How many words of a trie start with a prefix.",
            """
            var t = trie(["car", "card", "dog"]);
            print(countPrefix(t, "car"));
            """,
            "2"),
        ["countingSort"] = new(
            "Sorts integers by counting how many times each appears. It is very fast when they are close to each other.",
            """
            int[] v = [3, 1, 3, 2];
            countingSort(v);
            print(v);
            """,
            "[1, 2, 3, 3]"),
        ["covariance"] = new(
            "Tells if two lists grow together: positive if they do, negative if one falls when the other grows. It divides by how many pairs there are.",
            "print(covariance([1, 2, 3], [2, 4, 5]), covariance([1, 2, 3], [6, 4, 2]));",
            "1 -4/3"),
        ["criticalEdges"] = new(
            "The edges without which a part of the graph would be cut off.",
            """
            var g = graph(3);
            addEdge(g, 0, 1);
            addEdge(g, 1, 2);
            print(criticalEdges(g));
            """,
            "[[0, 1], [1, 2]]"),
        ["criticalNodes"] = new(
            "The nodes without which a part of the graph would be cut off.",
            """
            var g = graph(3);
            addEdge(g, 0, 1);
            addEdge(g, 1, 2);
            print(criticalNodes(g));
            """,
            "[1]"),
        ["cycles"] = new(
            "The cycles of a permutation.",
            "print(cycles([2, 3, 1, 5, 4]));",
            "[[1, 2, 3], [4, 5]]"),
        ["date"] = new(
            "Creates a date from its year, month and day. Without the name of a calendar, it is Gregorian, for every year. The others are julian, hebrew, islamic, persian, coptic, french, juche and minguo.",
            "print(date(1867, 6, 19), date(1859, 1, 24, \"julian\"));",
            "1867-06-19 1859-02-05"),
        ["dayOfWeek"] = new(
            "The day of the week, from 1 for Monday to 7 for Sunday.",
            "print(dayOfWeek(date(1867, 6, 19)));",
            "3"),
        ["daysBetween"] = new(
            "How many days there are from a date to another. It is negative if the second one is earlier.",
            "print(daysBetween(date(2024, 1, 1), date(2025, 1, 1)));",
            "366"),
        ["daysInMonth"] = new(
            "How many days a month has.",
            "print(daysInMonth(2024, 2), daysInMonth(2025, 2));",
            "29 28"),
        ["decimals"] = new(
            "Writes a number with a fixed number of decimals, as a text. It also keeps the zeros.",
            "print(decimals(div(26, 3), 2), decimals(5, 2));",
            "8.67 5.00"),
        ["degree"] = new(
            "The largest power of a symbol in a polynomial.",
            """
            symbol x;
            print(degree(x ** 3 - x, x));
            """,
            "3"),
        ["degrees"] = new(
            "How many edges each node of a graph has.",
            """
            var g = graph(3);
            addEdge(g, 0, 1);
            addEdge(g, 1, 2);
            print(degrees(g));
            """,
            "[1, 2, 1]"),
        ["dequeue"] = new(
            "Takes out the first element of a queue, or the smallest one of a priorityQueue.",
            """
            var q = queue([5, 2]);
            var p = priorityQueue([5, 2]);
            print(dequeue(q), dequeue(p));
            """,
            "5 2"),
        ["derangements"] = new(
            "How many permutations of n elements leave nothing in its place.",
            "print(derangements(4));",
            "9"),
        ["determinant"] = new(
            "The determinant of a square matrix.",
            "print(determinant([[1, 2], [3, 4]]));",
            "-2"),
        ["dfs"] = new(
            "Visits a graph by going as far as possible before turning back. The result has the nodes in the order of the visit.",
            """
            var g = graph(3);
            addEdge(g, 0, 1, 4);
            addEdge(g, 0, 2, 1);
            addEdge(g, 2, 1, 2);
            print(dfs(g, 0));
            """,
            "[0, 1, 2]"),
        ["diagonalize"] = new(
            "Writes a matrix as P * D * P ** -1, where D has numbers only on its diagonal. The result has P and D. Not every matrix can be written this way.",
            "print(diagonalize([[2, 1], [1, 2]]));",
            "[[[-1, 1], [1, 1]], [[1, 0], [0, 3]]]"),
        ["dial"] = new(
            "The smallest cost from a node to each of the others, by Dial's algorithm. It is fast when the costs are small integers.",
            """
            var g = graph(3);
            addEdge(g, 0, 1, 4);
            addEdge(g, 0, 2, 1);
            addEdge(g, 2, 1, 2);
            print(dial(g, 0));
            """,
            "[0, 3, 1]"),
        ["diff"] = new(
            "The derivative of an expression.",
            """
            symbol x;
            print(diff(x ** 3, x), diff(x ** 3, x, 2));
            """,
            "3 * x ** 2 6 * x"),
        ["digraph"] = new(
            "Creates a directed graph, whose edges can be followed only one way. Its nodes are 0..size-1.",
            """
            var g = digraph(2);
            addEdge(g, 0, 1, 5);
            print(g);
            """,
            "digraph(2) {0->1: 5}"),
        ["dijkstra"] = new(
            "The smallest cost from a node to each of the others, or null where there is no way. Costs cannot be negative.",
            """
            var g = graph(3);
            addEdge(g, 0, 1, 4);
            addEdge(g, 0, 2, 1);
            addEdge(g, 2, 1, 2);
            print(dijkstra(g, 0));
            """,
            "[0, 3, 1]"),
        ["distance"] = new(
            "The distance between two points.",
            "print(distance(point(0, 0), point(3, 4)), distance(point(0, 0), point(1, 1)));",
            "5 sqrt(2)"),
        ["distinctPermutations"] = new(
            "All the different orders of a list that can have equal elements.",
            "print(distinctPermutations([1, 1, 2]));",
            "[[1, 1, 2], [1, 2, 1], [2, 1, 1]]"),
        ["distribution"] = new(
            "A random variable from its table: the possible values, and the probability of each. The probabilities add up to 1. For the usual kinds there is no need for a table: uniformDistribution, binomialDistribution, geometricDistribution, hypergeometricDistribution, poissonDistribution, normalDistribution and exponentialDistribution.",
            """
            distribution d = distribution([0, 10, 100], [percent(90), percent(9), percent(1)]);
            print(d);
            print(mean(d));
            """,
            """
            {0: 0.9, 10: 0.09, 100: 0.01}
            1.9
            """),
        ["div"] = new(
            "Divides two numbers exactly. It is a function, and not an operator as in Pascal, where 7 div 2 is 3: for the integer quotient there is intdiv, and for percentages there is percent.",
            "print(div(7, 2), div(1, 3));",
            "3.5 1/3"),
        ["divisorCount"] = new(
            "How many divisors a number has.",
            "print(divisorCount(12));",
            "6"),
        ["divisorSum"] = new(
            "The sum of the divisors of a number, with 1 and the number itself.",
            "print(divisorSum(12));",
            "28"),
        ["divisors"] = new(
            "All the divisors of a number, from the smallest.",
            "print(divisors(12));",
            "[1, 2, 3, 4, 6, 12]"),
        ["double"] = new(
            "Converts a number to a double, which is approximate.",
            "print(double(div(1, 3)));",
            "0.3333333333333333"),
        ["eigenvalues"] = new(
            "The eigenvalues of a matrix.",
            "print(eigenvalues([[2, 1], [1, 2]]));",
            "[1, 3]"),
        ["eigenvectors"] = new(
            "The eigenvectors of a matrix for one of its eigenvalues.",
            "print(eigenvectors([[2, 1], [1, 2]], 3));",
            "[[1, 1]]"),
        ["endsWith"] = new(
            "Tells if a text ends with another.",
            "print(endsWith(\"program.moi\", \".moi\"));",
            "true"),
        ["enqueue"] = new(
            "Puts a value in a queue or a priorityQueue.",
            """
            var q = queue([1, 2]);
            enqueue(q, 3);
            print(q);
            """,
            "[1, 2, 3]"),
        ["equals"] = new(
            "Tells if two collections or objects have equal contents.",
            "print(equals([1, 2], [1, 2]), equals(set([1, 2]), set([2, 3])));",
            "true false"),
        ["eulerian"] = new(
            "The Eulerian number: how many permutations of n elements have exactly k places where the next element is larger.",
            "print(eulerian(4, 1));",
            "11"),
        ["eulerianCycle"] = new(
            "A way through a graph that uses each edge exactly once and returns to the start, or null if there is none.",
            """
            var g = graph(3);
            addEdge(g, 0, 1);
            addEdge(g, 1, 2);
            addEdge(g, 2, 0);
            print(eulerianCycle(g));
            """,
            "[0, 1, 2, 0]"),
        ["eulerianPath"] = new(
            "A way through a graph that uses each edge exactly once, or null if there is none.",
            """
            var g = graph(3);
            addEdge(g, 0, 1);
            addEdge(g, 1, 2);
            print(eulerianPath(g));
            """,
            "[0, 1, 2]"),
        ["evaluate"] = new(
            "Works out an expression written as a text. In this text, / is the exact division.",
            "print(evaluate(\"(1 + 2) * 3 / 2\"));",
            "4.5"),
        ["exactCover"] = new(
            "Chooses rows of a table of 0 and 1 so that each column has exactly one 1, or gives null if this is not possible.",
            "print(exactCover([[1, 0, 0], [0, 1, 1], [1, 1, 0]]));",
            "[0, 1]"),
        ["exp"] = new(
            "The number e raised to a power.",
            """
            symbol x;
            print(exp(0), exp(1), diff(exp(2 * x), x));
            """,
            "1 e 2 * e ** (2 * x)"),
        ["expand"] = new(
            "Multiplies out the parentheses of an expression.",
            """
            symbol x;
            print(expand((x + 1) ** 2));
            """,
            "x ** 2 + 2 * x + 1"),
        ["expandLog"] = new(
            "Writes a logarithm as a sum of simpler ones.",
            """
            symbol x;
            symbol y;
            print(expandLog(ln(x * y)));
            """,
            "ln(x) + ln(y), for x > 0, y > 0"),
        ["exponentialDistribution"] = new(
            "The time until something happens, if it happens at random moments. The rate is how many times it happens in a unit of time, so the mean is 1 / rate. One moment alone has the probability 0, so ask for an interval.",
            """
            var wait = exponentialDistribution(2);
            print(mean(wait), probability(wait, 0, 1), probability(wait, 1, infinity));
            """,
            "0.5 1 - 1 / e ** 2 1 / e ** 2"),
        ["expr"] = new(
            "Converts a number to an exact expression.",
            "print(expr(2) ** div(1, 2));",
            "sqrt(2)"),
        ["extendedGcd"] = new(
            "The greatest common divisor of a and b, and two numbers x and y for which a * x + b * y equals it.",
            "print(extendedGcd(30, 12));",
            "[6, 1, -2]"),
        ["factor"] = new(
            "Writes a polynomial as a product.",
            """
            symbol x;
            print(factor(x ** 2 - 5 * x + 6));
            """,
            "(x - 2) * (x - 3)"),
        ["factorial"] = new(
            "The product 1 * 2 * ... * n, which is also the number of permutations of n elements.",
            "print(factorial(5));",
            "120"),
        ["factorize"] = new(
            "The prime factors of n, each with its exponent. To see them written as on paper, use showFactors.",
            """
            print(factorize(360));
            map<int, int> factors = factorize(360);
            int divisors = 1;
            for (prime in factors) {
                divisors *= (factors[prime] ?? 0) + 1;
            }
            print(divisors, divisorCount(360));
            """,
            """
            {2: 3, 3: 2, 5: 1}
            24 24
            """),
        ["fenwickTree"] = new(
            "Creates a tree over a list of numbers, which quickly gives the sum of any part of it, even after changes.",
            """
            var t = fenwickTree([1, 2, 3, 4]);
            print(query(t, 1, 3));
            update(t, 1, 10);
            print(query(t, 1, 3));
            """,
            """
            5
            13
            """),
        ["fft"] = new(
            "The discrete Fourier transform of a list, by the fast algorithm.",
            "print(fft([1, 2, 3, 4]));",
            "[10+0i, -2+2i, -2+0i, -2-2i]"),
        ["fibonacci"] = new(
            "The Fibonacci number at a position, where the first two are 0 and 1.",
            "print(fibonacci(10));",
            "55"),
        ["fileExists"] = new(
            "Tells if a file is in the folder of the program.",
            """
            print(fileExists("missing.txt"));
            printTo("score.txt", 100);
            print(fileExists("score.txt"));
            """,
            """
            false
            true
            """),
        ["fill"] = new(
            "Changes all the elements of a list to one value.",
            """
            int[] v = [1, 2, 3];
            fill(v, 0);
            print(v);
            """,
            "[0, 0, 0]"),
        ["findCycle"] = new(
            "The nodes of a cycle in a graph, or null if there is none.",
            """
            var g = graph(3);
            addEdge(g, 0, 1);
            addEdge(g, 1, 2);
            addEdge(g, 2, 0);
            print(findCycle(g));
            """,
            "[0, 1, 2, 0]"),
        ["findModel"] = new(
            "Values of the symbols that make a formula true, or null if there are none.",
            """
            symbol p;
            symbol q;
            print(findModel(p && !q), findModel(p && !p));
            """,
            "{\"p\": true, \"q\": false} null"),
        ["flip"] = new(
            "Changes the bits of a bitset at the positions from..to-1.",
            """
            var b = bitset();
            b[1] = true;
            flip(b, 0, 3);
            print(b);
            """,
            "{0, 2}"),
        ["floor"] = new(
            "Rounds a number down to an integer.",
            "print(floor(2.9), floor(-2.1));",
            "2 -3"),
        ["floydWarshall"] = new(
            "The smallest cost between any two nodes of a graph, as a table.",
            """
            var g = graph(3);
            addEdge(g, 0, 1);
            addEdge(g, 1, 2);
            addEdge(g, 2, 0);
            print(floydWarshall(g));
            """,
            "[[0, 1, 1], [1, 0, 1], [1, 1, 0]]"),
        ["formulaHeight"] = new(
            "The number of levels of the syntax tree of a formula. For a symbol it is 1.",
            """
            symbol p;
            symbol q;
            print(formulaHeight(!(p && q)));
            """,
            "3"),
        ["formulaSize"] = new(
            "The number of nodes of the syntax tree of a formula. The parentheses are not counted.",
            """
            symbol p;
            symbol q;
            print(formulaSize(!(p && q)));
            """,
            "4"),
        ["fourierCoefficients"] = new(
            "The coefficients a0, ak and bk of the Fourier series of a function.",
            """
            symbol x;
            symbol k;
            print(fourierCoefficients(x, x, -pi, pi, k));
            """,
            "[0, 0, (-2 * (-1) ** k / k, for k in Z)]"),
        ["fourierSeries"] = new(
            "The first n waves of the Fourier series of a function.",
            """
            symbol x;
            print(fourierSeries(x, x, 2));
            """,
            "2 * sin(x) - sin(2 * x)"),
        ["fractionFromBase"] = new(
            "Reads a number that has a point, written in another base. The digits that repeat forever are between parentheses.",
            "print(fractionFromBase(\"0.1\", 2), fractionFromBase(\"0.(3)\", 10));",
            "0.5 1/3"),
        ["frequencies"] = new(
            "How many times each value appears. It also works for texts.",
            "print(frequencies([7, 9, 10, 4, 10]), frequencies([\"a\", \"b\", \"a\"]));",
            "{4: 1, 7: 1, 9: 1, 10: 2} {\"a\": 2, \"b\": 1}"),
        ["fromBase"] = new(
            "Reads an integer written in another base.",
            "print(fromBase(\"7EA\", 16), fromBase(\"1010\", 2));",
            "2026 10"),
        ["gamma"] = new(
            "The gamma function, which continues the factorial: gamma(n) is (n - 1)! for a positive integer.",
            "print(gamma(5), gamma(div(1, 2)));",
            "24 sqrt(pi)"),
        ["gauss"] = new(
            "Solves a system of linear equations by Gaussian elimination, from its coefficients and its constants. The result is null without a single solution.",
            "print(gauss([[1, 1], [1, -1]], [5, 1]));",
            "[3, 2]"),
        ["gcd"] = new(
            "The greatest common divisor of two integers, by Euclid's algorithm.",
            "print(gcd(48, 18));",
            "6"),
        ["geneticSearch"] = new(
            "Looks for integers that make an expression as small as possible, by a genetic algorithm. The result may not be the best one.",
            """
            randomSeed(1);
            symbol x;
            print(geneticSearch((x - 7) ** 2, [x], 0, 20));
            """,
            "[7]"),
        ["geometricDistribution"] = new(
            "Which trial is the first that succeeds, if each has the chance p: 1, 2, 3 and so on, without an end.",
            """
            var first = geometricDistribution(div(1, 6));
            print(probability(first, 1), probability(first, 4, infinity), mean(first));
            """,
            "1/6 125/216 6"),
        ["geometricMean"] = new(
            "For n positive numbers, the root of order n of their product. It is the right mean for things that multiply, like growth.",
            "print(geometricMean([2, 8]), geometricMean([1, 2, 3]));",
            "4 6 ** (1/3)"),
        ["getDay"] = new(
            "The day of a date in its month.",
            "print(getDay(date(1867, 6, 19)));",
            "19"),
        ["getMonth"] = new(
            "The month of a date, from 1 to 12.",
            "print(getMonth(date(1867, 6, 19)));",
            "6"),
        ["getX"] = new(
            "The first coordinate of a point.",
            "print(getX(point(3, 4)));",
            "3"),
        ["getY"] = new(
            "The second coordinate of a point.",
            "print(getY(point(3, 4)));",
            "4"),
        ["getYear"] = new(
            "The year of a date.",
            "print(getYear(date(1867, 6, 19)));",
            "1867"),
        ["graham"] = new(
            "The convex hull of some points, by Graham's algorithm.",
            "print(graham([point(0, 0), point(2, 0), point(1, 2), point(1, 1)]));",
            "[(0, 0), (2, 0), (1, 2)]"),
        ["graph"] = new(
            "Creates a graph whose edges can be followed both ways. Its nodes are 0..size-1.",
            """
            var g = graph(3);
            addEdge(g, 0, 1, 5);
            print(g);
            """,
            "graph(3) {0-1: 5}"),
        ["grayCode"] = new(
            "All the texts of n bits, in an order where a single bit changes each time.",
            "print(grayCode(2));",
            "[\"00\", \"01\", \"11\", \"10\"]"),
        ["hamiltonianCycle"] = new(
            "A way through a graph that visits each node exactly once and returns to the start, or null if there is none.",
            """
            var g = graph(3);
            addEdge(g, 0, 1);
            addEdge(g, 1, 2);
            addEdge(g, 2, 0);
            print(hamiltonianCycle(g));
            """,
            "[0, 2, 1, 0]"),
        ["hamiltonianPath"] = new(
            "A way through a graph that visits each node exactly once, or null if there is none.",
            """
            var g = graph(3);
            addEdge(g, 0, 1);
            addEdge(g, 1, 2);
            print(hamiltonianPath(g));
            """,
            "[2, 1, 0]"),
        ["hanoi"] = new(
            "The moves that solve the Towers of Hanoi. Each has the rod that a disk leaves and the rod where it goes.",
            "print(hanoi(2));",
            "[[1, 2], [1, 3], [2, 3]]"),
        ["harmonicMean"] = new(
            "How many numbers there are, divided by the sum of 1 divided by each of them. It is the mean speed for equal distances. The numbers must be positive.",
            "print(harmonicMean([40, 60]));",
            "48"),
        ["hasInput"] = new(
            "Tells if there is anything left to read.",
            """
            var sum = 0;
            while (hasInput()) {
                sum += readInt();
            }
            print(sum);
            """,
            "6",
            "1 2 3"),
        ["heapSort"] = new(
            "Sorts a list by using a heap, which always knows the largest element.",
            """
            int[] v = [3, 1, 2];
            heapSort(v);
            print(v);
            """,
            "[1, 2, 3]"),
        ["help"] = new(
            "Tells what a function does. It needs the name of the function, without quotes.",
            "help(gcd);",
            "What gcd does, with its parameters and an example, as on this page"),
        ["hideSteps"] = new(
            "After it, the built-in algorithms no longer print their steps. Write it after the last algorithm that you want to follow.",
            """
            showSteps();
            print(gcd(48, 18));
            hideSteps();
            print(gcd(10, 4));
            """,
            """
              gcd: 48 % 18 = 12
              gcd: 18 % 12 = 6
              gcd: 12 % 6 = 0
            6
            2
            """),
        ["horner"] = new(
            "Divides a polynomial by x - value, by Horner's scheme. The last number is the remainder, which is also the value of the polynomial.",
            """
            symbol x;
            print(horner(x ** 2 - 5 * x + 6, x, 2));
            """,
            "[1, -3, 0]"),
        ["huffman"] = new(
            "A code of 0 and 1 for each character of a text, shorter for those that appear often.",
            "print(huffman(\"aaabbc\"));",
            "{\"a\": \"0\", \"b\": \"11\", \"c\": \"10\"}"),
        ["hypergeometricDistribution"] = new(
            "How many good items are among those drawn, if none is put back. The example is a lottery with 49 numbers, where 6 are drawn.",
            "print(probability(hypergeometricDistribution(49, 6, 6), 6));",
            "1/13983816"),
        ["identity"] = new(
            "The identity matrix, with 1 on its diagonal and 0 elsewhere.",
            "print(identity(2));",
            "[[1, 0], [0, 1]]"),
        ["iff"] = new(
            "a if and only if b: true if both have the same value. With symbols, it is a formula.",
            """
            symbol p;
            symbol q;
            print(iff(true, false), iff(p, !q));
            """,
            "false iff(p, !q)"),
        ["implies"] = new(
            "If a, then b. For bool values it is false only if a is true and b is false. With possible, it follows the rule of Lukasiewicz: true if b is at least as true as a. With symbols, it is a formula.",
            """
            symbol p;
            symbol q;
            print(implies(true, false), implies(possible, possible), implies(p, q));
            """,
            "false true implies(p, q)"),
        ["inCalendar"] = new(
            "Writes a date in another calendar: gregorian, julian, hebrew, islamic, persian, coptic, french, juche or minguo.",
            """
            print(inCalendar(date(2026, 12, 27), "hebrew"));
            print(inCalendar(date(1794, 7, 27), "french"));
            """,
            """
            17 Tevet 5787
            9 Thermidor 2
            """),
        ["increase"] = new(
            "Adds an amount to an element of a segment tree or of a Fenwick tree.",
            """
            var t = sumTree([1, 2, 3]);
            increase(t, 0, 5);
            print(t, query(t, 0, 3));
            """,
            "[6, 2, 3] 11"),
        ["indexOf"] = new(
            "The first position of a value in a list, or of a text in another, or null if it is not there.",
            "print(indexOf([5, 7, 7], 7), indexOf(\"banana\", \"na\"), indexOf([1], 2));",
            "1 2 null"),
        ["insert"] = new(
            "Puts a value at a position of a list. The elements from there on move to the right.",
            """
            int[] v = [1, 3];
            insert(v, 1, 2);
            print(v);
            """,
            "[1, 2, 3]"),
        ["insertionSort"] = new(
            "Sorts a list by putting each element in its place among the previous ones.",
            """
            int[] v = [3, 1, 2];
            insertionSort(v);
            print(v);
            """,
            "[1, 2, 3]"),
        ["int"] = new(
            "Converts a number to an integer, by dropping its decimals.",
            "print(int(2.7), int(-2.7));",
            "2 -2"),
        ["intdiv"] = new(
            "The integer quotient of two integers, like the operator div in Pascal, but written as a function. For the exact quotient there is div.",
            "print(intdiv(7, 2));",
            "3"),
        ["integral"] = new(
            "The integral of an expression. With two ends it is a number, and without them it is an antiderivative.",
            """
            symbol x;
            print(integral(2 * x, x), integral(2 * x, x, 0, 3));
            """,
            "x ** 2 9"),
        ["inverse"] = new(
            "The inverse of a matrix.",
            "print(inverse([[1, 2], [3, 4]]));",
            "[[-2, 1], [3/2, -1/2]]"),
        ["inverseFft"] = new(
            "Goes back from the discrete Fourier transform to the original list.",
            "print(inverseFft([10, 0, 0, 0]));",
            "[2.5+0i, 2.5+0i, 2.5+0i, 2.5+0i]"),
        ["inverseLaplace"] = new(
            "Goes back from a Laplace transform to the original function.",
            """
            symbol s;
            symbol t;
            print(inverseLaplace((s ** 2 + 1) ** -1, s, t));
            """,
            "sin(t)"),
        ["inverseZTransform"] = new(
            "Goes back from a Z transform to the original sequence.",
            """
            symbol z;
            symbol n;
            print(inverseZTransform(z * (z - 2) ** -1, z, n));
            """,
            "2 ** n"),
        ["inversions"] = new(
            "How many pairs of elements are in the wrong order.",
            "print(inversions([3, 1, 2]));",
            "2"),
        ["isAcyclic"] = new(
            "Tells if a graph has no cycles.",
            """
            var g = graph(3);
            addEdge(g, 0, 1);
            addEdge(g, 1, 2);
            addEdge(g, 2, 0);
            print(isAcyclic(g));
            """,
            "false"),
        ["isAnagram"] = new(
            "Tells if two texts are made of the same letters.",
            "print(isAnagram(\"listen\", \"silent\"));",
            "true"),
        ["isBipartite"] = new(
            "Tells if the nodes of a graph can be split in two groups, so that every edge goes from one to the other.",
            """
            var g = graph(3);
            addEdge(g, 0, 1);
            addEdge(g, 1, 2);
            addEdge(g, 2, 0);
            print(isBipartite(g));
            """,
            "false"),
        ["isCertain"] = new(
            "Whether a lukamoi is true, and not only possible.",
            """
            lukamoi rain = possible;
            print(isCertain(rain), isCertain(true));
            """,
            "false true"),
        ["isConsequence"] = new(
            "Whether a formula is true each time when all the premises are true.",
            """
            symbol p;
            symbol q;
            print(isConsequence([p, implies(p, q)], q), isConsequence([q, implies(p, q)], p));
            """,
            "true false"),
        ["isContingent"] = new(
            "Whether a formula is true for some values of its symbols, and false for others.",
            """
            symbol p;
            symbol q;
            print(isContingent(p && q), isContingent(p || !p));
            """,
            "true false"),
        ["isContradiction"] = new(
            "Whether a formula is false for all the values of its symbols.",
            """
            symbol p;
            symbol q;
            print(isContradiction(p && !p), isContradiction(p && q));
            """,
            "true false"),
        ["isDigit"] = new(
            "Tells if a character is a digit.",
            "print(isDigit(\"7\"), isDigit(\"a\"));",
            "true false"),
        ["isEmpty"] = new(
            "Tells if a text or a collection has nothing in it.",
            "print(isEmpty([]), isEmpty(\"a\"));",
            "true false"),
        ["isLeapYear"] = new(
            "Tells if a year has 366 days.",
            "print(isLeapYear(2024), isLeapYear(1900), isLeapYear(2000));",
            "true false true"),
        ["isLetter"] = new(
            "Tells if a character is a letter.",
            "print(isLetter(\"a\"), isLetter(\"7\"));",
            "true false"),
        ["isPalindrome"] = new(
            "Tells if a text is the same when read backwards.",
            "print(isPalindrome(\"level\"), isPalindrome(\"moi\"));",
            "true false"),
        ["isPossible"] = new(
            "Whether a lukamoi is not false, so it is true or possible.",
            """
            lukamoi rain = possible;
            print(isPossible(rain), isPossible(false));
            """,
            "true false"),
        ["isPrime"] = new(
            "Tells if a number is prime.",
            "print(isPrime(97), isPrime(91));",
            "true false"),
        ["isSatisfiable"] = new(
            "Whether a formula is true for some values of its symbols.",
            """
            symbol p;
            symbol q;
            print(isSatisfiable(p && !q), isSatisfiable(p && !p));
            """,
            "true false"),
        ["isSpace"] = new(
            "Tells if a character is a space, a tab or a new line.",
            "print(isSpace(\" \"), isSpace(\"a\"));",
            "true false"),
        ["isTautology"] = new(
            "Whether a formula is true for all the values of its symbols.",
            """
            symbol p;
            symbol q;
            print(isTautology(p || !p), isTautology(p || q));
            """,
            "true false"),
        ["jarvis"] = new(
            "The convex hull of some points, by Jarvis's algorithm, which goes around them.",
            "print(jarvis([point(0, 0), point(2, 0), point(1, 2), point(1, 1)]));",
            "[(0, 0), (2, 0), (1, 2)]"),
        ["join"] = new(
            "Joins the elements of a list in one text, with a separator between them.",
            "print(join([1, 2, 3], \" + \"));",
            "1 + 2 + 3"),
        ["josephus"] = new(
            "People 1..n stand in a circle, and every k-th one leaves. The result is the last one left.",
            "print(josephus(41, 3));",
            "31"),
        ["keys"] = new(
            "The keys of a map, in order.",
            """
            map<string, int> m = map();
            m["b"] = 2;
            m["a"] = 1;
            print(keys(m));
            """,
            "[\"a\", \"b\"]"),
        ["kmp"] = new(
            "All the positions where a pattern appears in a text, by the algorithm of Knuth, Morris and Pratt.",
            "print(kmp(\"ababa\", \"aba\"));",
            "[0, 2]"),
        ["knapsack"] = new(
            "Chooses the items with the greatest total value that fit in a knapsack. The result has their positions.",
            "print(knapsack([2, 3, 4], [3, 4, 6], 5));",
            "[0, 1]"),
        ["knightTour"] = new(
            "A way for a knight to visit every square of an n x n chessboard once, or null if there is none. The numbers show the order.",
            "print(knightTour(5));",
            "[[1, 20, 9, 14, 3], [10, 15, 2, 19, 24], [21, 8, 25, 4, 13], [16, 11, 6, 23, 18], [7, 22, 17, 12, 5]]"),
        ["kruskal"] = new(
            "The cheapest edges that connect all the nodes of a graph, by Kruskal's algorithm.",
            """
            var g = graph(3);
            addEdge(g, 0, 1, 4);
            addEdge(g, 0, 2, 1);
            addEdge(g, 2, 1, 2);
            print(kruskal(g));
            """,
            "graph(3) {0-2: 1, 2-1: 2}"),
        ["laplace"] = new(
            "The Laplace transform of a function.",
            """
            symbol t;
            symbol s;
            print(laplace(sin(t), t, s));
            """,
            "1 / (s ** 2 + 1), for s > 0"),
        ["lastIndexOf"] = new(
            "The last position of a value in a list, or of a text in another, or null if it is not there.",
            "print(lastIndexOf([5, 7, 7], 7), lastIndexOf(\"banana\", \"na\"));",
            "2 4"),
        ["laurent"] = new(
            "The Laurent series of a function around a point, up to a power.",
            """
            symbol x;
            print(laurent(exp(x) * x ** -2, x, 0, 1));
            """,
            "x / 6 + 1/2 + 1 / x + 1 / x ** 2"),
        ["lcm"] = new(
            "The least common multiple of two integers.",
            "print(lcm(4, 6));",
            "12"),
        ["lee"] = new(
            "The shortest way through a maze, where 0 is free and 1 is a wall, or null if there is none.",
            "print(lee([[0, 1], [0, 0]], 0, 0, 1, 1));",
            "[[0, 0], [1, 0], [1, 1]]"),
        ["legendre"] = new(
            "The Legendre polynomial of degree n.",
            """
            symbol x;
            print(legendre(2, x));
            """,
            "3 * x ** 2 / 2 - 1/2"),
        ["len"] = new(
            "How many elements a collection has, or how many characters a text has.",
            "print(len([5, 7, 9]), len(\"moisil\"));",
            "3 6"),
        ["levenshtein"] = new(
            "How many letters must be added, removed or changed to turn one text into another.",
            "print(levenshtein(\"kitten\", \"sitting\"));",
            "3"),
        ["limit"] = new(
            "The limit of an expression when a symbol goes to a point, which can also be infinity.",
            """
            symbol x;
            print(limit(sin(x) * x ** -1, x, 0), limit(x ** -1, x, infinity));
            """,
            "1 0"),
        ["limitLeft"] = new(
            "The limit of an expression when a symbol goes to a point from smaller values.",
            """
            symbol x;
            print(limitLeft(x ** -1, x, 0));
            """,
            "-infinity"),
        ["limitRight"] = new(
            "The limit of an expression when a symbol goes to a point from larger values.",
            """
            symbol x;
            print(limitRight(x ** -1, x, 0));
            """,
            "infinity"),
        ["lineEquation"] = new(
            "The numbers a, b and c from the equation ax + by + c = 0 of the line through two points.",
            "print(lineEquation(point(0, 1), point(1, 3)));",
            "[2, -1, 1]"),
        ["lineIntersection"] = new(
            "The point where the line through a and b meets the line through c and d, or null if they are parallel.",
            "print(lineIntersection(point(0, 0), point(2, 2), point(0, 2), point(2, 0)));",
            "(1, 1)"),
        ["linearRegression"] = new(
            "The line that is closest to some points, as a formula in x. It makes the sum of the squares of the vertical distances as small as possible.",
            """
            symbol x;
            print(linearRegression([1, 2, 3], [2, 4, 5], x));
            """,
            "3 * x / 2 + 2/3"),
        ["ln"] = new(
            "The natural logarithm, with the base e.",
            "print(ln(1), ln(e), ln(8));",
            "0 1 3 * ln(2)"),
        ["lg"] = new(
            "The logarithm with the base 10.",
            "print(lg(1000), lg(0.01), lg(50));",
            "3 -2.0 lg(50)"),
        ["log"] = new(
            "The logarithm of a number in a given base. For the base 10 there is also lg, and for the base e there is ln.",
            "print(log(8, 2), log(1000, 10));",
            "3 3"),
        ["longestCommonSubsequence"] = new(
            "The longest text whose letters appear in both texts in the same order, but not always next to each other.",
            "print(longestCommonSubsequence(\"ABCBDAB\", \"BDCABA\"));",
            "BDAB"),
        ["longestIncreasingSubsequence"] = new(
            "The longest part of a list that grows, whose elements are not always next to each other.",
            "print(longestIncreasingSubsequence([3, 1, 4, 1, 5, 9, 2, 6]));",
            "[1, 4, 5, 6]"),
        ["longestPalindrome"] = new(
            "The longest part of a text that is the same when read backwards.",
            "print(longestPalindrome(\"bananas\"));",
            "anana"),
        ["lowerBound"] = new(
            "In a sorted list, the first position whose element is at least the value.",
            "print(lowerBound([1, 3, 3, 5], 3));",
            "1"),
        ["lowestCommonAncestor"] = new(
            "The nearest node that is above both a and b in a tree with a given root.",
            """
            var t = graph(5);
            addEdge(t, 0, 1);
            addEdge(t, 0, 2);
            addEdge(t, 1, 3);
            addEdge(t, 1, 4);
            print(lowestCommonAncestor(t, 0, 3, 4));
            """,
            "1"),
        ["lukamoiTable"] = new(
            "Like truthTable, but the symbols can also be possible.",
            """
            symbol p;
            lukamoiTable(p || !p, implies(p, p));
            """,
            """
            p        | p || !p  | implies(p, p)
            ---------+----------+--------------
            false    | true     | true
            possible | possible | true
            true     | true     | true
            """),
        ["makeList"] = new(
            "Makes a list with a number of elements, all with the same value. With more sizes, it makes a list of lists, where each row is separate.",
            """
            print(makeList(5, 0));
            int[][] g = makeList(2, 3, 0);
            g[0][1] = 7;
            print(g);
            """,
            """
            [0, 0, 0, 0, 0]
            [[0, 7, 0], [0, 0, 0]]
            """),
        ["map"] = new(
            "Creates an empty map, which keeps a value for each key.",
            """
            map<string, int> marks = map();
            marks["Ana"] = 10;
            print(marks, marks["Ana"]);
            """,
            "{\"Ana\": 10} 10"),
        ["matrix"] = new(
            "Creates a matrix from its rows.",
            """
            matrix a = matrix([[1, 2], [3, 4]]);
            print(a * a);
            """,
            "[[7, 10], [15, 22]]"),
        ["matrixChain"] = new(
            "The fewest multiplications of numbers for a product of matrices. The sizes 10, 20, 5 mean a 10 x 20 matrix and a 20 x 5 one.",
            "print(matrixChain([10, 20, 5, 30]));",
            "2500"),
        ["matrixChainOrder"] = new(
            "How to put parentheses in a product of matrices, so that there are the fewest multiplications.",
            "print(matrixChainOrder([10, 20, 5, 30]));",
            "((A1 * A2) * A3)"),
        ["max"] = new(
            "The largest element of a list, or the largest of some values.",
            "print(max([3, 9, 4]), max(2, 7));",
            "9 7"),
        ["maxFlow"] = new(
            "The largest amount that can flow through a graph between two nodes, where the cost of an edge is its capacity.",
            """
            var g = digraph(4);
            addEdge(g, 0, 1, 3);
            addEdge(g, 0, 2, 2);
            addEdge(g, 1, 3, 2);
            addEdge(g, 2, 3, 4);
            print(maxFlow(g, 0, 3));
            """,
            "4"),
        ["maxMatching"] = new(
            "The largest number of edges of a bipartite graph without common nodes.",
            """
            var g = graph(3);
            addEdge(g, 0, 1);
            addEdge(g, 1, 2);
            print(maxMatching(g));
            """,
            "[[0, 1]]"),
        ["maxSubarray"] = new(
            "The part of a list, with neighboring elements, that has the largest sum.",
            "print(maxSubarray([-2, 1, -3, 4, -1, 2, 1, -5, 4]));",
            "[4, -1, 2, 1]"),
        ["maxTree"] = new(
            "Creates a segment tree over a list, which quickly gives the largest element of any part of it.",
            """
            var t = maxTree([3, 9, 4, 1]);
            print(query(t, 2, 4));
            """,
            "4"),
        ["mean"] = new(
            "The arithmetic mean: the sum of the numbers, divided by how many they are. In other languages it is often called average. For a distribution, it is the expected value.",
            "print(mean([7, 9, 10, 4, 10]), mean([1, 2, 4]), mean(uniformDistribution(1, 6)));",
            "8 7/3 3.5"),
        ["median"] = new(
            "The number in the middle, after sorting. If there are two in the middle, it is their mean. The list itself does not change.",
            "print(median([7, 9, 10, 4, 10]), median([4, 1, 3, 2]));",
            "9 2.5"),
        ["mergeSort"] = new(
            "Sorts a list by sorting its halves and then merging them.",
            """
            int[] v = [3, 1, 2];
            mergeSort(v);
            print(v);
            """,
            "[1, 2, 3]"),
        ["min"] = new(
            "The smallest element of a list, or the smallest of some values.",
            "print(min([3, 9, 4]), min(2, 7));",
            "3 2"),
        ["minCostMaxFlow"] = new(
            "The largest flow between two nodes and its smallest cost. The capacities are in the order in which the edges were added.",
            """
            var g = digraph(3);
            addEdge(g, 0, 1, 2);
            addEdge(g, 1, 2, 3);
            print(minCostMaxFlow(g, [4, 3], 0, 2));
            """,
            "[3, 15]"),
        ["minTree"] = new(
            "Creates a segment tree over a list, which quickly gives the smallest element of any part of it.",
            """
            var t = minTree([3, 9, 4, 1]);
            print(query(t, 0, 3));
            """,
            "3"),
        ["mismatch"] = new(
            "The first position where two lists differ, or null if they are equal.",
            "print(mismatch([1, 2, 3], [1, 5, 3]));",
            "1"),
        ["mod"] = new(
            "The remainder from mathematics, which is never negative. The operator % keeps the sign of the first number, so -7 % 3 is -1.",
            "print(mod(-7, 3), -7 % 3, mod(2 - 5, 24));",
            "2 -1 21"),
        ["modInverse"] = new(
            "The number that multiplied by the value gives 1 modulo the modulus, or null if there is none.",
            "print(modInverse(3, 7), modInverse(2, 4));",
            "5 null"),
        ["modes"] = new(
            "The values that appear most often, from the smallest. There can be more of them. It also works for texts.",
            "print(modes([7, 9, 10, 4, 10]), modes([1, 2, 2, 1, 3]));",
            "[10] [1, 2]"),
        ["multinomial"] = new(
            "How many different orders some items have, when there are more of each kind.",
            "print(multinomial([2, 1, 1]));",
            "12"),
        ["nextClearBit"] = new(
            "The first position from the given one where a bitset has no bit.",
            """
            var b = bitset();
            b[0] = true;
            b[1] = true;
            print(nextClearBit(b, 0));
            """,
            "2"),
        ["nextPermutation"] = new(
            "Changes a list to its next order, as in a dictionary. The result is false after the last one.",
            """
            int[] v = [1, 2, 3];
            print(nextPermutation(v), v);
            """,
            "true [1, 3, 2]"),
        ["nextSetBit"] = new(
            "The first position from the given one where a bitset has a bit, or null if there is none.",
            """
            var b = bitset();
            b[5] = true;
            print(nextSetBit(b, 0), nextSetBit(b, 6));
            """,
            "5 null"),
        ["normalDistribution"] = new(
            "The bell curve, from its mean and its standard deviation, for things made of many small causes, like heights. Its probabilities are doubles, and one value alone has the probability 0, so ask for an interval.",
            """
            var points = normalDistribution(100, 15);
            print(probability(points, 85, 115));
            print(decimals(100 * probability(points, 130, infinity), 2));
            """,
            """
            0.682689492137086
            2.28
            """),
        ["orientation"] = new(
            "Tells how the way from a to b and then to c turns: 1 to the left, -1 to the right, and 0 straight ahead.",
            "print(orientation(point(0, 0), point(1, 0), point(1, 1)));",
            "1"),
        ["padLeft"] = new(
            "Puts spaces before a value, up to a width. It aligns columns to the right.",
            """
            print(padLeft(7, 4));
            print(padLeft(123, 4));
            """,
            """
               7
             123
            """),
        ["padRight"] = new(
            "Puts spaces after a value, up to a width. It aligns columns to the left.",
            """
            print(padRight("Ana", 6), 10);
            print(padRight("Dan", 6), 7);
            """,
            """
            Ana    10
            Dan    7
            """),
        ["parentheses"] = new(
            "All the correct ways to write n pairs of parentheses.",
            "print(parentheses(2));",
            "[\"(())\", \"()()\"]"),
        ["parseDouble"] = new(
            "Reads a double from a text, or gives null if the text is not a number.",
            "print(parseDouble(\"2.5\"), parseDouble(\"abc\"));",
            "2.5 null"),
        ["parseInt"] = new(
            "Reads an integer from a text, or gives null if the text is not an integer.",
            "print(parseInt(\"42\"), parseInt(\"4x\"));",
            "42 null"),
        ["partitions"] = new(
            "All the ways to write n as a sum of positive integers, without order.",
            "print(partitions(4));",
            "[[4], [3, 1], [2, 2], [2, 1, 1], [1, 1, 1, 1]]"),
        ["peek"] = new(
            "The element that would be taken out next, which stays in its place.",
            """
            var s = stack([1, 2]);
            print(peek(s), s);
            """,
            "2 [1, 2]"),
        ["percent"] = new(
            "A percentage: 19% is percent(19). Use it for everything that you would say with \"percent\", like a discount or a chance. For any other division use div, even if it is by 100, like changing 250 centimeters into meters: div(250, 100). Both calculate the same thing, so the choice only shows what you mean.",
            "print(percent(25), percent(12.5), 200 * percent(19));",
            "0.25 0.125 38"),
        ["permutationAt"] = new(
            "The permutation of 0..n-1 at a position of the dictionary order, where the first position is 0.",
            "print(permutationAt(3, 4));",
            "[2, 0, 1]"),
        ["permutationRank"] = new(
            "The position of a permutation in the dictionary order, from 0.",
            "print(permutationRank([2, 0, 1]));",
            "4"),
        ["permutationSign"] = new(
            "1 for a permutation made of an even number of swaps, and -1 for an odd one.",
            "print(permutationSign([2, 1, 3]));",
            "-1"),
        ["permutations"] = new(
            "All the orders of a list.",
            "print(permutations([1, 2, 3]));",
            "[[1, 2, 3], [1, 3, 2], [2, 1, 3], [2, 3, 1], [3, 1, 2], [3, 2, 1]]"),
        ["pickFromEnds"] = new(
            "Two players take numbers in turn from the ends of a list. The result is the most that the first one can surely get.",
            "print(pickFromEnds([4, 18, 2, 20]));",
            "38"),
        ["point"] = new(
            "Creates a point from its two coordinates.",
            "print(point(1, div(5, 2)));",
            "(1, 2.5)"),
        ["poissonDistribution"] = new(
            "How many times something happens, if it happens at random moments and its mean is known, like the calls that come in an hour.",
            """
            var calls = poissonDistribution(2);
            print(probability(calls, 0), probability(calls, 3));
            print(decimals(100 * probability(calls, 1, infinity), 1));
            """,
            """
            1 / e ** 2 4 / (3 * e ** 2)
            86.5
            """),
        ["polygonArea"] = new(
            "The area of a polygon, from its corners in order.",
            "print(polygonArea([point(0, 0), point(4, 0), point(4, 3)]));",
            "6"),
        ["pop"] = new(
            "Takes out the last element put in a stack.",
            """
            var s = stack([1, 2, 3]);
            print(pop(s), s);
            """,
            "3 [1, 2]"),
        ["postfix"] = new(
            "Writes an expression with the operators after their numbers, so that no parentheses are needed.",
            "print(postfix(\"(1 + 2) * 3\"));",
            "1 2 + 3 *"),
        ["powMod"] = new(
            "The remainder of a power divided by the modulus, without working out the whole power.",
            "print(powMod(2, 100, 7));",
            "2"),
        ["previousPermutation"] = new(
            "Changes a list to its previous order, as in a dictionary. The result is false before the first one.",
            """
            int[] v = [1, 3, 2];
            print(previousPermutation(v), v);
            """,
            "true [1, 2, 3]"),
        ["prim"] = new(
            "The cheapest edges that connect all the nodes of a graph, by Prim's algorithm.",
            """
            var g = graph(3);
            addEdge(g, 0, 1, 4);
            addEdge(g, 0, 2, 1);
            addEdge(g, 2, 1, 2);
            print(prim(g));
            """,
            "graph(3) {0-2: 1, 2-1: 2}"),
        ["primes"] = new(
            "All the prime numbers up to n, by the sieve of Eratosthenes.",
            "print(primes(20));",
            "[2, 3, 5, 7, 11, 13, 17, 19]"),
        ["primesRange"] = new(
            "All the prime numbers between two numbers, including both. If the first number is larger, they are in descending order. The numbers can be large, as long as they are not too far from each other.",
            """
            print(primesRange(980, 1000));
            print(primesRange(1000, 980));
            print(primesRange(1000000000, 1000000100));
            """,
            """
            [983, 991, 997]
            [997, 991, 983]
            [1000000007, 1000000009, 1000000021, 1000000033, 1000000087, 1000000093, 1000000097]
            """),
        ["print"] = new(
            "Shows some values on one line, with spaces between them.",
            "print(\"sum:\", 2 + 3, [1, 2]);",
            "sum: 5 [1, 2]"),
        ["printTable"] = new(
            "Prints rows as a table, with lines between the columns. Each column is as wide as it needs. Numbers are aligned to the right, with zeros added so that all those in a column have as many decimals. The titles of the columns can be missing.",
            """
            printTable(["n", "square", "half"], [[n, n ** 2, div(n, 2)] for (n in range(8, 12))]);
            print();
            printTable([[1, 20], [300, 4]]);
            """,
            """
             n | square | half
            ---+--------+-----
             8 |     64 |  4.0
             9 |     81 |  4.5
            10 |    100 |  5.0
            11 |    121 |  5.5

              1 | 20
            300 |  4
            """),
        ["printTo"] = new(
            "Like print, but in a file from the folder of the program. The file is created if it does not exist. Each time the program runs, the first printTo starts the file again, and the next ones add lines to it.",
            """
            printTo("result.txt", "The sum is", 2 + 3);
            printTo("result.txt", "The end");
            print(readLines("result.txt"));
            """,
            "[\"The sum is 5\", \"The end\"]"),
        ["priorityQueue"] = new(
            "Creates a queue from which the smallest element always comes out first.",
            """
            var q = priorityQueue([5, 1, 3]);
            print(dequeue(q), dequeue(q));
            """,
            "1 3"),
        ["probability"] = new(
            "The chance of a value of a distribution, or of a value between two others, which count too. The ends can also be infinity and -infinity.",
            """
            var die = uniformDistribution(1, 6);
            print(probability(die, 6), probability(die, 2, 4), probability(die + die, 10, infinity));
            """,
            "1/6 1/2 1/6"),
        ["product"] = new(
            "The product of the elements of a list.",
            "print(product([2, 3, 4]));",
            "24"),
        ["push"] = new(
            "Puts a value on top of a stack.",
            """
            var s = stack([1]);
            push(s, 2);
            print(s);
            """,
            "[1, 2]"),
        ["quantile"] = new(
            "The number at a part of the way through a sorted list, from 0 for the smallest to 1 for the largest: 0.5 gives the median, and 0.9 the 90th percentile.",
            "print(quantile([1, 2, 3, 4, 5, 6], 0.9), quantile([1, 2, 3, 4, 5, 6], div(1, 4)));",
            "5.5 2.25"),
        ["quartiles"] = new(
            "The three numbers that divide a sorted list into four parts. The second one is the median. If a place falls between two numbers, the result is between them too, as in NumPy, R and Excel.",
            "print(quartiles([1, 2, 3, 4, 5, 6]), quartiles([7, 9, 10, 4, 10]));",
            "[2.25, 3.5, 4.75] [7, 9, 10]"),
        ["queens"] = new(
            "Places n queens on an n x n chessboard so that they do not attack each other. Each solution has the column for each row.",
            "print(queens(4));",
            "[[1, 3, 0, 2], [2, 0, 3, 1]]"),
        ["query"] = new(
            "The answer of a tree for the positions from..to-1: a sum, the smallest or the largest element.",
            """
            var t = sumTree([1, 2, 3, 4]);
            print(query(t, 1, 3));
            """,
            "5"),
        ["queue"] = new(
            "Creates a queue, from which the elements come out in the order in which they were put.",
            """
            var q = queue([1, 2]);
            enqueue(q, 3);
            print(dequeue(q), q);
            """,
            "1 [2, 3]"),
        ["quickSort"] = new(
            "Sorts a list by splitting it around an element: smaller ones before it, and larger ones after.",
            """
            int[] v = [3, 1, 2];
            quickSort(v);
            print(v);
            """,
            "[1, 2, 3]"),
        ["quotient"] = new(
            "The quotient of two polynomials.",
            """
            symbol x;
            print(quotient(x ** 2 + 1, x - 1, x));
            """,
            "x + 1"),
        ["radixSort"] = new(
            "Sorts integers digit by digit.",
            """
            int[] v = [170, 45, 75];
            radixSort(v);
            print(v);
            """,
            "[45, 75, 170]"),
        ["random"] = new(
            "A random integer between two others, which can also be chosen. Without arguments, a random number at least 0 and less than 1.",
            """
            randomSeed(5);
            print(random(1, 6), random(1, 6));
            """,
            "4 2"),
        ["randomFrom"] = new(
            "A random value of a distribution, where the likely ones come more often. After randomSeed, the same values come again. Those of a normal or an exponential distribution are rounded to 10 decimals.",
            """
            randomSeed(1);
            var die = uniformDistribution(1, 6);
            print([randomFrom(die) for (i in range(0, 10))]);
            """,
            "[5, 6, 4, 4, 5, 3, 4, 5, 4, 5]"),
        ["randomSeed"] = new(
            "After the same seed, the same random numbers follow. It helps to repeat a run.",
            """
            randomSeed(5);
            var first = random(1, 100);
            randomSeed(5);
            print(first == random(1, 100));
            """,
            "true"),
        ["range"] = new(
            "A list of integers from one number up to another, which is not included. The step can also be negative.",
            "print(range(0, 5), range(10, 0, -3));",
            "[0, 1, 2, 3, 4] [10, 7, 4, 1]"),
        ["rank"] = new(
            "The rank of a matrix: how many of its rows do not depend on the others.",
            "print(rank([[1, 2], [2, 4]]));",
            "1"),
        ["rational"] = new(
            "Converts a number to an exact fraction.",
            "print(rational(0.375));",
            "0.375"),
        ["readDocs"] = new(
            "Opens the whole documentation in the browser. It takes no arguments and needs an Internet connection.",
            "readDocs();",
            "The documentation opens in the browser"),
        ["readDouble"] = new(
            "Reads a double from the data. The question is optional, and is shown only at the keyboard.",
            """
            double x = readDouble("x = ");
            print(x * 2);
            """,
            "5.0",
            "2.5"),
        ["readFrom"] = new(
            "After it, readInt, readWord and all the others read from this file, which is in the folder of the program. Without a name, they read again from the keyboard. The file is closed by itself.",
            """
            printTo("numbers.txt", 3);
            printTo("numbers.txt", 10, 20, 30);
            readFrom("numbers.txt");
            int n = readInt();
            print(readInts(n));
            """,
            "[10, 20, 30]"),
        ["readInt"] = new(
            "Reads an integer from the data. The question is optional, and is shown only at the keyboard.",
            """
            int n = readInt("n = ");
            print(n + 1);
            """,
            "6",
            "5"),
        ["readInts"] = new(
            "Reads some integers from the data, or all those on a line if the count is missing.",
            """
            int[] v = readInts(3);
            print(v);
            """,
            "[4, 5, 6]",
            "4 5 6"),
        ["readKey"] = new(
            "Waits for a key, without Enter. The keys that write nothing have names: enter, escape, backspace, up, down, left, right. In a file, each character that is not a space is a key.",
            """
            string key = readKey();
            print(key);
            """,
            "n",
            "n"),
        ["readLine"] = new(
            "Reads a whole line of text from the data.",
            """
            string line = readLine();
            print(line);
            """,
            "Grigore Moisil",
            "Grigore Moisil"),
        ["readLines"] = new(
            "All the lines of a file from the folder of the program.",
            """
            printTo("names.txt", "Ana");
            printTo("names.txt", "Dan");
            print(readLines("names.txt"));
            """,
            "[\"Ana\", \"Dan\"]"),
        ["readRational"] = new(
            "Reads an exact number from the data, written like 1/3 or like 0.25.",
            """
            rational x = readRational();
            print(x + 1);
            """,
            "4/3",
            "1/3"),
        ["readWord"] = new(
            "Reads one word from the data, up to the next space.",
            """
            string word = readWord();
            print(word);
            """,
            "Turbo",
            "Turbo Moisil"),
        ["remainder"] = new(
            "The remainder of the division of two polynomials.",
            """
            symbol x;
            print(remainder(x ** 2 + 1, x - 1, x));
            """,
            "2"),
        ["remove"] = new(
            "Takes a value out of a list or a set, a word out of a trie, or a key out of a map. In a list, only the first element equal to it is taken out. The result tells if it was there.",
            """
            int[] v = [5, 2, 8, 2];
            print(remove(v, 2), v);
            var s = set([1, 2]);
            print(remove(s, 5), s);
            """,
            """
            true [5, 8, 2]
            false {1, 2}
            """),
        ["removeAll"] = new(
            "Takes out of a list all the elements equal to a value. The result is how many there were. To empty a list, there is clear.",
            """
            int[] v = [5, 1, 5];
            print(removeAll(v, 5), v);
            """,
            "2 [1]"),
        ["removeAt"] = new(
            "Takes the element at a position out of a list, and returns it.",
            """
            int[] v = [10, 20, 30];
            print(removeAt(v, 1), v);
            """,
            "20 [10, 30]"),
        ["repeat"] = new(
            "Writes a text several times.",
            "print(repeat(\"ab\", 3));",
            "ababab"),
        ["replace"] = new(
            "Changes a text everywhere it appears in another.",
            "print(replace(\"banana\", \"na\", \"NA\"));",
            "baNANA"),
        ["residue"] = new(
            "The residue of a function at a point, used in complex analysis.",
            """
            symbol z;
            print(residue(exp(z) * z ** -2, z, 0));
            """,
            "1"),
        ["resolution"] = new(
            "Proves by resolution that a conclusion follows from some premises. After showSteps(), it shows the proof, or for what values the conclusion is false. To prove a contradiction, the conclusion is false.",
            """
            symbol p;
            symbol q;
            showSteps();
            print(resolution([p, implies(p, q)], q));
            """,
            """
              resolution: 1. {p}  premise
              resolution: 2. {!p, q}  premise
              resolution: 3. {!q}  from the opposite of the conclusion
              resolution: 4. {q}  resolution of 1 and 2, for p
              resolution: 5. {}  resolution of 4 and 3, for q
              resolution: the empty clause {} is always false, so the conclusion follows
            true
            """),
        ["reverse"] = new(
            "Gives a text written backwards, or changes a list so that its last element comes first.",
            """
            print(reverse("moisil"));
            int[] v = [1, 2, 3];
            reverse(v);
            print(v);
            """,
            """
            lisiom
            [3, 2, 1]
            """),
        ["rotate"] = new(
            "Moves the elements of a list to the left. Those that leave at the start come back at the end.",
            """
            int[] v = [1, 2, 3, 4];
            rotate(v, 1);
            print(v);
            """,
            "[2, 3, 4, 1]"),
        ["round"] = new(
            "Rounds a number to an integer, or to some decimals. A half goes away from 0.",
            "print(round(2.5), round(div(26, 3), 2));",
            "3 8.67"),
        ["rowEchelon"] = new(
            "The reduced row echelon form of a matrix, by Gauss-Jordan elimination.",
            "print(rowEchelon([[1, 2], [3, 4]]));",
            "[[1, 0], [0, 1]]"),
        ["rows"] = new(
            "How many rows a matrix has.",
            "print(rows([[1, 2, 3], [4, 5, 6]]));",
            "2"),
        ["runLength"] = new(
            "Shortens a text by writing how many times each letter repeats.",
            "print(runLength(\"aaabcc\"));",
            "a3b1c2"),
        ["sampleStandardDeviation"] = new(
            "The square root of the variance of a sample. It is what sd does in R.",
            "print(sampleStandardDeviation([7, 9, 10, 4, 10]));",
            "sqrt(26) / 2"),
        ["sampleVariance"] = new(
            "Estimates the variance of all the data from a sample of n numbers, so it divides by n - 1 and not by n. It is what var does in R.",
            "print(sampleVariance([7, 9, 10, 4, 10]));",
            "6.5"),
        ["segmentIntersection"] = new(
            "The point where the segment from a to b meets the segment from c to d, or null if they do not meet in one point.",
            "print(segmentIntersection(point(0, 0), point(2, 2), point(0, 2), point(2, 0)));",
            "(1, 1)"),
        ["segmentsIntersect"] = new(
            "Tells if the segment from a to b meets the segment from c to d.",
            "print(segmentsIntersect(point(0, 0), point(1, 1), point(2, 0), point(3, 5)));",
            "false"),
        ["selectionSort"] = new(
            "Sorts a list by finding the smallest element, then the next one, and so on.",
            """
            int[] v = [3, 1, 2];
            selectionSort(v);
            print(v);
            """,
            "[1, 2, 3]"),
        ["set"] = new(
            "Creates a set, where each value appears once and the values are in order.",
            "print(set([3, 1, 3, 2]));",
            "{1, 2, 3}"),
        ["setPartitions"] = new(
            "All the ways to put the elements of a list in groups.",
            "print(setPartitions([1, 2, 3]));",
            "[[[1, 2, 3]], [[1, 2], [3]], [[1, 3], [2]], [[1], [2, 3]], [[1], [2], [3]]]"),
        ["shortestPath"] = new(
            "The nodes on the cheapest way between two nodes, or null if there is no way.",
            """
            var g = graph(3);
            addEdge(g, 0, 1, 4);
            addEdge(g, 0, 2, 1);
            addEdge(g, 2, 1, 2);
            print(shortestPath(g, 0, 1));
            """,
            "[0, 2, 1]"),
        ["showFactors"] = new(
            "Prints n as a product of prime numbers, as on paper, or tells that it is prime. For computing with the factors, use factorize.",
            """
            showFactors(360);
            showFactors(1024);
            showFactors(97);
            """,
            """
            360 = (2 ** 3) * (3 ** 2) * 5
            1024 = 2 ** 10
            97 is prime
            """),
        ["showSteps"] = new(
            "After it, the built-in algorithms print the steps they make, until hideSteps() or the end of the program. Write it before the algorithm, usually in main.",
            """
            showSteps();
            print(gcd(48, 18));
            """,
            """
              gcd: 48 % 18 = 12
              gcd: 18 % 12 = 6
              gcd: 12 % 6 = 0
            6
            """),
        ["shuffle"] = new(
            "Puts the elements of a list in a random order.",
            """
            randomSeed(1);
            int[] v = [1, 2, 3, 4];
            shuffle(v);
            print(v);
            """,
            "[1, 2, 4, 3]"),
        ["simplify"] = new(
            "Writes an expression in a simpler form.",
            """
            symbol x;
            print(simplify(sin(x) ** 2 + cos(x) ** 2));
            """,
            "1"),
        ["sin"] = new(
            "The sine of an angle in radians. The result is exact when the angle is.",
            "print(sin(0), sin(div(pi, 6)));",
            "0 1/2"),
        ["slope"] = new(
            "The slope of the line through two points, or null if it is vertical.",
            "print(slope(point(0, 0), point(2, 1)));",
            "0.5"),
        ["solve"] = new(
            "The solutions of the equation f = g on a set: N, Z, Q, R or C. Without g, the equation is f = 0.",
            """
            symbol x;
            print(solve(x ** 2 - 5 * x + 6, 0, x, R));
            print(solve(x ** 2 + 1, 0, x, C));
            """,
            """
            [2, 3]
            [-i, i]
            """),
        ["solveMatrix"] = new(
            "Solves a matrix equation: A * X = B, or A * X * B = C.",
            "print(solveMatrix([[2, 0], [0, 4]], [[2], [4]]));",
            "[[1], [1]]"),
        ["solveOde"] = new(
            "Solves a differential equation. With starting values, the result has no constants left.",
            """
            symbol t;
            symbol y(t);
            print(solveOde(diff(y(t), t), 2 * y(t), y, t, 0, [3]));
            """,
            "3 * e ** (2 * t)"),
        ["solveRecurrence"] = new(
            "Finds a formula for a sequence given by a recurrence and its first values.",
            """
            symbol n;
            symbol f(n);
            print(solveRecurrence(f(n + 1), 2 * f(n), f, n, 0, [3]));
            """,
            "3 * 2 ** n"),
        ["solveSystem"] = new(
            "Solves a system of equations: each expression on the left equals the one on the right at the same position.",
            """
            symbol x;
            symbol y;
            print(solveSystem([x + y, x - y], [5, 1], [x, y]));
            print(solveSystem([x ** 2 + y ** 2, x + y], [25, 7], [x, y], R));
            """,
            """
            [3, 2]
            [[3, 4], [4, 3]]
            """),
        ["sort"] = new(
            "Sorts a list from the smallest element to the largest.",
            """
            int[] v = [3, 1, 2];
            sort(v);
            print(v);
            """,
            "[1, 2, 3]"),
        ["sortBy"] = new(
            "Sorts a list of objects by one of their fields. For objects of a class Student with a field mark: sortBy(students, \"mark\").",
            """
            open class Student {
                string name;
                int mark;
            }

            function main(): void {
                var students = [Student("Ana", 10), Student("Dan", 7)];
                sortBy(students, "mark");
                print(students[0].name);
            }
            """,
            "Dan"),
        ["split"] = new(
            "Cuts a text into pieces at each separator.",
            "print(split(\"a,b,c\", \",\"));",
            "[\"a\", \"b\", \"c\"]"),
        ["sqrt"] = new(
            "The square root of a number. The result stays exact.",
            "print(sqrt(16), sqrt(8), sqrt(2.0));",
            "4 2 * sqrt(2) 1.4142135623730951"),
        ["squaredDistance"] = new(
            "The square of the distance between two points, which needs no square root.",
            "print(squaredDistance(point(0, 0), point(1, 1)));",
            "2"),
        ["stack"] = new(
            "Creates a stack, from which the last element put in comes out first.",
            """
            var s = stack([1, 2]);
            push(s, 3);
            print(pop(s), s);
            """,
            "3 [1, 2]"),
        ["standardDeviation"] = new(
            "The square root of the variance, for all the data. If the numbers are only a sample, use sampleStandardDeviation.",
            "print(standardDeviation([7, 9, 10, 4, 10]), standardDeviation([2, 4, 4, 4, 5, 5, 7, 9]));",
            "sqrt(130) / 5 2"),
        ["startsWith"] = new(
            "Tells if a text starts with another.",
            "print(startsWith(\"moisil\", \"moi\"));",
            "true"),
        ["stirling1"] = new(
            "The Stirling number of the first kind: the coefficient of x ** k in x * (x - 1) * ... * (x - n + 1).",
            "print(stirling1(4, 2));",
            "11"),
        ["stirling2"] = new(
            "The Stirling number of the second kind: in how many ways n elements can be put in k groups.",
            "print(stirling2(4, 2));",
            "7"),
        ["strongComponents"] = new(
            "The groups of nodes of a directed graph where each node can be reached from any other.",
            """
            var g = digraph(3);
            addEdge(g, 0, 1);
            addEdge(g, 1, 0);
            addEdge(g, 1, 2);
            print(strongComponents(g));
            """,
            "[[0, 1], [2]]"),
        ["subformulas"] = new(
            "The formula itself and all the smaller formulas inside it, each only once.",
            """
            symbol p;
            symbol q;
            print(subformulas(!(p && q)));
            """,
            "[!(p && q), p && q, p, q]"),
        ["subsetSum"] = new(
            "Chooses numbers from a list that have a given sum. The result has their positions, or is null if this is not possible.",
            "print(subsetSum([3, 34, 4, 12, 5, 2], 9));",
            "[2, 4]"),
        ["subsets"] = new(
            "All the subsets of a list.",
            "print(subsets([1, 2, 3]));",
            "[[], [1], [2], [1, 2], [3], [1, 3], [2, 3], [1, 2, 3]]"),
        ["substitute"] = new(
            "Puts a value in place of a symbol.",
            """
            symbol x;
            print(substitute(x ** 2 + 1, x, 3));
            """,
            "10"),
        ["substring"] = new(
            "The part of a text at the positions from..to-1, or up to its end if the last position is missing.",
            "print(substring(\"moisil\", 0, 3), substring(\"moisil\", 3));",
            "moi sil"),
        ["sum"] = new(
            "The sum of the elements of a list.",
            "print(sum([1, 2, 3]), sum([0.5, 1]));",
            "6 1.5"),
        ["sumTree"] = new(
            "Creates a segment tree over a list, which quickly gives the sum of any part of it.",
            """
            var t = sumTree([1, 2, 3, 4]);
            update(t, 0, 10);
            print(query(t, 0, 2));
            """,
            "12"),
        ["syntaxTree"] = new(
            "Draws a formula as a tree, with the root at the top, to see what was joined first.",
            """
            symbol p;
            symbol q;
            symbol r;
            syntaxTree(p && !q && r);
            """,
            """
                _&&_
               /    \
              &&     r
             /  \
            p    !
                 |
                 q
            """),
        ["tan"] = new(
            "The tangent of an angle in radians. The result is exact when the angle is.",
            "print(tan(div(pi, 4)));",
            "1"),
        ["taylor"] = new(
            "The Taylor series of a function around a point, up to a power.",
            """
            symbol x;
            print(taylor(exp(x), x, 0, 3));
            """,
            "x ** 3 / 6 + x ** 2 / 2 + x + 1"),
        ["timeInSeconds"] = new(
            "The same as System.currentTimeMillis() in Java, but the result is directly in seconds. To measure how long something takes, read it before and after, and subtract.",
            """
            int[] v = [5, 2, 9, 1];
            var start = timeInSeconds();
            quickSort(v);
            var time = timeInSeconds() - start;
            print(time < 5);
            """,
            "true"),
        ["toBase"] = new(
            "Writes a number in another base. The digits that repeat forever are between parentheses.",
            "print(toBase(2026, 16), toBase(0.1, 2));",
            "7EA 0.0(0011)"),
        ["toCnf"] = new(
            "The conjunctive normal form of a formula: clauses joined by &&. After showSteps(), it shows each transformation.",
            """
            symbol p;
            symbol q;
            symbol r;
            print(toCnf(implies(p, q && r)));
            """,
            "(!p || q) && (!p || r)"),
        ["toDnf"] = new(
            "The disjunctive normal form of a formula: conjunctions like p && q, with \"or\" between them. After showSteps(), it shows each transformation.",
            """
            symbol p;
            symbol q;
            symbol r;
            print(toDnf((p || q) && !r));
            """,
            "p && !r || q && !r"),
        ["toList"] = new(
            "Puts the elements of a collection in a new list.",
            "print(toList(set([3, 1, 2])));",
            "[1, 2, 3]"),
        ["toLower"] = new(
            "Writes a text with small letters.",
            "print(toLower(\"Turbo Moisil\"));",
            "turbo moisil"),
        ["toUpper"] = new(
            "Writes a text with capital letters.",
            "print(toUpper(\"Turbo Moisil\"));",
            "TURBO MOISIL"),
        ["today"] = new(
            "The date on the clock of the computer.",
            """
            var d = today();
            print(daysBetween(d, addDays(d, 7)));
            """,
            "7"),
        ["topologicalSort"] = new(
            "The nodes of a directed graph in an order where each edge goes forward.",
            """
            var g = digraph(3);
            addEdge(g, 2, 1);
            addEdge(g, 1, 0);
            print(topologicalSort(g));
            """,
            "[2, 1, 0]"),
        ["totalCost"] = new(
            "The sum of the costs of the edges of a graph.",
            """
            var g = graph(3);
            addEdge(g, 0, 1, 4);
            addEdge(g, 0, 2, 1);
            addEdge(g, 2, 1, 2);
            print(totalCost(g), totalCost(kruskal(g)));
            """,
            "7 3"),
        ["totient"] = new(
            "How many numbers from 1 to n have no common divisor with n, except 1.",
            "print(totient(12));",
            "4"),
        ["trace"] = new(
            "The sum of the elements on the diagonal of a matrix.",
            "print(trace([[1, 2], [3, 4]]));",
            "5"),
        ["transpose"] = new(
            "Changes the rows of a matrix into columns.",
            "print(transpose([[1, 2], [3, 4]]));",
            "[[1, 3], [2, 4]]"),
        ["treeDiameter"] = new(
            "The nodes on the longest way in a tree.",
            """
            var t = graph(5);
            addEdge(t, 0, 1);
            addEdge(t, 0, 2);
            addEdge(t, 1, 3);
            addEdge(t, 1, 4);
            print(treeDiameter(t));
            """,
            "[3, 1, 0, 2]"),
        ["trianglePath"] = new(
            "The way with the greatest sum from the top of a triangle of numbers to its base. The result has the numbers on it.",
            "print(trianglePath([[1], [2, 3], [9, 1, 4]]));",
            "[1, 2, 9]"),
        ["trie"] = new(
            "Creates a trie, which quickly finds the words that start with a prefix.",
            """
            var t = trie(["car", "card", "dog"]);
            print(t, contains(t, "car"));
            """,
            "{\"car\", \"card\", \"dog\"} true"),
        ["trim"] = new(
            "Takes out the spaces at the start and at the end of a text.",
            "print(concat(\"[\", trim(\"  moi  \"), \"]\"));",
            "[moi]"),
        ["truthTable"] = new(
            "Prints the values of some formulas for all the values of their symbols.",
            """
            symbol p;
            symbol q;
            truthTable(p && q, implies(p, q));
            """,
            """
            p     | q     | p && q | implies(p, q)
            ------+-------+--------+--------------
            false | false | false  | true
            false | true  | false  | true
            true  | false | false  | false
            true  | true  | true   | true
            """),
        ["uniformDistribution"] = new(
            "A random variable whose values are all the integers between two others, equally likely, like a die.",
            """
            distribution die = uniformDistribution(1, 6);
            print(die);
            print(die + die);
            """,
            """
            {1: 1/6, 2: 1/6, 3: 1/6, 4: 1/6, 5: 1/6, 6: 1/6}
            {2: 1/36, 3: 1/18, 4: 1/12, 5: 1/9, 6: 5/36, 7: 1/6, 8: 5/36, 9: 1/9, 10: 1/12, 11: 1/18, 12: 1/36}
            """),
        ["unique"] = new(
            "Makes a new list where each value appears only once.",
            "print(unique([3, 1, 3, 2, 1]));",
            "[3, 1, 2]"),
        ["update"] = new(
            "Changes an element of a segment tree or of a Fenwick tree.",
            """
            var t = sumTree([1, 2, 3]);
            update(t, 1, 10);
            print(t);
            """,
            "[1, 10, 3]"),
        ["upperBound"] = new(
            "In a sorted list, the first position whose element is greater than the value.",
            "print(upperBound([1, 3, 3, 5], 3));",
            "3"),
        ["values"] = new(
            "The values of a map, in the order of their keys.",
            """
            map<string, int> m = map();
            m["b"] = 2;
            m["a"] = 1;
            print(values(m));
            """,
            "[1, 2]"),
        ["variance"] = new(
            "How far the numbers are from their mean: the mean of the squares of the differences. It divides by how many numbers there are, so it is for all the data. If the numbers are only a sample, use sampleVariance.",
            "print(variance([7, 9, 10, 4, 10]));",
            "5.2"),
        ["weightedMean"] = new(
            "The mean where each number counts as much as its weight, like an exam that counts three times.",
            "print(weightedMean([8, 10], [1, 3]));",
            "9.5"),
        ["wordsWithPrefix"] = new(
            "The words of a trie that start with a prefix, in order.",
            """
            var t = trie(["car", "card", "dog"]);
            print(wordsWithPrefix(t, "ca"));
            """,
            "[\"car\", \"card\"]"),
        ["zTransform"] = new(
            "The Z transform of a sequence.",
            """
            symbol n;
            symbol z;
            print(zTransform(2 ** n, n, z));
            """,
            "z / (z - 2), for |z| > 2")
    };
}
