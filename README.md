# Turbo Moisil

A programming language with the classic algorithms and exact mathematics already built in, for pupils, students and contests.

The name is a homage to [Grigore Moisil](https://en.wikipedia.org/wiki/Grigore_Moisil), the Romanian mathematician who was a pioneer of computer science, and to Turbo Pascal, where so many of us wrote our first programs.

```moi
function main(): void {
    symbol x;
    print(solve(x ** 2 - 5 * x + 6, 0, x, R));
    print(integral(x * sin(x), x));
    print(div(1, 2) + div(1, 3));

    var cities = graph(4);
    addEdge(cities, 0, 1, 4);
    addEdge(cities, 0, 2, 1);
    addEdge(cities, 2, 1, 2);
    print(dijkstra(cities, 0));
}
```

```
[2, 3]
-x * cos(x) + sin(x)
5/6
[0, 3, 1, null]
```

Node 3 cannot be reached, so its distance is `null`.

- **Algorithms are part of the language.** More than 200 functions, from `quickSort` and `kmp` to `maxFlow` and `convexHull`.
- **You do not have to use them**, but writing them again is not recommended, except for learning: they are tested and fast. See [your own algorithms](docs/README.md#your-own-algorithms).
- **Results are exact.** `div(1, 3)` stays `1/3` and `sqrt(2)` stays `sqrt(2)`. You get approximate numbers only when you ask for them.
- **Algorithms explain themselves.** After `showSteps()`, they print what they do, like on a blackboard.

**Contents:**
  [Installing](#installing) ·
  [The language in five minutes](#the-language-in-five-minutes) ·
  [Classes](#classes) ·
  [Nondeterministic algorithms](#nondeterministic-algorithms) ·
  [Help](#help) ·
  [Reading data](#reading-data) ·
  [Dates and calendars](#dates-and-calendars) ·
  [Exact mathematics](#exact-mathematics) ·
  [Step by step](#step-by-step) ·
  [What is built in](#what-is-built-in) ·
  [Turbo Moisil and Alk](#turbo-moisil-and-alk) ·
  [Turbo Moisil and JavaScript](#turbo-moisil-and-javascript) ·
  [Turbo Moisil and PHP](#turbo-moisil-and-php) ·
  [Limits](#limits) ·
  [Development](#development) ·
  [References](#references) ·
  [License](#license)

## Installing

Download the program for Windows, macOS or Linux from [Releases](https://github.com/lucadani7/TurboMoisil/releases). The steps for each system are on the release page. You do not need .NET.

```
moisil program.moi
```

`moisil --version` tells which version you have.

To build it from the source code, you need the [.NET 11 SDK](https://dotnet.microsoft.com/download):

- macOS and Linux: `./install.sh`
- Windows: `powershell -ExecutionPolicy Bypass -File install.ps1`

To remove everything, the program and the VS Code extension:

- macOS and Linux: `./uninstall.sh`
- Windows: `powershell -ExecutionPolicy Bypass -File uninstall.ps1`

Your own programs are not deleted. Without the source code, follow the steps from the release page.

The [extension for VS Code](https://marketplace.visualstudio.com/items?itemName=lucadani7.turbo-moisil) adds colors, errors while you type, completion and a Run button. In VS Code, search for **Turbo Moisil** in the Extensions view.

## The language in five minutes

The first program needs no class. This is all of it:

```moi
function main(): void {
    print("Hello World");
}
```

```
Hello World
```

This is why `main` stays outside classes: nobody should have to write a class only to print a line, as in Java before version 25. A larger program looks like this:

```moi
function average(int[] v): rational {
    var sum = 0;
    for (x in v) {
        sum += x;
    }
    return div(sum, len(v));
}

function main(): void {
    int[] marks = [9, 10, 7];
    print(average(marks), decimals(average(marks), 2));

    for (var i = 0; i < len(marks); i += 1) {
        if (marks[i] == 10) {
            print("found at", i);
        }
    }

    var position = binarySearch([1, 3, 5], 4);
    print(position ?? -1);
    print(2 ** 100, intdiv(7, 2), 7 % 2, 6 ^ 3);
}
```

```
26/3 8.67
found at 1
-1
1267650600228229401496703205376 3 1 5
```

- **`main` is mandatory.** You have to write `function main(): void { ... }` yourself, in every program, because nothing adds it for you. Without it, the program does not run.
- **Three functions stay outside classes of any kind: `main()`, `help()` and `readDocs()`.** They cannot be in an `open class` or in a `final class`. All the others can be in a class or outside.
- Braces and semicolons are mandatory.
- Write the type, or `var` when there is a value to tell it. Types are checked before the program starts.
- There is no `/`. In many languages `7 / 2` is `3`, although a beginner expects `3.5`. Here you say which one you want: `div(7, 2)` is `3.5`, and `intdiv(7, 2)` is `3`.
- **`div()` and `intdiv()` are functions, not operators.** In Pascal, `div` is an operator, and `7 div 2` is `3`. Here `7 div 2` is an error, and what Pascal calls `div` is `intdiv(7, 2)`.
- A text and a number cannot be added. `"5" + 1` is `51` in Java and C#, and `6` in PHP. Here it is an error: `concat("5", 1)` joins them, and `parseInt("5")` gives the number. [Why?](docs/README.md#why-is-5--1-an-error)
- A quotient is shown with decimals when they are exact, like `3.5`, and as a fraction when they never end, like `26/3`. `round(x, 2)` rounds it to the number `8.67`, and `decimals(x, 2)` gives a text for printing, which also keeps the zeros of `5.00`.
- `**` is the power and `^` is XOR.
- `while` tests before the body, so the body may never run. `do { ... } while (condition);` tests after it, so the body runs at least once.
- There are two kinds of `for`: the classic one, `for (var i = 0; i < n; i += 1)`, which counts, and the enhanced one, `for (x in v)`, which gives each value directly, like `foreach` in other languages. [When to use each](docs/README.md#two-kinds-of-for).
- `x in v` tells if a list, a set, a map, a trie or a string contains `x`.
- `[x ** 2 for (x in v) if (x > 0)]` is a new list, made by a rule, like the sets in mathematics. The part with `if` is optional.
- An `int` can be as large as you need, and `1_000_000` is easier to read than `1000000`.
- `const int LIMIT = 100;` is a constant. Written outside functions, all of them can use it. Nothing can change it, not even what is inside a constant list.
- `-7 % 3` is `-1`, as in Java and C#, and `mod(-7, 3)` is `2`, as in mathematics.
- `int?` can also be `null`, and `a ?? b` means "b, if a is null". Operations with `null` are forbidden: `null + 5` is an error, although in SQL it is allowed and gives `null`. [Why?](docs/README.md#operations-with-null-are-forbidden)

## Classes

They are optional: a program can use only functions. Two words say who can use the fields of an object.

```moi
open class Student {
    string name;
    int mark;
}

final class Account {
    int balance;

    function deposit(int amount): void {
        assert(amount > 0);
        balance += amount;
    }

    function getBalance(): int {
        return balance;
    }
}

function main(): void {
    var ana = Student("Ana", 10);
    ana.mark = 9;
    print(ana);

    var account = Account(100);
    account.deposit(50);
    print(account.getBalance());
}
```

```
Student(name: "Ana", mark: 9)
150
```

- In an `open class`, everyone can read and change the fields. It is like a `struct` in C++.
- In a `final class`, only the functions of the class can. Here `account.balance = 0;` is an error. It is like a `class` with private fields in C++, Java or C#. [Which one to choose](docs/README.md#open-class-or-final-class).
- `class` alone is an error: you always choose `open` or `final`.
- An object is created with a value for each field, in order, without `new`. There is no constructor to write. A field like `int mark = 1;` can be missing: `Student("Dan")`. If the class has a function `check(): void`, it runs right then and can refuse wrong values. If it has `toString(): string`, `print` uses it. [Both are optional](docs/README.md#check-and-tostring).
- Both kinds can have functions, except `main()`, `help()` and `readDocs()`, which are always outside.
- Classes do not inherit from each other. In some languages `open` and `final` are about inheritance, but not here.
- After `var b = a;` both names mean the same object, as with lists. `copyOf(a)` makes another one and also copies the lists inside it, and `equals(a, b)` compares the fields.
- `sortBy(students, "mark")` sorts a list of objects by a field, from the smallest. Objects with the same mark keep their order.

## Nondeterministic algorithms

`choose` takes a value without saying how to find the right one. `search` finds choices that lead to success, if there are any.

```moi
function main(): void {
    search {
        var a = choose(range(1, 50));
        var b = choose(range(a, 50));
        if (a * b != 391) {
            failure;
        }
        print(a, b);
    } else {
        print("no solution");
    }

    var count = 0;
    search all {
        var letters = [choose("ABC") for (k in range(0, 3))];
        if (len(unique(letters)) < 3) {
            failure;
        }
        count += 1;
    }
    print(count);
}
```

```
17 23
6
```

- `failure;` goes back to the last choice, and the next value is tried. Variables, lists and objects become what they were, and what the branch printed is not shown.
- `success;` ends the branch with a solution. So does the end of the block.
- `search` stops at the first solution and keeps its changes. `else` runs when there is none.
- `search all` goes through all the solutions. What each of them builds is declared inside, and what they keep together, like `count`, outside.
- `choose` and `failure` also work in functions called from `search`.
- The values are tried in order, so the same program always gives the same answer.
- Data cannot be read inside `search`, because its branches start again and again.

## Help

`help` tells what a function does. Write its name between the parentheses, without quotes.

```moi
function main(): void {
    help(lcm);
}
```

```
lcm(int a, int b): int
The least common multiple of two integers.
Example:
    print(lcm(4, 6));
Result:
    12
```

- `help()` is not accepted: it always needs the name of a function.
- If there is no such function, you get `Unknown function`. If the name looks like another one, you are asked about it: `Unknown function quikSort. Did you mean quickSort?` For a name from another language, you get the one from here: `Unknown function strlen. In Turbo Moisil, use len`
- Like `main`, `help` cannot be in an `open class` or in a `final class`.
- `readDocs()` opens the whole [documentation](docs/README.md) in the browser. It takes no arguments, needs an Internet connection, and cannot be in a class either.
- It also works for the functions of your program: `help(average)` shows their parameters and their result.

## Reading data

```moi
function main(): void {
    int n = readInt("n = ");
    int[] v = readInts(n);
    print(maxSubarray(v));
}
```

- `moisil program.moi` reads from the keyboard, and `moisil program.moi data.in` from a file.
- The question, like `n = `, is shown only at the keyboard, so it does not get mixed with the results.
- There are also `readRational`, `readDouble`, `readWord` and `readLine`, and `hasInput()` tells if anything is left.
- Wrong data stops the program, with the line and the column where it is. A number is never guessed.
- A program cannot open files by itself. Only you choose the file, in the command.

## Dates and calendars

```moi
function main(): void {
    var union = date(1859, 1, 24, "julian");
    print(union, inCalendar(union, "julian"));
    print(daysBetween(union, date(1918, 12, 1)), "days");
    print(inCalendar(date(2026, 12, 27), "hebrew"));
}
```

```
1859-02-05 24 January 1859
21848 days
17 Tevet 5787
```

**Why does a language for algorithms have calendars?**

- **They are algorithms too.** Leap years, the day of the week and the days between two dates are classic exercises, and easy to get wrong.
- **History did not start in 1970.** Many programs count time in seconds from 1 January 1970, which is not made for old dates. Here a date is a year, a month and a day, for any year, with the same exactness as the other results.
- **The same day has many names.** Old documents, holidays and other cultures use other calendars. Romania itself changed from the Julian to the Gregorian calendar only in 1919, so a date from an older document can be 12 or 13 days away from ours.

A date is Gregorian if nothing else is written. The other calendars are written by name, between quotes:

| Calendar | Where it is used | Years |
|---|---|---|
| `gregorian` | almost everywhere today | any |
| `julian` | old documents, and the feasts of some Orthodox churches | any |
| `hebrew` | the Jewish holidays | from its year 1 |
| `islamic` | the Muslim holidays; it is calculated, so the observed one can differ by a day | from 622 |
| `persian` | Iran, where the year starts with the spring | from 622 |
| `coptic` | the Coptic Church of Egypt | from 284 |
| `french` | the French Revolution, with months like Thermidor | only 1792 to 1805 |
| `juche` | North Korea, where the year 1 is 1912 | only 1912 to 2024 |
| `minguo` | Taiwan, where the year 1 is also 1912 | from 1912 |

`calendar();` opens a calendar in the terminal, and `calendar(1867, 6);` starts with June 1867. The keys `n` and `p`, or the arrows, move through the months, `g` goes to a year, `t` to today, and `q` leaves. The [documentation](docs/README.md#dates) has more about dates.

## Exact mathematics

```moi
function main(): void {
    symbol x;
    symbol y;
    symbol n;
    symbol f(n);
    print(solve(x ** 2 + 1, 0, x, R), solve(x ** 2 + 1, 0, x, C));
    print(combineLog(ln(x) + ln(y)));
    print(solveSystem([x ** 2 + y ** 2, x + y], [25, 7], [x, y], R));
    print(limit(sin(x) * x ** -1, x, 0));
    print(integral(x * exp(-x), x, 0, infinity));
    print(solveRecurrence(f(n + 2), f(n + 1) + f(n), f, n, 0, [0, 1]));
    print(inverse(matrix([[1, 2], [3, 4]])));
}
```

```
[] [-i, i]
ln(x * y), for x > 0, y > 0
[[3, 4], [4, 3]]
1
1
-sqrt(5) * (1/2 - sqrt(5) / 2) ** n / 5 + sqrt(5) * (1/2 + sqrt(5) / 2) ** n / 5
[[-2, 1], [3/2, -1/2]]
```

- You always say on which set an equation is solved: `N`, `Z`, `Q`, `R` or `C`. The set changes the answer.
- When a result is true only sometimes, the condition is part of it.
- The imaginary unit is `i`.

## Step by step

```moi
function main(): void {
    showSteps();
    print(gcd(48, 18));
    symbol x;
    print(diff(x ** 2 * sin(3 * x), x));
}
```

```
  gcd: 48 % 18 = 12
  gcd: 18 % 12 = 6
  gcd: 12 % 6 = 0
6
  diff: power rule: (x ** 2)' = 2 * x
  diff: chain rule: (sin(3 * x))' = 3 * cos(3 * x)
  diff: product rule: (x ** 2 * sin(3 * x))' = 3 * x ** 2 * cos(3 * x) + 2 * x * sin(3 * x)
3 * x ** 2 * cos(3 * x) + 2 * x * sin(3 * x)
```

- Write `showSteps();` inside a function, usually in `main`, **before** the algorithm that you want to follow.
- Write `hideSteps();` **after** it, if the next algorithms should be silent. Without it, the steps are shown until the end of the program.
- Only the built-in algorithms show their steps, not your own functions.

## What is built in

| Domain | Functions |
|---|---|
| [Printing, help and checks](docs/functions.md#printing-help-and-checks) | `print`, `help`, `readDocs`, `showSteps`, `hideSteps`, `assert`, `clearScreen` |
| [Reading data](docs/functions.md#reading-data) | `readInt`, `readInts`, `readRational`, `readDouble`, `readWord`, `readLine`, `readKey`, `hasInput` |
| [Numbers](docs/functions.md#numbers) | `div`, `intdiv`, `mod`, `abs`, `floor`, `ceil`, `round`, `decimals`, `min`, `max`, `sum`, `product`, `int`, `rational`, `double`, `complex`, `expr` |
| [Exact functions](docs/functions.md#exact-functions) | `sqrt`, `exp`, `ln`, `log`, `sin`, `cos`, `tan`, `arcsin`, `arccos`, `arctan` |
| [Number theory](docs/functions.md#number-theory) | `gcd`, `lcm`, `extendedGcd`, `isPrime`, `primes`, `factorize`, `divisors`, `divisorCount`, `divisorSum`, `totient`, `powMod`, `modInverse`, `chineseRemainder`, `fibonacci` |
| [Numeral systems](docs/functions.md#numeral-systems) | `toBase`, `fromBase`, `fractionFromBase`, `convertBase` |
| [Random numbers](docs/functions.md#random-numbers) | `random`, `randomSeed`, `shuffle`, `geneticSearch` |
| [Lists](docs/functions.md#lists) | `len`, `isEmpty`, `append`, `insert`, `remove`, `removeAt`, `removeAll`, `clear`, `contains`, `count`, `indexOf`, `lastIndexOf`, `reverse`, `rotate`, `fill`, `unique`, `range`, `equals`, `compare`, `mismatch`, `copyOf`, `copyOfRange`, `toList` |
| [Sorting and searching](docs/functions.md#sorting-and-searching) | `sort`, `sortBy`, `bubbleSort`, `insertionSort`, `selectionSort`, `mergeSort`, `quickSort`, `heapSort`, `countingSort`, `radixSort`, `binarySearch`, `lowerBound`, `upperBound`, `inversions` |
| [Texts](docs/functions.md#texts) | `concat`, `substring`, `split`, `join`, `replace`, `trim`, `repeat`, `padLeft`, `padRight`, `startsWith`, `endsWith`, `toUpper`, `toLower`, `isLetter`, `isDigit`, `isSpace`, `code`, `char`, `parseInt`, `parseDouble`, `isPalindrome`, `isAnagram`, `kmp`, `levenshtein`, `longestPalindrome`, `longestCommonSubsequence`, `runLength`, `huffman`, `caesar`, `evaluate`, `postfix` |
| [Stacks, queues, sets and maps](docs/functions.md#stacks-queues-sets-and-maps) | `stack`, `push`, `pop`, `queue`, `priorityQueue`, `enqueue`, `dequeue`, `peek`, `set`, `add`, `map`, `containsKey`, `keys`, `values` |
| [Bitsets](docs/functions.md#bitsets) | `bitset`, `cardinality`, `nextSetBit`, `nextClearBit`, `flip` |
| [Trees](docs/functions.md#trees) | `sumTree`, `minTree`, `maxTree`, `fenwickTree`, `query`, `update`, `increase`, `trie`, `countPrefix`, `wordsWithPrefix`, `lowestCommonAncestor`, `treeDiameter` |
| [Graphs](docs/functions.md#graphs) | `graph`, `digraph`, `addEdge`, `totalCost`, `degrees`, `bfs`, `dfs`, `components`, `isAcyclic`, `findCycle`, `topologicalSort`, `strongComponents`, `criticalNodes`, `criticalEdges`, `isBipartite`, `bipartition`, `eulerianPath`, `eulerianCycle`, `hamiltonianPath`, `hamiltonianCycle` |
| [Shortest paths, trees of smallest cost and flows](docs/functions.md#shortest-paths-trees-of-smallest-cost-and-flows) | `dijkstra`, `dial`, `bellmanFord`, `floydWarshall`, `shortestPath`, `kruskal`, `prim`, `maxFlow`, `minCostMaxFlow`, `maxMatching` |
| [Dynamic programming, choices and puzzles](docs/functions.md#dynamic-programming-choices-and-puzzles) | `knapsack`, `coinChange`, `subsetSum`, `activitySelection`, `longestIncreasingSubsequence`, `maxSubarray`, `matrixChain`, `matrixChainOrder`, `trianglePath`, `pickFromEnds`, `countParenthesizations`, `choose`, `queens`, `knightTour`, `hanoi`, `lee`, `exactCover`, `josephus` |
| [Combinatorics](docs/functions.md#combinatorics) | `factorial`, `permutations`, `distinctPermutations`, `arrangements`, `countArrangements`, `combinations`, `combinationsWithRepetition`, `cartesianProduct`, `subsets`, `partitions`, `countPartitions`, `setPartitions`, `binomial`, `binomialMod`, `binomialTerms`, `multinomial`, `derangements`, `eulerian`, `catalan`, `parentheses`, `bell`, `stirling1`, `stirling2`, `countDivisible`, `grayCode`, `nextPermutation`, `previousPermutation`, `permutationRank`, `permutationAt`, `permutationSign`, `cycles` |
| [Dates](docs/functions.md#dates) | `calendar`, `date`, `inCalendar`, `today`, `getYear`, `getMonth`, `getDay`, `dayOfWeek`, `addDays`, `addMonths`, `daysBetween`, `daysInMonth`, `isLeapYear` |
| [Geometry](docs/functions.md#geometry) | `point`, `getX`, `getY`, `distance`, `squaredDistance`, `slope`, `lineEquation`, `lineIntersection`, `orientation`, `segmentsIntersect`, `segmentIntersection`, `polygonArea`, `convexHull`, `graham`, `jarvis` |
| [Algebra](docs/functions.md#algebra) | `solve`, `solveSystem`, `simplify`, `expand`, `factor`, `substitute`, `coefficients`, `degree`, `quotient`, `remainder`, `commonFactor`, `horner`, `combineLog`, `expandLog`, `conditions` |
| [Matrices](docs/functions.md#matrices) | `matrix`, `identity`, `rows`, `columns`, `transpose`, `determinant`, `inverse`, `rank`, `trace`, `rowEchelon`, `solveMatrix`, `gauss`, `eigenvalues`, `eigenvectors`, `characteristicPolynomial`, `diagonalize` |
| [Limits, derivatives and integrals](docs/functions.md#limits-derivatives-and-integrals) | `limit`, `limitLeft`, `limitRight`, `diff`, `integral`, `taylor`, `laurent`, `residue` |
| [Transforms](docs/functions.md#transforms) | `laplace`, `inverseLaplace`, `fourierSeries`, `fourierCoefficients`, `fft`, `inverseFft`, `zTransform`, `inverseZTransform` |
| [Differential equations and recurrences](docs/functions.md#differential-equations-and-recurrences) | `solveOde`, `solveRecurrence` |
| [Special functions](docs/functions.md#special-functions) | `gamma`, `legendre`, `besselJ`, `besselY` |

These are all the functions. A click on a domain shows what each of them does, with an example. The [documentation](docs/README.md) also explains the whole language. There are longer programs in [TurboMoisil/Examples](TurboMoisil/Examples).

## Turbo Moisil and Alk

[Alk](https://github.com/alk-language/java-semantics) is an educational platform for learning algorithms and algorithmic thinking. It and Turbo Moisil share an audience, but answer different questions: Alk helps you **write and analyze your own algorithm**, while Turbo Moisil gives you **ready-made algorithms and exact mathematics** to build on. Turbo Moisil is an independent project. It does not use code from Alk.

| | Alk | Turbo Moisil |
|---|---|---|
| Classic algorithms | you describe them, close to pseudocode | built in, and you can also write your own |
| Types | not declared | declared or deduced, and checked before running |
| Division | the operator `/`, and `3 / 2` is `1` | no `/`: `div(7, 2)` is exactly `3.5`, and `intdiv(7, 2)` is `3` |
| Data | arrays, lists, sets, maps, structures | lists, sets, maps, stacks, queues, graphs, trees, matrices, and also `open class` and `final class` |
| Lists of `bool` | yes, like any other list: `[false, true]` | no `bool[]`: a `bitset` does its work, with one bit for each value |
| Dates | not in the manual | `date`, for any year and in 9 calendars, and `calendar()`, which opens a calendar in the terminal |
| Random algorithms | yes: `uniform` and others | yes: `random`, `shuffle`, and `randomSeed` to repeat the same numbers |
| Nondeterministic algorithms | yes: `choose`, `success`, `failure`, and an exhaustive mode | yes: `choose`, `success`, `failure` inside `search` or `search all` |
| Correctness | preconditions, postconditions, loop invariants, assertions, symbolic execution | only `assert` |
| Input data | from a file or the command line | from the keyboard or a file |
| Symbolic mathematics | not its goal: symbolic execution follows the paths of an algorithm | equations, limits, integrals, transforms, matrices |
| Explaining an algorithm | debugger mode | `showSteps()` prints the steps of the built-in algorithms |
| Made with | Java and ANTLR | C#, with a hand-written parser |
| VS Code extension | yes | yes |

Choose Alk when you want to prove something about an algorithm. Choose Turbo Moisil when you want the result, its steps, or the surrounding mathematics.

The comparison is based on the documentation and the grammar in the Alk repository, read in December 2026. If something is wrong or has changed, please open an issue.

## Turbo Moisil and JavaScript

JavaScript was made for web pages, where it is better to continue than to stop, so it gives almost everything a meaning. In an algorithm, a wrong result is worse than an error, so Turbo Moisil stops and says what is wrong, for most mistakes before the program starts.

| | JavaScript | Turbo Moisil |
|---|---|---|
| Sorting `[10, 9, 1]` | `[1, 10, 9]`, because it compares them as texts | `[1, 9, 10]` |
| `"5" + 1` and `"5" - 1` | `"51"` and `4` | errors |
| `[1, 2] + [3]` | the text `"1,23"` | the list `[1, 2, 3]` |
| `3 > 2 > 1` | `false` | an error that suggests `&&` |
| `9007199254740992 + 1` | `9007199254740992` | `9007199254740993` |
| `"0" == false` | `true` | an error: they can never be equal |
| `null + 1` | `1` | an error: check it with `!= null`, or use `??` |
| `[1, 2, 3][5]` | `undefined` | an error: `Index 5 does not exist` |
| `parseInt("12abc")` | `12` | `null` |
| One divided by zero | `Infinity` | an error: `Division by zero` |
| A variable that was never declared, `total = 5` | creates a global one, outside strict mode | an error: `Unknown variable total` |
| Two parameters, but only one argument | the second is `undefined` | an error: the function needs 2 arguments |

Some things are the same in both. `0.1 + 0.2` is `0.30000000000000004`, because these are approximate numbers, but here `div(1, 10) + div(2, 10)` is exactly `0.3`. `"10" < "9"` is `true`, because texts are compared letter by letter. And `-7 % 3` is `-1`, but here there is also `mod(-7, 3)`, which is `2`.

This is not about which language is better: a web page needs JavaScript, and an algorithm needs an exact answer.

## Turbo Moisil and PHP

PHP was also made for web pages, where everything that comes from a form is a text. This is why it turns texts into numbers by itself. PHP 8 made many of these rules stricter, and the table shows what PHP 8.3 does.

| | PHP | Turbo Moisil |
|---|---|---|
| `"5" + 1` | `6`, and texts are joined with `.` | an error: use `parseInt` or `concat` |
| `"5 apples" + 1` | `6`, with a warning | an error |
| `"1e3" == "1000"` | `true`, because both look like numbers | `false`: they are different texts |
| `if ($x = 5)`, with one `=` | gives `$x` the value 5, and the test is true | an error: `Use == to compare, = only assigns` |
| Is `"a"` in `"abc"`: `if (strpos("abc", "a"))` | false, because the position is `0` and `0` means false | an error: `Expected bool, but this is int?`. Write `"a" in "abc"`, or compare `indexOf` with `null` |
| `if ("0")` and `if ("0.0")` | the first is false, and the second is true | errors: `if` needs a `bool` |
| `$x = true and false` | `$x` is `true`, because `=` comes before `and` | an error: `Use && instead of and` |
| `010 + 1` | `9`, because a number that starts with `0` is in base 8 | `11` |
| The keys `1`, `"1"` and `true` of an array | the same key, so only the last value stays | an error: all the keys of a map have the same type |
| A variable without a value, `$total + 1` | `1`, with a warning | an error: `Unknown variable total` |
| `[1, 2] + [3, 4, 5]` | `[1, 2, 5]`, because it adds only the missing positions | `[1, 2, 3, 4, 5]` |
| `[1, 2, 3][5]` | `null`, with a warning | an error: `Index 5 does not exist` |
| Taking out the first of `[1, 2, 3]` | after `unset($v[0])`, the positions are 1 and 2 | after `removeAt(v, 0)`, they are 0 and 1 |
| The largest `int`, plus 1 | becomes approximate: `9.2233720368548E+18` | exact: `9223372036854775808` |
| The length of `"résumé"` | `strlen` gives `8`, because it counts bytes, and `mb_strlen` gives `6` | `len` gives `6` |
| `$w = $v;` for a list | `$w` is a copy | `w` is the same list, as in Java and Python, and `copyOf(v)` is a copy |

The most surprising one is `foreach` with `&`, which changes the elements of a list:

```php
$v = [1, 2, 3];
foreach ($v as &$x) { $x *= 10; }
foreach ($v as $x) { }
echo implode(", ", $v);
```

This prints `10, 20, 20`, although the second loop does nothing. After the first loop, `$x` still exists and is another name for the last element, so the second loop writes each value into it. The solution is `unset($x);` between the loops.

In Turbo Moisil, the variable of a loop exists only in that loop, and changing it does not change the list. To change the elements, use their positions:

```moi
function main(): void {
    int[] v = [1, 2, 3];
    for (var i = 0; i < len(v); i += 1) {
        v[i] *= 10;
    }
    for (x in v) {
        x = 0;
    }
    print(v);
}
```

```
[10, 20, 30]
```

In some places PHP is closer to Turbo Moisil than JavaScript: `7 / 2` is `3.5`, division by zero is an error, and so is a missing argument. `0.1 + 0.2 == 0.3` is `false` in all three.

## Limits

- Some equations, integrals and limits have no answer that can be written simply, and others are not covered yet. Then you get a message, not a guess.
- `geneticSearch` gives the best integers it found, which may not be the best possible.
- `search` tries the choices one by one, so its time can grow exponentially with their number.
- Programs are interpreted, so a long loop is slower than in a compiled language. Prefer the built-in algorithms.
- The downloaded programs are not signed, so Windows and macOS may show a warning at the first start.

## Development

`dotnet test` runs the tests. After a change in the texts of `help`, `dotnet run --project TurboMoisil -- --docs > docs/functions.md` writes the page of the functions again. The code is in `TurboMoisil`: `Language` has the lexer, the parser and the type checker, `Runtime` the interpreter, `Algorithms` the classic algorithms and `Symbolic` the mathematics.

## References

- Laslo E. Eugen, Ionescu Vlad-Sebastian. *Algoritmică* (in Romanian). The authors are from the University of Oradea. The classic algorithms were chosen from this book and written again in C#. The work with texts, symbolic mathematics and transforms was added.
- A.-I. Lungu, V. Teodorescu, A. Zaborilă, O. Andrei, D. Lucanu. *Alk: A Formal-Methods-based Educational Platform for Enhancing Algorithmic Thinking*. Scientific Annals of Computer Science, 2024. [doi:10.47743/SACS.2024.1.39](https://doi.org/10.47743/SACS.2024.1.39)

## License

[Apache License 2.0](LICENSE). Copyright 2026 Luca Daniel Ionescu.
