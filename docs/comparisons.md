# Turbo Moisil and other languages

- [Alk](#turbo-moisil-and-alk), another language for learning algorithms
- [JavaScript](#turbo-moisil-and-javascript) and [PHP](#turbo-moisil-and-php), whose rules are often surprising
- In the guide: [Pascal](README.md#div-and-intdiv-are-functions), [SQL](README.md#operations-with-null-are-forbidden), [C++ and Java](README.md#open-class-or-final-class)

The results from JavaScript and PHP were checked by running them.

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
