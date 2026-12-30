# The words of Turbo Moisil

This page is written by `moisil --docs keywords`, so do not change it by hand. The names of the functions are on [another page](functions.md).

Each word has the first version where it is available. **Work in progress...** means that no release has it yet, so there is nothing to try. `moisil --version` tells which version you have, and the latest one is on the page of the [releases](https://github.com/lucadani7/TurboMoisil/releases).

## Reserved words

Nothing in a program can have one of these names: not a variable, not a function, and not a class.

### Variables, functions and classes

| Word | What it is | Example | Since |
|---|---|---|---|
| `var` | a variable whose type is known from its value | `var n = 5;` | 0.1.0 |
| `const` | a value that never changes | `const int MAX = 100;` | 0.5.0 |
| `function` | a function | `function f(int n): int { ... }` | 0.1.0 |
| `return` | ends a function and gives its result | `return n + 1;` | 0.1.0 |
| `void` | the result of a function that gives nothing | `function main(): void { ... }` | 0.1.0 |
| `class` | a class, always after `open` or `final` | `final class Account { ... }` | 0.2.0 |
| `swap` | exchanges two values | `swap(a, b);` | 0.1.0 |

### Conditions and loops

| Word | What it is | Example | Since |
|---|---|---|---|
| `if` | runs a block only if a condition is true | `if (n > 0) { ... }` | 0.1.0 |
| `else` | the block for when it is false | `else { ... }` | 0.1.0 |
| `switch` | chooses by a value | `switch (n) { ... }` | 0.1.0 |
| `case` | one of the values of a `switch` | `case 1, 2 -> print("small");` | 0.1.0 |
| `default` | what a `switch` does for the other values | `default -> print("large");` | 0.1.0 |
| `for` | counts, or goes through some values | `for (x in v) { ... }` | 0.1.0 |
| `in` | between a variable and its values, or a question about them | `if (x in v) { ... }` | 0.1.0 |
| `while` | repeats as long as a condition is true | `while (n > 0) { ... }` | 0.1.0 |
| `do` | like `while`, but the block runs at least once | `do { ... } while (n > 0);` | 0.2.0 |
| `break` | leaves the loop | `break;` | 0.1.0 |
| `continue` | goes to the next step of the loop | `continue;` | 0.1.0 |

### Types

| Word | What it is | Example | Since |
|---|---|---|---|
| `int` | an integer of any size | `int n = 5;` | 0.1.0 |
| `rational` | an exact fraction | `rational r = div(1, 3);` | 0.1.0 |
| `double` | an approximate number with decimals | `double d = 2.5;` | 0.1.0 |
| `complex` | an approximate complex number | `complex z = complex(1, 2);` | 0.1.0 |
| `expr` | an exact expression, like `sqrt(2)` | `expr f = x ** 2 + 1;` | 0.1.0 |
| `symbol` | an unknown, like in mathematics | `symbol x;` | 0.1.0 |
| `bool` | `true` or `false` | `bool found = false;` | 0.1.0 |
| `string` | a text | `string s = "Ana";` | 0.1.0 |
| `bitset` | many values that are only 0 or 1 | `bitset b = bitset(100);` | 0.1.0 |
| `graph` | a graph | `graph g = graph(5);` | 0.1.0 |
| `point` | a point in the plane | `point p = point(3, 4);` | 0.1.0 |

### Values

| Word | What it is | Example | Since |
|---|---|---|---|
| `true` | the condition holds | `bool found = true;` | 0.1.0 |
| `false` | the condition does not hold | `bool found = false;` | 0.1.0 |
| `null` | no value | `int? n = null;` | 0.1.0 |

## Words that are special only in some places

A variable can also have one of these names, and then it comes first: after `int e = 3;`, `e` is 3 in that place. It is better to choose another name, so that nobody is confused.

### Classes and the program

| Word | What it is | Example | Since |
|---|---|---|---|
| `open` | a class whose fields can be used by everyone | `open class Point3 { ... }` | 0.2.0 |
| `final` | a class whose fields can be used only by its functions | `final class Account { ... }` | 0.2.0 |
| `check` | a function of a class, which runs when an object is created | `function check(): void { ... }` | 0.5.0 |
| `toString` | a function of a class, which `print` uses | `function toString(): string { ... }` | 0.5.0 |
| `main` | the function where the program starts | `function main(): void { ... }` | 0.1.0 |

### Nondeterministic algorithms

| Word | What it is | Example | Since |
|---|---|---|---|
| `search` | tries choices until one succeeds | `search { ... }` | 0.2.0 |
| `all` | after `search`, finds all the ways to succeed | `search all { ... }` | 0.2.0 |
| `success` | the choices are good | `success;` | 0.2.0 |
| `failure` | the choices are bad, so others are tried | `failure;` | 0.2.0 |

### Proofs

| Word | What it is | Example | Since |
|---|---|---|---|
| `proof` | a proof by natural deduction, checked before the program runs | `proof { ... }` | *Work in progress...* |
| `by` | in a line of a proof, before its rule | `[p] \|- p by premise;` | *Work in progress...* |

### Types of collections, and others

| Word | What it is | Example | Since |
|---|---|---|---|
| `stack` | the last value added comes out first | `stack<int> s = stack();` | 0.1.0 |
| `queue` | the first value added comes out first | `queue<int> q = queue();` | 0.1.0 |
| `priorityQueue` | the smallest value comes out first | `priorityQueue<int> q = priorityQueue();` | 0.1.0 |
| `set` | different values, in order | `set<int> s = set();` | 0.1.0 |
| `map` | values found by a key | `map<string, int> m = map();` | 0.1.0 |
| `segmentTree` | answers about parts of a list that changes | `segmentTree<int> t = sumTree([1, 2, 3]);` | 0.1.0 |
| `fenwickTree` | sums of parts of a list that changes | `fenwickTree<int> t = fenwickTree([1, 2, 3]);` | 0.1.0 |
| `trie` | words, found by how they start | `trie t = trie(["car", "card"]);` | 0.1.0 |
| `matrix` | a matrix | `matrix m = matrix([[1, 2], [3, 4]]);` | 0.1.0 |
| `date` | a day | `date d = date(2024, 2, 29);` | 0.4.0 |
| `distribution` | a random variable: uniform, binomial, geometric, hypergeometric, Poisson, normal, exponential, or from a table | `distribution die = uniformDistribution(1, 6);` | 0.7.0 |
| `lukamoi` | like `bool`, but it can also be `possible` | `lukamoi rain = possible;` | 0.7.0 |
| `formula` | a formula of logic, whose symbols have no values yet | `formula f = p \|\| !p;` | *Work in progress...* |

### Mathematics and logic

| Word | What it is | Example | Since |
|---|---|---|---|
| `possible` | the third value of `lukamoi`, between `false` and `true` | `print(possible \|\| true);` | 0.7.0 |
| `pi` | the number pi, exactly | `print(sin(pi));` | 0.1.0 |
| `e` | the base of the natural logarithm, exactly | `print(ln(e));` | 0.1.0 |
| `i` | the imaginary unit, also written `1i` | `print(i ** 2);` | 0.1.0 |
| `infinity` | for limits and integrals | `print(limit(x ** -1, x, infinity));` | 0.1.0 |
| `N` | the natural numbers | `solve(x ** 2 - 4, x, N)` | 0.1.0 |
| `Z` | the integers | `solve(x ** 2 - 4, x, Z)` | 0.1.0 |
| `Q` | the rational numbers | `solve(x ** 2 - 4, x, Q)` | 0.1.0 |
| `R` | the real numbers | `solve(x ** 2 - 4, x, R)` | 0.1.0 |
| `C` | the complex numbers | `solve(x ** 2 + 4, x, C)` | 0.1.0 |
