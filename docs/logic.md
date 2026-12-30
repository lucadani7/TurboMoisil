# Logic for computer science

***Work in progress...***

This page is for a course of propositional logic: formulas, truth tables, and what follows from what.

- [Formulas](#formulas)
- [Truth tables](#truth-tables)
- [Always, sometimes, never](#always-sometimes-never)
- [Equivalent formulas](#equivalent-formulas)
- [What follows from what](#what-follows-from-what)
- [Normal forms](#normal-forms)
- [Resolution](#resolution)
- [With a third value](#with-a-third-value)

## Formulas

What a course of logic calls a propositional variable is a `symbol` here: a name without a value. A `formula` is made from symbols, and it is only written, not calculated:

```moi
function main(): void {
    symbol p;
    symbol q;
    formula f = implies(p && implies(p, q), q);
    print(f);
    print(substitute(f, q, p || !p));
}
```

```
implies(p && implies(p, q), q)
implies(p && implies(p, p || !p), p || !p)
```

| In a course | Here |
|---|---|
| ¬p | `!p` |
| p ∧ q | `p && q` |
| p ∨ q | `p \|\| q` |
| p → q | `implies(p, q)` |
| p ↔ q | `iff(p, q)`, read "p if and only if q" |
| ⊤, ⊥ | `true`, `false` |

- `!` binds the tightest, then `&&`, then `||`. When a formula is printed, it has parentheses only where they are needed.
- `if (p && q)` is an error, because nobody knows yet if `p` and `q` are true. You can ask something about the formula, as below.
- With `bool` values, `implies` and `iff` calculate a `bool`: `implies(x > 2, x > 1)` can be a condition.

## Truth tables

`truthTable` takes one or more formulas, and writes their values for all the values of the symbols:

```moi
function main(): void {
    symbol p;
    symbol q;
    truthTable(implies(p, q), !p || q, iff(p, q));
}
```

```
p     | q     | implies(p, q) | !p || q | iff(p, q)
------+-------+---------------+---------+----------
false | false | true          | true    | true
false | true  | true          | true    | false
true  | false | false         | false   | false
true  | true  | true          | true    | true
```

## Always, sometimes, never

| Question | True if the formula is true |
|---|---|
| `isTautology(f)` | for all the values of its symbols. It is also called a valid formula |
| `isSatisfiable(f)` | for some values |
| `isContradiction(f)` | for none |
| `isContingent(f)` | for some values, but not for all |

After `showSteps()`, they also say for what values. `findModel` gives such values as a map, or `null` if there are none:

```moi
function main(): void {
    symbol p;
    symbol q;
    print(isContradiction(p && !p), isContingent(p || q));
    print(findModel(p && !q), findModel(p && !p));
    showSteps();
    print(isTautology(implies(p || q, p && q)));
}
```

```
true true
{"p": true, "q": false} null
  isTautology: it is false for p = true, q = false
false
```

These questions do not write the whole table, so they also work for formulas with many symbols. But this is a famously hard problem: for some formulas the time grows very quickly, and nobody knows a method that is always fast.

## Equivalent formulas

```moi
function main(): void {
    symbol p;
    symbol q;
    print(areEquivalent(!(p && q), !p || !q));

    formula f = p && q;
    formula g = q && p;
    print(areEquivalent(f, g), f == g);
}
```

```
true
true false
```

Two formulas are **equivalent** if they have the same value for all the values of their symbols. This is not what `==` asks: it only looks if they are written in the same way. Inside a formula, use `iff(p, q)` and not `p == q`.

## What follows from what

A formula is a **consequence** of others, the premises, if it is true each time when all of them are true:

```moi
function main(): void {
    symbol rain;
    symbol wet;
    showSteps();

    // If it rains, the street is wet. It rains.
    print(isConsequence([implies(rain, wet), rain], wet));

    // If it rains, the street is wet. The street is wet.
    print(isConsequence([implies(rain, wet), wet], rain));
}
```

```
  isConsequence: each time when all the premises are true, the conclusion is true too
true
  isConsequence: all the premises are true, but the conclusion is false, for rain = false, wet = true
false
```

The second one is a common mistake: maybe somebody has washed the street.

## Normal forms

| Form | How it looks | Function |
|---|---|---|
| conjunctive (CNF) | clauses joined by `&&`, like `(p \|\| q) && !r` | `toCnf(f)` |
| disjunctive (DNF) | conjunctions joined by `\|\|`, like `p && q \|\| !r` | `toDnf(f)` |

A **clause** is made of letters and negated letters joined by `||`. After `showSteps()`, each transformation is shown with its rule:

```moi
function main(): void {
    symbol p;
    symbol q;
    symbol r;
    showSteps();
    print(toCnf(iff(p, q && r)));
}
```

```
  toCnf: iff(a, b) is implies(a, b) && implies(b, a): implies(p, q && r) && implies(q && r, p)
  toCnf: implies(a, b) is !a || b: (!p || q && r) && (!(q && r) || p)
  toCnf: ! goes inside, next to the symbols: (!p || q && r) && (!q || !r || p)
  toCnf: a || b && c is (a || b) && (a || c): (!p || q) && (!p || r) && (!q || !r || p)
(!p || q) && (!p || r) && (!q || !r || p)
```

- The result is always equivalent to the formula: `areEquivalent(f, toCnf(f))` is `true`.
- If nothing is left, the formula was always `true` or always `false`, and this is the result.
- `clauses(f)` gives the clauses as lists: for `(p || q) && !r` they are `[[p, q], [!r]]`.
- A normal form can be much longer than the formula. The other questions do not need one, so they also work when it would be too long.

## Resolution

To prove that a conclusion follows from some premises, suppose that it is false, and look for a contradiction. Resolution has a single rule: from two clauses, one with `p` and the other with `!p`, it makes a clause with everything else from both. If it reaches the **empty clause**, which can never be true, the proof is complete:

```moi
function main(): void {
    symbol p;
    symbol q;
    symbol r;
    showSteps();
    print(resolution([p || q, implies(p, r), implies(q, r)], r));
}
```

```
  resolution: 1. {p, q}  premise
  resolution: 2. {!p, r}  premise
  resolution: 3. {!q, r}  premise
  resolution: 4. {!r}  from the opposite of the conclusion
  resolution: 5. {!p}  resolution of 2 and 4, for r
  resolution: 6. {q}  resolution of 1 and 5, for p
  resolution: 7. {!q}  resolution of 3 and 4, for r
  resolution: 8. {}  resolution of 6 and 7, for q
  resolution: the empty clause {} is always false, so the conclusion follows
true
```

- Only the clauses that the proof needs are shown, numbered as on paper.
- Without premises, it proves that a formula is a tautology: `resolution([], p || !p)`.
- To prove that a formula is a contradiction, use the conclusion `false`: `resolution([f], false)`.
- The result is the same as for `isConsequence`, which only answers, and is usually faster.

If the conclusion does not follow, it tells for what values:

```moi
function main(): void {
    symbol p;
    symbol q;
    showSteps();
    print(resolution([q, implies(p, q)], p));
}
```

```
  resolution: no new clause can be made, and none is empty, so the conclusion does not follow
  resolution: all the premises are true, but the conclusion is false, for p = false, q = true
false
```

## With a third value

`lukamoiTable` is like `truthTable`, but each symbol can also be [`possible`](lukamoi.md), so it shows which laws no longer hold:

```moi
function main(): void {
    symbol p;
    lukamoiTable(p || !p, implies(p, p), !(p && !p));
}
```

```
p        | p || !p  | implies(p, p) | !(p && !p)
---------+----------+---------------+-----------
false    | true     | true          | true
possible | possible | true          | possible
true     | true     | true          | true
```

The other questions on this page are about the usual logic, with two values.
