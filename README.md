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
sin(x) - x * cos(x)
5/6
[0, 3, 1, null]
```

Node 3 cannot be reached, so its distance is `null`.

- **Algorithms are part of the language.** More than 200 functions, from `quickSort` and `kmp` to `maxFlow` and `convexHull`.
- **You do not have to use them**, but writing them again is not recommended, except for learning: they are tested and fast. See [your own algorithms](docs/README.md#your-own-algorithms).
- **Results are exact.** `div(1, 3)` stays `1/3` and `sqrt(2)` stays `sqrt(2)`. You get approximate numbers only when you ask for them.
- **Algorithms explain themselves.** After `showSteps()`, they print what they do, like on a blackboard.

## Why is it a language and not a library?

A library can add functions to a language, but it cannot change how the language works. Functions like `gcd` and `dijkstra` could come from a library. These things could not:

- **Exact numbers.** In Python, `x + 1/3` with the library [SymPy](https://www.sympy.org) gives `x + 0.333333333333333`, because Python calculates `1/3` before SymPy sees it. Here, `x + div(1, 3)` is `x + 1/3`.
- **New statements.** In a [`search`](docs/README.md#nondeterministic-algorithms), `failure;` goes back to the last choice, and the variables become as they were there. In most languages, a library cannot add such a statement.
- **What is forbidden.** `"5" + 1` and [operations with `null`](docs/README.md#operations-with-null-are-forbidden) are errors before the program starts. A library cannot take away something that its language allows.
- **Nothing else to learn first.** There is one program to install, without packages, imports or another language to know.

`moisil` is written in C#, but C# never sees your program: Turbo Moisil has its own grammar, types and checks. In the same way, the usual interpreter of Python is written in C, and Python is not a library for C.

A library also has advantages: it works together with everything else in its language, and Turbo Moisil cannot use the libraries of Python or Java. For a website or a large application, a general language is the better choice.

## Documentation

- **[The guide](docs/README.md)** explains the whole language, with examples. `readDocs();` opens it from a program.
- **[All the functions](docs/functions.md)**, each with an example. `help(gcd);` shows the same for one of them.
- **[All the words of the language](docs/keywords.md)**, like `for` and `switch`.
- **[Mathematics, step by step](docs/steps.md)**: how limits, equations and integrals are explained.
- **[Logic for computer science](docs/logic.md)**: formulas, truth tables, normal forms, and proofs by resolution and natural deduction.
- **[`lukamoi`](docs/lukamoi.md)**: `true`, `false` and `possible`, the logic of Łukasiewicz and Moisil.
- **[Turbo Moisil and other languages](docs/comparisons.md)**: Alk, JavaScript and PHP.
- **[A short history of programming languages](docs/history.md)**, with their creators, and what we have in common.
- **[Examples](TurboMoisil/Examples)**: longer programs.

## Installing

We recommend [VS Code](https://code.visualstudio.com), but Turbo Moisil also works without it. Copy one line into a terminal:

**Windows,** in PowerShell:

```
irm https://raw.githubusercontent.com/lucadani7/TurboMoisil/main/get.ps1 | iex
```

**Mac and Linux,** in a terminal:

```
curl -fsSL https://raw.githubusercontent.com/lucadani7/TurboMoisil/main/get.sh | sh
```

It installs the program `moisil`, and also the extension for VS Code, if you have it. You do not need .NET or anything else.

To see that it works, create a file named `hello.moi` and write this in it:

```
function main(): void {
    print("Hello world!");
}
```

- **With VS Code,** there is nothing more to do: press **F5**. You also get colors, errors while you type, and what each function does.
- **Without VS Code,** use any text editor, open a new terminal in the folder of the file (on Linux, log in again first), and write `moisil hello.moi`. It is the same language, with the same results.

If you install VS Code later, open **Extensions** in it and search for **Turbo Moisil**.

Installing by hand and building from the source code are on [another page](docs/installing.md).

## Updating

Use the same line as for installing. It replaces the old version with the latest one.

**Windows,** in PowerShell:

```
irm https://raw.githubusercontent.com/lucadani7/TurboMoisil/main/get.ps1 | iex
```

**Mac and Linux,** in a terminal:

```
curl -fsSL https://raw.githubusercontent.com/lucadani7/TurboMoisil/main/get.sh | sh
```

`moisil --version` tells which version you have. VS Code tells you when there is a new one, and without it, you can see it on the page of the [releases](https://github.com/lucadani7/TurboMoisil/releases).

## Uninstalling

**Windows,** in PowerShell:

```
irm https://raw.githubusercontent.com/lucadani7/TurboMoisil/main/uninstall.ps1 | iex
```

**Mac and Linux,** in a terminal:

```
curl -fsSL https://raw.githubusercontent.com/lucadani7/TurboMoisil/main/uninstall.sh | sh
```

This removes the program, the extension, and the folder from `PATH`. Your own programs are not deleted.

## The language in five minutes

The first program needs no class. This is all of it:

```moi
function main(): void {
    print("Hello world!");
}
```

```
Hello world!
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

