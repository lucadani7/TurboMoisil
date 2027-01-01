# The functions of Turbo Moisil

This page is written by `moisil --docs` from the texts of `help`, so do not change it by hand. The examples are checked by the tests.

Each function has the first version where it is available. **Work in progress...** means that no release has it yet, so there is nothing to try. `moisil --version` tells which version you have, and the latest one is on the page of the [releases](https://github.com/lucadani7/TurboMoisil/releases).

- **Printing, help and checks**: [`print`](#print), [`printTable`](#printtable), [`help`](#help), [`readDocs`](#readdocs), [`showSteps`](#showsteps), [`hideSteps`](#hidesteps), [`assert`](#assert), [`timeInSeconds`](#timeinseconds), [`clearScreen`](#clearscreen)
- **Reading data**: [`readInt`](#readint), [`readInts`](#readints), [`readRational`](#readrational), [`readDouble`](#readdouble), [`readWord`](#readword), [`readLine`](#readline), [`readKey`](#readkey), [`hasInput`](#hasinput)
- **Files**: [`readFrom`](#readfrom), [`readLines`](#readlines), [`fileExists`](#fileexists), [`printTo`](#printto)
- **Numbers**: [`div`](#div), [`percent`](#percent), [`intdiv`](#intdiv), [`mod`](#mod), [`abs`](#abs), [`floor`](#floor), [`ceil`](#ceil), [`round`](#round), [`decimals`](#decimals), [`min`](#min), [`max`](#max), [`sum`](#sum), [`product`](#product), [`int`](#int), [`rational`](#rational), [`double`](#double), [`complex`](#complex), [`expr`](#expr)
- **Statistics**: [`mean`](#mean), [`weightedMean`](#weightedmean), [`geometricMean`](#geometricmean), [`harmonicMean`](#harmonicmean), [`median`](#median), [`quartiles`](#quartiles), [`quantile`](#quantile), [`modes`](#modes), [`frequencies`](#frequencies), [`variance`](#variance), [`standardDeviation`](#standarddeviation), [`sampleVariance`](#samplevariance), [`sampleStandardDeviation`](#samplestandarddeviation), [`covariance`](#covariance), [`correlation`](#correlation), [`linearRegression`](#linearregression)
- **Probability**: [`bayes`](#bayes), [`distribution`](#distribution), [`uniformDistribution`](#uniformdistribution), [`binomialDistribution`](#binomialdistribution), [`geometricDistribution`](#geometricdistribution), [`hypergeometricDistribution`](#hypergeometricdistribution), [`poissonDistribution`](#poissondistribution), [`normalDistribution`](#normaldistribution), [`exponentialDistribution`](#exponentialdistribution), [`probability`](#probability), [`randomFrom`](#randomfrom)
- **Logic**: [`implies`](#implies), [`iff`](#iff), [`truthTable`](#truthtable), [`isTautology`](#istautology), [`isSatisfiable`](#issatisfiable), [`isContradiction`](#iscontradiction), [`isContingent`](#iscontingent), [`areEquivalent`](#areequivalent), [`isConsequence`](#isconsequence), [`findModel`](#findmodel), [`syntaxTree`](#syntaxtree), [`subformulas`](#subformulas), [`formulaHeight`](#formulaheight), [`formulaSize`](#formulasize), [`toCnf`](#tocnf), [`toDnf`](#todnf), [`clauses`](#clauses), [`complement`](#complement), [`resolution`](#resolution), [`checkProof`](#checkproof), [`isPossible`](#ispossible), [`isCertain`](#iscertain), [`lukamoiTable`](#lukamoitable)
- **Exact functions**: [`sqrt`](#sqrt), [`exp`](#exp), [`ln`](#ln), [`log`](#log), [`lg`](#lg), [`sin`](#sin), [`cos`](#cos), [`tan`](#tan), [`arcsin`](#arcsin), [`arccos`](#arccos), [`arctan`](#arctan)
- **Number theory**: [`gcd`](#gcd), [`lcm`](#lcm), [`extendedGcd`](#extendedgcd), [`isPrime`](#isprime), [`primes`](#primes), [`primesRange`](#primesrange), [`factorize`](#factorize), [`showFactors`](#showfactors), [`divisors`](#divisors), [`divisorCount`](#divisorcount), [`divisorSum`](#divisorsum), [`totient`](#totient), [`powMod`](#powmod), [`modInverse`](#modinverse), [`chineseRemainder`](#chineseremainder), [`fibonacci`](#fibonacci)
- **Numeral systems**: [`toBase`](#tobase), [`fromBase`](#frombase), [`fractionFromBase`](#fractionfrombase), [`convertBase`](#convertbase)
- **Random numbers**: [`random`](#random), [`randomSeed`](#randomseed), [`shuffle`](#shuffle), [`geneticSearch`](#geneticsearch)
- **Lists**: [`makeList`](#makelist), [`len`](#len), [`isEmpty`](#isempty), [`append`](#append), [`insert`](#insert), [`remove`](#remove), [`removeAt`](#removeat), [`removeAll`](#removeall), [`clear`](#clear), [`contains`](#contains), [`count`](#count), [`indexOf`](#indexof), [`lastIndexOf`](#lastindexof), [`reverse`](#reverse), [`rotate`](#rotate), [`fill`](#fill), [`unique`](#unique), [`range`](#range), [`equals`](#equals), [`compare`](#compare), [`mismatch`](#mismatch), [`copyOf`](#copyof), [`copyOfRange`](#copyofrange), [`toList`](#tolist)
- **Sorting and searching**: [`sort`](#sort), [`sortBy`](#sortby), [`bubbleSort`](#bubblesort), [`insertionSort`](#insertionsort), [`selectionSort`](#selectionsort), [`mergeSort`](#mergesort), [`quickSort`](#quicksort), [`heapSort`](#heapsort), [`countingSort`](#countingsort), [`radixSort`](#radixsort), [`binarySearch`](#binarysearch), [`lowerBound`](#lowerbound), [`upperBound`](#upperbound), [`inversions`](#inversions)
- **Texts**: [`concat`](#concat), [`substring`](#substring), [`split`](#split), [`join`](#join), [`replace`](#replace), [`trim`](#trim), [`repeat`](#repeat), [`padLeft`](#padleft), [`padRight`](#padright), [`startsWith`](#startswith), [`endsWith`](#endswith), [`toUpper`](#toupper), [`toLower`](#tolower), [`isLetter`](#isletter), [`isDigit`](#isdigit), [`isSpace`](#isspace), [`code`](#code), [`char`](#char), [`parseInt`](#parseint), [`parseDouble`](#parsedouble), [`isPalindrome`](#ispalindrome), [`isAnagram`](#isanagram), [`kmp`](#kmp), [`levenshtein`](#levenshtein), [`longestPalindrome`](#longestpalindrome), [`longestCommonSubsequence`](#longestcommonsubsequence), [`runLength`](#runlength), [`huffman`](#huffman), [`caesar`](#caesar), [`evaluate`](#evaluate), [`postfix`](#postfix)
- **Stacks, queues, sets and maps**: [`stack`](#stack), [`push`](#push), [`pop`](#pop), [`queue`](#queue), [`priorityQueue`](#priorityqueue), [`enqueue`](#enqueue), [`dequeue`](#dequeue), [`peek`](#peek), [`set`](#set), [`add`](#add), [`map`](#map), [`containsKey`](#containskey), [`keys`](#keys), [`values`](#values)
- **Bitsets**: [`bitset`](#bitset), [`cardinality`](#cardinality), [`nextSetBit`](#nextsetbit), [`nextClearBit`](#nextclearbit), [`flip`](#flip)
- **Trees**: [`sumTree`](#sumtree), [`minTree`](#mintree), [`maxTree`](#maxtree), [`fenwickTree`](#fenwicktree), [`query`](#query), [`update`](#update), [`increase`](#increase), [`trie`](#trie), [`countPrefix`](#countprefix), [`wordsWithPrefix`](#wordswithprefix), [`lowestCommonAncestor`](#lowestcommonancestor), [`treeDiameter`](#treediameter)
- **Graphs**: [`graph`](#graph), [`digraph`](#digraph), [`addEdge`](#addedge), [`totalCost`](#totalcost), [`degrees`](#degrees), [`bfs`](#bfs), [`dfs`](#dfs), [`components`](#components), [`isAcyclic`](#isacyclic), [`findCycle`](#findcycle), [`topologicalSort`](#topologicalsort), [`strongComponents`](#strongcomponents), [`criticalNodes`](#criticalnodes), [`criticalEdges`](#criticaledges), [`isBipartite`](#isbipartite), [`bipartition`](#bipartition), [`eulerianPath`](#eulerianpath), [`eulerianCycle`](#euleriancycle), [`hamiltonianPath`](#hamiltonianpath), [`hamiltonianCycle`](#hamiltoniancycle)
- **Shortest paths, trees of smallest cost and flows**: [`dijkstra`](#dijkstra), [`dial`](#dial), [`bellmanFord`](#bellmanford), [`floydWarshall`](#floydwarshall), [`shortestPath`](#shortestpath), [`kruskal`](#kruskal), [`prim`](#prim), [`maxFlow`](#maxflow), [`minCostMaxFlow`](#mincostmaxflow), [`maxMatching`](#maxmatching)
- **Dynamic programming, choices and puzzles**: [`knapsack`](#knapsack), [`coinChange`](#coinchange), [`subsetSum`](#subsetsum), [`activitySelection`](#activityselection), [`longestIncreasingSubsequence`](#longestincreasingsubsequence), [`maxSubarray`](#maxsubarray), [`matrixChain`](#matrixchain), [`matrixChainOrder`](#matrixchainorder), [`trianglePath`](#trianglepath), [`pickFromEnds`](#pickfromends), [`countParenthesizations`](#countparenthesizations), [`choose`](#choose), [`queens`](#queens), [`knightTour`](#knighttour), [`hanoi`](#hanoi), [`lee`](#lee), [`exactCover`](#exactcover), [`josephus`](#josephus)
- **Combinatorics**: [`factorial`](#factorial), [`permutations`](#permutations), [`distinctPermutations`](#distinctpermutations), [`arrangements`](#arrangements), [`countArrangements`](#countarrangements), [`combinations`](#combinations), [`combinationsWithRepetition`](#combinationswithrepetition), [`cartesianProduct`](#cartesianproduct), [`subsets`](#subsets), [`partitions`](#partitions), [`countPartitions`](#countpartitions), [`setPartitions`](#setpartitions), [`binomial`](#binomial), [`binomialMod`](#binomialmod), [`binomialTerms`](#binomialterms), [`multinomial`](#multinomial), [`derangements`](#derangements), [`eulerian`](#eulerian), [`catalan`](#catalan), [`parentheses`](#parentheses), [`bell`](#bell), [`stirling1`](#stirling1), [`stirling2`](#stirling2), [`countDivisible`](#countdivisible), [`grayCode`](#graycode), [`nextPermutation`](#nextpermutation), [`previousPermutation`](#previouspermutation), [`permutationRank`](#permutationrank), [`permutationAt`](#permutationat), [`permutationSign`](#permutationsign), [`cycles`](#cycles)
- **Dates**: [`calendar`](#calendar), [`date`](#date), [`inCalendar`](#incalendar), [`today`](#today), [`getYear`](#getyear), [`getMonth`](#getmonth), [`getDay`](#getday), [`dayOfWeek`](#dayofweek), [`addDays`](#adddays), [`addMonths`](#addmonths), [`daysBetween`](#daysbetween), [`daysInMonth`](#daysinmonth), [`isLeapYear`](#isleapyear)
- **Geometry**: [`point`](#point), [`getX`](#getx), [`getY`](#gety), [`distance`](#distance), [`squaredDistance`](#squareddistance), [`slope`](#slope), [`lineEquation`](#lineequation), [`lineIntersection`](#lineintersection), [`orientation`](#orientation), [`segmentsIntersect`](#segmentsintersect), [`segmentIntersection`](#segmentintersection), [`polygonArea`](#polygonarea), [`convexHull`](#convexhull), [`graham`](#graham), [`jarvis`](#jarvis)
- **Algebra**: [`solve`](#solve), [`solveSystem`](#solvesystem), [`simplify`](#simplify), [`expand`](#expand), [`factor`](#factor), [`substitute`](#substitute), [`coefficients`](#coefficients), [`degree`](#degree), [`quotient`](#quotient), [`remainder`](#remainder), [`commonFactor`](#commonfactor), [`horner`](#horner), [`combineLog`](#combinelog), [`expandLog`](#expandlog), [`conditions`](#conditions)
- **Matrices**: [`matrix`](#matrix), [`identity`](#identity), [`rows`](#rows), [`columns`](#columns), [`transpose`](#transpose), [`determinant`](#determinant), [`inverse`](#inverse), [`rank`](#rank), [`trace`](#trace), [`rowEchelon`](#rowechelon), [`solveMatrix`](#solvematrix), [`gauss`](#gauss), [`eigenvalues`](#eigenvalues), [`eigenvectors`](#eigenvectors), [`characteristicPolynomial`](#characteristicpolynomial), [`diagonalize`](#diagonalize)
- **Limits, derivatives and integrals**: [`limit`](#limit), [`limitLeft`](#limitleft), [`limitRight`](#limitright), [`diff`](#diff), [`integral`](#integral), [`taylor`](#taylor), [`laurent`](#laurent), [`residue`](#residue)
- **Transforms**: [`laplace`](#laplace), [`inverseLaplace`](#inverselaplace), [`fourierSeries`](#fourierseries), [`fourierCoefficients`](#fouriercoefficients), [`fft`](#fft), [`inverseFft`](#inversefft), [`zTransform`](#ztransform), [`inverseZTransform`](#inverseztransform)
- **Differential equations and recurrences**: [`solveOde`](#solveode), [`solveRecurrence`](#solverecurrence)
- **Special functions**: [`gamma`](#gamma), [`legendre`](#legendre), [`besselJ`](#besselj), [`besselY`](#bessely)

## Printing, help and checks

### print

`print(values...): void`

*Since 0.1.0*

Shows some values on one line, with spaces between them.

```moi
print("sum:", 2 + 3, [1, 2]);
```

```
sum: 5 [1, 2]
```

### printTable

`printTable(string[] titles, T[][] rows): void, or printTable(T[][] rows): void`

*Since 0.6.0*

Prints rows as a table, with lines between the columns. Each column is as wide as it needs. Numbers are aligned to the right, with zeros added so that all those in a column have as many decimals. The titles of the columns can be missing.

```moi
printTable(["n", "square", "half"], [[n, n ** 2, div(n, 2)] for (n in range(8, 12))]);
print();
printTable([[1, 20], [300, 4]]);
```

```
 n | square | half
---+--------+-----
 8 |     64 |  4.0
 9 |     81 |  4.5
10 |    100 |  5.0
11 |    121 |  5.5

  1 | 20
300 |  4
```

### help

`help(function): void, with the name of a function, without quotes`

*Since 0.2.0*

Tells what a function does. It needs the name of the function, without quotes.

```moi
help(gcd);
```

```
What gcd does, with its parameters and an example, as on this page
```

### readDocs

`readDocs(): void`

*Since 0.2.0*

Opens the whole documentation in the browser. It takes no arguments and needs an Internet connection.

```moi
readDocs();
```

```
The documentation opens in the browser
```

### showSteps

`showSteps(): void`

*Since 0.1.0*

After it, the built-in algorithms print the steps they make, until hideSteps() or the end of the program. Write it before the algorithm, usually in main.

```moi
showSteps();
print(gcd(48, 18));
```

```
  gcd: 48 % 18 = 12
  gcd: 18 % 12 = 6
  gcd: 12 % 6 = 0
6
```

### hideSteps

`hideSteps(): void`

*Since 0.1.0*

After it, the built-in algorithms no longer print their steps. Write it after the last algorithm that you want to follow.

```moi
showSteps();
print(gcd(48, 18));
hideSteps();
print(gcd(10, 4));
```

```
  gcd: 48 % 18 = 12
  gcd: 18 % 12 = 6
  gcd: 12 % 6 = 0
6
2
```

### assert

`assert(bool condition, string message): void, where the message is optional`

*Since 0.2.0*

Stops the program with a message if the condition is false. It is for things that must always be true.

```moi
int mark = 9;
assert(mark <= 10, "a mark is at most 10");
print("fine");
```

```
fine
```

### timeInSeconds

`timeInSeconds(): rational`

*Since 0.6.0*

The same as System.currentTimeMillis() in Java, but the result is directly in seconds. To measure how long something takes, read it before and after, and subtract.

```moi
int[] v = [5, 2, 9, 1];
var start = timeInSeconds();
quickSort(v);
var time = timeInSeconds() - start;
print(time < 5);
```

```
true
```

### clearScreen

`clearScreen(): void`

*Since 0.4.0*

Clears the terminal. It does nothing when the output goes to a file.

```moi
clearScreen();
print("a clean screen");
```

```
a clean screen
```

## Reading data

### readInt

`readInt(string question): int, where the question is optional and is shown only at the keyboard`

*Since 0.2.0*

Reads an integer from the data. The question is optional, and is shown only at the keyboard.

```moi
int n = readInt("n = ");
print(n + 1);
```

With the data:

```
5
```

```
6
```

### readInts

`readInts(int count, string question): int[], where both are optional; without the count, it reads a line`

*Since 0.2.0*

Reads some integers from the data, or all those on a line if the count is missing.

```moi
int[] v = readInts(3);
print(v);
```

With the data:

```
4 5 6
```

```
[4, 5, 6]
```

### readRational

`readRational(string question): rational, where the question is optional and is shown only at the keyboard`

*Since 0.2.0*

Reads an exact number from the data, written like 1/3 or like 0.25.

```moi
rational x = readRational();
print(x + 1);
```

With the data:

```
1/3
```

```
4/3
```

### readDouble

`readDouble(string question): double, where the question is optional and is shown only at the keyboard`

*Since 0.2.0*

Reads a double from the data. The question is optional, and is shown only at the keyboard.

```moi
double x = readDouble("x = ");
print(x * 2);
```

With the data:

```
2.5
```

```
5.0
```

### readWord

`readWord(string question): string, where the question is optional and is shown only at the keyboard`

*Since 0.2.0*

Reads one word from the data, up to the next space.

```moi
string word = readWord();
print(word);
```

With the data:

```
Turbo Moisil
```

```
Turbo
```

### readLine

`readLine(string question): string, where the question is optional and is shown only at the keyboard`

*Since 0.2.0*

Reads a whole line of text from the data.

```moi
string line = readLine();
print(line);
```

With the data:

```
Grigore Moisil
```

```
Grigore Moisil
```

### readKey

`readKey(): string, without waiting for Enter`

*Since 0.4.0*

Waits for a key, without Enter. The keys that write nothing have names: enter, escape, backspace, up, down, left, right. In a file, each character that is not a space is a key.

```moi
string key = readKey();
print(key);
```

With the data:

```
n
```

```
n
```

### hasInput

`hasInput(): bool, true if there is anything left to read`

*Since 0.2.0*

Tells if there is anything left to read.

```moi
var sum = 0;
while (hasInput()) {
    sum += readInt();
}
print(sum);
```

With the data:

```
1 2 3
```

```
6
```

## Files

### readFrom

`readFrom(string name): void, or readFrom(): void`

*Since 0.6.0*

After it, readInt, readWord and all the others read from this file, which is in the folder of the program. Without a name, they read again from the keyboard. The file is closed by itself.

```moi
printTo("numbers.txt", 3);
printTo("numbers.txt", 10, 20, 30);
readFrom("numbers.txt");
int n = readInt();
print(readInts(n));
```

```
[10, 20, 30]
```

### readLines

`readLines(string name): string[]`

*Since 0.6.0*

All the lines of a file from the folder of the program.

```moi
printTo("names.txt", "Ana");
printTo("names.txt", "Dan");
print(readLines("names.txt"));
```

```
["Ana", "Dan"]
```

### fileExists

`fileExists(string name): bool`

*Since 0.6.0*

Tells if a file is in the folder of the program.

```moi
print(fileExists("missing.txt"));
printTo("score.txt", 100);
print(fileExists("score.txt"));
```

```
false
true
```

### printTo

`printTo(string name, values...): void`

*Since 0.6.0*

Like print, but in a file from the folder of the program. The file is created if it does not exist. Each time the program runs, the first printTo starts the file again, and the next ones add lines to it.

```moi
printTo("result.txt", "The sum is", 2 + 3);
printTo("result.txt", "The end");
print(readLines("result.txt"));
```

```
["The sum is 5", "The end"]
```

## Numbers

### div

`div(a, b): rational, or the wider type of a and b`

*Since 0.1.0*

Divides two numbers exactly. It is a function, and not an operator as in Pascal, where 7 div 2 is 3: for the integer quotient there is intdiv, and for percentages there is percent.

```moi
print(div(7, 2), div(1, 3));
```

```
3.5 1/3
```

### percent

`percent(value): rational, or the type of the value if it is wider`

*Since 0.7.0*

A percentage: 19% is percent(19). Use it for everything that you would say with "percent", like a discount or a chance. For any other division use div, even if it is by 100, like changing 250 centimeters into meters: div(250, 100). Both calculate the same thing, so the choice only shows what you mean.

```moi
print(percent(25), percent(12.5), 200 * percent(19));
```

```
0.25 0.125 38
```

### intdiv

`intdiv(int a, int b): int`

*Since 0.1.0*

The integer quotient of two integers, like the operator div in Pascal, but written as a function. For the exact quotient there is div.

```moi
print(intdiv(7, 2));
```

```
3
```

### mod

`mod(int a, int b): int, from 0 to b - 1`

*Since 0.5.0*

The remainder from mathematics, which is never negative. The operator % keeps the sign of the first number, so -7 % 3 is -1.

```moi
print(mod(-7, 3), -7 % 3, mod(2 - 5, 24));
```

```
2 -1 21
```

### abs

`abs(x): T, or double for a complex`

*Since 0.2.0*

Gives a number without its sign. For a complex number, it is the distance from 0.

```moi
print(abs(-3), abs(2.5));
```

```
3 2.5
```

### floor

`floor(x): int, rounded down`

*Since 0.2.0*

Rounds a number down to an integer.

```moi
print(floor(2.9), floor(-2.1));
```

```
2 -3
```

### ceil

`ceil(x): int, rounded up`

*Since 0.2.0*

Rounds a number up to an integer.

```moi
print(ceil(2.1), ceil(-2.9));
```

```
3 -2
```

### round

`round(x): int, or round(x, int count): rational, with a number of decimals`

*Since 0.2.0*

Rounds a number to an integer, or to some decimals. A half goes away from 0.

```moi
print(round(2.5), round(div(26, 3), 2));
```

```
3 8.67
```

### decimals

`decimals(x, int count): string, rounded, like 8.67`

*Since 0.2.0*

Writes a number with a fixed number of decimals, as a text. It also keeps the zeros.

```moi
print(decimals(div(26, 3), 2), decimals(5, 2));
```

```
8.67 5.00
```

### min

`min(T[] v): T, or min(a, b...): T`

*Since 0.2.0*

The smallest element of a list, or the smallest of some values.

```moi
print(min([3, 9, 4]), min(2, 7));
```

```
3 2
```

### max

`max(T[] v): T, or max(a, b...): T`

*Since 0.2.0*

The largest element of a list, or the largest of some values.

```moi
print(max([3, 9, 4]), max(2, 7));
```

```
9 7
```

### sum

`sum(T[] v): T`

*Since 0.2.0*

The sum of the elements of a list.

```moi
print(sum([1, 2, 3]), sum([0.5, 1]));
```

```
6 1.5
```

### product

`product(T[] v): T`

*Since 0.2.0*

The product of the elements of a list.

```moi
print(product([2, 3, 4]));
```

```
24
```

### int

`int(x): int`

*Since 0.1.0*

Converts a number to an integer, by dropping its decimals.

```moi
print(int(2.7), int(-2.7));
```

```
2 -2
```

### rational

`rational(x): rational`

*Since 0.1.0*

Converts a number to an exact fraction.

```moi
print(rational(0.375));
```

```
0.375
```

### double

`double(x): double`

*Since 0.1.0*

Converts a number to a double, which is approximate.

```moi
print(double(div(1, 3)));
```

```
0.3333333333333333
```

### complex

`complex(real, imaginary): complex, where imaginary is optional`

*Since 0.1.0*

Makes a complex number from its real and imaginary parts.

```moi
print(complex(2, 3) * complex(0, 1));
```

```
-3+2i
```

### expr

`expr(x): expr`

*Since 0.1.0*

Converts a number to an exact expression.

```moi
print(expr(2) ** div(1, 2));
```

```
sqrt(2)
```

## Statistics

### mean

`mean(T[] v): rational, or double for doubles, or mean(distribution d): rational`

*Since 0.7.0*

The arithmetic mean: the sum of the numbers, divided by how many they are. In other languages it is often called average. For a distribution, it is the expected value.

```moi
print(mean([7, 9, 10, 4, 10]), mean([1, 2, 4]), mean(uniformDistribution(1, 6)));
```

```
8 7/3 3.5
```

### weightedMean

`weightedMean(T[] v, T[] weights): rational, or double for doubles`

*Since 0.7.0*

The mean where each number counts as much as its weight, like an exam that counts three times.

```moi
print(weightedMean([8, 10], [1, 3]));
```

```
9.5
```

### geometricMean

`geometricMean(T[] v): expr, or double for doubles`

*Since 0.7.0*

For n positive numbers, the root of order n of their product. It is the right mean for things that multiply, like growth.

```moi
print(geometricMean([2, 8]), geometricMean([1, 2, 3]));
```

```
4 6 ** (1/3)
```

### harmonicMean

`harmonicMean(T[] v): rational, or double for doubles`

*Since 0.7.0*

How many numbers there are, divided by the sum of 1 divided by each of them. It is the mean speed for equal distances. The numbers must be positive.

```moi
print(harmonicMean([40, 60]));
```

```
48
```

### median

`median(T[] v): rational, or double for doubles`

*Since 0.7.0*

The number in the middle, after sorting. If there are two in the middle, it is their mean. The list itself does not change.

```moi
print(median([7, 9, 10, 4, 10]), median([4, 1, 3, 2]));
```

```
9 2.5
```

### quartiles

`quartiles(T[] v): rational[], or double[] for doubles`

*Since 0.7.0*

The three numbers that divide a sorted list into four parts. The second one is the median. If a place falls between two numbers, the result is between them too, as in NumPy, R and Excel.

```moi
print(quartiles([1, 2, 3, 4, 5, 6]), quartiles([7, 9, 10, 4, 10]));
```

```
[2.25, 3.5, 4.75] [7, 9, 10]
```

### quantile

`quantile(T[] v, rational p): rational, or double for doubles, where p is from 0 to 1`

*Since 0.7.0*

The number at a part of the way through a sorted list, from 0 for the smallest to 1 for the largest: 0.5 gives the median, and 0.9 the 90th percentile.

```moi
print(quantile([1, 2, 3, 4, 5, 6], 0.9), quantile([1, 2, 3, 4, 5, 6], div(1, 4)));
```

```
5.5 2.25
```

### modes

`modes(T[] v): T[]`

*Since 0.7.0*

The values that appear most often, from the smallest. There can be more of them. It also works for texts.

```moi
print(modes([7, 9, 10, 4, 10]), modes([1, 2, 2, 1, 3]));
```

```
[10] [1, 2]
```

### frequencies

`frequencies(T[] v): map<T, int>`

*Since 0.7.0*

How many times each value appears. It also works for texts.

```moi
print(frequencies([7, 9, 10, 4, 10]), frequencies(["a", "b", "a"]));
```

```
{4: 1, 7: 1, 9: 1, 10: 2} {"a": 2, "b": 1}
```

### variance

`variance(T[] v): rational, or double for doubles, or variance(distribution d): rational`

*Since 0.7.0*

How far the numbers are from their mean: the mean of the squares of the differences. It divides by how many numbers there are, so it is for all the data. If the numbers are only a sample, use sampleVariance.

```moi
print(variance([7, 9, 10, 4, 10]));
```

```
5.2
```

### standardDeviation

`standardDeviation(T[] v): expr, or double for doubles, or standardDeviation(distribution d): expr`

*Since 0.7.0*

The square root of the variance, for all the data. If the numbers are only a sample, use sampleStandardDeviation.

```moi
print(standardDeviation([7, 9, 10, 4, 10]), standardDeviation([2, 4, 4, 4, 5, 5, 7, 9]));
```

```
sqrt(130) / 5 2
```

### sampleVariance

`sampleVariance(T[] v): rational, or double for doubles`

*Since 0.7.0*

Estimates the variance of all the data from a sample of n numbers, so it divides by n - 1 and not by n. It is what var does in R.

```moi
print(sampleVariance([7, 9, 10, 4, 10]));
```

```
6.5
```

### sampleStandardDeviation

`sampleStandardDeviation(T[] v): expr, or double for doubles`

*Since 0.7.0*

The square root of the variance of a sample. It is what sd does in R.

```moi
print(sampleStandardDeviation([7, 9, 10, 4, 10]));
```

```
sqrt(26) / 2
```

### covariance

`covariance(T[] xs, T[] ys): rational, or double for doubles`

*Since 0.7.0*

Tells if two lists grow together: positive if they do, negative if one falls when the other grows. It divides by how many pairs there are.

```moi
print(covariance([1, 2, 3], [2, 4, 5]), covariance([1, 2, 3], [6, 4, 2]));
```

```
1 -4/3
```

### correlation

`correlation(T[] xs, T[] ys): expr, or double for doubles`

*Since 0.7.0*

How close the pairs from two lists are to a line, from -1 to 1. At 1 they are exactly on a line that goes up, and at -1 on one that goes down.

```moi
print(correlation([1, 2, 3], [2, 4, 5]), correlation([1, 2, 3], [6, 4, 2]));
```

```
3 * sqrt(21) / 14 -1
```

### linearRegression

`linearRegression(T[] xs, T[] ys, symbol x): expr`

*Since 0.7.0*

The line that is closest to some points, as a formula in x. It makes the sum of the squares of the vertical distances as small as possible.

```moi
symbol x;
print(linearRegression([1, 2, 3], [2, 4, 5], x));
```

```
3 * x / 2 + 2/3
```

## Probability

### bayes

`bayes(T[] before, T[] observed): rational[]`

*Since 0.7.0*

The chance of each cause, after something was observed. The first list has the chance of each cause without knowing that, and the second one how likely the observation is for each cause. In the example, 1% of the people are ill, and a test finds 99% of them, but it is also wrong for 5% of the healthy ones. After a positive test, the chance to be ill is only 1/6.

```moi
print(bayes([percent(1), percent(99)], [percent(99), percent(5)]));
```

```
[1/6, 5/6]
```

### distribution

`distribution(T[] values, T[] probabilities): distribution`

*Since 0.7.0*

A random variable from its table: the possible values, and the probability of each. The probabilities add up to 1. For the usual kinds there is no need for a table: uniformDistribution, binomialDistribution, geometricDistribution, hypergeometricDistribution, poissonDistribution, normalDistribution and exponentialDistribution.

```moi
distribution d = distribution([0, 10, 100], [percent(90), percent(9), percent(1)]);
print(d);
print(mean(d));
```

```
{0: 0.9, 10: 0.09, 100: 0.01}
1.9
```

### uniformDistribution

`uniformDistribution(int from, int to): distribution`

*Since 0.7.0*

A random variable whose values are all the integers between two others, equally likely, like a die.

```moi
distribution die = uniformDistribution(1, 6);
print(die);
print(die + die);
```

```
{1: 1/6, 2: 1/6, 3: 1/6, 4: 1/6, 5: 1/6, 6: 1/6}
{2: 1/36, 3: 1/18, 4: 1/12, 5: 1/9, 6: 5/36, 7: 1/6, 8: 5/36, 9: 1/9, 10: 1/12, 11: 1/18, 12: 1/36}
```

### binomialDistribution

`binomialDistribution(int trials, rational p): distribution`

*Since 0.7.0*

How many trials succeed, if there are some independent ones with the same chance p, like the heads in 10 throws of a coin.

```moi
var heads = binomialDistribution(10, percent(50));
print(probability(heads, 3), mean(heads), variance(heads));
```

```
15/128 5 2.5
```

### geometricDistribution

`geometricDistribution(rational p): distribution`

*Since 0.7.0*

Which trial is the first that succeeds, if each has the chance p: 1, 2, 3 and so on, without an end.

```moi
var first = geometricDistribution(div(1, 6));
print(probability(first, 1), probability(first, 4, infinity), mean(first));
```

```
1/6 125/216 6
```

### hypergeometricDistribution

`hypergeometricDistribution(int total, int good, int drawn): distribution`

*Since 0.7.0*

How many good items are among those drawn, if none is put back. The example is a lottery with 49 numbers, where 6 are drawn.

```moi
print(probability(hypergeometricDistribution(49, 6, 6), 6));
```

```
1/13983816
```

### poissonDistribution

`poissonDistribution(rational mean): distribution`

*Since 0.7.0*

How many times something happens, if it happens at random moments and its mean is known, like the calls that come in an hour.

```moi
var calls = poissonDistribution(2);
print(probability(calls, 0), probability(calls, 3));
print(decimals(100 * probability(calls, 1, infinity), 1));
```

```
1 / e ** 2 4 / (3 * e ** 2)
86.5
```

### normalDistribution

`normalDistribution(rational mean, rational deviation): distribution`

*Since 0.7.0*

The bell curve, from its mean and its standard deviation, for things made of many small causes, like heights. Its probabilities are doubles, and one value alone has the probability 0, so ask for an interval.

```moi
var points = normalDistribution(100, 15);
print(probability(points, 85, 115));
print(decimals(100 * probability(points, 130, infinity), 2));
```

```
0.682689492137086
2.28
```

### exponentialDistribution

`exponentialDistribution(rational rate): distribution, with the mean 1 / rate`

*Since 0.7.0*

The time until something happens, if it happens at random moments. The rate is how many times it happens in a unit of time, so the mean is 1 / rate. One moment alone has the probability 0, so ask for an interval.

```moi
var wait = exponentialDistribution(2);
print(mean(wait), probability(wait, 0, 1), probability(wait, 1, infinity));
```

```
0.5 1 - 1 / e ** 2 1 / e ** 2
```

### probability

`probability(distribution d, value): expr, or probability(distribution d, from, to): expr, where both ends count`

*Since 0.7.0*

The chance of a value of a distribution, or of a value between two others, which count too. The ends can also be infinity and -infinity.

```moi
var die = uniformDistribution(1, 6);
print(probability(die, 6), probability(die, 2, 4), probability(die + die, 10, infinity));
```

```
1/6 1/2 1/6
```

### randomFrom

`randomFrom(distribution d): rational`

*Since 0.7.0*

A random value of a distribution, where the likely ones come more often. After randomSeed, the same values come again. Those of a normal or an exponential distribution are rounded to 10 decimals.

```moi
randomSeed(1);
var die = uniformDistribution(1, 6);
print([randomFrom(die) for (i in range(0, 10))]);
```

```
[5, 6, 4, 4, 5, 3, 4, 5, 4, 5]
```

## Logic

### implies

`implies(a, b): bool, lukamoi or formula, like a and b`

*Since 0.7.0. In 0.7.0, only for lukamoi values*

If a, then b. For bool values it is false only if a is true and b is false. With possible, it follows the rule of Lukasiewicz: true if b is at least as true as a. With symbols, it is a formula.

```moi
symbol p;
symbol q;
print(implies(true, false), implies(possible, possible), implies(p, q));
```

```
false true implies(p, q)
```

### iff

`iff(a, b): bool, lukamoi or formula, like a and b`

*Since 0.8.0*

a if and only if b: true if both have the same value. With symbols, it is a formula.

```moi
symbol p;
symbol q;
print(iff(true, false), iff(p, !q));
```

```
false iff(p, !q)
```

### truthTable

`truthTable(formula f, formula g...): void`

*Since 0.8.0*

Prints the values of some formulas for all the values of their symbols.

```moi
symbol p;
symbol q;
truthTable(p && q, implies(p, q));
```

```
p     | q     | p && q | implies(p, q)
------+-------+--------+--------------
false | false | false  | true
false | true  | false  | true
true  | false | false  | false
true  | true  | true   | true
```

### isTautology

`isTautology(formula f): bool`

*Since 0.8.0*

Whether a formula is true for all the values of its symbols.

```moi
symbol p;
symbol q;
print(isTautology(p || !p), isTautology(p || q));
```

```
true false
```

### isSatisfiable

`isSatisfiable(formula f): bool`

*Since 0.8.0*

Whether a formula is true for some values of its symbols.

```moi
symbol p;
symbol q;
print(isSatisfiable(p && !q), isSatisfiable(p && !p));
```

```
true false
```

### isContradiction

`isContradiction(formula f): bool`

*Since 0.8.0*

Whether a formula is false for all the values of its symbols.

```moi
symbol p;
symbol q;
print(isContradiction(p && !p), isContradiction(p && q));
```

```
true false
```

### isContingent

`isContingent(formula f): bool`

*Since 0.8.0*

Whether a formula is true for some values of its symbols, and false for others.

```moi
symbol p;
symbol q;
print(isContingent(p && q), isContingent(p || !p));
```

```
true false
```

### areEquivalent

`areEquivalent(formula f, formula g): bool`

*Since 0.8.0*

Whether two formulas have the same value for all the values of their symbols. The operator == only asks if they are written in the same way.

```moi
symbol p;
symbol q;
print(areEquivalent(implies(p, q), !p || q), areEquivalent(p, q));
```

```
true false
```

### isConsequence

`isConsequence(formula[] premises, formula f): bool`

*Since 0.8.0*

Whether a formula is true each time when all the premises are true.

```moi
symbol p;
symbol q;
print(isConsequence([p, implies(p, q)], q), isConsequence([q, implies(p, q)], p));
```

```
true false
```

### findModel

`findModel(formula f): map<string, bool>?`

*Since 0.8.0*

Values of the symbols that make a formula true, or null if there are none.

```moi
symbol p;
symbol q;
print(findModel(p && !q), findModel(p && !p));
```

```
{"p": true, "q": false} null
```

### syntaxTree

`syntaxTree(formula f): void`

*Since 0.8.0*

Draws a formula as a tree, with the root at the top, to see what was joined first.

```moi
symbol p;
symbol q;
symbol r;
syntaxTree(p && !q && r);
```

```
    _&&_
   /    \
  &&     r
 /  \
p    !
     |
     q
```

### subformulas

`subformulas(formula f): formula[]`

*Since 0.8.0*

The formula itself and all the smaller formulas inside it, each only once.

```moi
symbol p;
symbol q;
print(subformulas(!(p && q)));
```

```
[!(p && q), p && q, p, q]
```

### formulaHeight

`formulaHeight(formula f): int`

*Since 0.8.0*

The number of levels of the syntax tree of a formula. For a symbol it is 1.

```moi
symbol p;
symbol q;
print(formulaHeight(!(p && q)));
```

```
3
```

### formulaSize

`formulaSize(formula f): int`

*Since 0.8.0*

The number of nodes of the syntax tree of a formula. The parentheses are not counted.

```moi
symbol p;
symbol q;
print(formulaSize(!(p && q)));
```

```
4
```

### toCnf

`toCnf(formula f): formula`

*Since 0.8.0*

The conjunctive normal form of a formula: clauses joined by &&. After showSteps(), it shows each transformation.

```moi
symbol p;
symbol q;
symbol r;
print(toCnf(implies(p, q && r)));
```

```
(!p || q) && (!p || r)
```

### toDnf

`toDnf(formula f): formula`

*Since 0.8.0*

The disjunctive normal form of a formula: conjunctions like p && q, with "or" between them. After showSteps(), it shows each transformation.

```moi
symbol p;
symbol q;
symbol r;
print(toDnf((p || q) && !r));
```

```
p && !r || q && !r
```

### clauses

`clauses(formula f): formula[][]`

*Since 0.8.0*

The clauses of the conjunctive normal form of a formula, each as a list of symbols and negated symbols.

```moi
symbol p;
symbol q;
symbol r;
print(clauses(implies(p, q) && r));
```

```
[[!p, q], [r]]
```

### complement

`complement(formula f): formula`

*Since 0.8.0*

Changes each symbol of a formula into its opposite, and exchanges "and" with "or". It is equivalent to the negation, and it changes a CNF into a DNF, and a DNF into a CNF.

```moi
symbol p;
symbol q;
symbol r;
print(complement((p && q) && !r));
```

```
!p || !q || r
```

### resolution

`resolution(formula[] premises, formula conclusion): bool`

*Since 0.8.0*

Proves by resolution that a conclusion follows from some premises. After showSteps(), it shows the proof, or for what values the conclusion is false. To prove a contradiction, the conclusion is false.

```moi
symbol p;
symbol q;
showSteps();
print(resolution([p, implies(p, q)], q));
```

```
  resolution: 1. {p}  premise
  resolution: 2. {!p, q}  premise
  resolution: 3. {!q}  from the opposite of the conclusion
  resolution: 4. {q}  resolution of 1 and 2, for p
  resolution: 5. {}  resolution of 4 and 3, for q
  resolution: the empty clause {} is always false, so the conclusion follows
true
```

### checkProof

`checkProof(string[] lines): bool, or checkProof(string[] lines, formula[] premises, formula conclusion): bool, also with what had to be proved`

*Since 0.8.0*

Whether a proof by natural deduction from texts is correct, for example one from a file. For a proof of your own, write proof { ... } in the program, which is checked before it runs. Each text is a line, written as inside proof { ... }. After showSteps(), it explains each wrong line. With the premises and the conclusion of an exercise, the last line must be exactly that.

```moi
symbol p;
symbol q;
var lines = [
    "[p && q] |- p && q by premise",
    "[p && q] |- p by andE1(1)"
];
print(checkProof(lines), checkProof(lines, [p && q], q));
```

```
true false
```

### isPossible

`isPossible(lukamoi a): bool, false only for false`

*Since 0.7.0*

Whether a lukamoi is not false, so it is true or possible.

```moi
lukamoi rain = possible;
print(isPossible(rain), isPossible(false));
```

```
true false
```

### isCertain

`isCertain(lukamoi a): bool, true only for true`

*Since 0.7.0*

Whether a lukamoi is true, and not only possible.

```moi
lukamoi rain = possible;
print(isCertain(rain), isCertain(true));
```

```
false true
```

### lukamoiTable

`lukamoiTable(formula f, formula g...): void`

*Since 0.8.0*

Like truthTable, but the symbols can also be possible.

```moi
symbol p;
lukamoiTable(p || !p, implies(p, p));
```

```
p        | p || !p  | implies(p, p)
---------+----------+--------------
false    | true     | true
possible | possible | true
true     | true     | true
```

## Exact functions

### sqrt

`sqrt(x): expr, or double for a double`

*Since 0.1.0*

The square root of a number. The result stays exact.

```moi
print(sqrt(16), sqrt(8), sqrt(2.0));
```

```
4 2 * sqrt(2) 1.4142135623730951
```

### exp

`exp(x): expr, or double for a double`

*Since 0.1.0*

The number e raised to a power.

```moi
symbol x;
print(exp(0), exp(1), diff(exp(2 * x), x));
```

```
1 e 2 * e ** (2 * x)
```

### ln

`ln(x): expr, or double for a double`

*Since 0.1.0*

The natural logarithm, with the base e.

```moi
print(ln(1), ln(e), ln(8));
```

```
0 1 3 * ln(2)
```

### log

`log(x, base): expr, or double for a double`

*Since 0.1.0*

The logarithm of a number in a given base. For the base 10 there is also lg, and for the base e there is ln.

```moi
print(log(8, 2), log(1000, 10));
```

```
3 3
```

### lg

`lg(x): expr, or double for a double`

*Since 0.8.5*

The logarithm with the base 10.

```moi
print(lg(1000), lg(0.01), lg(50));
```

```
3 -2.0 lg(50)
```

### sin

`sin(x): expr, or double for a double`

*Since 0.1.0*

The sine of an angle in radians. The result is exact when the angle is.

```moi
print(sin(0), sin(div(pi, 6)));
```

```
0 1/2
```

### cos

`cos(x): expr, or double for a double`

*Since 0.1.0*

The cosine of an angle in radians. The result is exact when the angle is.

```moi
print(cos(pi), cos(div(pi, 4)));
```

```
-1 sqrt(2) / 2
```

### tan

`tan(x): expr, or double for a double`

*Since 0.1.0*

The tangent of an angle in radians. The result is exact when the angle is.

```moi
print(tan(div(pi, 4)));
```

```
1
```

### arcsin

`arcsin(x): expr, or double for a double`

*Since 0.1.0*

The angle, in radians, that has the given sine.

```moi
print(arcsin(1));
```

```
pi / 2
```

### arccos

`arccos(x): expr, or double for a double`

*Since 0.1.0*

The angle, in radians, that has the given cosine.

```moi
print(arccos(0));
```

```
pi / 2
```

### arctan

`arctan(x): expr, or double for a double`

*Since 0.1.0*

The angle, in radians, that has the given tangent.

```moi
print(arctan(1));
```

```
pi / 4
```

## Number theory

### gcd

`gcd(int a, int b): int`

*Since 0.1.0*

The greatest common divisor of two integers, by Euclid's algorithm.

```moi
print(gcd(48, 18));
```

```
6
```

### lcm

`lcm(int a, int b): int`

*Since 0.1.0*

The least common multiple of two integers.

```moi
print(lcm(4, 6));
```

```
12
```

### extendedGcd

`extendedGcd(int a, int b): int[], with [gcd, x, y]`

*Since 0.1.0*

The greatest common divisor of a and b, and two numbers x and y for which a * x + b * y equals it.

```moi
print(extendedGcd(30, 12));
```

```
[6, 1, -2]
```

### isPrime

`isPrime(int n): bool`

*Since 0.1.0*

Tells if a number is prime.

```moi
print(isPrime(97), isPrime(91));
```

```
true false
```

### primes

`primes(int n): int[]`

*Since 0.1.0*

All the prime numbers up to n, by the sieve of Eratosthenes.

```moi
print(primes(20));
```

```
[2, 3, 5, 7, 11, 13, 17, 19]
```

### primesRange

`primesRange(int from, int to): int[]`

*Since 0.6.0*

All the prime numbers between two numbers, including both. If the first number is larger, they are in descending order. The numbers can be large, as long as they are not too far from each other.

```moi
print(primesRange(980, 1000));
print(primesRange(1000, 980));
print(primesRange(1000000000, 1000000100));
```

```
[983, 991, 997]
[997, 991, 983]
[1000000007, 1000000009, 1000000021, 1000000033, 1000000087, 1000000093, 1000000097]
```

### factorize

`factorize(int n): map<int, int>`

*Since 0.1.0. Until 0.5.1, it gave a list, like [2, 2, 3] for 12*

The prime factors of n, each with its exponent. To see them written as on paper, use showFactors.

```moi
print(factorize(360));
map<int, int> factors = factorize(360);
int divisors = 1;
for (prime in factors) {
    divisors *= (factors[prime] ?? 0) + 1;
}
print(divisors, divisorCount(360));
```

```
{2: 3, 3: 2, 5: 1}
24 24
```

### showFactors

`showFactors(int n): void`

*Since 0.6.0*

Prints n as a product of prime numbers, as on paper, or tells that it is prime. For computing with the factors, use factorize.

```moi
showFactors(360);
showFactors(1024);
showFactors(97);
```

```
360 = (2 ** 3) * (3 ** 2) * 5
1024 = 2 ** 10
97 is prime
```

### divisors

`divisors(int n): int[]`

*Since 0.2.0*

All the divisors of a number, from the smallest.

```moi
print(divisors(12));
```

```
[1, 2, 3, 4, 6, 12]
```

### divisorCount

`divisorCount(int n): int`

*Since 0.2.0*

How many divisors a number has.

```moi
print(divisorCount(12));
```

```
6
```

### divisorSum

`divisorSum(int n): int`

*Since 0.2.0*

The sum of the divisors of a number, with 1 and the number itself.

```moi
print(divisorSum(12));
```

```
28
```

### totient

`totient(int n): int`

*Since 0.1.0*

How many numbers from 1 to n have no common divisor with n, except 1.

```moi
print(totient(12));
```

```
4
```

### powMod

`powMod(int value, int exponent, int modulus): int`

*Since 0.1.0*

The remainder of a power divided by the modulus, without working out the whole power.

```moi
print(powMod(2, 100, 7));
```

```
2
```

### modInverse

`modInverse(int value, int modulus): int?`

*Since 0.1.0*

The number that multiplied by the value gives 1 modulo the modulus, or null if there is none.

```moi
print(modInverse(3, 7), modInverse(2, 4));
```

```
5 null
```

### chineseRemainder

`chineseRemainder(int[] remainders, int[] moduli): int?`

*Since 0.1.0*

The smallest number with the given remainders, or null if there is none. Here it gives 2 when divided by 3, and 3 when divided by 5.

```moi
print(chineseRemainder([2, 3], [3, 5]));
```

```
8
```

### fibonacci

`fibonacci(int n): int`

*Since 0.1.0*

The Fibonacci number at a position, where the first two are 0 and 1.

```moi
print(fibonacci(10));
```

```
55
```

## Numeral systems

### toBase

`toBase(x, int base): string, with a base from 2 to 36, where the period is between parentheses, like 0.0(0011)`

*Since 0.1.0*

Writes a number in another base. The digits that repeat forever are between parentheses.

```moi
print(toBase(2026, 16), toBase(0.1, 2));
```

```
7EA 0.0(0011)
```

### fromBase

`fromBase(string digits, int base): int, with a base from 2 to 36`

*Since 0.1.0*

Reads an integer written in another base.

```moi
print(fromBase("7EA", 16), fromBase("1010", 2));
```

```
2026 10
```

### fractionFromBase

`fractionFromBase(string digits, int base): rational, where the period is between parentheses, like 0.0(0011)`

*Since 0.2.0*

Reads a number that has a point, written in another base. The digits that repeat forever are between parentheses.

```moi
print(fractionFromBase("0.1", 2), fractionFromBase("0.(3)", 10));
```

```
0.5 1/3
```

### convertBase

`convertBase(string digits, int from, int to): string, with bases from 2 to 36`

*Since 0.2.0*

Writes a number from one base in another. It can have a point and a period.

```moi
print(convertBase("7EA", 16, 2), convertBase("0.1", 3, 10));
```

```
11111101010 0.(3)
```

## Random numbers

### random

`random(int from, int to): int, where both can also be chosen, or random(): double, from 0 to 1`

*Since 0.2.0*

A random integer between two others, which can also be chosen. Without arguments, a random number at least 0 and less than 1.

```moi
randomSeed(5);
print(random(1, 6), random(1, 6));
```

```
4 2
```

### randomSeed

`randomSeed(int seed): void, so that the same random numbers come each time`

*Since 0.2.0*

After the same seed, the same random numbers follow. It helps to repeat a run.

```moi
randomSeed(5);
var first = random(1, 100);
randomSeed(5);
print(first == random(1, 100));
```

```
true
```

### shuffle

`shuffle(T[] v): void`

*Since 0.2.0*

Puts the elements of a list in a random order.

```moi
randomSeed(1);
int[] v = [1, 2, 3, 4];
shuffle(v);
print(v);
```

```
[1, 2, 4, 3]
```

### geneticSearch

`geneticSearch(expr f, symbol[] unknowns, int from, int to): int[], the integers found that make f small`

*Since 0.2.0*

Looks for integers that make an expression as small as possible, by a genetic algorithm. The result may not be the best one.

```moi
randomSeed(1);
symbol x;
print(geneticSearch((x - 7) ** 2, [x], 0, 20));
```

```
[7]
```

## Lists

### makeList

`makeList(int size, T value): T[], or makeList(int rows, int columns, T value): T[][], and so on`

*Since 0.5.0*

Makes a list with a number of elements, all with the same value. With more sizes, it makes a list of lists, where each row is separate.

```moi
print(makeList(5, 0));
int[][] g = makeList(2, 3, 0);
g[0][1] = 7;
print(g);
```

```
[0, 0, 0, 0, 0]
[[0, 7, 0], [0, 0, 0]]
```

### len

`len(c): int, for a list, a string or another collection`

*Since 0.1.0*

How many elements a collection has, or how many characters a text has.

```moi
print(len([5, 7, 9]), len("moisil"));
```

```
3 6
```

### isEmpty

`isEmpty(c): bool`

*Since 0.1.0*

Tells if a text or a collection has nothing in it.

```moi
print(isEmpty([]), isEmpty("a"));
```

```
true false
```

### append

`append(T[] v, T value): void`

*Since 0.1.0*

Puts a value at the end of a list.

```moi
int[] v = [1, 2];
append(v, 3);
print(v);
```

```
[1, 2, 3]
```

### insert

`insert(T[] v, int position, T value): void, where the elements from that position move to the right`

*Since 0.2.0*

Puts a value at a position of a list. The elements from there on move to the right.

```moi
int[] v = [1, 3];
insert(v, 1, 2);
print(v);
```

```
[1, 2, 3]
```

### remove

`remove(c, value): bool, for a list, a set, a trie or a key of a map, true if it was there`

*Since 0.1.0*

Takes a value out of a list or a set, a word out of a trie, or a key out of a map. In a list, only the first element equal to it is taken out. The result tells if it was there.

```moi
int[] v = [5, 2, 8, 2];
print(remove(v, 2), v);
var s = set([1, 2]);
print(remove(s, 5), s);
```

```
true [5, 8, 2]
false {1, 2}
```

### removeAt

`removeAt(T[] v, int position): T, the element that was there`

*Since 0.2.0*

Takes the element at a position out of a list, and returns it.

```moi
int[] v = [10, 20, 30];
print(removeAt(v, 1), v);
```

```
20 [10, 30]
```

### removeAll

`removeAll(T[] v, T value): int, how many were removed`

*Since 0.2.0*

Takes out of a list all the elements equal to a value. The result is how many there were. To empty a list, there is clear.

```moi
int[] v = [5, 1, 5];
print(removeAll(v, 5), v);
```

```
2 [1]
```

### clear

`clear(c): void, for any collection except trees`

*Since 0.5.0*

Takes everything out of a list or another collection. Other names of the same collection see it empty too.

```moi
int[] v = [1, 2, 3];
clear(v);
print(v, isEmpty(v));
```

```
[] true
```

### contains

`contains(c, T value): bool, for a string, a list, a set or a trie`

*Since 0.1.0*

Tells if a value is in a list, a set or a trie, or if a text contains another. The operator in does the same.

```moi
print(contains([1, 2, 3], 2), contains("banana", "nan"));
```

```
true true
```

### count

`count(c, T value): int, for a string or a list`

*Since 0.1.0*

How many times a value appears in a list, or a text in another.

```moi
print(count([1, 2, 1], 1), count("banana", "an"));
```

```
2 2
```

### indexOf

`indexOf(c, T value): int?, for a string or a list`

*Since 0.1.0*

The first position of a value in a list, or of a text in another, or null if it is not there.

```moi
print(indexOf([5, 7, 7], 7), indexOf("banana", "na"), indexOf([1], 2));
```

```
1 2 null
```

### lastIndexOf

`lastIndexOf(c, T value): int?, for a string or a list`

*Since 0.1.0*

The last position of a value in a list, or of a text in another, or null if it is not there.

```moi
print(lastIndexOf([5, 7, 7], 7), lastIndexOf("banana", "na"));
```

```
2 4
```

### reverse

`reverse(string s): string, or reverse(T[] v): void`

*Since 0.1.0*

Gives a text written backwards, or changes a list so that its last element comes first.

```moi
print(reverse("moisil"));
int[] v = [1, 2, 3];
reverse(v);
print(v);
```

```
lisiom
[3, 2, 1]
```

### rotate

`rotate(T[] v, int places): void, to the left`

*Since 0.2.0*

Moves the elements of a list to the left. Those that leave at the start come back at the end.

```moi
int[] v = [1, 2, 3, 4];
rotate(v, 1);
print(v);
```

```
[2, 3, 4, 1]
```

### fill

`fill(T[] v, T value): void`

*Since 0.1.0*

Changes all the elements of a list to one value.

```moi
int[] v = [1, 2, 3];
fill(v, 0);
print(v);
```

```
[0, 0, 0]
```

### unique

`unique(T[] v): T[]`

*Since 0.2.0*

Makes a new list where each value appears only once.

```moi
print(unique([3, 1, 3, 2, 1]));
```

```
[3, 1, 2]
```

### range

`range(int from, int to, int step): int[], where step is optional`

*Since 0.1.0*

A list of integers from one number up to another, which is not included. The step can also be negative.

```moi
print(range(0, 5), range(10, 0, -3));
```

```
[0, 1, 2, 3, 4] [10, 7, 4, 1]
```

### equals

`equals(a, b): bool, for two collections or objects of the same type`

*Since 0.1.0*

Tells if two collections or objects have equal contents.

```moi
print(equals([1, 2], [1, 2]), equals(set([1, 2]), set([2, 3])));
```

```
true false
```

### compare

`compare(T[] a, T[] b): int`

*Since 0.1.0*

Compares two lists like words in a dictionary. The result is negative, 0 or positive, for before, equal or after.

```moi
print(compare([1, 2], [1, 3]), compare([2], [1, 9]), compare([1], [1]));
```

```
-1 1 0
```

### mismatch

`mismatch(T[] a, T[] b): int?`

*Since 0.1.0*

The first position where two lists differ, or null if they are equal.

```moi
print(mismatch([1, 2, 3], [1, 5, 3]));
```

```
1
```

### copyOf

`copyOf(c), for any collection or object`

*Since 0.1.0*

Makes a new collection or object with the same contents. The lists and other collections inside are copied too, so that changing the copy does not change the original. Only the objects inside stay shared.

```moi
int[][] v = [[1, 2], [3]];
var w = copyOf(v);
w[0][0] = 9;
print(v, w);
```

```
[[1, 2], [3]] [[9, 2], [3]]
```

### copyOfRange

`copyOfRange(T[] v, int from, int to): T[]`

*Since 0.1.0*

Makes a new list from the positions from..to-1 of another.

```moi
print(copyOfRange([10, 20, 30, 40], 1, 3));
```

```
[20, 30]
```

### toList

`toList(c): T[], for any collection except bitset and map`

*Since 0.1.0*

Puts the elements of a collection in a new list.

```moi
print(toList(set([3, 1, 2])));
```

```
[1, 2, 3]
```

## Sorting and searching

### sort

`sort(T[] v): void`

*Since 0.1.0*

Sorts a list from the smallest element to the largest.

```moi
int[] v = [3, 1, 2];
sort(v);
print(v);
```

```
[1, 2, 3]
```

### sortBy

`sortBy(T[] v, string field): void, for a list of objects, where the field is written between quotes`

*Since 0.2.0*

Sorts a list of objects by one of their fields. For objects of a class Student with a field mark: sortBy(students, "mark").

```moi
open class Student {
    string name;
    int mark;
}

function main(): void {
    var students = [Student("Ana", 10), Student("Dan", 7)];
    sortBy(students, "mark");
    print(students[0].name);
}
```

```
Dan
```

### bubbleSort

`bubbleSort(T[] v): void`

*Since 0.1.0*

Sorts a list by swapping neighbors that are in the wrong order.

```moi
int[] v = [3, 1, 2];
bubbleSort(v);
print(v);
```

```
[1, 2, 3]
```

### insertionSort

`insertionSort(T[] v): void`

*Since 0.1.0*

Sorts a list by putting each element in its place among the previous ones.

```moi
int[] v = [3, 1, 2];
insertionSort(v);
print(v);
```

```
[1, 2, 3]
```

### selectionSort

`selectionSort(T[] v): void`

*Since 0.1.0*

Sorts a list by finding the smallest element, then the next one, and so on.

```moi
int[] v = [3, 1, 2];
selectionSort(v);
print(v);
```

```
[1, 2, 3]
```

### mergeSort

`mergeSort(T[] v): void`

*Since 0.1.0*

Sorts a list by sorting its halves and then merging them.

```moi
int[] v = [3, 1, 2];
mergeSort(v);
print(v);
```

```
[1, 2, 3]
```

### quickSort

`quickSort(T[] v): void`

*Since 0.1.0*

Sorts a list by splitting it around an element: smaller ones before it, and larger ones after.

```moi
int[] v = [3, 1, 2];
quickSort(v);
print(v);
```

```
[1, 2, 3]
```

### heapSort

`heapSort(T[] v): void`

*Since 0.1.0*

Sorts a list by using a heap, which always knows the largest element.

```moi
int[] v = [3, 1, 2];
heapSort(v);
print(v);
```

```
[1, 2, 3]
```

### countingSort

`countingSort(int[] v): void`

*Since 0.1.0*

Sorts integers by counting how many times each appears. It is very fast when they are close to each other.

```moi
int[] v = [3, 1, 3, 2];
countingSort(v);
print(v);
```

```
[1, 2, 3, 3]
```

### radixSort

`radixSort(int[] v): void`

*Since 0.1.0*

Sorts integers digit by digit.

```moi
int[] v = [170, 45, 75];
radixSort(v);
print(v);
```

```
[45, 75, 170]
```

### binarySearch

`binarySearch(T[] v, T value): int?`

*Since 0.1.0*

Finds the position of a value in a sorted list by halving it again and again, or null if it is not there.

```moi
print(binarySearch([1, 3, 5, 7], 5), binarySearch([1, 3], 2));
```

```
2 null
```

### lowerBound

`lowerBound(T[] v, T value): int, the first position with at least the value`

*Since 0.2.0*

In a sorted list, the first position whose element is at least the value.

```moi
print(lowerBound([1, 3, 3, 5], 3));
```

```
1
```

### upperBound

`upperBound(T[] v, T value): int, the first position with more than the value`

*Since 0.2.0*

In a sorted list, the first position whose element is greater than the value.

```moi
print(upperBound([1, 3, 3, 5], 3));
```

```
3
```

### inversions

`inversions(T[] v): int, the pairs in the wrong order`

*Since 0.2.0*

How many pairs of elements are in the wrong order.

```moi
print(inversions([3, 1, 2]));
```

```
2
```

## Texts

### concat

`concat(values...): string`

*Since 0.1.0*

Joins some values of any type in one text.

```moi
print(concat("x = ", 5, ", y = ", 2.5));
```

```
x = 5, y = 2.5
```

### substring

`substring(string s, int from, int to): string, where to is optional`

*Since 0.1.0*

The part of a text at the positions from..to-1, or up to its end if the last position is missing.

```moi
print(substring("moisil", 0, 3), substring("moisil", 3));
```

```
moi sil
```

### split

`split(string s, string separator): string[]`

*Since 0.1.0*

Cuts a text into pieces at each separator.

```moi
print(split("a,b,c", ","));
```

```
["a", "b", "c"]
```

### join

`join(T[] v, string separator): string`

*Since 0.1.0*

Joins the elements of a list in one text, with a separator between them.

```moi
print(join([1, 2, 3], " + "));
```

```
1 + 2 + 3
```

### replace

`replace(string s, string pattern, string replacement): string`

*Since 0.1.0*

Changes a text everywhere it appears in another.

```moi
print(replace("banana", "na", "NA"));
```

```
baNANA
```

### trim

`trim(string s): string`

*Since 0.1.0*

Takes out the spaces at the start and at the end of a text.

```moi
print(concat("[", trim("  moi  "), "]"));
```

```
[moi]
```

### repeat

`repeat(string s, int times): string`

*Since 0.1.0*

Writes a text several times.

```moi
print(repeat("ab", 3));
```

```
ababab
```

### padLeft

`padLeft(value, int width): string`

*Since 0.4.0*

Puts spaces before a value, up to a width. It aligns columns to the right.

```moi
print(padLeft(7, 4));
print(padLeft(123, 4));
```

```
   7
 123
```

### padRight

`padRight(value, int width): string`

*Since 0.4.0*

Puts spaces after a value, up to a width. It aligns columns to the left.

```moi
print(padRight("Ana", 6), 10);
print(padRight("Dan", 6), 7);
```

```
Ana    10
Dan    7
```

### startsWith

`startsWith(string s, string prefix): bool`

*Since 0.1.0*

Tells if a text starts with another.

```moi
print(startsWith("moisil", "moi"));
```

```
true
```

### endsWith

`endsWith(string s, string suffix): bool`

*Since 0.1.0*

Tells if a text ends with another.

```moi
print(endsWith("program.moi", ".moi"));
```

```
true
```

### toUpper

`toUpper(string s): string`

*Since 0.1.0*

Writes a text with capital letters.

```moi
print(toUpper("Turbo Moisil"));
```

```
TURBO MOISIL
```

### toLower

`toLower(string s): string`

*Since 0.1.0*

Writes a text with small letters.

```moi
print(toLower("Turbo Moisil"));
```

```
turbo moisil
```

### isLetter

`isLetter(string character): bool`

*Since 0.1.0*

Tells if a character is a letter.

```moi
print(isLetter("a"), isLetter("7"));
```

```
true false
```

### isDigit

`isDigit(string character): bool`

*Since 0.1.0*

Tells if a character is a digit.

```moi
print(isDigit("7"), isDigit("a"));
```

```
true false
```

### isSpace

`isSpace(string character): bool`

*Since 0.1.0*

Tells if a character is a space, a tab or a new line.

```moi
print(isSpace(" "), isSpace("a"));
```

```
true false
```

### code

`code(string character): int`

*Since 0.1.0*

The Unicode code of a character.

```moi
print(code("A"));
```

```
65
```

### char

`char(int code): string`

*Since 0.1.0*

The character with a given Unicode code.

```moi
print(char(65));
```

```
A
```

### parseInt

`parseInt(string s): int?`

*Since 0.1.0*

Reads an integer from a text, or gives null if the text is not an integer.

```moi
print(parseInt("42"), parseInt("4x"));
```

```
42 null
```

### parseDouble

`parseDouble(string s): double?`

*Since 0.1.0*

Reads a double from a text, or gives null if the text is not a number.

```moi
print(parseDouble("2.5"), parseDouble("abc"));
```

```
2.5 null
```

### isPalindrome

`isPalindrome(string s): bool`

*Since 0.1.0*

Tells if a text is the same when read backwards.

```moi
print(isPalindrome("level"), isPalindrome("moi"));
```

```
true false
```

### isAnagram

`isAnagram(string a, string b): bool`

*Since 0.1.0*

Tells if two texts are made of the same letters.

```moi
print(isAnagram("listen", "silent"));
```

```
true
```

### kmp

`kmp(string text, string pattern): int[]`

*Since 0.1.0*

All the positions where a pattern appears in a text, by the algorithm of Knuth, Morris and Pratt.

```moi
print(kmp("ababa", "aba"));
```

```
[0, 2]
```

### levenshtein

`levenshtein(string a, string b): int`

*Since 0.1.0*

How many letters must be added, removed or changed to turn one text into another.

```moi
print(levenshtein("kitten", "sitting"));
```

```
3
```

### longestPalindrome

`longestPalindrome(string s): string`

*Since 0.1.0*

The longest part of a text that is the same when read backwards.

```moi
print(longestPalindrome("bananas"));
```

```
anana
```

### longestCommonSubsequence

`longestCommonSubsequence(string a, string b): string`

*Since 0.1.0*

The longest text whose letters appear in both texts in the same order, but not always next to each other.

```moi
print(longestCommonSubsequence("ABCBDAB", "BDCABA"));
```

```
BDAB
```

### runLength

`runLength(string s): string`

*Since 0.1.0*

Shortens a text by writing how many times each letter repeats.

```moi
print(runLength("aaabcc"));
```

```
a3b1c2
```

### huffman

`huffman(string s): map<string, string>`

*Since 0.1.0*

A code of 0 and 1 for each character of a text, shorter for those that appear often.

```moi
print(huffman("aaabbc"));
```

```
{"a": "0", "b": "11", "c": "10"}
```

### caesar

`caesar(string s, int shift): string`

*Since 0.1.0*

Moves each letter of a text by some places in the alphabet. A negative shift decodes it.

```moi
print(caesar("abc xyz", 3), caesar("def abc", -3));
```

```
def abc abc xyz
```

### evaluate

`evaluate(string expression): rational, with + - * / ** and parentheses`

*Since 0.2.0*

Works out an expression written as a text. In this text, / is the exact division.

```moi
print(evaluate("(1 + 2) * 3 / 2"));
```

```
4.5
```

### postfix

`postfix(string expression): string`

*Since 0.2.0*

Writes an expression with the operators after their numbers, so that no parentheses are needed.

```moi
print(postfix("(1 + 2) * 3"));
```

```
1 2 + 3 *
```

## Stacks, queues, sets and maps

### stack

`stack(T[] v): stack<T>, where v is optional`

*Since 0.1.0*

Creates a stack, from which the last element put in comes out first.

```moi
var s = stack([1, 2]);
push(s, 3);
print(pop(s), s);
```

```
3 [1, 2]
```

### push

`push(stack<T> s, T value): void`

*Since 0.1.0*

Puts a value on top of a stack.

```moi
var s = stack([1]);
push(s, 2);
print(s);
```

```
[1, 2]
```

### pop

`pop(stack<T> s): T`

*Since 0.1.0*

Takes out the last element put in a stack.

```moi
var s = stack([1, 2, 3]);
print(pop(s), s);
```

```
3 [1, 2]
```

### queue

`queue(T[] v): queue<T>, where v is optional`

*Since 0.1.0*

Creates a queue, from which the elements come out in the order in which they were put.

```moi
var q = queue([1, 2]);
enqueue(q, 3);
print(dequeue(q), q);
```

```
1 [2, 3]
```

### priorityQueue

`priorityQueue(T[] v): priorityQueue<T>, where v is optional`

*Since 0.1.0*

Creates a queue from which the smallest element always comes out first.

```moi
var q = priorityQueue([5, 1, 3]);
print(dequeue(q), dequeue(q));
```

```
1 3
```

### enqueue

`enqueue(q, T value): void, for a queue or a priorityQueue`

*Since 0.1.0*

Puts a value in a queue or a priorityQueue.

```moi
var q = queue([1, 2]);
enqueue(q, 3);
print(q);
```

```
[1, 2, 3]
```

### dequeue

`dequeue(q): T, for a queue or a priorityQueue`

*Since 0.1.0*

Takes out the first element of a queue, or the smallest one of a priorityQueue.

```moi
var q = queue([5, 2]);
var p = priorityQueue([5, 2]);
print(dequeue(q), dequeue(p));
```

```
5 2
```

### peek

`peek(c): T, for a stack, a queue or a priorityQueue`

*Since 0.1.0*

The element that would be taken out next, which stays in its place.

```moi
var s = stack([1, 2]);
print(peek(s), s);
```

```
2 [1, 2]
```

### set

`set(T[] v): set<T>, where v is optional`

*Since 0.1.0*

Creates a set, where each value appears once and the values are in order.

```moi
print(set([3, 1, 3, 2]));
```

```
{1, 2, 3}
```

### add

`add(c, T value): bool, for a set or a trie, true if it was not there`

*Since 0.1.0*

Puts a value in a set, or a word in a trie. The result tells if it was new.

```moi
var s = set([1, 2]);
print(add(s, 3), add(s, 1), s);
```

```
true false {1, 2, 3}
```

### map

`map(): map<K, V>`

*Since 0.1.0*

Creates an empty map, which keeps a value for each key.

```moi
map<string, int> marks = map();
marks["Ana"] = 10;
print(marks, marks["Ana"]);
```

```
{"Ana": 10} 10
```

### containsKey

`containsKey(map<K, V> m, K key): bool`

*Since 0.1.0*

Tells if a map has a value for a key.

```moi
map<string, int> m = map();
m["Ana"] = 10;
print(containsKey(m, "Ana"), containsKey(m, "Dan"));
```

```
true false
```

### keys

`keys(map<K, V> m): K[]`

*Since 0.1.0*

The keys of a map, in order.

```moi
map<string, int> m = map();
m["b"] = 2;
m["a"] = 1;
print(keys(m));
```

```
["a", "b"]
```

### values

`values(map<K, V> m): V[]`

*Since 0.1.0*

The values of a map, in the order of their keys.

```moi
map<string, int> m = map();
m["b"] = 2;
m["a"] = 1;
print(values(m));
```

```
[1, 2]
```

## Bitsets

### bitset

`bitset(int size): bitset, where size is optional and only reserves space`

*Since 0.1.0*

Creates an empty set of indexes, which works like a long row of true and false values.

```moi
var b = bitset();
b[3] = true;
print(b, b[3], b[4]);
```

```
{3} true false
```

### cardinality

`cardinality(bitset b): int`

*Since 0.1.0*

How many bits are set in a bitset.

```moi
var b = bitset();
b[2] = true;
b[7] = true;
print(cardinality(b));
```

```
2
```

### nextSetBit

`nextSetBit(bitset b, int from): int?`

*Since 0.1.0*

The first position from the given one where a bitset has a bit, or null if there is none.

```moi
var b = bitset();
b[5] = true;
print(nextSetBit(b, 0), nextSetBit(b, 6));
```

```
5 null
```

### nextClearBit

`nextClearBit(bitset b, int from): int`

*Since 0.1.0*

The first position from the given one where a bitset has no bit.

```moi
var b = bitset();
b[0] = true;
b[1] = true;
print(nextClearBit(b, 0));
```

```
2
```

### flip

`flip(bitset b, int from, int to): void`

*Since 0.1.0*

Changes the bits of a bitset at the positions from..to-1.

```moi
var b = bitset();
b[1] = true;
flip(b, 0, 3);
print(b);
```

```
{0, 2}
```

## Trees

### sumTree

`sumTree(T[] v): segmentTree<T>`

*Since 0.1.0*

Creates a segment tree over a list, which quickly gives the sum of any part of it.

```moi
var t = sumTree([1, 2, 3, 4]);
update(t, 0, 10);
print(query(t, 0, 2));
```

```
12
```

### minTree

`minTree(T[] v): segmentTree<T>`

*Since 0.1.0*

Creates a segment tree over a list, which quickly gives the smallest element of any part of it.

```moi
var t = minTree([3, 9, 4, 1]);
print(query(t, 0, 3));
```

```
3
```

### maxTree

`maxTree(T[] v): segmentTree<T>`

*Since 0.1.0*

Creates a segment tree over a list, which quickly gives the largest element of any part of it.

```moi
var t = maxTree([3, 9, 4, 1]);
print(query(t, 2, 4));
```

```
4
```

### fenwickTree

`fenwickTree(T[] v): fenwickTree<T>`

*Since 0.1.0*

Creates a tree over a list of numbers, which quickly gives the sum of any part of it, even after changes.

```moi
var t = fenwickTree([1, 2, 3, 4]);
print(query(t, 1, 3));
update(t, 1, 10);
print(query(t, 1, 3));
```

```
5
13
```

### query

`query(tree, int from, int to): T, for positions from..to-1`

*Since 0.1.0*

The answer of a tree for the positions from..to-1: a sum, the smallest or the largest element.

```moi
var t = sumTree([1, 2, 3, 4]);
print(query(t, 1, 3));
```

```
5
```

### update

`update(tree, int position, T value): void`

*Since 0.1.0*

Changes an element of a segment tree or of a Fenwick tree.

```moi
var t = sumTree([1, 2, 3]);
update(t, 1, 10);
print(t);
```

```
[1, 10, 3]
```

### increase

`increase(tree, int position, T amount): void`

*Since 0.1.0*

Adds an amount to an element of a segment tree or of a Fenwick tree.

```moi
var t = sumTree([1, 2, 3]);
increase(t, 0, 5);
print(t, query(t, 0, 3));
```

```
[6, 2, 3] 11
```

### trie

`trie(string[] words): trie, where words is optional`

*Since 0.1.0*

Creates a trie, which quickly finds the words that start with a prefix.

```moi
var t = trie(["car", "card", "dog"]);
print(t, contains(t, "car"));
```

```
{"car", "card", "dog"} true
```

### countPrefix

`countPrefix(trie t, string prefix): int`

*Since 0.1.0*

How many words of a trie start with a prefix.

```moi
var t = trie(["car", "card", "dog"]);
print(countPrefix(t, "car"));
```

```
2
```

### wordsWithPrefix

`wordsWithPrefix(trie t, string prefix): string[]`

*Since 0.1.0*

The words of a trie that start with a prefix, in order.

```moi
var t = trie(["car", "card", "dog"]);
print(wordsWithPrefix(t, "ca"));
```

```
["car", "card"]
```

### lowestCommonAncestor

`lowestCommonAncestor(graph tree, int root, int a, int b): int`

*Since 0.1.0*

The nearest node that is above both a and b in a tree with a given root.

```moi
var t = graph(5);
addEdge(t, 0, 1);
addEdge(t, 0, 2);
addEdge(t, 1, 3);
addEdge(t, 1, 4);
print(lowestCommonAncestor(t, 0, 3, 4));
```

```
1
```

### treeDiameter

`treeDiameter(graph tree): int[], with the nodes of the longest path`

*Since 0.2.0*

The nodes on the longest way in a tree.

```moi
var t = graph(5);
addEdge(t, 0, 1);
addEdge(t, 0, 2);
addEdge(t, 1, 3);
addEdge(t, 1, 4);
print(treeDiameter(t));
```

```
[3, 1, 0, 2]
```

## Graphs

### graph

`graph(int size): graph`

*Since 0.1.0*

Creates a graph whose edges can be followed both ways. Its nodes are 0..size-1.

```moi
var g = graph(3);
addEdge(g, 0, 1, 5);
print(g);
```

```
graph(3) {0-1: 5}
```

### digraph

`digraph(int size): graph`

*Since 0.1.0*

Creates a directed graph, whose edges can be followed only one way. Its nodes are 0..size-1.

```moi
var g = digraph(2);
addEdge(g, 0, 1, 5);
print(g);
```

```
digraph(2) {0->1: 5}
```

### addEdge

`addEdge(graph g, int from, int to, int cost): void, where cost is optional`

*Since 0.1.0*

Adds an edge to a graph. Without a cost, the cost is 1.

```moi
var g = graph(3);
addEdge(g, 0, 1);
addEdge(g, 1, 2, 5);
print(g);
```

```
graph(3) {0-1: 1, 1-2: 5}
```

### totalCost

`totalCost(graph g): int`

*Since 0.1.0*

The sum of the costs of the edges of a graph.

```moi
var g = graph(3);
addEdge(g, 0, 1, 4);
addEdge(g, 0, 2, 1);
addEdge(g, 2, 1, 2);
print(totalCost(g), totalCost(kruskal(g)));
```

```
7 3
```

### degrees

`degrees(graph g): int[]`

*Since 0.2.0*

How many edges each node of a graph has.

```moi
var g = graph(3);
addEdge(g, 0, 1);
addEdge(g, 1, 2);
print(degrees(g));
```

```
[1, 2, 1]
```

### bfs

`bfs(graph g, int start): int[]`

*Since 0.1.0*

Visits a graph level by level, from the nearest nodes to the farthest. The result has the nodes in the order of the visit.

```moi
var g = graph(3);
addEdge(g, 0, 1, 4);
addEdge(g, 0, 2, 1);
addEdge(g, 2, 1, 2);
print(bfs(g, 0));
```

```
[0, 1, 2]
```

### dfs

`dfs(graph g, int start): int[]`

*Since 0.1.0*

Visits a graph by going as far as possible before turning back. The result has the nodes in the order of the visit.

```moi
var g = graph(3);
addEdge(g, 0, 1, 4);
addEdge(g, 0, 2, 1);
addEdge(g, 2, 1, 2);
print(dfs(g, 0));
```

```
[0, 1, 2]
```

### components

`components(graph g): int[][]`

*Since 0.1.0*

The connected components of a graph: groups of nodes with a way between any two.

```moi
var g = graph(4);
addEdge(g, 0, 1);
addEdge(g, 2, 3);
print(components(g));
```

```
[[0, 1], [2, 3]]
```

### isAcyclic

`isAcyclic(graph g): bool`

*Since 0.2.0*

Tells if a graph has no cycles.

```moi
var g = graph(3);
addEdge(g, 0, 1);
addEdge(g, 1, 2);
addEdge(g, 2, 0);
print(isAcyclic(g));
```

```
false
```

### findCycle

`findCycle(graph g): int[]?`

*Since 0.2.0*

The nodes of a cycle in a graph, or null if there is none.

```moi
var g = graph(3);
addEdge(g, 0, 1);
addEdge(g, 1, 2);
addEdge(g, 2, 0);
print(findCycle(g));
```

```
[0, 1, 2, 0]
```

### topologicalSort

`topologicalSort(graph g): int[]`

*Since 0.1.0*

The nodes of a directed graph in an order where each edge goes forward.

```moi
var g = digraph(3);
addEdge(g, 2, 1);
addEdge(g, 1, 0);
print(topologicalSort(g));
```

```
[2, 1, 0]
```

### strongComponents

`strongComponents(graph g): int[][]`

*Since 0.1.0*

The groups of nodes of a directed graph where each node can be reached from any other.

```moi
var g = digraph(3);
addEdge(g, 0, 1);
addEdge(g, 1, 0);
addEdge(g, 1, 2);
print(strongComponents(g));
```

```
[[0, 1], [2]]
```

### criticalNodes

`criticalNodes(graph g): int[]`

*Since 0.1.0*

The nodes without which a part of the graph would be cut off.

```moi
var g = graph(3);
addEdge(g, 0, 1);
addEdge(g, 1, 2);
print(criticalNodes(g));
```

```
[1]
```

### criticalEdges

`criticalEdges(graph g): int[][], with [from, to] pairs`

*Since 0.1.0*

The edges without which a part of the graph would be cut off.

```moi
var g = graph(3);
addEdge(g, 0, 1);
addEdge(g, 1, 2);
print(criticalEdges(g));
```

```
[[0, 1], [1, 2]]
```

### isBipartite

`isBipartite(graph g): bool`

*Since 0.1.0*

Tells if the nodes of a graph can be split in two groups, so that every edge goes from one to the other.

```moi
var g = graph(3);
addEdge(g, 0, 1);
addEdge(g, 1, 2);
addEdge(g, 2, 0);
print(isBipartite(g));
```

```
false
```

### bipartition

`bipartition(graph g): int[][]?`

*Since 0.1.0*

Splits the nodes of a graph in two groups, so that every edge goes from one to the other. The result is null if this is not possible.

```moi
var g = graph(3);
addEdge(g, 0, 1);
addEdge(g, 1, 2);
print(bipartition(g));
```

```
[[0, 2], [1]]
```

### eulerianPath

`eulerianPath(graph g): int[]?`

*Since 0.1.0*

A way through a graph that uses each edge exactly once, or null if there is none.

```moi
var g = graph(3);
addEdge(g, 0, 1);
addEdge(g, 1, 2);
print(eulerianPath(g));
```

```
[0, 1, 2]
```

### eulerianCycle

`eulerianCycle(graph g): int[]?`

*Since 0.1.0*

A way through a graph that uses each edge exactly once and returns to the start, or null if there is none.

```moi
var g = graph(3);
addEdge(g, 0, 1);
addEdge(g, 1, 2);
addEdge(g, 2, 0);
print(eulerianCycle(g));
```

```
[0, 1, 2, 0]
```

### hamiltonianPath

`hamiltonianPath(graph g): int[]?`

*Since 0.1.0*

A way through a graph that visits each node exactly once, or null if there is none.

```moi
var g = graph(3);
addEdge(g, 0, 1);
addEdge(g, 1, 2);
print(hamiltonianPath(g));
```

```
[2, 1, 0]
```

### hamiltonianCycle

`hamiltonianCycle(graph g): int[]?`

*Since 0.1.0*

A way through a graph that visits each node exactly once and returns to the start, or null if there is none.

```moi
var g = graph(3);
addEdge(g, 0, 1);
addEdge(g, 1, 2);
addEdge(g, 2, 0);
print(hamiltonianCycle(g));
```

```
[0, 2, 1, 0]
```

## Shortest paths, trees of smallest cost and flows

### dijkstra

`dijkstra(graph g, int start): int?[]`

*Since 0.1.0*

The smallest cost from a node to each of the others, or null where there is no way. Costs cannot be negative.

```moi
var g = graph(3);
addEdge(g, 0, 1, 4);
addEdge(g, 0, 2, 1);
addEdge(g, 2, 1, 2);
print(dijkstra(g, 0));
```

```
[0, 3, 1]
```

### dial

`dial(graph g, int start): int?[], for small costs`

*Since 0.2.0*

The smallest cost from a node to each of the others, by Dial's algorithm. It is fast when the costs are small integers.

```moi
var g = graph(3);
addEdge(g, 0, 1, 4);
addEdge(g, 0, 2, 1);
addEdge(g, 2, 1, 2);
print(dial(g, 0));
```

```
[0, 3, 1]
```

### bellmanFord

`bellmanFord(graph g, int start): int?[]`

*Since 0.1.0*

The smallest cost from a node to each of the others, or null where there is no way. Costs can be negative.

```moi
var g = digraph(3);
addEdge(g, 0, 1, 4);
addEdge(g, 0, 2, 5);
addEdge(g, 2, 1, -3);
print(bellmanFord(g, 0));
```

```
[0, 2, 5]
```

### floydWarshall

`floydWarshall(graph g): int?[][]`

*Since 0.1.0*

The smallest cost between any two nodes of a graph, as a table.

```moi
var g = graph(3);
addEdge(g, 0, 1);
addEdge(g, 1, 2);
addEdge(g, 2, 0);
print(floydWarshall(g));
```

```
[[0, 1, 1], [1, 0, 1], [1, 1, 0]]
```

### shortestPath

`shortestPath(graph g, int from, int to): int[]?`

*Since 0.1.0*

The nodes on the cheapest way between two nodes, or null if there is no way.

```moi
var g = graph(3);
addEdge(g, 0, 1, 4);
addEdge(g, 0, 2, 1);
addEdge(g, 2, 1, 2);
print(shortestPath(g, 0, 1));
```

```
[0, 2, 1]
```

### kruskal

`kruskal(graph g): graph`

*Since 0.1.0*

The cheapest edges that connect all the nodes of a graph, by Kruskal's algorithm.

```moi
var g = graph(3);
addEdge(g, 0, 1, 4);
addEdge(g, 0, 2, 1);
addEdge(g, 2, 1, 2);
print(kruskal(g));
```

```
graph(3) {0-2: 1, 2-1: 2}
```

### prim

`prim(graph g): graph`

*Since 0.1.0*

The cheapest edges that connect all the nodes of a graph, by Prim's algorithm.

```moi
var g = graph(3);
addEdge(g, 0, 1, 4);
addEdge(g, 0, 2, 1);
addEdge(g, 2, 1, 2);
print(prim(g));
```

```
graph(3) {0-2: 1, 2-1: 2}
```

### maxFlow

`maxFlow(graph g, int source, int sink): int`

*Since 0.1.0*

The largest amount that can flow through a graph between two nodes, where the cost of an edge is its capacity.

```moi
var g = digraph(4);
addEdge(g, 0, 1, 3);
addEdge(g, 0, 2, 2);
addEdge(g, 1, 3, 2);
addEdge(g, 2, 3, 4);
print(maxFlow(g, 0, 3));
```

```
4
```

### minCostMaxFlow

`minCostMaxFlow(graph g, int[] capacities, int source, int sink): int[], with [flow, cost]`

*Since 0.1.0*

The largest flow between two nodes and its smallest cost. The capacities are in the order in which the edges were added.

```moi
var g = digraph(3);
addEdge(g, 0, 1, 2);
addEdge(g, 1, 2, 3);
print(minCostMaxFlow(g, [4, 3], 0, 2));
```

```
[3, 15]
```

### maxMatching

`maxMatching(graph g): int[][], with pairs of nodes`

*Since 0.1.0*

The largest number of edges of a bipartite graph without common nodes.

```moi
var g = graph(3);
addEdge(g, 0, 1);
addEdge(g, 1, 2);
print(maxMatching(g));
```

```
[[0, 1]]
```

## Dynamic programming, choices and puzzles

### knapsack

`knapsack(int[] weights, int[] values, int capacity): int[]`

*Since 0.1.0*

Chooses the items with the greatest total value that fit in a knapsack. The result has their positions.

```moi
print(knapsack([2, 3, 4], [3, 4, 6], 5));
```

```
[0, 1]
```

### coinChange

`coinChange(int[] coins, int sum): int[]?`

*Since 0.1.0*

The fewest coins that give a sum, or null if it cannot be done. Each coin can be used many times.

```moi
print(coinChange([1, 5, 10, 25], 30));
```

```
[5, 25]
```

### subsetSum

`subsetSum(int[] numbers, int sum): int[]?`

*Since 0.1.0*

Chooses numbers from a list that have a given sum. The result has their positions, or is null if this is not possible.

```moi
print(subsetSum([3, 34, 4, 12, 5, 2], 9));
```

```
[2, 4]
```

### activitySelection

`activitySelection(int[] starts, int[] ends): int[]`

*Since 0.1.0*

Chooses the largest number of activities that do not overlap. The result has their positions in the lists.

```moi
print(activitySelection([1, 3, 0, 5], [4, 5, 6, 7]));
```

```
[0, 3]
```

### longestIncreasingSubsequence

`longestIncreasingSubsequence(T[] v): T[]`

*Since 0.1.0*

The longest part of a list that grows, whose elements are not always next to each other.

```moi
print(longestIncreasingSubsequence([3, 1, 4, 1, 5, 9, 2, 6]));
```

```
[1, 4, 5, 6]
```

### maxSubarray

`maxSubarray(T[] v): T[]`

*Since 0.1.0*

The part of a list, with neighboring elements, that has the largest sum.

```moi
print(maxSubarray([-2, 1, -3, 4, -1, 2, 1, -5, 4]));
```

```
[4, -1, 2, 1]
```

### matrixChain

`matrixChain(int[] sizes): int`

*Since 0.1.0*

The fewest multiplications of numbers for a product of matrices. The sizes 10, 20, 5 mean a 10 x 20 matrix and a 20 x 5 one.

```moi
print(matrixChain([10, 20, 5, 30]));
```

```
2500
```

### matrixChainOrder

`matrixChainOrder(int[] sizes): string`

*Since 0.1.0*

How to put parentheses in a product of matrices, so that there are the fewest multiplications.

```moi
print(matrixChainOrder([10, 20, 5, 30]));
```

```
((A1 * A2) * A3)
```

### trianglePath

`trianglePath(int[][] triangle): int[], with the greatest sum from the top to the base`

*Since 0.2.0*

The way with the greatest sum from the top of a triangle of numbers to its base. The result has the numbers on it.

```moi
print(trianglePath([[1], [2, 3], [9, 1, 4]]));
```

```
[1, 2, 9]
```

### pickFromEnds

`pickFromEnds(int[] v): int, the greatest sum of the first of two players`

*Since 0.2.0*

Two players take numbers in turn from the ends of a list. The result is the most that the first one can surely get.

```moi
print(pickFromEnds([4, 18, 2, 20]));
```

```
38
```

### countParenthesizations

`countParenthesizations(string expression): int, for T and F with & | ^ between them`

*Since 0.2.0*

In how many ways parentheses can be added so that a logical expression is true. T is true and F is false.

```moi
print(countParenthesizations("T|F&T"));
```

```
2
```

### choose

`choose(v): T, a value of a collection that leads to success, only inside search`

*Since 0.2.0*

Takes a value from a collection so that the search succeeds. It is used inside search, where failure goes back to the last choice.

```moi
search {
    var x = choose(range(1, 10));
    if (x ** 2 != 49) {
        failure;
    }
    print(x);
}
```

```
7
```

### queens

`queens(int n): int[][]`

*Since 0.1.0*

Places n queens on an n x n chessboard so that they do not attack each other. Each solution has the column for each row.

```moi
print(queens(4));
```

```
[[1, 3, 0, 2], [2, 0, 3, 1]]
```

### knightTour

`knightTour(int n): int[][]?`

*Since 0.1.0*

A way for a knight to visit every square of an n x n chessboard once, or null if there is none. The numbers show the order.

```moi
print(knightTour(5));
```

```
[[1, 20, 9, 14, 3], [10, 15, 2, 19, 24], [21, 8, 25, 4, 13], [16, 11, 6, 23, 18], [7, 22, 17, 12, 5]]
```

### hanoi

`hanoi(int disks): int[][], with [from, to] pairs`

*Since 0.1.0*

The moves that solve the Towers of Hanoi. Each has the rod that a disk leaves and the rod where it goes.

```moi
print(hanoi(2));
```

```
[[1, 2], [1, 3], [2, 3]]
```

### lee

`lee(int[][] maze, int startRow, int startColumn, int endRow, int endColumn): int[][]?, with [row, column] pairs`

*Since 0.1.0*

The shortest way through a maze, where 0 is free and 1 is a wall, or null if there is none.

```moi
print(lee([[0, 1], [0, 0]], 0, 0, 1, 1));
```

```
[[0, 0], [1, 0], [1, 1]]
```

### exactCover

`exactCover(int[][] table): int[]?, with the chosen rows`

*Since 0.2.0*

Chooses rows of a table of 0 and 1 so that each column has exactly one 1, or gives null if this is not possible.

```moi
print(exactCover([[1, 0, 0], [0, 1, 1], [1, 1, 0]]));
```

```
[0, 1]
```

### josephus

`josephus(int n, int k): int, the last of the people 1..n when every k-th one leaves`

*Since 0.2.0*

People 1..n stand in a circle, and every k-th one leaves. The result is the last one left.

```moi
print(josephus(41, 3));
```

```
31
```

## Combinatorics

### factorial

`factorial(int n): int`

*Since 0.2.0*

The product 1 * 2 * ... * n, which is also the number of permutations of n elements.

```moi
print(factorial(5));
```

```
120
```

### permutations

`permutations(T[] v): T[][]`

*Since 0.1.0*

All the orders of a list.

```moi
print(permutations([1, 2, 3]));
```

```
[[1, 2, 3], [1, 3, 2], [2, 1, 3], [2, 3, 1], [3, 1, 2], [3, 2, 1]]
```

### distinctPermutations

`distinctPermutations(T[] v): T[][]`

*Since 0.2.0*

All the different orders of a list that can have equal elements.

```moi
print(distinctPermutations([1, 1, 2]));
```

```
[[1, 1, 2], [1, 2, 1], [2, 1, 1]]
```

### arrangements

`arrangements(T[] v, int k): T[][]`

*Since 0.1.0*

All the ordered choices of k elements from a list.

```moi
print(arrangements([1, 2, 3], 2));
```

```
[[1, 2], [1, 3], [2, 1], [2, 3], [3, 1], [3, 2]]
```

### countArrangements

`countArrangements(int n, int k): int`

*Since 0.2.0*

In how many ways k elements can be chosen from n, when the order matters.

```moi
print(countArrangements(5, 2));
```

```
20
```

### combinations

`combinations(T[] v, int k): T[][]`

*Since 0.1.0*

All the choices of k elements from a list, without order.

```moi
print(combinations([1, 2, 3], 2));
```

```
[[1, 2], [1, 3], [2, 3]]
```

### combinationsWithRepetition

`combinationsWithRepetition(T[] v, int k): T[][]`

*Since 0.2.0*

All the choices of k elements from a list, without order, where an element can be taken more than once.

```moi
print(combinationsWithRepetition([1, 2, 3], 2));
```

```
[[1, 1], [1, 2], [1, 3], [2, 2], [2, 3], [3, 3]]
```

### cartesianProduct

`cartesianProduct(T[][] lists): T[][], with one element from each list`

*Since 0.2.0*

All the lists with one element from each of the given lists.

```moi
print(cartesianProduct([[1, 2], [3, 4]]));
```

```
[[1, 3], [1, 4], [2, 3], [2, 4]]
```

### subsets

`subsets(T[] v): T[][]`

*Since 0.1.0*

All the subsets of a list.

```moi
print(subsets([1, 2, 3]));
```

```
[[], [1], [2], [1, 2], [3], [1, 3], [2, 3], [1, 2, 3]]
```

### partitions

`partitions(int n): int[][]`

*Since 0.1.0*

All the ways to write n as a sum of positive integers, without order.

```moi
print(partitions(4));
```

```
[[4], [3, 1], [2, 2], [2, 1, 1], [1, 1, 1, 1]]
```

### countPartitions

`countPartitions(int n): int`

*Since 0.1.0*

In how many ways n can be written as a sum of positive integers, without order.

```moi
print(countPartitions(5));
```

```
7
```

### setPartitions

`setPartitions(T[] v): T[][][]`

*Since 0.1.0*

All the ways to put the elements of a list in groups.

```moi
print(setPartitions([1, 2, 3]));
```

```
[[[1, 2, 3]], [[1, 2], [3]], [[1, 3], [2]], [[1], [2, 3]], [[1], [2], [3]]]
```

### binomial

`binomial(int n, int k): int`

*Since 0.1.0*

In how many ways k elements can be chosen from n, without order.

```moi
print(binomial(5, 2));
```

```
10
```

### binomialMod

`binomialMod(int n, int k, int p): int, for a prime p`

*Since 0.2.0*

The binomial coefficient modulo a prime, by the theorem of Lucas. It works even for very large n.

```moi
print(binomialMod(10, 3, 7));
```

```
1
```

### binomialTerms

`binomialTerms(expr a, expr b, int n): expr[], the terms of (a + b) ** n`

*Since 0.2.0*

The terms of (a + b) ** n, by Newton's binomial theorem.

```moi
symbol x;
print(binomialTerms(x, 2, 3));
```

```
[x ** 3, 6 * x ** 2, 12 * x, 8]
```

### multinomial

`multinomial(int[] counts): int, the different orders of items of more kinds`

*Since 0.2.0*

How many different orders some items have, when there are more of each kind.

```moi
print(multinomial([2, 1, 1]));
```

```
12
```

### derangements

`derangements(int n): int, the permutations where nothing stays in its place`

*Since 0.2.0*

How many permutations of n elements leave nothing in its place.

```moi
print(derangements(4));
```

```
9
```

### eulerian

`eulerian(int n, int k): int, the permutations of n elements with k rises`

*Since 0.2.0*

The Eulerian number: how many permutations of n elements have exactly k places where the next element is larger.

```moi
print(eulerian(4, 1));
```

```
11
```

### catalan

`catalan(int n): int, the ways to write n pairs of parentheses`

*Since 0.2.0*

The Catalan number: in how many ways n pairs of parentheses can be written correctly.

```moi
print(catalan(3));
```

```
5
```

### parentheses

`parentheses(int n): string[], all the correct ways to write n pairs`

*Since 0.2.0*

All the correct ways to write n pairs of parentheses.

```moi
print(parentheses(2));
```

```
["(())", "()()"]
```

### bell

`bell(int n): int, the ways to put n elements in groups`

*Since 0.2.0*

The Bell number: in how many ways n elements can be put in groups.

```moi
print(bell(4));
```

```
15
```

### stirling1

`stirling1(int n, int k): int, the coefficient of x ** k in x * (x - 1) * ... * (x - n + 1)`

*Since 0.2.0*

The Stirling number of the first kind: the coefficient of x ** k in x * (x - 1) * ... * (x - n + 1).

```moi
print(stirling1(4, 2));
```

```
11
```

### stirling2

`stirling2(int n, int k): int, the ways to put n elements in k groups`

*Since 0.2.0*

The Stirling number of the second kind: in how many ways n elements can be put in k groups.

```moi
print(stirling2(4, 2));
```

```
7
```

### countDivisible

`countDivisible(int n, int[] divisors): int, how many of 1..n are divisible by at least one`

*Since 0.2.0*

How many numbers from 1 to n are divisible by at least one of the divisors.

```moi
print(countDivisible(20, [2, 3]));
```

```
13
```

### grayCode

`grayCode(int n): string[], all the texts of n bits, where one bit changes each time`

*Since 0.2.0*

All the texts of n bits, in an order where a single bit changes each time.

```moi
print(grayCode(2));
```

```
["00", "01", "11", "10"]
```

### nextPermutation

`nextPermutation(T[] v): bool, false after the last one`

*Since 0.2.0*

Changes a list to its next order, as in a dictionary. The result is false after the last one.

```moi
int[] v = [1, 2, 3];
print(nextPermutation(v), v);
```

```
true [1, 3, 2]
```

### previousPermutation

`previousPermutation(T[] v): bool, false before the first one`

*Since 0.2.0*

Changes a list to its previous order, as in a dictionary. The result is false before the first one.

```moi
int[] v = [1, 3, 2];
print(previousPermutation(v), v);
```

```
true [1, 2, 3]
```

### permutationRank

`permutationRank(int[] permutation): int, its position in dictionary order, from 0`

*Since 0.2.0*

The position of a permutation in the dictionary order, from 0.

```moi
print(permutationRank([2, 0, 1]));
```

```
4
```

### permutationAt

`permutationAt(int n, int position): int[], the permutation of 0..n-1 at a position from 0`

*Since 0.2.0*

The permutation of 0..n-1 at a position of the dictionary order, where the first position is 0.

```moi
print(permutationAt(3, 4));
```

```
[2, 0, 1]
```

### permutationSign

`permutationSign(int[] permutation): int, 1 for even and -1 for odd`

*Since 0.2.0*

1 for a permutation made of an even number of swaps, and -1 for an odd one.

```moi
print(permutationSign([2, 1, 3]));
```

```
-1
```

### cycles

`cycles(int[] permutation): int[][]`

*Since 0.2.0*

The cycles of a permutation.

```moi
print(cycles([2, 3, 1, 5, 4]));
```

```
[[1, 2, 3], [4, 5]]
```

## Dates

### calendar

`calendar(int year, int month): void, or calendar(): void, which starts with today`

*Since 0.4.0*

Opens a calendar in the terminal, at the current month or at a given one. The keys: n and p for the next and the previous month, g for a year, t for today, q to leave. The arrows also work.

```moi
calendar(1867, 6);
```

```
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
```

### date

`date(int year, int month, int day, string calendar): date, where the calendar is optional`

*Since 0.4.0*

Creates a date from its year, month and day. Without the name of a calendar, it is Gregorian, for every year. The others are julian, hebrew, islamic, persian, coptic, french, juche and minguo.

```moi
print(date(1867, 6, 19), date(1859, 1, 24, "julian"));
```

```
1867-06-19 1859-02-05
```

### inCalendar

`inCalendar(date d, string calendar): string`

*Since 0.4.0*

Writes a date in another calendar: gregorian, julian, hebrew, islamic, persian, coptic, french, juche or minguo.

```moi
print(inCalendar(date(2026, 12, 27), "hebrew"));
print(inCalendar(date(1794, 7, 27), "french"));
```

```
17 Tevet 5787
9 Thermidor 2
```

### today

`today(): date`

*Since 0.4.0*

The date on the clock of the computer.

```moi
var d = today();
print(daysBetween(d, addDays(d, 7)));
```

```
7
```

### getYear

`getYear(date d): int`

*Since 0.4.0*

The year of a date.

```moi
print(getYear(date(1867, 6, 19)));
```

```
1867
```

### getMonth

`getMonth(date d): int`

*Since 0.4.0*

The month of a date, from 1 to 12.

```moi
print(getMonth(date(1867, 6, 19)));
```

```
6
```

### getDay

`getDay(date d): int`

*Since 0.4.0*

The day of a date in its month.

```moi
print(getDay(date(1867, 6, 19)));
```

```
19
```

### dayOfWeek

`dayOfWeek(date d): int, from 1 for Monday to 7 for Sunday`

*Since 0.4.0*

The day of the week, from 1 for Monday to 7 for Sunday.

```moi
print(dayOfWeek(date(1867, 6, 19)));
```

```
3
```

### addDays

`addDays(date d, int days): date`

*Since 0.4.0*

The date after a number of days, or before it for a negative number.

```moi
print(addDays(date(2024, 2, 28), 2), addDays(date(2024, 1, 1), -1));
```

```
2024-03-01 2023-12-31
```

### addMonths

`addMonths(date d, int months): date`

*Since 0.4.0*

The date after a number of months, or before it for a negative number. If the new month is too short, the result is its last day.

```moi
print(addMonths(date(2024, 1, 31), 1), addMonths(date(2024, 1, 31), -2));
```

```
2024-02-29 2023-11-30
```

### daysBetween

`daysBetween(date from, date to): int`

*Since 0.4.0*

How many days there are from a date to another. It is negative if the second one is earlier.

```moi
print(daysBetween(date(2024, 1, 1), date(2025, 1, 1)));
```

```
366
```

### daysInMonth

`daysInMonth(int year, int month): int`

*Since 0.4.0*

How many days a month has.

```moi
print(daysInMonth(2024, 2), daysInMonth(2025, 2));
```

```
29 28
```

### isLeapYear

`isLeapYear(int year): bool`

*Since 0.4.0*

Tells if a year has 366 days.

```moi
print(isLeapYear(2024), isLeapYear(1900), isLeapYear(2000));
```

```
true false true
```

## Geometry

### point

`point(rational x, rational y): point`

*Since 0.1.0*

Creates a point from its two coordinates.

```moi
print(point(1, div(5, 2)));
```

```
(1, 2.5)
```

### getX

`getX(point p): rational`

*Since 0.1.0*

The first coordinate of a point.

```moi
print(getX(point(3, 4)));
```

```
3
```

### getY

`getY(point p): rational`

*Since 0.1.0*

The second coordinate of a point.

```moi
print(getY(point(3, 4)));
```

```
4
```

### distance

`distance(point a, point b): expr`

*Since 0.1.0*

The distance between two points.

```moi
print(distance(point(0, 0), point(3, 4)), distance(point(0, 0), point(1, 1)));
```

```
5 sqrt(2)
```

### squaredDistance

`squaredDistance(point a, point b): rational`

*Since 0.1.0*

The square of the distance between two points, which needs no square root.

```moi
print(squaredDistance(point(0, 0), point(1, 1)));
```

```
2
```

### slope

`slope(point a, point b): rational?`

*Since 0.1.0*

The slope of the line through two points, or null if it is vertical.

```moi
print(slope(point(0, 0), point(2, 1)));
```

```
0.5
```

### lineEquation

`lineEquation(point a, point b): int[], with [a, b, c] from ax + by + c = 0`

*Since 0.1.0*

The numbers a, b and c from the equation ax + by + c = 0 of the line through two points.

```moi
print(lineEquation(point(0, 1), point(1, 3)));
```

```
[2, -1, 1]
```

### lineIntersection

`lineIntersection(point a, point b, point c, point d): point?`

*Since 0.1.0*

The point where the line through a and b meets the line through c and d, or null if they are parallel.

```moi
print(lineIntersection(point(0, 0), point(2, 2), point(0, 2), point(2, 0)));
```

```
(1, 1)
```

### orientation

`orientation(point a, point b, point c): int, 1 for a left turn, -1 for a right turn`

*Since 0.1.0*

Tells how the way from a to b and then to c turns: 1 to the left, -1 to the right, and 0 straight ahead.

```moi
print(orientation(point(0, 0), point(1, 0), point(1, 1)));
```

```
1
```

### segmentsIntersect

`segmentsIntersect(point a, point b, point c, point d): bool`

*Since 0.1.0*

Tells if the segment from a to b meets the segment from c to d.

```moi
print(segmentsIntersect(point(0, 0), point(1, 1), point(2, 0), point(3, 5)));
```

```
false
```

### segmentIntersection

`segmentIntersection(point a, point b, point c, point d): point?`

*Since 0.1.0*

The point where the segment from a to b meets the segment from c to d, or null if they do not meet in one point.

```moi
print(segmentIntersection(point(0, 0), point(2, 2), point(0, 2), point(2, 0)));
```

```
(1, 1)
```

### polygonArea

`polygonArea(point[] corners): rational`

*Since 0.1.0*

The area of a polygon, from its corners in order.

```moi
print(polygonArea([point(0, 0), point(4, 0), point(4, 3)]));
```

```
6
```

### convexHull

`convexHull(point[] points): point[]`

*Since 0.1.0*

The smallest convex polygon that contains all the points. The result has its corners.

```moi
print(convexHull([point(0, 0), point(4, 0), point(4, 4), point(0, 4), point(1, 2)]));
```

```
[(0, 0), (4, 0), (4, 4), (0, 4)]
```

### graham

`graham(point[] points): point[]`

*Since 0.1.0*

The convex hull of some points, by Graham's algorithm.

```moi
print(graham([point(0, 0), point(2, 0), point(1, 2), point(1, 1)]));
```

```
[(0, 0), (2, 0), (1, 2)]
```

### jarvis

`jarvis(point[] points): point[]`

*Since 0.1.0*

The convex hull of some points, by Jarvis's algorithm, which goes around them.

```moi
print(jarvis([point(0, 0), point(2, 0), point(1, 2), point(1, 1)]));
```

```
[(0, 0), (2, 0), (1, 2)]
```

## Algebra

### solve

`solve(expr f, expr g, symbol x, set): expr[], where g is optional and set is N, Z, Q, R or C, or the two ends of an interval`

*Since 0.1.0*

The solutions of the equation f = g on a set: N, Z, Q, R or C. Without g, the equation is f = 0.

```moi
symbol x;
print(solve(x ** 2 - 5 * x + 6, 0, x, R));
print(solve(x ** 2 + 1, 0, x, C));
```

```
[2, 3]
[-i, i]
```

### solveSystem

`solveSystem(expr[] left, expr[] right, symbol[] unknowns): expr[], for linear systems, or solveSystem(expr[] left, expr[] right, symbol[] unknowns, set): expr[][], for all systems, where set is N, Z, Q, R or C`

*Since 0.1.0*

Solves a system of equations: each expression on the left equals the one on the right at the same position.

```moi
symbol x;
symbol y;
print(solveSystem([x + y, x - y], [5, 1], [x, y]));
print(solveSystem([x ** 2 + y ** 2, x + y], [25, 7], [x, y], R));
```

```
[3, 2]
[[3, 4], [4, 3]]
```

### simplify

`simplify(expr f): expr`

*Since 0.1.0*

Writes an expression in a simpler form.

```moi
symbol x;
print(simplify(sin(x) ** 2 + cos(x) ** 2));
```

```
1
```

### expand

`expand(expr f): expr`

*Since 0.1.0*

Multiplies out the parentheses of an expression.

```moi
symbol x;
print(expand((x + 1) ** 2));
```

```
x ** 2 + 2 * x + 1
```

### factor

`factor(expr f): expr`

*Since 0.1.0*

Writes a polynomial as a product.

```moi
symbol x;
print(factor(x ** 2 - 5 * x + 6));
```

```
(x - 2) * (x - 3)
```

### substitute

`substitute(expr f, symbol x, expr value): expr, or substitute(formula f, symbol p, formula g): formula`

*Since 0.1.0. For formulas of logic, since 0.8.0*

Puts a value in place of a symbol.

```moi
symbol x;
print(substitute(x ** 2 + 1, x, 3));
```

```
10
```

### coefficients

`coefficients(expr f, symbol x): expr[], from the largest power`

*Since 0.1.0*

The coefficients of a polynomial, from the largest power to the smallest.

```moi
symbol x;
print(coefficients(x ** 3 - 2 * x + 5, x));
```

```
[1, 0, -2, 5]
```

### degree

`degree(expr f, symbol x): int`

*Since 0.1.0*

The largest power of a symbol in a polynomial.

```moi
symbol x;
print(degree(x ** 3 - x, x));
```

```
3
```

### quotient

`quotient(expr f, expr g, symbol x): expr`

*Since 0.1.0*

The quotient of two polynomials.

```moi
symbol x;
print(quotient(x ** 2 + 1, x - 1, x));
```

```
x + 1
```

### remainder

`remainder(expr f, expr g, symbol x): expr`

*Since 0.1.0*

The remainder of the division of two polynomials.

```moi
symbol x;
print(remainder(x ** 2 + 1, x - 1, x));
```

```
2
```

### commonFactor

`commonFactor(expr f, expr g): expr`

*Since 0.1.0*

The greatest common divisor of two polynomials.

```moi
symbol x;
print(commonFactor(x ** 2 - 1, x ** 2 - 3 * x + 2));
```

```
x - 1
```

### horner

`horner(expr f, symbol x, expr value): expr[], with the coefficients of the quotient and the remainder`

*Since 0.1.0*

Divides a polynomial by x - value, by Horner's scheme. The last number is the remainder, which is also the value of the polynomial.

```moi
symbol x;
print(horner(x ** 2 - 5 * x + 6, x, 2));
```

```
[1, -3, 0]
```

### combineLog

`combineLog(expr f): expr`

*Since 0.1.0*

Writes a sum of logarithms as a single logarithm.

```moi
symbol x;
symbol y;
print(combineLog(ln(x) + ln(y)));
```

```
ln(x * y), for x > 0, y > 0
```

### expandLog

`expandLog(expr f): expr`

*Since 0.1.0*

Writes a logarithm as a sum of simpler ones.

```moi
symbol x;
symbol y;
print(expandLog(ln(x * y)));
```

```
ln(x) + ln(y), for x > 0, y > 0
```

### conditions

`conditions(expr f): string[]`

*Since 0.1.0*

The conditions under which a result is true, as texts.

```moi
symbol x;
symbol y;
print(conditions(combineLog(ln(x) + ln(y))));
```

```
["x > 0", "y > 0"]
```

## Matrices

### matrix

`matrix(expr[][] rows): matrix`

*Since 0.1.0*

Creates a matrix from its rows.

```moi
matrix a = matrix([[1, 2], [3, 4]]);
print(a * a);
```

```
[[7, 10], [15, 22]]
```

### identity

`identity(int n): matrix`

*Since 0.1.0*

The identity matrix, with 1 on its diagonal and 0 elsewhere.

```moi
print(identity(2));
```

```
[[1, 0], [0, 1]]
```

### rows

`rows(matrix A): int`

*Since 0.1.0*

How many rows a matrix has.

```moi
print(rows([[1, 2, 3], [4, 5, 6]]));
```

```
2
```

### columns

`columns(matrix A): int`

*Since 0.1.0*

How many columns a matrix has.

```moi
print(columns([[1, 2, 3], [4, 5, 6]]));
```

```
3
```

### transpose

`transpose(matrix A): matrix`

*Since 0.1.0*

Changes the rows of a matrix into columns.

```moi
print(transpose([[1, 2], [3, 4]]));
```

```
[[1, 3], [2, 4]]
```

### determinant

`determinant(matrix A): expr`

*Since 0.1.0*

The determinant of a square matrix.

```moi
print(determinant([[1, 2], [3, 4]]));
```

```
-2
```

### inverse

`inverse(matrix A): matrix`

*Since 0.1.0*

The inverse of a matrix.

```moi
print(inverse([[1, 2], [3, 4]]));
```

```
[[-2, 1], [3/2, -1/2]]
```

### rank

`rank(matrix A): int`

*Since 0.1.0*

The rank of a matrix: how many of its rows do not depend on the others.

```moi
print(rank([[1, 2], [2, 4]]));
```

```
1
```

### trace

`trace(matrix A): expr`

*Since 0.1.0*

The sum of the elements on the diagonal of a matrix.

```moi
print(trace([[1, 2], [3, 4]]));
```

```
5
```

### rowEchelon

`rowEchelon(matrix A): matrix`

*Since 0.1.0*

The reduced row echelon form of a matrix, by Gauss-Jordan elimination.

```moi
print(rowEchelon([[1, 2], [3, 4]]));
```

```
[[1, 0], [0, 1]]
```

### solveMatrix

`solveMatrix(matrix A, matrix B): matrix, for A * X = B, or solveMatrix(matrix A, matrix B, matrix C), for A * X * B = C; the result is empty if there are no solutions`

*Since 0.1.0*

Solves a matrix equation: A * X = B, or A * X * B = C.

```moi
print(solveMatrix([[2, 0], [0, 4]], [[2], [4]]));
```

```
[[1], [1]]
```

### gauss

`gauss(rational[][] coefficients, rational[] constants): rational[]?`

*Since 0.1.0*

Solves a system of linear equations by Gaussian elimination, from its coefficients and its constants. The result is null without a single solution.

```moi
print(gauss([[1, 1], [1, -1]], [5, 1]));
```

```
[3, 2]
```

### eigenvalues

`eigenvalues(matrix A): expr[]`

*Since 0.1.0*

The eigenvalues of a matrix.

```moi
print(eigenvalues([[2, 1], [1, 2]]));
```

```
[1, 3]
```

### eigenvectors

`eigenvectors(matrix A, expr value): expr[][]`

*Since 0.1.0*

The eigenvectors of a matrix for one of its eigenvalues.

```moi
print(eigenvectors([[2, 1], [1, 2]], 3));
```

```
[[1, 1]]
```

### characteristicPolynomial

`characteristicPolynomial(matrix A, symbol x): expr`

*Since 0.1.0*

The polynomial whose solutions are the eigenvalues of a matrix.

```moi
symbol x;
print(characteristicPolynomial([[2, 1], [1, 2]], x));
```

```
x ** 2 - 4 * x + 3
```

### diagonalize

`diagonalize(matrix A): matrix[], with P and D, where A = P * D * P ** -1`

*Since 0.1.0*

Writes a matrix as P * D * P ** -1, where D has numbers only on its diagonal. The result has P and D. Not every matrix can be written this way.

```moi
print(diagonalize([[2, 1], [1, 2]]));
```

```
[[[-1, 1], [1, 1]], [[1, 0], [0, 3]]]
```

## Limits, derivatives and integrals

### limit

`limit(expr f, symbol x, expr point): expr`

*Since 0.1.0*

The limit of an expression when a symbol goes to a point, which can also be infinity.

```moi
symbol x;
print(limit(sin(x) * x ** -1, x, 0), limit(x ** -1, x, infinity));
```

```
1 0
```

### limitLeft

`limitLeft(expr f, symbol x, expr point): expr`

*Since 0.1.0*

The limit of an expression when a symbol goes to a point from smaller values.

```moi
symbol x;
print(limitLeft(x ** -1, x, 0));
```

```
-infinity
```

### limitRight

`limitRight(expr f, symbol x, expr point): expr`

*Since 0.1.0*

The limit of an expression when a symbol goes to a point from larger values.

```moi
symbol x;
print(limitRight(x ** -1, x, 0));
```

```
infinity
```

### diff

`diff(expr f, symbol x, int times): expr, where times is optional`

*Since 0.1.0*

The derivative of an expression.

```moi
symbol x;
print(diff(x ** 3, x), diff(x ** 3, x, 2));
```

```
3 * x ** 2 6 * x
```

### integral

`integral(expr f, symbol x, expr from, expr to): expr, where from and to are optional together`

*Since 0.1.0*

The integral of an expression. With two ends it is a number, and without them it is an antiderivative.

```moi
symbol x;
print(integral(2 * x, x), integral(2 * x, x, 0, 3));
```

```
x ** 2 9
```

### taylor

`taylor(expr f, symbol x, expr point, int degree): expr`

*Since 0.1.0*

The Taylor series of a function around a point, up to a power.

```moi
symbol x;
print(taylor(exp(x), x, 0, 3));
```

```
x ** 3 / 6 + x ** 2 / 2 + x + 1
```

### laurent

`laurent(expr f, symbol x, expr point, int degree): expr`

*Since 0.1.0*

The Laurent series of a function around a point, up to a power.

```moi
symbol x;
print(laurent(exp(x) * x ** -2, x, 0, 1));
```

```
x / 6 + 1/2 + 1 / x + 1 / x ** 2
```

### residue

`residue(expr f, symbol x, expr point): expr`

*Since 0.1.0*

The residue of a function at a point, used in complex analysis.

```moi
symbol z;
print(residue(exp(z) * z ** -2, z, 0));
```

```
1
```

## Transforms

### laplace

`laplace(expr f, symbol t, symbol s): expr`

*Since 0.1.0*

The Laplace transform of a function.

```moi
symbol t;
symbol s;
print(laplace(sin(t), t, s));
```

```
1 / (s ** 2 + 1), for s > 0
```

### inverseLaplace

`inverseLaplace(expr f, symbol s, symbol t): expr`

*Since 0.1.0*

Goes back from a Laplace transform to the original function.

```moi
symbol s;
symbol t;
print(inverseLaplace((s ** 2 + 1) ** -1, s, t));
```

```
sin(t)
```

### fourierSeries

`fourierSeries(expr f, symbol x, expr from, expr to, int n): expr, where the interval is -pi, pi if missing; for several pieces: fourierSeries(expr[] pieces, symbol x, expr[] ends, int n)`

*Since 0.1.0*

The first n waves of the Fourier series of a function.

```moi
symbol x;
print(fourierSeries(x, x, 2));
```

```
2 * sin(x) - sin(2 * x)
```

### fourierCoefficients

`fourierCoefficients(expr f, symbol x, expr from, expr to, symbol k): expr[], with a0, ak and bk, where the interval is -pi, pi if missing; for several pieces: fourierCoefficients(expr[] pieces, symbol x, expr[] ends, symbol k)`

*Since 0.1.0*

The coefficients a0, ak and bk of the Fourier series of a function.

```moi
symbol x;
symbol k;
print(fourierCoefficients(x, x, -pi, pi, k));
```

```
[0, 0, (-2 * (-1) ** k / k, for k in Z)]
```

### fft

`fft(complex[] v): complex[], where the list can have any numbers`

*Since 0.1.0*

The discrete Fourier transform of a list, by the fast algorithm.

```moi
print(fft([1, 2, 3, 4]));
```

```
[10+0i, -2+2i, -2+0i, -2-2i]
```

### inverseFft

`inverseFft(complex[] v): complex[], where the list can have any numbers`

*Since 0.1.0*

Goes back from the discrete Fourier transform to the original list.

```moi
print(inverseFft([10, 0, 0, 0]));
```

```
[2.5+0i, 2.5+0i, 2.5+0i, 2.5+0i]
```

### zTransform

`zTransform(expr f, symbol n, symbol z): expr`

*Since 0.1.0*

The Z transform of a sequence.

```moi
symbol n;
symbol z;
print(zTransform(2 ** n, n, z));
```

```
z / (z - 2), for |z| > 2
```

### inverseZTransform

`inverseZTransform(expr f, symbol z, symbol n): expr`

*Since 0.1.0*

Goes back from a Z transform to the original sequence.

```moi
symbol z;
symbol n;
print(inverseZTransform(z * (z - 2) ** -1, z, n));
```

```
2 ** n
```

## Differential equations and recurrences

### solveOde

`solveOde(expr left, expr right, expr y, symbol t, expr point, expr[] values): expr, where the values are y, y', y'' and so on at the point; the point is 0 if missing, and without values all solutions are given`

*Since 0.1.0*

Solves a differential equation. With starting values, the result has no constants left.

```moi
symbol t;
symbol y(t);
print(solveOde(diff(y(t), t), 2 * y(t), y, t, 0, [3]));
```

```
3 * e ** (2 * t)
```

### solveRecurrence

`solveRecurrence(expr left, expr right, expr f, symbol n, int start, expr[] values): expr, where the values are f(start), f(start + 1) and so on; the start is 0 if missing, and without values all solutions are given`

*Since 0.1.0*

Finds a formula for a sequence given by a recurrence and its first values.

```moi
symbol n;
symbol f(n);
print(solveRecurrence(f(n + 1), 2 * f(n), f, n, 0, [3]));
```

```
3 * 2 ** n
```

## Special functions

### gamma

`gamma(x): expr, or double for a double`

*Since 0.1.0*

The gamma function, which continues the factorial: gamma(n) is (n - 1)! for a positive integer.

```moi
print(gamma(5), gamma(div(1, 2)));
```

```
24 sqrt(pi)
```

### legendre

`legendre(int n, expr x): expr`

*Since 0.1.0*

The Legendre polynomial of degree n.

```moi
symbol x;
print(legendre(2, x));
```

```
3 * x ** 2 / 2 - 1/2
```

### besselJ

`besselJ(double order, double x): double`

*Since 0.1.0*

The Bessel function of the first kind.

```moi
print(besselJ(0, 0));
```

```
1.0
```

### besselY

`besselY(int order, double x): double`

*Since 0.1.0*

The Bessel function of the second kind.

```moi
print(round(besselY(0, 1), 4));
```

```
0.0883
```
