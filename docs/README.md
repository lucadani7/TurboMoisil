# Turbo Moisil: the documentation

`readDocs()` opens this page in the browser. For a single function, `help(gcd)` answers without the Internet.

> **Work in progress...** means that no release has something yet, so there is nothing to try. The pages with [all the functions](functions.md) and [all the words](keywords.md) tell the first version of each one. `moisil --version` tells which version you have, and the latest one is on the page of the [releases](https://github.com/lucadani7/TurboMoisil/releases).

- **[All the functions](functions.md)**, by domain, each with an example
- **[All the words of the language](keywords.md)**, like `for` and `switch`, with those that cannot be names
- **[Mathematics, step by step](steps.md)**: how limits, equations and integrals are explained after `showSteps()`
- **[Logic for computer science](logic.md)**: formulas, truth tables, normal forms, and proofs by resolution and natural deduction
- **[`lukamoi`: true, false and possible](lukamoi.md)**, the third value of logic
- **[Turbo Moisil and other languages](comparisons.md)**: Alk, JavaScript and PHP
- **[A short history of programming languages](history.md)**, with their creators, and what we have in common
- **The language**, on this page:
  [the program](#the-program) ·
  [how a program runs](#how-a-program-runs) ·
  [variables and types](#variables-and-types) ·
  [operators](#operators) ·
  [conditions](#conditions) ·
  [loops](#loops) ·
  [functions](#functions) ·
  [lists](#lists) ·
  [texts](#texts) ·
  [collections](#collections) ·
  [dates](#dates) ·
  [null](#null) ·
  [classes](#classes) ·
  [exact mathematics](#exact-mathematics) ·
  [statistics](#statistics) ·
  [probability](#probability) ·
  [nondeterministic algorithms](#nondeterministic-algorithms) ·
  [reading data](#reading-data) ·
  [help and errors](#help-and-errors)

## The program

```moi
// This is a comment, up to the end of the line
function main(): void {
    print("Hello world!");
}
```

```
Hello world!
```

- **`main` is mandatory**, and you have to write it yourself, in every program. The program starts with it.
- It needs no class: nobody should have to write a class only to print a line, as in Java before version 25.
- `main` takes no arguments, returns `void`, and stays outside classes. So do [`help` and `readDocs`](#functions-that-cannot-be-in-a-class). [Why is it like this, and how is it in other languages?](comparisons.md#the-function-main-in-other-languages)
- Around it there can be other functions and classes, in any order.
- Comments start with `//`. To explain a whole function there is also `<summary>`, and [they are not the same](#comment-or-summary).
- Braces are mandatory, and simple statements end with a semicolon.

## How a program runs

Turbo Moisil is an **interpreted** language, but the whole program is checked before it starts:

1. The **lexer** splits the text into words and signs.
2. The **parser** builds a tree of the program from them.
3. The **type checker** looks for mistakes in the whole tree, and shows all of them. If there is one, the program does not start.
4. The **interpreter** prepares each function at its first call, by finding the places of its variables, and then runs it.

- There is nothing to compile: `moisil program.moi` checks and runs the program, and creates no other file next to it.
- Wrong types and unknown names are found before the start, even in a function that is never called. Mistakes that depend on values, like a division by a variable that is 0, appear while it runs.
- A long loop is slower than in a compiled language. The built-in algorithms, like `sort` and `dijkstra`, are compiled as a part of `moisil`, so prefer them.

### For other values

*Since 0.8.5*

A program can run without any error and still give another result than the one you expected. For example, this one looks for the second largest number:

```moi
function second(int[] v): int {
    int best = v[0];
    int next = v[0];
    for (x in v) {
        if (x > best) {
            next = best;
            best = x;
        }
    }
    return next;
}

function main(): void {
    print(second([5, 7, 10]));
}
```

```
7
```

The result is right, but only by chance. So, after the program ends, its functions are called once more, with values close to yours:

```
By the way, for other values:
  second([5, 10, 7]) gives 5
  second([10, 5, 7]) gives 10
```

Nobody says that something is wrong, because only you know what you wanted. If this is what you expected, go on. If not, you know for what values to look.

If everything is in `main`, the whole program runs once more, as if you had typed something else. A program that calculates a product of odd numbers, for example, may show this after you type `4`:

```
By the way, for other values:
  n = -4: The product of the first -4 odd numbers is 1
```

Nobody would ask for the first -4 numbers, and you know that. But this rule is only in your head: the program knows only that `n` is an integer, so it answers as for any other. If it matters, write the rule in the program, and the line above does not appear anymore:

```moi
function main(): void {
    int n = -4;
    if (n < 1) {
        print("n must be at least 1");
        return;
    }
    print(n);
}
```

```
n must be at least 1
```

- You have nothing to write. It works for functions called from `main`, whose parameters are numbers, texts or lists of them, and for programs that read integers from the keyboard.
- It shows at most three lines for a function, and only once for a program, whatever you type next time. After you change the program, it can show something else. If there is nothing worth seeing, nothing appears.
- **Silence does not mean that the program is correct.** It only means that nothing special was found for a few values.
- Whatever writes files, reads them, or uses random numbers is never run once more.
- It takes at most one second, and appears only when you run the program yourself, not when its data comes from a file or its result goes to one.

## Variables and types

```moi
function main(): void {
    int count = 3;
    var name = "Ana";
    double height;
    height = 1.65;
    count += 1;
    print(count, name, height);

    var a = 1;
    var b = 2;
    swap(a, b);
    print(a, b);
}
```

```
4 Ana 1.65
2 1
```

`var` takes the type from the value. Without a value, or with [`null`](#null), the type must be written. A variable cannot be used before it has a value, and two variables that are visible in the same place cannot have the same name.

| Type | What it keeps |
|---|---|
| `int` | an integer of any size |
| `rational` | an exact fraction, like `1/3` |
| `double` | an approximate number, like `0.1`. [Why approximate?](#why-is-01--02--03-false) |
| `complex` | an approximate complex number |
| `expr` | an exact formula, like `sqrt(2)` or `x ** 2 + 1` |
| `symbol` | an unknown, like `x` |
| `bool` | `true` or `false` |
| `lukamoi` | `true`, `false` or [`possible`](lukamoi.md) |
| `formula` | a [formula of logic](logic.md), like `p && !q`, whose symbols have no values yet |
| `string` | a text |
| `point` | a point in the plane, like `point(3, 4)` |
| `date` | a day, in any of [9 calendars](#dates) |
| `matrix` | a matrix for [exact mathematics](#exact-mathematics), like `matrix([[1, 2], [3, 4]])` |
| `graph` | a graph: `graph(5)` if the edges go both ways, and `digraph(5)` if they have a direction. The type is `graph` for both |
| `bitset` | many values that are only 0 or 1 |
| `trie` | words, found by how they start |
| `distribution` | a [random variable](#probability): uniform, binomial, geometric, hypergeometric, Poisson, normal, exponential, or from your own table |
| `int[]`, `string[][]` | a list, and a list of lists |
| `stack<int>`, `queue<int>`, `priorityQueue<int>`, `set<int>`, `map<string, int>` | [collections](#collections) |
| `segmentTree<int>`, `fenwickTree<int>` | trees over a list of numbers |
| `int?` | an `int` or `null` |

There is no `bool[]`: [use a `bitset`](comparisons.md#turbo-moisil-c-and-java-bool-and-bitset), which is used in the same way. A value of one type can become another one, [sometimes by itself, and sometimes only if you ask](#from-one-type-to-another).

### From one type to another

The rule is short: **a number becomes a wider type by itself, and for anything else you have to ask.** Wider means that it can hold more: every integer is also a fraction, but not every fraction is an integer.

```moi
function main(): void {
    rational five = 5;
    double approximate = div(1, 3);
    expr exact = div(1, 3);
    print(five, approximate, exact);
    print(5 + div(1, 2), 5 + 0.5);
}
```

```
5 0.3333333333333333 1/3
5.5 5.5
```

| From | To, by itself |
|---|---|
| `int` | `rational`, `double`, `expr`, `complex` |
| `rational` | `double`, `expr`, `complex` |
| `double` | `expr`, `complex` |
| `bool` | `lukamoi` |

The two sums above print the same, but they are not: the first one is an exact `rational`, and the second one is a `double`.

One of them needs care: a `double` [is only approximate](#why-is-01--02--03-false), so after `double x = div(1, 3);` the exact third is lost. It stays approximate after that, also if it meets exact numbers: `div(1, 2) + 0.5` is `1.0`, a `double`.

**When you have to ask.** In the other direction something may be lost, so the program does not start until you say what you want. The name of the type is also the function that converts:

```moi
function main(): void {
    print(int(2.7), int(-2.7), int(div(7, 2)));
    print(round(2.7), floor(-2.7), ceil(2.1));
    print(double(sqrt(2)), rational(0.375));
}
```

```
2 -2 3
3 -3 3
1.4142135623730951 0.375
```

- `int` cuts what is after the point, toward 0. For the nearest integer there is `round`, and `floor` and `ceil` always go down or up.
- `int n = div(6, 2);` is an error, although the result is 3: the type of `div` is `rational` for any numbers. Write `intdiv(6, 2)` or `int(div(6, 2))`.
- `rational(sqrt(2))` is an error while the program runs, because no fraction is equal to it. Neither can `double(x + 1)` be calculated, if `x` is a symbol without a value.

**Texts never become numbers by themselves, and numbers never become texts.** `"5" + 1` [is an error](#why-is-5--1-an-error), and so is `int("5")`:

```moi
function main(): void {
    int n = parseInt("5") ?? 0;
    print(n + 1, parseInt("five"), parseDouble("2.5"));
    print(concat("n = ", n), len(concat(n)));
    print(code("A"), char(65));
}
```

```
6 null 2.5
n = 5 1
65 A
```

- From a text to a number: `parseInt` and `parseDouble`. They give `null` if the text is not a number, so you choose what happens then, here with `?? 0`.
- From a number to a text: `concat`, or `decimals(x, 2)` for a fixed number of decimals.
- A letter and its code in the computer: `code` and `char`.

**A `bool` is not a number.** `int(true)` and `if (1)` are errors. For 1 and 0, write `condition ? 1 : 0`, and to go back, `n != 0`.

**A list keeps its type.** An `int[]` does not become a `double[]` by itself. Convert each element, and you get a new list:

```moi
function main(): void {
    int[] v = [1, 2, 3];
    double[] w = [double(x) for (x in v)];
    print(v, w);
}
```

```
[1, 2, 3] [1.0, 2.0, 3.0]
```

### Constants

```moi
const int MOD = 1_000_000_007;
const int[] MOVES = [1, -1];

function addMod(int a, int b): int {
    return mod(a + b, MOD);
}

function main(): void {
    const double RATE = 1.5;
    print(addMod(MOD, 5), MOVES[1], RATE);
}
```

```
5 -1 1.5
```

- A constant needs a type and a value: `const int MOD = 7;`.
- Outside functions, it can be used by the whole program. Inside a function, only from there to the end of its block. It cannot be in a class.
- Its value cannot change, and neither can the elements of a constant list or collection, or the fields of a constant object. `append(MOVES, 0)` is an error, even through another name of the list. To change a copy, use `copyOf(MOVES)`.
- The value of a constant outside functions can use built-in functions and the constants written before it, like `const int[] P = primes(100);`, but not your functions.
- There are no variables outside functions. Give them as parameters.

An underscore can separate the digits of a number: `1_000_000` is `1000000`.

## Operators

```moi
function main(): void {
    print(7 + 2, 7 - 2, 7 * 2, 7 % 2, 7 ** 2);
    print(div(7, 2), intdiv(7, 2));
    print(6 & 3, 6 | 3, 6 ^ 3, ~6, 1 << 4, 16 >> 2);
    print(1 < 2 && !(2 < 1), 1 == 2 || 1 != 2);
    print(3 in [1, 2, 3], 5 > 3 ? "yes" : "no");
}
```

```
9 5 14 1 49
3.5 3
2 7 5 -7 16 4
true true
true yes
```

From those that bind the tightest to the loosest:

| Operators | Meaning |
|---|---|
| `v[0]` `ana.mark` `f(x)` | an element, a field, a call |
| `**` | power, from right to left |
| `-x` `!x` `~x` | opposite, not, all the bits changed |
| `*` `%` | multiplication and remainder |
| `+` `-` | addition and subtraction; `+` also joins texts and lists |
| `<<` `>>` | moving bits |
| `&` `^` `\|` | and, xor, or for bits; also the common part, the difference both ways and the union of two sets |
| `==` `!=` `<` `<=` `>` `>=` `in` | comparisons, which cannot be chained |
| `&&` | and |
| `\|\|` | or |
| `a ?? b` | `b` if `a` is null |
| `c ? a : b` | `a` if `c` is true, and `b` otherwise |

- There is no `/`, because it means different things in different languages. Use the **functions** `div(a, b)` for the exact quotient and `intdiv(a, b)` for the integer one. [They are not operators, as in Pascal](#div-and-intdiv-are-functions).
- A quotient is shown with decimals when they are exact, like `3.5`, and as a fraction when they never end, like `26/3`. `round(x, 2)` rounds it to the number `8.67`, and `decimals(x, 2)` gives a text for printing, which also keeps the zeros of `5.00`.
- There are no `++` and `--`: write `i += 1` and `i -= 1`.
- `%` keeps the sign of the first number, as in Java and C#: `-7 % 3` is `-1`. For the remainder from mathematics, which is never negative, use `mod(-7, 3)`, which is `2`.
- `-` between two sets gives the elements that are only in the first one.

### div and intdiv are functions

They are written before the parentheses, with both numbers inside: `div(7, 2)`, and not `7 div 2`. Be careful if you know Pascal, because there `div` is an operator, and it means something else:

| | Pascal | Turbo Moisil |
|---|---|---|
| Integer quotient | the operator `div`: `7 div 2` is `3` | the function `intdiv`: `intdiv(7, 2)` is `3` |
| Exact quotient | the operator `/`: `7 / 2` is `3.5` | the function `div`: `div(7, 2)` is `3.5` |
| Remainder | the operator `mod`: `7 mod 2` is `1` | the operator `%`: `7 % 2` is `1`, or the function `mod`: `mod(7, 2)` is `1` |

`7 div 2` is an error here, and the message tells what to write instead.

### Why is `0.1 + 0.2 == 0.3` false?

Because `0.1`, `0.2` and `0.3`, written with a point, are of type `double`, and a `double` is only approximate:

```moi
function main(): void {
    print(0.1 + 0.2, 0.1 + 0.2 == 0.3);
    print(div(1, 10) + div(2, 10), div(1, 10) + div(2, 10) == div(3, 10));
    print(0.5 + 0.25 == 0.75);
}
```

```
0.30000000000000004 false
0.3 true
true
```

**What goes wrong.** You know this from school: one third is 0.333..., and the 3s never end. If you stop somewhere, what you wrote is a little less than one third. A `double` has the same problem, but with other numbers, because the computer counts with 0 and 1. It can write exactly only halves, quarters, eighths and so on. One tenth never ends there, so it is cut:

| You write | What the computer keeps |
|---|---|
| `0.1` | 0.1000000000000000055... |
| `0.2` | 0.2000000000000000111... |
| `0.1 + 0.2` | 0.3000000000000000444... |
| `0.3` | 0.2999999999999999888... |

The last two are not the same, so `==` says `false`, and it is right. The line with `0.5 + 0.25` is `true`, because a half and a quarter are kept exactly.

**Why `div` is different.** `div(1, 10)` is a `rational`: the computer keeps the two integers, 1 and 10, and nothing is cut. The sum is calculated as on paper, and gives 3/10. It is printed as `0.3`, but it is still a fraction.

**What to use:**

- If the result must be exact, like money or marks, use `div`, or `percent` for percentages. To read such a number, use `readRational()`.
- Be exact from the beginning. `rational(0.1)` is too late, because `0.1` was already cut: it gives `3602879701896397/36028797018963968`, the fraction that the computer really keeps.
- If approximate numbers are enough, like a length that somebody measured, use `double`. Then do not compare with `==`, but ask if the numbers are very close: `abs(a - b) < 1e-9`.

This is not a mistake of Turbo Moisil: almost all languages keep numbers with a point in the same way. The difference is that here the exact way is always at hand.

## Conditions

```moi
function describe(int n): string {
    if (n < 0) {
        return "negative";
    } else if (n == 0) {
        return "zero";
    } else {
        return "positive";
    }
}

function main(): void {
    print(describe(-5), describe(0), describe(7));

    var day = 6;
    switch (day) {
        case 6, 7 -> print("weekend");
        default -> print("workday");
    }
}
```

```
negative zero positive
weekend
```

- In a `switch`, a case with **one statement needs no braces**. With more statements, they are mandatory: `case 1 -> { ... }`. Everywhere else, as in `if` and `for`, the braces are always written.
- **No `break` is needed.** In C++, and in Java with `case 1:`, a case without `break` also runs the next one. Here, only the case that fits is run. [Why is it so?](comparisons.md#turbo-moisil-c-and-java-switch)
- **A value can have only one case.** With a second `case 2`, the program does not start, and you see both lines, one under the other.
- Inside a loop, a `break` in a `switch` leaves the loop. In C++, it would leave only the `switch`.

### When the answer is only possible

*Since 0.7.0*

A `lukamoi` is like a `bool` with a third value, `possible`, for things that are not decided yet. It cannot be a condition by itself, so you say what you mean:

```moi
function main(): void {
    lukamoi rain = possible;
    if (isPossible(rain)) {
        print("take the umbrella");
    }
    print(isCertain(rain), rain && true, rain || true);
}
```

```
take the umbrella
false possible true
```

The name comes from Łukasiewicz and Moisil. [Another page](lukamoi.md) tells who they were, all the rules, and what happens to the laws of logic.

## Loops

```moi
function main(): void {
    for (var i = 0; i < 3; i += 1) {
        print("for", i);
    }

    for (letter in "abc") {
        if (letter == "b") {
            continue;
        }
        print(letter);
    }

    var n = 5;
    while (n < 5) {
        print("never");
    }
    do {
        print("once");
        n += 1;
    } while (n < 5);
}
```

```
for 0
for 1
for 2
a
c
once
```

- There are [two kinds of `for`](#two-kinds-of-for).
- `while` tests before the body, so the body may never run. `do ... while` tests after it, so the body runs at least once.
- `break` leaves the loop, and `continue` goes to its next step.

### Two kinds of for

| | Classic `for` | Enhanced `for` |
|---|---|---|
| How it looks | `for (var i = 0; i < len(v); i += 1) { ... }` | `for (x in v) { ... }` |
| What it gives | the positions: `0`, `1`, `2` | the values themselves |
| Use it when | you need the position, another step, or to change the elements | you only need each value |
| In other languages | the `for` of C, C++, Java, C# and JavaScript | `for (int x : v)` in Java and C++, `foreach` in C# and PHP, `for x in v` in Python |

```moi
function main(): void {
    int[] v = [5, 2, 8];

    // Classic: changes the elements, by their positions
    for (var i = 0; i < len(v); i += 1) {
        v[i] *= 10;
    }

    // Enhanced: only reads the values
    var sum = 0;
    for (x in v) {
        sum += x;
    }
    print(v, sum);

    // Classic, from the end to the beginning
    for (var i = len(v) - 1; i >= 0; i -= 1) {
        print(i, v[i]);
    }
}
```

```
[50, 20, 80] 150
2 80
1 20
0 50
```

- The classic `for` has three parts: where it starts, how long it goes on, and what happens after each step. All three are needed.
- The enhanced `for` goes through a list, a text, a set, a trie or the keys of a map.
- **`for (x in v)` creates the variable `x` itself**, so `x` is not declared anywhere else. Its type is not written, because it is known from `v`: in an `int[]`, each `x` is an `int`, and it stays an `int`. It exists only in the loop, and its name must be a new one.
- In the enhanced `for`, changing `x` does not change the list. If the body changes the list itself, the loop still goes through the values that were there when it started.

## Functions

```moi
function power(int base, int exponent): int {
    if (exponent == 0) {
        return 1;
    }
    return base * power(base, exponent - 1);
}

function addAll(int[] target, int[] source): void {
    for (x in source) {
        append(target, x);
    }
}

function main(): void {
    print(power(2, 10));
    int[] v = [1];
    addAll(v, [2, 3]);
    print(v);
}
```

```
1024
[1, 2, 3]
```

- The types of the parameters and of the result are always written. `void` means that there is no result.
- Lists, collections and objects are shared: a function that changes its parameter changes the original. `copyOf` makes a copy, together with the lists and collections inside. Only the objects inside stay shared.
- A function of yours can have the name of a built-in one, and then yours is used.

### Comment or summary?

*`<summary>`, since 0.8.5*

Both are for people, and neither changes what the program does. The difference is who reads them:

- **`//` is for somebody who reads the code.** It tells why a line is there, or how it works.
- **`<summary>` is for somebody who uses the function**, and may never look inside it. It tells what the function does.

```moi
<summary>
Counts the elements that are larger than a limit.
For [3, 8, 5] and the limit 4, the result is 2.
</summary>
function countLarger(int[] v, int limit): int {
    int count = 0;
    for (x in v) {
        // The limit itself is not counted
        if (x > limit) {
            count += 1;
        }
    }
    return count;
}

function main(): void {
    help(countLarger);
}
```

```
countLarger(int[] v, int limit): int
Counts the elements that are larger than a limit.
For [3, 8, 5] and the limit 4, the result is 2.
```

`help` shows the summary, but not the comment.

| | `//` | `<summary>` ... `</summary>` |
|---|---|---|
| Where | anywhere | only right above a function or a class, also above a function of a class |
| How long | up to the end of the line | as many lines as you need |
| Who shows it | nobody, it is only in the code | `help`, and VS Code when the mouse is over the name of the function |

In another place, `<summary>` is an error. A comment on more lines has `//` on each of them.

### Why is it `<summary>` and not `/* ... */`?

Other languages have other answers to the same question, "what does this function do?":

| Language | How a function is explained | Why not here |
|---|---|---|
| C, C++ | usually `/* ... */`, like any other comment | nothing tells whether the text explains the function or only a line of it |
| Java, Kotlin | `/** ... */`, with two stars | with only one star it is an ordinary comment: a small mistake, and nobody tells you about it |
| C# | `/// <summary>`, with `///` on each line | the tags are what we took from it, without the three slashes |
| Python | a text between `"""`, as the first thing inside the function | the explanation comes after the name, and it is a value of the program, not a comment |
| Pascal | `{ ... }` or `(* ... *)` | our braces already hold the blocks |

So we kept the tags of C#, because:

- **The word says what to write.** Somebody who sees `<summary>` for the first time understands that a short description follows. `/**` has to be learned.
- **It cannot be written wrongly in silence.** Without its end, or in a place where it explains nothing, it is an error that tells what to do.
- **There is one way for each purpose:** `//` for the code, and `<summary>` for the function. With `/* ... */` there would be two kinds of ordinary comments, and you would have to choose each time.
- **The text stays clean.** There is no star or slash at the start of each line, so you can write it, or copy it, as it is.

It also has a price: an ordinary comment on many lines needs `//` on each of them. In VS Code, select the lines and press `Ctrl+/` (`Cmd+/` on a Mac), and they all get it at once. The same keys take it away, which is also how you can stop a part of the program for a while.

If you write `/*` from habit, the error tells what to use instead.

### Your own algorithms

Nobody has to use the built-in functions. But writing them again is **not recommended**, except for learning how an algorithm works, or when your teacher asks for it: the built-in ones are tested, and faster, because they are compiled.

When you do it, choose another name, so that everybody sees which one is used:

```moi
function myGcd(int a, int b): int {
    while (b != 0) {
        var remainder = a % b;
        a = b;
        b = remainder;
    }
    return a;
}

function mySort(int[] v): void {
    for (var i = 1; i < len(v); i += 1) {
        for (var j = i; j > 0 && v[j - 1] > v[j]; j -= 1) {
            swap(v[j - 1], v[j]);
        }
    }
}

function main(): void {
    int[] v = [5, 2, 8, 1];
    mySort(v);
    print(v);
    print(myGcd(48, 18), gcd(48, 18));
}
```

```
[1, 2, 5, 8]
6 6
```

The same name also works, and then the program uses yours. This way, a program that already has a function called `mod` still runs when a new version brings a built-in one. VS Code shows a warning there, because it can be confusing. It can only see the name: whether `mySort` really sorts, only you know.

Almost every name can be used again. These cannot:

- `help` and `readDocs`, which belong to the language
- `swap`, because it changes the variables themselves, which a function cannot do with numbers
- the names of types, like `int`, `double`, `graph` or `point`

## Lists

```moi
function main(): void {
    int[] v = [5, 2, 8];
    append(v, 1);
    v[0] = 7;
    print(v, len(v), v[2]);
    sort(v);
    print(v);
    print([x ** 2 for (x in v) if (x > 1)]);
}
```

```
[7, 2, 8, 1] 4 8
[1, 2, 7, 8]
[4, 49, 64]
```

Positions start from 0. A list described by a rule, like the last one, is a new list, and its part with `if` is optional.

### Lists and arrays

Many languages have two kinds of lists: **arrays**, whose size never changes, and **lists**, which can grow. Turbo Moisil has only lists, although `int[]` looks like an array from Java or C#:

| Language | Fixed size | Can grow |
|---|---|---|
| Java | `int[]` | `ArrayList<Integer>` |
| C# | `int[]` | `List<int>` |
| C++ | `int v[10]`, `std::array` | `std::vector` |
| Python, JavaScript, PHP | not in everyday programs | the usual `[1, 2, 3]` |
| Turbo Moisil | does not exist | `int[]` |

**Why are there no arrays?**

- **A list does everything that an array does.** `v[i]` goes directly to the element, for any position, so it is not slower on a long list.
- **There is nothing to choose.** With two kinds, everybody has to learn when to use each, how to change one into the other, and why a function takes only one of them.
- **An array often forces you to guess.** When you do not know how many values will come, you either make it too large and count how many are used, or make a larger one and copy everything. `append` does this by itself.
- **What you lose is small.** An array protects you from changing its size by mistake. If a list must not change at all, make it a constant: `const int[] MOVES = [1, -1];`.

If you know the size, you can still ask for it from the beginning. `makeList` takes the size and the value of every element, and with two sizes it makes a table:

```moi
function main(): void {
    int[] v = makeList(5, 0);
    v[2] = 7;
    print(v, len(v));

    int[][] table = makeList(2, 3, 0);
    table[0][1] = 7;
    print(table);

    append(v, 9);
    print(v, len(v));
}
```

```
[0, 0, 7, 0, 0] 5
[[0, 7, 0], [0, 0, 0]]
[0, 0, 7, 0, 0, 9] 6
```

- The value is always written, because a list never has empty places. In Java, `new String[5]` is full of `null`, which is found only when the program stops.
- The rows of a table are separate, so a change in one is not seen in the others. In Python, `[[0] * 3] * 2` has the same row twice.
- `len(v)` is exactly how many elements a list has. Other numbers that you may know, like the capacity 10 of an `ArrayList`, are only about memory, and here nobody has to think about them.

### Adding and removing

There are two ways to put a value in a list:

| Function | Where the value goes | For `v = [5, 2, 8]` |
|---|---|---|
| `append(v, 9)` | always at the end | `[5, 2, 8, 9]` |
| `insert(v, 1, 9)` | at the position you write, here 1 | `[5, 9, 2, 8]` |

`insert` moves the elements from that position to the right, so on a long list it is slower than `append`. The position is between 0 and `len(v)`, and `insert(v, len(v), 9)` does the same as `append(v, 9)`.

There are four ways to take values out:

| Function | What it takes out | For `v = [5, 2, 8, 2]` | Result |
|---|---|---|---|
| `removeAt(v, 0)` | the element at a position | `[2, 8, 2]` | the element, `5` |
| `remove(v, 2)` | the first element equal to a value | `[5, 8, 2]` | `true`, because it was there |
| `removeAll(v, 2)` | all the elements equal to a value | `[5, 8]` | how many, `2` |
| `clear(v)` | everything | `[]` | nothing |

`v = [];` gives `v` a new list, and other names of the old one still see its elements. `clear(v)` empties the list itself.

All the elements of a list have the same type, so `[3, "10", 2]` is an error, found before the program starts: `A list cannot contain both int and string`. Different kinds of numbers can stay together, because they have a common type: `[1, 2.5]` is a `double[]`. To keep a name and a mark together, use an [`open class`](#classes).

## Texts

```moi
function main(): void {
    var name = "Moisil";
    print(len(name), name[0], substring(name, 0, 3));
    print("Turbo " + name);
    print(concat("n = ", 5));
    print("a quote: \", and a backslash: \\");
}
```

```
6 M Moi
Turbo Moisil
n = 5
a quote: ", and a backslash: \
```

`+` joins only texts. `concat` joins values of any type. `\n` is a new line and `\t` a tab.

### Why is `"5" + 1` an error?

Because a text and a number cannot be added, and programming languages do not agree on what it would mean:

| Language | `"5" + 1` |
|---|---|
| Java, C#, JavaScript | the text `51` |
| PHP | the number `6` |
| Python | an error, when the program gets there |
| Turbo Moisil | an error, before the program starts |

The last two are not the same. Python finds the error only if it reaches that line:

```python
n = 5
if n > 1000:
    print("5" + 1)
print("done")
```

This prints `done`, so the program looks correct until somebody tries it with a larger `n`. Turbo Moisil checks the whole program first, so the same mistake is found every time, for any `n`:

```
string and int cannot be added: use concat() to join them as text, or parseInt() to turn the text into a number
```

Where it is allowed, a wrong result can go unnoticed: in Java, `"Sum: " + 1 + 2` is `Sum: 12`, not `Sum: 3`. Here you say which one you want:

```moi
function main(): void {
    print(concat("5", 1));
    print((parseInt("5") ?? 0) + 1);
    print("Sum:", 1 + 2);
}
```

```
51
6
Sum: 3
```

`parseInt` gives `null` if the text is not a number, and `?? 0` says what to use then.

## Collections

```moi
function main(): void {
    map<string, int> count = map();
    for (word in ["ana", "are", "mere", "ana"]) {
        count[word] = (count[word] ?? 0) + 1;
    }
    print(count);

    var a = set([1, 2, 3]);
    var b = set([3, 4]);
    print(a | b, a & b, a - b);

    stack<int> s = stack();
    push(s, 1);
    push(s, 2);
    print(pop(s), s);
}
```

```
{"ana": 2, "are": 1, "mere": 1}
{1, 2, 3, 4} {3} {1, 2}
2 [1]
```

The values of a set and the keys of a map are kept in order.

## Dates

```moi
function main(): void {
    var d = date(1867, 6, 19);
    print(d, dayOfWeek(d), addMonths(d, 1), addDays(d, 100));
    print(daysBetween(date(2024, 1, 1), date(2025, 1, 1)), "days");
    print(d < date(1989, 12, 22), isLeapYear(1900));
}
```

```
1867-06-19 3 1867-07-19 1867-09-27
366 days
true false
```

- The rules of the Gregorian calendar are used for every year, also before 1582, and years can be as large as needed. The year before 1 is 0.
- `dayOfWeek` goes from 1, which is Monday, to 7, which is Sunday.
- `calendar();` opens a calendar in the terminal, and `calendar(1867, 6);` starts with June 1867. The keys are `n` and `p` for the next and the previous month, `g` for a year, `t` for today and `q` to leave. The arrows also work.
- `today()` is the date on the clock of the computer.
- Dates can be compared and sorted, and they can be in a set or be the keys of a map.

A date is Gregorian if nothing else is written, but the same day can have other names:

```moi
function main(): void {
    var d = date(1859, 1, 24, "julian");
    print(d, inCalendar(d, "julian"));
    for (name in ["hebrew", "islamic", "persian", "coptic"]) {
        print(name, inCalendar(date(2026, 12, 27), name));
    }
}
```

```
1859-02-05 24 January 1859
hebrew 17 Tevet 5787
islamic 17 Rajab 1448
persian 6 Dey 1405
coptic 18 Koiak 1743
```

| Calendar | Good to know |
|---|---|
| `"gregorian"` | the one used when no calendar is written |
| `"julian"` | for old documents: Romania used it until 1919 |
| `"hebrew"` | month 1 is Nisan, and the year starts with Tishri, which is month 7; in leap years, 12 is Adar I and 13 is Adar II |
| `"islamic"` | the calculated one; the observed one can differ by a day |
| `"persian"` | from 622 on; for years far from ours, it can differ by a day from other sources |
| `"coptic"` | from 284 on |
| `"french"` | only from 1792-09-22 to 1805-12-31, when it was used; month 13 has the last 5 or 6 days of the year |
| `"juche"` | only from 1912, which is Juche 1, to 2024, the last year in which it was used |
| `"minguo"` | Taiwan, from 1912 on, which is the year 1 |

A `date` keeps the day and not the calendar, so dates written in different calendars can be compared.

### Why are there calendars?

- **They are algorithms too.** Leap years, the day of the week and the days between two dates are classic exercises, and easy to get wrong.
- **History did not start in 1970.** Many programs count time in seconds from 1 January 1970, which is not made for old dates. Here a date is a year, a month and a day, for any year.
- **The same day has many names.** Old documents, holidays and other cultures use other calendars. Romania itself changed from the Julian to the Gregorian calendar only in 1919, so a date from an older document can be 12 or 13 days away from ours.

## Null

```moi
function main(): void {
    int? position = binarySearch([1, 3, 5], 4);
    print(position, position ?? -1);

    var number = parseInt("42");
    if (number != null) {
        print(number + 1);
    }
}
```

```
null -1
43
```

A type with `?` can also be `null`, which means that there is no value. Such a value can be used only after a check with `!= null`, or with `??`.

A type without `?` is never `null`, not even `string`. And `null` alone does not say what type a variable has, so `var` needs help:

| Code | Allowed? |
|---|---|
| `int? x = null;` | yes |
| `var x = null;` | no: the type is not clear, so it must be written |
| `int x = null;` | no: an `int` cannot be `null` |
| `var x = 5;` and then `x = null;` | no: `x` is an `int`, not an `int?` |
| `var x = parseInt("7");` and then `x = null;` | yes: `parseInt` gives an `int?` |
| `var v = [1, null, 3];` | yes: the type is `int?[]` |
| `var v = [];` | no, for the same reason: write `int[] v = [];` |

### Operations with null are forbidden

`null` means that there is no value, so there is nothing to add, compare or give to a function. Languages do not agree here either:

| | SQL | JavaScript | Turbo Moisil |
|---|---|---|---|
| `null + 5` | `null` | `5` | an error |
| `null < 5` | `null` | `true` | an error |
| The sum of 1, `null` and 3 | `4`, because `null` is skipped | `4` | an error |
| Is `null` equal to `null`? | `null`, so not true | `true` | `true` |

Where such operations are allowed, a missing value goes further without being noticed: in SQL, the average of 1, `null` and 3 is `2`, as if there were only two numbers. Here the program does not start until you say what to do when there is no value.

The same is true for a variable that may be `null`, like `int? k`: `k + 5` is an error until you check it.

Only these work with `null`, and none of them calculates with it:

- comparing with `==` and `!=`: `if (k != null) { print(k + 5); }`
- replacing it with another value: `(k ?? 0) + 5`
- showing it: `print(k)`, and `concat("k = ", k)`, which writes the word `null`
- keeping it in a variable or in a list, and looking for it there: `null in [1, null]`

## Classes

```moi
open class Student {
    string name;
    int mark;

    function hasPassed(): bool {
        return mark >= 5;
    }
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
    var students = [Student("Ana", 10), Student("Dan", 4)];
    students[1].mark += 2;
    sortBy(students, "mark");
    print(students[0], students[0].hasPassed());

    var account = Account(100);
    account.deposit(50);
    print(account.getBalance(), account);
}
```

```
Student(name: "Dan", mark: 6) true
150 Account(...)
```

- In an `open class`, everyone can use the fields. In a `final class`, only its functions can. [Which one to choose](#open-class-or-final-class).
- An object is created with a value for each field, in order, without `new`.
- Inside a class, its fields and functions are used directly by name, without `this`.
- Classes do not inherit from each other.
- `sortBy(students, "mark")` sorts a list of objects by a field, from the smallest. Objects with the same mark keep their order.
- `equals(a, b)` compares two objects, and `copyOf(a)` makes a copy, together with the lists inside. The objects inside stay shared.

### open class or final class?

The word `class` alone is an error: you always say which kind you want, `open class` or `final class`.

| | `open class` | `final class` |
|---|---|---|
| Similar to | a `struct` in C++ | a `class` with private fields and public functions, as usual in C++, Java or C# |
| Who can use the fields | everyone: `ana.mark = 9;` | only the functions of the class: outside, `account.balance` is an error |
| Use it for | data that belongs together, like a name and a mark, or the two ends of an edge | data that must follow a rule, like a balance that changes only by `deposit` |
| `print` shows | the fields: `Student(name: "Ana", mark: 10)` | only the name: `Account(...)` |

To choose, ask one question: **can an object have wrong values?**

| Object | Wrong values? | Write |
|---|---|---|
| a point with `x` and `y` | no, any numbers are good | `open class` |
| an account | yes, a negative balance | `final class` with `check()` |
| a fraction | yes, the denominator 0 | `final class` with `check()` |
| an interval | yes, an end before the start | `final class` with `check()` |

If you choose `final class` but cannot say what the rule is, you probably need an `open class`.

Two things are different from other languages:

- **Objects are shared, also those of an `open class`.** In C++, `Student b = a;` copies a `struct`, so changing `b` does not change `a`. Here, as in Java, `var b = a;` gives a second name to the same object, and `copyOf(a)` makes a copy.
- **`open` and `final` say only who can use the fields.** They have nothing to do with inheritance, as in Kotlin or Java, because here classes do not inherit from each other.

### Constructors

Every class has exactly one constructor, and nobody has to write it. It has the name of the class, and takes a value for each field, in order. In Java, the same thing needs several lines like `this.name = name;`.

A field can also get a value in the class. Then it can be missing when an object is created:

```moi
open class Student {
    string name;
    int mark = 1;
    string[] friends = [];
}

function studentFrom(string line): Student {
    var parts = split(line, " ");
    return Student(parts[0], parseInt(parts[1]) ?? 1);
}

function main(): void {
    print(Student("Dan"));
    print(Student("Ana", 10));
    print(Student("Mia", 9, ["Ana"]));
    print(studentFrom("Tom 7"));
}
```

```
Student(name: "Dan", mark: 1, friends: [])
Student(name: "Ana", mark: 10, friends: [])
Student(name: "Mia", mark: 9, friends: ["Ana"])
Student(name: "Tom", mark: 7, friends: [])
```

- The fields without a value come first, and those with a value after them.
- The value is calculated again for each object, so every student has another list of friends.
- To create an object from something else, like a line of text, write a usual function, as `studentFrom`. Its name says what it does, which several constructors with the same name could not.

### check and toString

Two functions of a class are called by the language itself. Both are **optional**:

```moi
final class Account {
    int balance;

    // Runs after each object is created
    function check(): void {
        assert(balance >= 0, "the balance cannot be negative");
    }

    function withdraw(int amount): void {
        balance -= amount;
        check();
    }

    // What print shows
    function toString(): string {
        return concat("an account with ", balance);
    }
}

function main(): void {
    var account = Account(100);
    account.withdraw(30);
    print(account);
}
```

```
an account with 70
```

- `check(): void` is where the rule of the class is written. It runs by itself when an object is created, so `Account(-5)` is an error: `the balance cannot be negative`. After other changes, call it yourself, as `withdraw` does.
- `toString(): string` gives the text for `print` and `concat`. Without it, an `open class` shows its fields, and a `final class` only its name.
- In an `open class`, `check()` protects less, because everyone can change the fields after the object is created.

What you may know from other languages:

| | Here |
|---|---|
| Constructor | [already made](#constructors): `Student("Ana", 10)`, with a value for each field. `check()` can refuse them |
| Getters and setters | usual functions, like `getBalance()`. An `open class` does not need them |
| `equals` | already made: `equals(a, b)` compares the fields, and `ana in students` uses it too |
| `hashCode` | not needed: sets and maps keep their values in order. Objects cannot be keys |
| Destructor | not needed: the memory of an object is freed by itself, as in Java and C# |

### Functions that cannot be in a class

Three functions must stay outside classes, both `open class` and `final class`:

| Function | Why |
|---|---|
| `main()` | it starts the program, and nobody should have to write a class for that |
| `help(name)` | it explains a function to the person who writes the program, so it is not part of what an object does |
| `readDocs()` | it opens the documentation for the same person |

They can be neither declared nor called there. All the other functions can be in a class or outside.

## Exact mathematics

```moi
function main(): void {
    print(div(1, 2) + div(1, 3), sqrt(8), sin(div(pi, 6)));
    print(double(sqrt(2)));

    symbol x;
    print(solve(x ** 2 + 1, 0, x, R), solve(x ** 2 + 1, 0, x, C));
    print(diff(x ** 3, x), integral(x ** 2, x));
    print(limit(sin(x) * x ** -1, x, 0));
}
```

```
5/6 2 * sqrt(2) 1/2
1.4142135623730951
[] [-i, i]
3 * x ** 2 x ** 3 / 3
1
```

- Results stay exact until you ask for a `double`.
- `pi`, `e`, `infinity` and the imaginary unit `i` are known. A variable can use these names, and then they mean the variable. The `e` from `1e3` [is something else](#the-two-meanings-of-e).
- When a result is true only sometimes, the condition is part of it: `ln(x * y), for x > 0, y > 0`.
- An equation is solved on a set that you always write: `N`, `Z`, `Q`, `R` or `C`.
- After `showSteps();`, limits, equations, derivatives and integrals explain how they get there: [mathematics, step by step](steps.md).
- A symbol is declared without a value. `symbol y(t);` is an unknown function, for differential equations and recurrences.

The set matters, because the same equation can have other solutions on each of them:

```moi
function main(): void {
    symbol x;
    var f = expand((x - 1) * (x + 2) * (2 * x - 1) * (x ** 2 - 2) * (x ** 2 + 1));
    print("N:", solve(f, 0, x, N));
    print("Z:", solve(f, 0, x, Z));
    print("Q:", solve(f, 0, x, Q));
    print("R:", solve(f, 0, x, R));
    print("C:", solve(f, 0, x, C));
}
```

```
N: [1]
Z: [-2, 1]
Q: [-2, 1/2, 1]
R: [-2, -sqrt(2), 1/2, 1, sqrt(2)]
C: [-2, -sqrt(2), -i, i, 1/2, 1, sqrt(2)]
```

Each larger set brings new solutions: the negative one, the fraction, the square roots, and then those with `i`. The degree is 7, so there are 7 solutions on `C`.

Equations of degree 3 are solved exactly too, even without rational solutions:

```moi
function main(): void {
    symbol x;
    print(solve(x ** 3 - 6 * x - 6, 0, x, R));
    print(solve(x ** 3 - 3 * x + 1, 0, x, R));
    print([double(s) for (s in solve(x ** 3 - 3 * x + 1, 0, x, R))]);
}
```

```
[2 ** (2/3) + 2 ** (1/3)]
[-2 * cos(pi / 9), 2 * sin(pi / 18), 2 * cos(2 * pi / 9)]
[-1.8793852415718169, 0.3472963553338607, 1.532088886237956]
```

With one real solution, it comes from Cardano's formula, with cube roots. With three, that formula would need complex numbers although the solutions are real, so they are written with the angle found by Viete. After `showSteps();` you see which case it is. For larger degrees, only some equations have an exact answer: write a number as a double, like `1.0`, for approximate solutions.

### The two meanings of e

The letter `e` can mean two things, which have nothing to do with each other:

| You write | It means | Value |
|---|---|---|
| `e` | Euler's number, the base of `ln` | about 2.718 |
| `1e3` | 1 times 10 to the power 3, a short way to write a large or a small number | 1000 |

In `1e3`, the `e` comes from *exponent*. Almost all languages write it like this, and calculators show it too:

```moi
function main(): void {
    print(1e3, 2.5e-3);
    print(e ** 3, double(e ** 3));
    print(1e3 == 10 ** 3, 1e3 == e ** 3);
}
```

```
1000.0 0.0025
e ** 3 20.085536923187668
true false
```

- It is easy to see which one it is: right after a digit, without a space, and followed by another number, it is the exponent. Everywhere else it is Euler's number.
- Two times Euler's number is `2 * e`. `2e` is an error, because after the `e` the exponent is missing.
- `1e3` is a `double`, so it is printed as `1000.0`. For an exact 1000, write `1000` or `10 ** 3`.

## Statistics

*Since 0.7.0*

```moi
function main(): void {
    int[] marks = [7, 9, 10, 4, 10];
    print(mean(marks), median(marks), modes(marks));
    print(frequencies(marks));
    print(variance(marks), standardDeviation(marks));

    // Hours of study, and the marks after them
    symbol x;
    int[] hours = [1, 2, 3, 4];
    int[] results = [4, 6, 7, 9];
    var line = linearRegression(hours, results, x);
    print(line, substitute(line, x, 5));
}
```

```
8 9 [10]
{4: 1, 7: 1, 9: 1, 10: 2}
5.2 sqrt(130) / 5
8 * x / 5 + 5/2 21/2
```

- **Results are exact** for integers and fractions. For doubles, they are doubles, and `double(standardDeviation(marks))` changes an exact one.
- `modes` gives a list, because more values can appear equally often.
- An empty list is an error, because it has no mean.
- After `showSteps()`, most of these functions explain what they calculate.

### Quartiles

Three quartiles divide the sorted numbers into four parts, and the one in the middle is the median. For the other two there are several definitions, so programs can give different answers for the same numbers. Here `quartiles` and `quantile` do what NumPy, R and `QUARTILE.INC` from Excel do by default:

```moi
function main(): void {
    showSteps();
    print(quartiles([1, 2, 3, 4, 5, 6]));
    hideSteps();
    print(quantile([1, 2, 3, 4, 5, 6], 0.9));
}
```

```
  quartiles: in order: [1, 2, 3, 4, 5, 6]
  quartiles: 0.25 of the way from position 0 to 5 is 1.25, between 2 and 3: 2 + 0.25 * (3 - 2) = 2.25
  quartiles: 0.5 of the way from position 0 to 5 is 2.5, between 3 and 4: 3 + 0.5 * (4 - 3) = 3.5
  quartiles: 0.75 of the way from position 0 to 5 is 3.75, between 4 and 5: 4 + 0.75 * (5 - 4) = 4.75
[2.25, 3.5, 4.75]
5.5
```

- The first quartile is at a quarter of the way from the first number to the last one. If this falls between two numbers, the result is between them too.
- `quantile` takes any part from 0 to 1, so `0.9` is the 90th percentile.
- Another method, easier by hand, takes the medians of the two halves. For the numbers from above it gives 2 and 5.
- For the distance between the quartiles, write `q[2] - q[0]`, where `var q = quartiles(v);`.

### Divided by n or by n - 1?

The variance is the mean of the squares of the differences from the mean. For the marks from above, the squares are 1, 1, 4, 16 and 4, so it is 26 / 5 = 5.2. But languages do not agree:

| | Divides by | For the marks from above |
|---|---|---|
| `variance` here, `var` in NumPy | `n` | `5.2` |
| `sampleVariance` here, `var` in R | `n - 1` | `6.5` |

- **Use `variance` when you have all the data,** like the marks of the whole class. It is the definition from school, and it also works for a single number.
- **Use `sampleVariance` when you have only a part of the data,** like 5 pupils from a large school, and want to estimate the variance of all of it. The mean of the sample is closer to its own numbers than the real mean, so dividing by `n` would give too little.

`standardDeviation` and `sampleStandardDeviation` are the square roots of the two.

## Probability

*Since 0.7.0*

A `distribution` is a random variable: something whose result is not known, like a die, but where each result has a known chance. You describe it once, and then ask what you want about it. There are [eight kinds](#the-kinds-of-distributions).

```moi
function main(): void {
    // A test with 10 questions and 4 answers for each, where somebody only guesses
    distribution test = binomialDistribution(10, percent(25));
    var chance = probability(test, 5, 10);
    print(chance, decimals(100 * chance, 1));
    print(mean(test));

    // Two dice
    var die = uniformDistribution(1, 6);
    print(probability(die + die, 7));
}
```

```
40961/524288 7.8
2.5
1/6
```

### The kinds of distributions

| Distribution | What it counts |
|---|---|
| `uniformDistribution(1, 6)` | integers that are equally likely, like for a die |
| `binomialDistribution(10, p)` | how many of 10 trials succeed, where each has the chance `p` |
| `geometricDistribution(p)` | which trial is the first that succeeds |
| `hypergeometricDistribution(49, 6, 6)` | how many good items are among 6 drawn from 49, where 6 are good and none is put back |
| `distribution([0, 10], [percent(90), percent(10)])` | any table with values and their probabilities |
| `poissonDistribution(2)` | how many times something happens, at random moments, if the mean is 2 |
| `normalDistribution(100, 15)` | the bell curve, with the mean 100 and the standard deviation 15 |
| `exponentialDistribution(2)` | the time until something happens, if it happens 2 times in a unit of time |

### Questions about a distribution

- `probability(d, 3)` is the chance of one value, and `probability(d, 3, 5)` the chance of a value from 3 to 5, with both ends. They can also be `infinity` and `-infinity`.
- `mean`, `variance` and `standardDeviation` are the same functions as for [lists](#statistics). For a die they give what they give for the list `[1, 2, 3, 4, 5, 6]`, because `variance` divides by `n`.
- **`die + die` means two different dice**, which do not depend on each other. It is not the same die counted twice. Two Poisson distributions, or two normal ones, can also be added.
- **Results are exact,** like `4 / (3 * e ** 2)` for a Poisson distribution. Only the probabilities of a normal one are doubles, because they cannot be written with powers and roots. A chance written as a `double` is taken as it looks, so `0.25` is 1/4.
- **For a normal or an exponential distribution, ask for an interval.** One value alone, like a height of exactly 170 cm with infinitely many zeros after it, has the probability 0.
- `probability` gives an `expr`. To compare it with `<`, write `rational(probability(d, 3))`.

```moi
function main(): void {
    var calls = poissonDistribution(2);
    print(probability(calls, 3), decimals(100 * probability(calls, 1, infinity), 1));

    // How many people are at most one or two standard deviations away from the mean
    var points = normalDistribution(100, 15);
    print(decimals(100 * probability(points, 85, 115), 1), decimals(100 * probability(points, 70, 130), 1));
}
```

```
4 / (3 * e ** 2) 86.5
68.3 95.4
```

### An experiment

`randomFrom` gives a random value, so an experiment can be compared with the theory:

```moi
function main(): void {
    randomSeed(5);
    var dice = uniformDistribution(1, 6) + uniformDistribution(1, 6);
    rational[] throws = [randomFrom(dice) for (i in range(0, 10000))];
    print("theory:", decimals(mean(dice), 2), decimals(variance(dice), 2));
    print("experiment:", decimals(mean(throws), 2), decimals(variance(throws), 2));
}
```

```
theory: 7.00 5.83
experiment: 6.99 5.82
```

### A test that is almost always right

An illness has 1% of the people. A test finds 99% of those who are ill, but it is also positive for 5% of the healthy ones. If the test is positive, what is the chance to be ill?

```moi
function main(): void {
    showSteps();
    print(bayes([percent(1), percent(99)], [percent(99), percent(5)]));
}
```

```
  bayes: the chance of each cause together with what was observed: [0.0099, 0.0495]
  bayes: their sum, the chance of what was observed, is 0.0594
  bayes: each of them divided by the sum: [1/6, 5/6]
[1/6, 5/6]
```

Only 1 in 6. There are 99 times more healthy people, so even a few mistakes among them are more than all the ill ones. This is the rule of Bayes: the first list has the chances before the test, and the second one how likely a positive test is in each case.

## Nondeterministic algorithms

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
        var x = choose(range(1, 10));
        if (x % 3 != 0) {
            failure;
        }
        count += 1;
    }
    print(count);
}
```

```
17 23
3
```

- `choose` takes a value so that the search succeeds. `failure;` goes back to the last choice, and everything becomes as it was there. What the branch printed is not shown.
- `success;`, or the end of the block, is a solution. `search` stops at the first one, and `search all` goes through all of them.
- `else` runs when there is no solution.
- In `search all`, what each solution builds is declared inside, and what they keep together, outside.
- `choose` and `failure` also work in functions called from `search`.
- The values are tried in order, so the same program always gives the same answer.
- Data cannot be read inside `search`, because its branches start again and again.

## Reading data

```moi
function main(): void {
    int n = readInt("n = ");
    int[] v = readInts(n);
    print(sum(v));
}
```

`moisil program.moi` reads from the keyboard, and `moisil program.moi data.in` from a file. A question is shown only at the keyboard. Wrong data stops the program, with the line and the column where it is. A number is never guessed.

Only numbers are read, not calculations. If you write `7 * 3` when the program needs an integer, it stops with an error, because reading only the `7` would be a guess (until 0.5.1, only the `7` was read). To type calculations, read the line as a text and use `evaluate`:

```moi
function main(): void {
    int n = int(evaluate(readLine("n = ")));
    showFactors(n);
}
```

For `2 ** 64 + 1`, it prints `18446744073709551617 = 274177 * 67280421310721`. `evaluate` can also give a fraction, and `int` cuts its decimals.

There are also `readRational`, `readDouble`, `readWord` and `readLine`, and `hasInput()` tells if anything is left.

For interactive programs, `readKey()` waits for a key without Enter, and `clearScreen()` clears the terminal. [calendar.moi](../TurboMoisil/Examples/calendar.moi) shows how to make a calendar with them.

### Files

*Since 0.6.0*

A program can also open files by itself. Here `bac.txt` has a number `n`, and then `n` integers:

```moi
function main(): void {
    readFrom("bac.txt");
    int n = readInt();
    int[] v = readInts(n);
    printTo("bac.out", "The sum is", sum(v));
}
```

| Function | What it does | In Java |
|---|---|---|
| `readFrom("bac.txt");` | from here on, `readInt`, `readWord`, `hasInput` and the others read from this file | `new Scanner(new File("bac.txt"))` |
| `readFrom();` | they read from the keyboard again | `new Scanner(System.in)` |
| `readLines("poem.txt")` | gives all the lines, as a `string[]` | `Files.readAllLines(...)` |
| `printTo("bac.out", a, b);` | like `print(a, b);`, but in this file | `PrintWriter.println(...)` |
| `fileExists("score.txt")` | tells if there is such a file | `Files.exists(...)` |

- **Nothing has to be closed.** Files are closed when the program ends, also after an error. In Java, this needs `AutoCloseable` and a `try` with parentheses.
- **`printTo` creates the file** if it does not exist. Each time the program runs, the first `printTo` starts the file again, and the next ones add lines. So when the input changes, run the program again, and the output is the right one for it.
- **Only in the folder of the program**, or in folders inside it, like `"data/bac.txt"`. This way, a program from somebody else cannot look at your documents, or change them.
- `printTo` writes only data: the name ends in `.txt`, `.out`, `.in`, `.ok`, `.dat`, `.csv`, `.tsv`, `.log` or `.md`. It cannot write over a program.
- A mistake stops the program and tells what is wrong: `There is no file bac.txt in the folder ... Did you mean bac.txt.txt?` There is no `try` and `catch`. When it is normal that a file is missing, ask first:

```moi
function main(): void {
    int best = 0;
    if (fileExists("score.txt")) {
        readFrom("score.txt");
        best = readInt();
        readFrom();
    }
    print("The best score is", best);
}
```

## Help and errors

```moi
function main(): void {
    help(gcd);
    showSteps();
    print(gcd(48, 18));
}
```

```
gcd(int a, int b): int
The greatest common divisor of two integers, by Euclid's algorithm.
Example:
    print(gcd(48, 18));
Result:
    6
  gcd: 48 % 18 = 12
  gcd: 18 % 12 = 6
  gcd: 12 % 6 = 0
6
```

- `help(gcd)` tells what a function does. It always needs the name of a function, without quotes, and also works for the functions and classes of your program.
- `readDocs()` opens this documentation in the browser. It takes no arguments and needs an Internet connection.
- `showSteps()` makes the built-in algorithms print what they do, and `hideSteps()` stops it. [Where to write them](#where-to-write-showsteps-and-hidesteps).
- Types, names and missing values are checked before the program starts, and all the mistakes are shown together. After a mistake in the syntax, like a missing `;`, the rest cannot be understood, so only that one is shown.
- An error has the line and the column where it is, and shows that line. If it appears while the program runs, it also tells how the program got there:

```
Line 2, column 14: Index 5 does not exist: there are 2 elements, numbered from 0
  2 |     return v[i];
    |              ^
  called from main, line 5
```

- In VS Code, there are also warnings, which do not stop the program: `count is never used`, and `The program never gets here`, for example after `return`.
- `Unknown function quikSort. Did you mean quickSort?` is how a wrong name is explained.
- Names that you know from other languages are explained too: `Unknown function strpos. In Turbo Moisil, use indexOf`.

### Where to write showSteps and hideSteps

`showSteps();` comes **before** the algorithm that you want to follow, and `hideSteps();` **after** it:

```moi
function main(): void {
    print(gcd(10, 4));

    showSteps();
    print(gcd(48, 18));
    hideSteps();

    print(gcd(9, 6));
}
```

```
2
  gcd: 48 % 18 = 12
  gcd: 18 % 12 = 6
  gcd: 12 % 6 = 0
6
3
```

- They are statements, so they are written inside a function, usually in `main`. Outside functions they are an error. Unlike `help` and `readDocs`, they can also be in a function of a class.
- They work from that moment on, in the whole program, also in the functions called later, and not only in the block where they are written.
- `hideSteps()` is optional: without it, the steps are shown until the end of the program.
- After the algorithm, `showSteps()` is too late: what has already run is not shown.
- Only the built-in algorithms show their steps. For a function of yours, use `print`.

### How long does it take?

*Since 0.6.0*

`timeInSeconds()` does exactly what `System.currentTimeMillis()` does in Java, but the result is directly in seconds. Read it before and after, and subtract:

```moi
function main(): void {
    int[] v = [random(1, 1000000) for (i in range(0, 4000))];
    int[] w = copyOf(v);

    var start = timeInSeconds();
    bubbleSort(v);
    print("bubbleSort:", timeInSeconds() - start);

    start = timeInSeconds();
    quickSort(w);
    print("quickSort:", timeInSeconds() - start);
}
```

On one computer, it printed `0.226304` for `bubbleSort` and `0.003166` for `quickSort`. With 8000 elements, instead of 4000, the first one becomes much slower, and the second one almost does not change.

- Both count from January 1, 1970, so a single value says little, and only the difference matters:

  | Java | Turbo Moisil |
  |---|---|
  | `long start = System.currentTimeMillis();` | `var start = timeInSeconds();` |
  | `(System.currentTimeMillis() - start) / 1000.0` | `timeInSeconds() - start` |

- The result is an exact number with at most 6 decimals, so nothing has to be divided or rounded.
- The time is **approximate**: it is different each time, because the computer also does other things. The first algorithm of a program is often a little slower.
- Measure without `showSteps()`. Printing the steps can take much longer than the algorithm.
- Copy the list before, as above. A list that is already sorted is not a fair race.

To compare more sizes, put the results in a list of rows and print them with `printTable`:

```moi
function main(): void {
    rational[][] rows = [];
    for (n in [1000, 2000, 4000, 8000]) {
        int[] v = [random(1, 1000000) for (i in range(0, n))];
        int[] w = copyOf(v);

        var start = timeInSeconds();
        bubbleSort(v);
        var bubble = timeInSeconds() - start;

        start = timeInSeconds();
        quickSort(w);
        append(rows, [n, bubble, timeInSeconds() - start]);
    }
    printTable(["elements", "bubbleSort", "quickSort"], rows);
}
```

On one computer:

```text
elements | bubbleSort | quickSort
---------+------------+----------
    1000 |   0.032843 |  0.001068
    2000 |   0.094229 |  0.001674
    4000 |   0.212713 |  0.002636
    8000 |   0.411221 |  0.001916
```

`printTable` makes each column as wide as it needs, and adds zeros where some numbers have fewer decimals: `0.23852` becomes `0.238520` under `0.094229`. All the values are of the same kind, as in any list of lists. To put texts and numbers together, make texts of the numbers: `["Ana", concat(10)]`.