- **`main` is mandatory.** You have to write `function main(): void { ... }` yourself, in every program, because nothing adds it for you.
- **Three functions stay outside classes of any kind: `main()`, `help()` and `readDocs()`.**
- Braces and semicolons are mandatory. Types are written, or deduced with `var`, and checked before the program starts.
- There is no `/`, because it means different things in different languages. The functions `div(7, 2)` and `intdiv(7, 2)` give `3.5` and `3`. [They are not operators, as in Pascal](docs/README.md#div-and-intdiv-are-functions).
- A text and a number cannot be added: [`"5" + 1` is an error](docs/README.md#why-is-5--1-an-error). Operations with `null` [are forbidden](docs/README.md#operations-with-null-are-forbidden) too.
- There are [two kinds of `for`](docs/README.md#two-kinds-of-for): the classic one, which counts, and `for (x in v)`, which gives each value.
- Classes are optional. In an [`open class`](docs/README.md#open-class-or-final-class) everyone can use the fields, like in a `struct` from C++. In a `final class`, only its functions can.
- An `int` can be as large as you need.

## More than algorithms

```moi
function main(): void {
    // Exact mathematics, on the set that you choose
    symbol x;
    print(solve(x ** 2 + 1, 0, x, R), solve(x ** 2 + 1, 0, x, C));
    print(limit(sin(x) * x ** -1, x, 0), integral(x * exp(-x), x, 0, infinity));

    // An algorithm that explains itself
    showSteps();
    print(gcd(48, 18));
    hideSteps();

    // Choices that lead to a solution, if there is one
    search {
        var a = choose(range(2, 50));
        var b = choose(range(a, 50));
        if (a * b != 391) {
            failure;
        }
        print("391 =", a, "*", b);
    }

    // Dates in nine calendars, for any year
    print(inCalendar(date(2026, 12, 27), "hebrew"));
}
```

```
[] [-i, i]
1 1
  gcd: 48 % 18 = 12
  gcd: 18 % 12 = 6
  gcd: 12 % 6 = 0
6
391 = 17 * 23
17 Tevet 5787
```

More about [exact mathematics](docs/README.md#exact-mathematics), [showing the steps](docs/README.md#where-to-write-showsteps-and-hidesteps), [nondeterministic algorithms](docs/README.md#nondeterministic-algorithms) and [dates](docs/README.md#dates).

The functions, by domain: [Printing, help and checks](docs/functions.md#printing-help-and-checks), [Reading data](docs/functions.md#reading-data), [Files](docs/functions.md#files), [Numbers](docs/functions.md#numbers), [Statistics](docs/functions.md#statistics), [Probability](docs/functions.md#probability), [Logic](docs/functions.md#logic), [Exact functions](docs/functions.md#exact-functions), [Number theory](docs/functions.md#number-theory), [Numeral systems](docs/functions.md#numeral-systems), [Random numbers](docs/functions.md#random-numbers), [Lists](docs/functions.md#lists), [Sorting and searching](docs/functions.md#sorting-and-searching), [Texts](docs/functions.md#texts), [Stacks, queues, sets and maps](docs/functions.md#stacks-queues-sets-and-maps), [Bitsets](docs/functions.md#bitsets), [Trees](docs/functions.md#trees), [Graphs](docs/functions.md#graphs), [Shortest paths, trees of smallest cost and flows](docs/functions.md#shortest-paths-trees-of-smallest-cost-and-flows), [Dynamic programming, choices and puzzles](docs/functions.md#dynamic-programming-choices-and-puzzles), [Combinatorics](docs/functions.md#combinatorics), [Dates](docs/functions.md#dates), [Geometry](docs/functions.md#geometry), [Algebra](docs/functions.md#algebra), [Matrices](docs/functions.md#matrices), [Limits, derivatives and integrals](docs/functions.md#limits-derivatives-and-integrals), [Transforms](docs/functions.md#transforms), [Differential equations and recurrences](docs/functions.md#differential-equations-and-recurrences), [Special functions](docs/functions.md#special-functions).

## Limits

- Some equations, integrals and limits have no answer that can be written simply, and others are not covered yet. Then you get a message, not a guess.
- `geneticSearch` gives the best integers it found, which may not be the best possible.
- `search` tries the choices one by one, so its time can grow exponentially with their number.
- Programs are interpreted, so a long loop is slower than in a compiled language. Prefer the built-in algorithms.
- The programs do not have a certificate that Windows and macOS recognize. With the installer there should be no question about it, but if you download them with a browser, you may see a [warning at the first start](docs/installing.md#by-hand).

## Contributing

Contributions are welcome. You need the .NET 11 SDK or newer, and any editor that you like: Rider, Visual Studio, VS Code or only a terminal. [CONTRIBUTING.md](CONTRIBUTING.md) tells where things are and how to add a function.

## References

- Laslo E. Eugen, Ionescu Vlad-Sebastian. *Algoritmică* (in Romanian). The authors are from the University of Oradea. The classic algorithms were chosen from this book and written again in C#. The work with texts, symbolic mathematics and transforms was added.
- A.-I. Lungu, V. Teodorescu, A. Zaborilă, O. Andrei, D. Lucanu. *Alk: A Formal-Methods-based Educational Platform for Enhancing Algorithmic Thinking*. Scientific Annals of Computer Science, 2024. [doi:10.47743/SACS.2024.1.39](https://doi.org/10.47743/SACS.2024.1.39)
- A. Arusoaie, Șt. Ciobâcă, R. Condurache. *[Logică pentru informatică](https://logicincs.github.io/)* (lecture notes, [in Romanian](https://logicincs.github.io/note_curs_lp.pdf) and [in English](https://logicincs.github.io/notes_pl.pdf)). Alexandru Ioan Cuza University of Iași, 2026-2027. The page about [logic](docs/logic.md) follows them.

## License

[Apache License 2.0](LICENSE). Copyright 2026 Luca Daniel Ionescu.
