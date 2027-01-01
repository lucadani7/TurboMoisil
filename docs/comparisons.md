# Turbo Moisil and other languages

- [Alk](#turbo-moisil-and-alk), another language for learning algorithms
- [JavaScript](#turbo-moisil-and-javascript) and [PHP](#turbo-moisil-and-php), whose rules are often surprising
- [C++ and Java](#turbo-moisil-c-and-java-bool-and-bitset): why there is no `bool[]` here, and which one is faster
- [C++](#turbo-moisil-and-c-macros-inline-and-constexpr): why there are no macros, no `inline` and no `constexpr`
- [The function `main`](#the-function-main-in-other-languages) in other languages, and why ours is `void`
- In the guide: [Pascal](README.md#div-and-intdiv-are-functions), [SQL](README.md#operations-with-null-are-forbidden), [C++ and Java](README.md#open-class-or-final-class)

The results from JavaScript and PHP were checked by running them.

## Turbo Moisil and Alk

[Alk](https://github.com/alk-language/java-semantics) is an educational platform for learning algorithms and algorithmic thinking. It and Turbo Moisil share an audience, but answer different questions: Alk helps you **write and analyze your own algorithm**, while Turbo Moisil gives you **ready-made algorithms and exact mathematics** to build on. Turbo Moisil is an independent project. It does not use code from Alk.

| | Alk | Turbo Moisil |
|---|---|---|
| Classic algorithms | you describe them, close to pseudocode | built in, and you can also write your own |
| Types | not declared | declared or deduced, and checked before running |
| Comments | `//`, and `/* ... */` on many lines | `//`, and [`<summary>`](README.md#comment-or-summary), which explains a function and appears in `help` |
| Division | the operator `/`, and `3 / 2` is `1` | no `/`: `div(7, 2)` is exactly `3.5`, and `intdiv(7, 2)` is `3` |
| Data | arrays, lists, sets, maps, structures | lists, sets, maps, stacks, queues, graphs, trees, matrices, and also `open class` and `final class` |
| Lists of `bool` | yes, like any other list: `[false, true]` | no `bool[]`: a `bitset` does its work, with one bit for each value. [Why?](#turbo-moisil-c-and-java-bool-and-bitset) |
| Dates | not in the manual | `date`, for any year and in 9 calendars, and `calendar()`, which opens a calendar in the terminal |
| Random algorithms | yes: `uniform` and others | yes: `random`, `shuffle`, and `randomSeed` to repeat the same numbers |
| Nondeterministic algorithms | yes: `choose`, `success`, `failure`, and an exhaustive mode | yes: `choose`, `success`, `failure` inside `search` or `search all` |
| Correctness | preconditions, postconditions, loop invariants, assertions, symbolic execution | only `assert`, which proves nothing. After a run, you may also see [results for other values](README.md#for-other-values) |
| Input data | from a file or the command line | from the keyboard or a file |
| Symbolic mathematics | not its goal: symbolic execution follows the paths of an algorithm | equations, limits, derivatives, integrals, transforms, matrices |
| Logic for computer science | not in the manual | [truth tables, normal forms, resolution](logic.md), and natural deduction, checked line by line |
| Explaining an algorithm | debugger mode, which follows your own algorithm | `showSteps()` prints the steps of the built-in algorithms, and [in mathematics](steps.md) also why they are allowed |
| Made with | Java and ANTLR | C#, with a hand-written parser |
| VS Code extension | yes | yes |

### What does it mean to prove an algorithm?

The row about correctness has words that not everybody knows, so here they are with an example: a function that returns the larger of two numbers.

- **Running** it for 3 and 5 shows that it is right for 3 and 5. For other numbers, you still do not know.
- **Proving** it means to be sure for all the numbers at once, without running it for each of them, which would never end.

For a proof, you first write what the algorithm needs (a *precondition*), and what it promises (a *postcondition*): here, that the result is one of the two numbers, and that none of them is larger. For a loop, you also write what stays true after each step (a *loop invariant*). *Symbolic execution* means to run the algorithm with letters, like a and b, instead of numbers.

Then somebody must check the promise. This is the work of **Z3**, a program from Microsoft Research. It gets a question like "are there any a and b for which the promise is broken?", and looks for an answer:

- If it can show that there are none, the algorithm is proved.
- If it finds some, they are an example of a mistake.
- Sometimes it cannot decide, and then you have to write more details.

Z3 is not a programming language, and it is not a part of only one of them. [Dafny](https://dafny.org), a language made for proofs, uses it, and so does Alk.

Turbo Moisil does not use Z3 and proves nothing about your algorithms. `assert` only checks the values of the current run:

```moi
function larger(int a, int b): int {
    int result = a > b ? a : b;
    assert(result >= a && result >= b, "the result must be the largest");
    return result;
}

function main(): void {
    print(larger(3, 5));
}
```

```
5
```

Here nothing went wrong for 3 and 5, and this is all we know. The only proofs here are those of [logic](logic.md), about formulas, and not about programs.

### Why is there no Z3 here?

It was not forgotten. It is a choice, because of whom this language is for:

- **Z3 does not know what you wanted.** It can only check a promise that you wrote. Somebody who learns alone often does not know that a promise is missing, so the tool would be there, and nobody would use it.
- **There would be a second language to learn.** Preconditions, postconditions and invariants have their own rules. The invariant of a loop is often harder to find than the loop itself.
- **Its answers need experience.** "I cannot decide" does not mean that the algorithm is wrong, but this is how a beginner would read it.

So we ask for nothing, and show something instead: after a run, you may see [results for other values](README.md#for-other-values). You are the one who notices that one of them is strange.

This is less than a proof. It looks at a few values, and can miss a mistake that Z3 would find. If you must be sure, for example for a program on which people depend, use Dafny or Alk.

### Which one to choose?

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
| `parseInt("12abc")` | `12` | `null`, because this text is not a number. [How to get 12](#how-to-get-12-from-12abc) |
| One divided by zero | `Infinity` | an error: `Division by zero` |
| A variable that was never declared, `total = 5` | creates a global one, outside strict mode | an error: `Unknown variable total` |
| Two parameters, but only one argument | the second is `undefined` | an error: the function needs 2 arguments |

Some things are the same in both. `0.1 + 0.2` is `0.30000000000000004`, because these are [approximate numbers](README.md#why-is-01--02--03-false), but here `div(1, 10) + div(2, 10)` is exactly `0.3`. `"10" < "9"` is `true`, because texts are compared letter by letter. And `-7 % 3` is `-1`, but here there is also `mod(-7, 3)`, which is `2`.

This is not about which language is better: a web page needs JavaScript, and an algorithm needs an exact answer.

### How to get 12 from "12abc"?

JavaScript takes the digits from the start and forgets the rest, without telling you. So a typing mistake, like `12o` instead of `120`, becomes 12. Here, `parseInt` gives `null`, and you decide what happens next.

If you do want the number from the start, say it in the program: count the digits, and read only them.

```moi
<summary>
Reads the number from the start of a text.
For "12abc" it is 12, and for "abc" it is null.
</summary>
function numberAtStart(string text): int? {
    int end = 0;
    while (end < len(text) && isDigit(text[end])) {
        end += 1;
    }
    return parseInt(substring(text, 0, end));
}

function main(): void {
    print(parseInt("12abc"), numberAtStart("12abc"));
    print(numberAtStart("abc"), numberAtStart("abc") ?? 0);
}
```

```
null 12
null 0
```

- The result is `int?`, because there may be no digit at the start. With `?? 0` you choose what to use then.
- It is for numbers without a sign: for `"-5x"` it gives `null`, and JavaScript gives `-5`.

## Turbo Moisil and PHP

PHP was also made for web pages, where everything that comes from a form is a text. This is why it turns texts into numbers by itself. PHP 8 made many of these rules stricter, and the table shows what PHP 8.3 does.

| | PHP | Turbo Moisil |
|---|---|---|
| `"5" + 1` | `6`, and texts are joined with `.` | an error: use `parseInt` or `concat` |
| `"5 apples" + 1` | `6`, with a warning | an error |
| `"1e3" == "1000"` | `true`, because both look like numbers | `false`: they are different texts. [Why?](#why-is-1e3--1000-false-here) |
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

In some places PHP is closer to Turbo Moisil than JavaScript: `7 / 2` is `3.5`, division by zero is an error, and so is a missing argument. `0.1 + 0.2 == 0.3` is `false` in all three, and [here is why](README.md#why-is-01--02--03-false).

### Why is `"1e3" == "1000"` false here?

`1e3` is a short way to write 1 times 10 to the power 3, which is 1000. This `e` is [not Euler's number](README.md#the-two-meanings-of-e). So, as **numbers**, they are equal. But with quotes they are **texts**, and two texts are equal only if they have the same characters, in the same order. `"1e3"` has three, and `"1000"` has four.

PHP looks inside the texts. If both look like numbers, it compares the numbers, even if nobody asked for this. That is useful for a form on a web page, but it also makes other texts equal:

| | PHP | Turbo Moisil |
|---|---|---|
| `"007" == "7"` | `true` | `false` |
| `"0e12" == "0e34"` | `true`, because both are 0 | `false` |

If these are codes, or parts of a password, they are not the same at all. To compare exactly the texts, PHP has another operator, `===`. Here there is only one `==`, and the types tell what it compares:

```moi
function main(): void {
    print("1e3" == "1000");
    print(1e3 == 1000);
    print(parseDouble("1e3") == parseDouble("1000"));
}
```

```
false
true
true
```

The first line compares texts, and the second one numbers. In the third one, you said that the texts must be read as numbers, so they are equal.

## Turbo Moisil, C++ and Java: bool[] and bitset

In C++ and Java you can choose between a list of `bool` and a bitset. Here there is only the `bitset`, because it does the same work, and there is one thing less to choose:

```moi
function main(): void {
    bitset seen = bitset();
    for (x in [3, 8, 3, 5]) {
        if (seen[x]) {
            print(x, "appears again");
        }
        seen[x] = true;
    }
    print(seen, cardinality(seen), seen[1000]);
}
```

```
3 appears again
{3, 5, 8} 3 false
```

| | C++ | Java | Turbo Moisil |
|---|---|---|---|
| List of `bool` | `bool v[100]` | `boolean[]` | no |
| Bitset | `bitset<100>`, whose size must be known when the program is compiled | `BitSet`, which grows | `bitset`, which grows |
| Memory for a million values | usually 1 MB for the list, and 8 times less for the bitset | the same | as for a bitset |

- **You use it like a list:** `seen[x] = true;` and `if (seen[x])`. So there is nothing to gain from a second type, only a choice to make each time.
- **You do not have to know its size.** A position that was never used is `false`, and is not an error. `bitset(100)` only reserves space.
- **It can do more:** `a & b`, `a | b` and `a ^ b` work on all the values at once, `cardinality` counts those that are `true`, and `nextSetBit` finds the next one.

**Then why is there a `bitset[]`?** Because it is something else. One `bitset` is already a whole row of `true` and `false`, so a `bitset[]` is a list of rows, which means a table. In C++ and Java, it would be `bool[][]`:

```moi
function main(): void {
    // Who knows whom, among 4 people
    bitset[] knows = [bitset(4) for (i in range(0, 4))];
    knows[0][1] = true;
    knows[0][3] = true;
    knows[2][1] = true;
    knows[2][3] = true;
    knows[2][0] = true;

    print(knows);
    print(knows[0][1], knows[1][0]);
    print("0 and 2 both know", knows[0] & knows[2]);
}
```

```
[{1, 3}, {}, {0, 1, 3}, {}]
true false
0 and 2 both know {1, 3}
```

Each row is printed with the positions that are `true`. For a single row you need only a `bitset`, without `[]`.

There is also a price. A bitset does not know how many values you meant to have, because after the last `true` everything is `false`. So it has no `len`, and you cannot write `[true, false, false]`. If the number of values matters, keep it in an `int`.

`bool` itself is not forbidden elsewhere: `stack<bool>` and `map<int, bool>` exist.

### Which one is faster?

To see it in C++ and Java, which have both, these programs find the prime numbers up to N with the sieve of Eratosthenes, first with a list and then with a bitset. They write and read one value at a time, which is the hardest case for a bitset.

| | C++, list | C++, bitset | Java, list | Java, bitset |
|---|---|---|---|---|
| N = 100 million | 440 to 480 ms | 250 to 390 ms | 430 to 500 ms | 380 to 390 ms |
| N = 1 million | 1.0 ms | 1.4 ms | 1.2 ms | 2.5 ms |
| Memory for 100 million | 100 MB | 12.5 MB | about 100 MB | about 12.5 MB |

What we learn from it:

- **For few values, the list is faster.** To change one bit, the computer must read the whole group where it is, change it, and write it back.
- **For many values, the bitset is faster.** It is 8 times smaller, so more of it fits in the fast memory of the processor.
- **The difference is small, but the memory is not.** For a million values, it is less than two thousandths of a second.

Measured with g++ 13 and Java 21, on one computer. On yours, the numbers will be others, so try it:

<details>
<summary>The program in C++</summary>

```cpp
#include <algorithm>
#include <bitset>
#include <chrono>
#include <iostream>

const int N = 100'000'000;
bool list[N + 1];
std::bitset<N + 1> bits; // N must be known here

template <class T> void sieve(T& composite) {
    for (long long i = 2; i * i <= N; i++) {
        if (composite[i]) continue;
        for (long long j = i * i; j <= N; j += i) composite[j] = true;
    }
}

// The best of 20 tries, in milliseconds
template <class F> double timeOf(F work) {
    double best = 1e9;
    for (int i = 0; i < 20; i++) {
        auto start = std::chrono::steady_clock::now();
        work();
        std::chrono::duration<double, std::milli> time = std::chrono::steady_clock::now() - start;
        best = std::min(best, time.count());
    }
    return best;
}

int main() {
    std::cout << "bool[]: " << sizeof(list) << " bytes, " << timeOf([] { std::fill(list, list + N + 1, false); sieve(list); }) << " ms\n";
    std::cout << "bitset: " << sizeof(bits) << " bytes, " << timeOf([] { bits.reset(); sieve(bits); }) << " ms\n";
}
```

Compile it with `g++ -O2 -std=c++17 primes.cpp -o primes`.

</details>

<details>
<summary>The program in Java</summary>

```java
import java.util.BitSet;

public class Primes {
    static final int N = 100_000_000;

    static void sieveList() {
        boolean[] composite = new boolean[N + 1];
        for (long i = 2; i * i <= N; i++) {
            if (composite[(int) i]) continue;
            for (long j = i * i; j <= N; j += i) composite[(int) j] = true;
        }
    }

    static void sieveBits() {
        BitSet composite = new BitSet(N + 1);
        for (long i = 2; i * i <= N; i++) {
            if (composite.get((int) i)) continue;
            for (long j = i * i; j <= N; j += i) composite.set((int) j);
        }
    }

    // The best of 20 tries, in milliseconds
    static double timeOf(Runnable work) {
        double best = 1e9;
        for (int i = 0; i < 20; i++) {
            long start = System.nanoTime();
            work.run();
            best = Math.min(best, (System.nanoTime() - start) / 1e6);
        }
        return best;
    }

    public static void main(String[] args) {
        System.out.println("boolean[]: " + timeOf(Primes::sieveList) + " ms");
        System.out.println("BitSet: " + timeOf(Primes::sieveBits) + " ms");
    }
}
```

Run it with `java Primes.java`.

</details>

There are no times for Turbo Moisil here, because it is interpreted: a loop written by you is slower than in both, with any kind of list. For primes, use the built-in `primes(n)`, which is compiled.

## Turbo Moisil and C++: macros, inline and constexpr

**Macros** come from C, which had nothing else for some of these things when it was made. A macro is not a function: before the program is compiled, its text is put in place of its name, without understanding it. So this happens:

```cpp
#include <iostream>
#define SQUARE(x) x * x
#define SIZE 2 + 3
inline int square(int x) { return x * x; }

int main() {
    std::cout << SQUARE(1 + 2) << " " << SIZE * 2 << "\n";
    std::cout << square(1 + 2) << "\n";
}
```

```
5 8
9
```

`SQUARE(1 + 2)` became `1 + 2 * 1 + 2`, which is 5, and not 9. In the same way, `SIZE * 2` became `2 + 3 * 2`, which is 8, and not 10. There is no error, only a wrong number, and this is the worst kind of mistake. In C++ it is solved with more parentheses, or by not using macros.

Here, a constant is a value and a function is a function, so there is nothing to be careful about:

```moi
const int SIZE = 2 + 3;

function square(int x): int {
    return x * x;
}

function main(): void {
    print(square(1 + 2), SIZE * 2);
}
```

```
9 10
```

| A macro is used in C++ for | Here |
|---|---|
| a constant, `#define N 100` | `const int N = 100;`, which also has a type |
| a short function, `#define MAX(a, b) ...` | `max(a, b)` and many others are built in, or write your own function |
| including other files, or other code for each system | not needed: everything is built in, and the same program runs on Windows, Mac and Linux |

**`inline`** is a correct function, unlike a macro. At first, it was a way to ask the compiler to put the body of a short function where it is called, because a call takes a little time. Today compilers decide this by themselves, with or without the word. In C++ it is still needed for another reason: a function may then be written in several files of the same program. Here a program has only one file, and how fast a function is called is the work of the language, not yours. So there is nothing that the word could do.

**`constexpr`** is the good answer of C++ to macros for constants. It means that the compiler can calculate the value, before the program starts:

```cpp
#include <iostream>

constexpr int square(int x) { return x * x; }
constexpr int SIZE = square(10); // calculated by the compiler

int main() {
    int table[SIZE]; // needs a size known before the program starts
    std::cout << SIZE << " " << sizeof(table) / sizeof(table[0]) << "\n";
}
```

This is useful there for two reasons: the value costs no time when the program runs, and some things, like the size of an array or of a `bitset<100>`, must be known to the compiler. Here the size of a list or of a `bitset` can be any number, also one that was just read, so the second reason does not exist. And there is no separate compilation: a program is checked, and then it runs. So one word is enough, `const`:

```moi
const int SIZE = 10 ** 2;
const int[] SMALL = primes(20);

function main(): void {
    print(SIZE, SMALL);
}
```

```
100 [2, 3, 5, 7, 11, 13, 17, 19]
```

Its value is calculated once, when the program starts, and can use the built-in functions, but [not yours](README.md#constants). In C++, a `constexpr` can also use your functions, if they are `constexpr` too.

If you write `#define`, `#include`, `inline` or `constexpr` from habit, the error tells what to write instead.

## Turbo Moisil, C++ and Java: switch

Java has two kinds of `switch`: the classic one, with `case 2:`, which comes from C, and a newer one, with `case 2 ->`, since Java 14. Turbo Moisil has only the one with the arrow.

### Why not the classic one?

Because of what happens when you forget a `break`. This is C++, and it looks correct:

```cpp
int day = 2;
switch (day) {
    case 1: cout << "Monday\n";
    case 2: cout << "Tuesday\n";
    case 3: cout << "Wednesday\n";
    default: cout << "another day\n";
}
```

It prints:

```text
Tuesday
Wednesday
another day
```

In the classic `switch`, `case 2:` is only the place where the program jumps in. From there it runs everything to the end, if no `break` stops it. The program starts, gives no error, and the answer is wrong. The classic `switch` of Java does the same.

With the arrow, a case is a pair: this value, this work.

```moi
function main(): void {
    int day = 2;
    switch (day) {
        case 1 -> print("Monday");
        case 2 -> print("Tuesday");
        case 3 -> print("Wednesday");
        default -> print("another day");
    }
}
```

```
Tuesday
```

There is no `break` to forget. If something must be written at the end of almost every case, and it is a mistake to leave it out, the language can do it for you.

### But sometimes I want the same work for more values

This is the good use of a case without `break`: `case 6: case 7:`. Here you write the values together, `case 6, 7 -> print("weekend");`, and everybody sees that it was on purpose.

### Why not both, as in Java?

Java had the classic one for many years, and could not remove it without breaking old programs. Turbo Moisil has no old programs to protect, so it can have one `switch`, with one rule. If you write `case 1:` out of habit, the message tells you what to write instead:

```text
Write -> instead of ':' in a switch, as in case 5 -> print("five"); and no break is needed after it
```

### What if I write the same value twice?

It is an error in all three languages, because the second case could never run. Here, you see both of them:

```text
Line 6, column 14: 2 already has a case, on line 5, so this one can never run. If you typed it in a hurry, write here the value that you wanted. If you could not decide between the two, keep only one
  5 |         case 2 -> print("Tuesday");
    |              ^
  6 |         case 2 -> print("Wednesday");
    |              ^
```

### What is different from the switch of Java?

- In Java, the new `switch` can also give a value: `String name = switch (day) { ... };`. Here, `switch` only does something. For a value, write a function with a `return` in each case.
- In Java and C++, a `break` in a `switch` leaves the `switch`. Here it has nothing to do there, so it leaves the surrounding loop.

## The function main in other languages

Every program must start somewhere. Languages tell it in different ways:

| Language | Where the program starts |
|---|---|
| C, C++ | `int main()`, which returns a number to the operating system |
| Java, before version 25 | `public static void main(String[] args)`, inside a class |
| Java, since version 25 | `void main()` is enough, without a class |
| C# | `static void Main()` or `static int Main()` in a class, or directly with the first line of the file |
| Go, Rust, Kotlin | `func main()`, `fn main()`, `fun main()` |
| Pascal | `begin` ... `end.`, at the end of the file |
| Python, JavaScript, PHP | no `main`: the file runs from its first line to the last one |
| Turbo Moisil | `function main(): void`, outside classes |

### Why is it mandatory?

Without `main`, as in Python, a program of one line is shorter. But in a longer one, lines that run are mixed with functions, and you have to read the whole file to find where it starts. Here you look for `main`. Around it there are only functions, classes and constants, which do nothing by themselves, so their order does not matter.

Python programmers feel the need for it too, so many longer programs end like this:

```python
if __name__ == "__main__":
    main()
```

It is a `main` made by hand, with two lines that no beginner understands. If you get there anyway, it is better to have it from the beginning, with a clean name.

### Then why do some languages let you leave it out?

Because of the first lesson. This is how somebody used to meet C#:

```csharp
class Program
{
    static void Main(string[] args)
    {
        Console.WriteLine("Hello world!");
    }
}
```

`class`, `static`, `string[] args`: three things to hear "I will explain this later" about, before the first word appears on the screen. So newer versions of C# let you write only the line in the middle. It is also handy for a few lines that you run once and throw away.

The problem is real, but there are two ways to solve it. One is to hide `main`, and then you meet it later, when the program grows. The other is to keep it, and remove what is around it:

```moi
function main(): void {
    print("Hello world!");
}
```

```
Hello world!
```

What is left can be explained in one sentence: the program starts here, and it returns nothing.

### Why does it return void?

Because of what the result type of function means. If it is `int`, `string` or anything else, the function promises a value, and you must write a `return` with that value. `void` means that it returns nothing, so there is nothing to write.

`main` does its work by printing. If it were `int`, you would have to invent a number for it at the end of each program, and the natural question would be: what for?

In C and C++, `main` returns a number for the **operating system**, and not for the person who runs the program. It is called an exit code: 0 means that everything went well, and another number means a problem. Other programs can read it, for example a script that stops at the first failure.

Somebody who learns with C++ writes `return 0;` at the end of each program for months, without knowing what 0 is, or who gets it. We do not want a line that you must write and cannot understand.

The number still exists, but it is the work of the language, because it already knows how the program ended:

| How the program ended | Exit code |
|---|---|
| it reached the end of `main`, or a `return;` in it | 0 |
| an error, before the start or while it was running, also from `assert` | 1 |

So `main` has nobody to give a result to, and `void` says exactly this: no result. We write it, and do not leave it out, because each function here tells its result, and `main` [is a function like the others](README.md#functions).

What we lose: a program cannot choose another number, like 2 or 3, as in C++. If it must say what went wrong, it can print it, or write it in a file.

### Why does it have no parameters?

In C++ and Java, `args` has what was written after the name of the program in the terminal. Most programs for learning never use it. Here, data is [read from the keyboard or from a file](README.md#reading-data), which works in the same way in a terminal and in VS Code.

### And what does our own main look like?

`moisil`, the program that runs yours, is written in C#, and it starts like this:

```csharp
class Program
{
    static int Main(string[] args)
    {
        ...
        return exitCode;
    }
}
```

A class around it, `int` instead of `void`, parameters, and a `return` at the end: everything that we have just refused. We say one thing and do another! But there is a reason for each of them:

- `args` tells it which program you want to run, or that you wrote `--version`.
- `int` is for the exit code from the table above.

So somebody still has to write that `return`. We do it once, and nobody who writes in Turbo Moisil has to do it again.

C# also lets a program start directly with its first line, without `Main`, and for ten lines this is comfortable. We did not use it: in a large program, you should know at once where everything begins. In this, both languages follow the same rule: look for `main`.
