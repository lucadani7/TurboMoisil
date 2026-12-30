# lukamoi: true, false and possible

*Since 0.7.0*

A `lukamoi` is like a `bool`, but with a third value: `possible`.

```moi
function main(): void {
    lukamoi rain = possible;
    lukamoi cold = true;
    print(rain && cold, rain || cold, !rain);
}
```

```
possible true possible
```

- [Where the name comes from](#where-the-name-comes-from)
- [Why two values are not always enough](#why-two-values-are-not-always-enough)
- [The rules](#the-rules)
- [From three values back to two](#from-three-values-back-to-two)
- [Laws that are no longer laws](#laws-that-are-no-longer-laws)
- [Possible, null and percent](#possible-null-and-percent)

## Where the name comes from

**Luka**siewicz + **Moi**sil. `bool` comes in the same way from [George Boole](https://en.wikipedia.org/wiki/George_Boole), who made an algebra for `true` and `false`.

- **[Jan Łukasiewicz](https://en.wikipedia.org/wiki/Jan_%C5%81ukasiewicz)** (1878-1956) was a Polish logician. In 1920, he proposed a logic with a third value, "possible". Programmers meet him in another place too: he also invented the Polish notation, where parentheses are not needed. The function [`postfix`](functions.md#postfix) uses it, only with the operators at the end.
- **[Grigore Moisil](https://en.wikipedia.org/wiki/Grigore_Moisil)** (1906-1973) was a Romanian mathematician, and half of the name of this language comes from him. In 1940, he made an algebra for the logic of Łukasiewicz, as Boole had done for the usual one. It is now called a [Łukasiewicz-Moisil algebra](https://en.wikipedia.org/wiki/%C5%81ukasiewicz%E2%80%93Moisil_algebra).

## Why two values are not always enough

Aristotle asked this more than 2000 years ago: "There will be a sea battle tomorrow." Is this true or false **today**?

- If it is already true, the battle cannot be avoided, whatever the admirals decide.
- If it is already false, it cannot happen, whatever they decide.

Both sound wrong, because tomorrow is not decided yet. For Łukasiewicz, such a sentence is neither true nor false today, but only possible.

The same happens with "it will rain tomorrow", with a pupil whose exam was not graded yet, or with a question that somebody did not answer.

## The rules

Think of `false` as 0, `possible` as 1/2 and `true` as 1. Then each operator is a small calculation:

| Operator | In words | As numbers |
|---|---|---|
| `!a` | the opposite, and the opposite of `possible` is `possible` | `1 - a` |
| `a && b` | the smaller one | `min(a, b)` |
| `a \|\| b` | the larger one | `max(a, b)` |
| `implies(a, b)` | "if a, then b": `true` if b is at least a | `min(1, 1 - a + b)` |

This program shows all the cases:

```moi
const lukamoi[] VALUES = [false, possible, true];

function main(): void {
    lukamoi[][] rows = [];
    for (a in VALUES) {
        for (b in VALUES) {
            append(rows, [a, b, a && b, a || b, implies(a, b)]);
        }
    }
    printTable(["a", "b", "a && b", "a || b", "implies(a, b)"], rows);
}
```

```
a        | b        | a && b   | a || b   | implies(a, b)
---------+----------+----------+----------+--------------
false    | false    | false    | false    | true
false    | possible | false    | possible | true
false    | true     | false    | true     | true
possible | false    | false    | possible | possible
possible | possible | possible | possible | true
possible | true     | possible | true     | true
true     | false    | false    | true     | false
true     | possible | possible | true     | possible
true     | true     | true     | true     | true
```

- Without `possible`, all the rules are the usual ones. Look only at the rows with `true` and `false`.
- `true || a` is `true` even if `a` is only `possible`: whatever it turns out to be, the result is the same.
- As for `bool`, the right side of `&&` and `||` is calculated only if it can still change the result.

## From three values back to two

A `bool` becomes a `lukamoi` by itself, but not the other way around. `if (rain)` is an error, because nobody knows what to do with "possible". You have to choose:

```moi
function main(): void {
    lukamoi rain = possible;
    if (isPossible(rain)) {
        print("Take the umbrella, to be sure");
    }
    if (!isCertain(rain)) {
        print("But do not cancel the picnic yet");
    }
}
```

```
Take the umbrella, to be sure
But do not cancel the picnic yet
```

| `a` | `isPossible(a)` | `isCertain(a)` |
|---|---|---|
| `false` | `false` | `false` |
| `possible` | `true` | `false` |
| `true` | `true` | `true` |

The two answers together always tell which of the three values it was, so nothing is lost. This is at the heart of the logic of **Moisil**, and is called nuancing: something with three values can be described completely by questions with only two answers.

`a == possible` also gives a `bool`, and `switch (a) { case possible -> ... }` works too.

## Laws that are no longer laws

For a course of logic, a program can check whether a formula is always true, by trying all the values:

```moi
const lukamoi[] VALUES = [false, possible, true];

function main(): void {
    var excludedMiddle = true;  // a or not a
    var identity = true;        // if a, then a
    var contraposition = true;  // "if a, then b" is the same as "if not b, then not a"
    var contraction = true;     // if a implies that a implies b, then a implies b
    for (a in VALUES) {
        excludedMiddle = excludedMiddle && isCertain(a || !a);
        identity = identity && isCertain(implies(a, a));
        for (b in VALUES) {
            contraposition = contraposition && implies(a, b) == implies(!b, !a);
            contraction = contraction && isCertain(implies(implies(a, implies(a, b)), implies(a, b)));
        }
    }
    print("excluded middle:", excludedMiddle);
    print("identity:", identity);
    print("contraposition:", contraposition);
    print("contraction:", contraction);
}
```

```
excluded middle: false
identity: true
contraposition: true
contraction: false
```

- **The law of excluded middle fails.** "It will rain tomorrow or it will not" is only `possible` here, because both sides are. Not everybody agrees with this, since most people feel that it should be true.
- **"If a, then a" is still a law**, because of the way Łukasiewicz defined `implies`. If it were only `!a || b`, it would fail too.
- With `[false, true]` instead of `VALUES`, all four are laws.
- For formulas with symbols, [`lukamoiTable`](logic.md#with-a-third-value) writes the whole table by itself.

## Possible, null and percent

Three things that look alike:

| | What it says | Example |
|---|---|---|
| `possible` | a value: neither true nor false yet | `lukamoi rain = possible;` |
| `null` | there is no value at all | `lukamoi? answer = null;` |
| `percent(30)` | how likely it is, exactly | `rational chance = percent(30);` |

- In SQL, a comparison with `null` is "unknown", and `NOT`, `AND` and `OR` follow the same tables as here. But SQL has no `implies`, and `WHERE` keeps only what is certain, without saying it. Here you have to say it.
- `possible` does not become more likely when it is combined with another `possible`. For that you need [probabilities](README.md#probability).
- If you have no use for a third value, nothing changes: `bool` works as before.
