# Logic for computer science

***Work in progress...***

This page is for a course of propositional logic: formulas, truth tables, and proofs. It follows the lecture notes from the [bibliography](#bibliography), but it does not replace them.

- [Formulas](#formulas)
- [How a formula is made](#how-a-formula-is-made)
- [Truth tables](#truth-tables)
- [Always, sometimes, never](#always-sometimes-never)
- [Equivalent formulas](#equivalent-formulas)
- [What follows from what](#what-follows-from-what)
- [Normal forms](#normal-forms)
- [Resolution](#resolution)
- [Natural deduction](#natural-deduction): [writing a proof](#writing-a-proof), and [checking the proofs of others](#checking-the-proofs-of-others)
- [With a third value](#with-a-third-value)
- [Bibliography](#bibliography)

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

## How a formula is made

`syntaxTree` draws a formula as a tree, so you see what was joined first. The parentheses are not in the tree, because its shape already tells the order:

```moi
function main(): void {
    symbol p;
    symbol q;
    symbol r;
    formula f = p && !q && r;
    syntaxTree(f);
    print(formulaHeight(f), formulaSize(f));
    print(subformulas(f));
}
```

```
    _&&_
   /    \
  &&     r
 /  \
p    !
     |
     q
4 6
[p && !q && r, p && !q, p, !q, q, r]
```

| In a course | Here | What it is |
|---|---|---|
| h(φ) | `formulaHeight(f)` | the number of levels of the tree, 1 for a symbol |
| size(φ) | `formulaSize(f)` | the number of nodes of the tree |
| subf(φ) | `subformulas(f)` | the formula itself and all the smaller ones, each once |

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

The **complement** of a formula changes each symbol into its opposite, `&&` into `||`, and `||` into `&&`. It is equivalent to the negation, and it changes a CNF into a DNF, and a DNF into a CNF:

```moi
function main(): void {
    symbol p;
    symbol q;
    symbol r;
    formula f = (!p || q) && (p || !r);
    print(complement(f));
    print(areEquivalent(complement(f), !f));
}
```

```
p && !q || !p && r
true
```

It is only for formulas with `!`, `&&` and `||`, so write the others first with `toCnf` or `toDnf`.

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

## Natural deduction

Here you write the proof, and the language only checks it. There are two ways, with the same lines and the same rules, because a proof can be a part of the program, or data for it:

| | [`proof { ... }`](#writing-a-proof) | [`checkProof(lines)`](#checking-the-proofs-of-others) |
|---|---|---|
| The proof is | written in the program, by you | a list of texts, for example from a file |
| Use it | to learn, to solve an exercise, in a laboratory | to check the answers to a test, or many proofs at once |
| It is checked | before the program runs, like the types | while the program runs |
| If it is wrong | the program does not start, and each mistake is shown at its place | the result is `false`, and the program goes on |
| Compared with an exercise | no | yes, if you also give the premises and the conclusion |

In short: **for your own proof, use `proof`. For the proofs of others, use `checkProof`.** With only one of them, either a student would find the mistakes later and without their place, or the first wrong answer would stop the program of the teacher.

### Writing a proof

The proof is checked together with the types. Each line has some premises, what follows from them, and the rule, with the numbers of the earlier lines that it uses:

```moi
function main(): void {
    symbol p;
    symbol q;
    proof {
        [p || q] |- p || q by premise;
        [p || q, p] |- p by premise;
        [p || q, p] |- q || p by orI2(2);
        [p || q, q] |- q by premise;
        [p || q, q] |- q || p by orI1(4);
        [p || q] |- q || p by orE(1, 3, 5);
    }
    print("The proof is correct");
}
```

```
The proof is correct
```

These are the rules, where `G` stands for any premises. The last four can be proved from the others:

| Rule | In a course | From | It gives |
|---|---|---|---|
| `premise` |  | nothing | `G \|- a`, if `a` is in `G` |
| `extend` |  | `G \|- a` | `G, b \|- a` |
| `andI` | ∧i | `G \|- a` and `G \|- b` | `G \|- a && b` |
| `andE1` | ∧e₁ | `G \|- a && b` | `G \|- a` |
| `andE2` | ∧e₂ | `G \|- a && b` | `G \|- b` |
| `orI1` | ∨i₁ | `G \|- a` | `G \|- a \|\| b` |
| `orI2` | ∨i₂ | `G \|- b` | `G \|- a \|\| b` |
| `orE` | ∨e | `G \|- a \|\| b`, `G, a \|- c` and `G, b \|- c` | `G \|- c` |
| `impliesI` | →i | `G, a \|- b` | `G \|- implies(a, b)` |
| `impliesE` | →e | `G \|- implies(a, b)` and `G \|- a` | `G \|- b` |
| `notI` | ¬i | `G, a \|- false` | `G \|- !a` |
| `notE` | ¬e | `G \|- a` and `G \|- !a` | `G \|- false` |
| `falseE` | ⊥e | `G \|- false` | `G \|- a`, for any `a` |
| `notNotE` | ¬¬e | `G \|- !!a` | `G \|- a` |
| `notNotI` | ¬¬i | `G \|- a` | `G \|- !!a` |
| `excludedMiddle` | LEM | nothing | `G \|- a \|\| !a`, for any `a` |
| `contradiction` | PBC | `G, !a \|- false` | `G \|- a` |
| `modusTollens` | MT | `G \|- implies(a, b)` and `G \|- !b` | `G \|- !a` |

- `|-` is the sign ⊢ from a course, and `false` is ⊥.
- The lines are numbered from 1, and the order of the premises does not matter.
- Two formulas are the same only if they are written in the same way: `p || q` is not `q || p`.
- After a mistake, the program does not start. The message tells whether the line has another rule, the lines are in another order, other premises are needed, or the line is false, and for what values.

### Checking the proofs of others

`checkProof` takes the same lines as texts, for example from a file with `readLines`. A wrong proof does not stop the program: the result is `false`, and after `showSteps()` each wrong line is explained:

```moi
function main(): void {
    showSteps();
    print(checkProof([
        "[p && q] |- p && q by premise;",
        "[p && q] |- q by andE1(1);"
    ]));
}
```

```
  checkProof: line 2: andE1 does not fit here: from G |- a && b, it gives G |- a. Another rule gives this line: andE2(1)
false
```

A correct proof can still be of something else. With the premises and the conclusion of the exercise, the last line must be exactly that:

```moi
function main(): void {
    symbol p;
    symbol q;
    showSteps();
    print(checkProof(["[p] |- p by premise"], [p || q], q || p));
}
```

```
  checkProof: the last line is [p] |- p, but it had to be [p || q] |- q || p
false
```

- The symbols in the texts do not need to be declared, and the `;` may be missing.
- Empty lines and comments are not counted.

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

## Bibliography

Andrei Arusoaie, Ștefan Ciobâcă and Rodica Condurache, lecture notes for the course [Logic for Computer Science](https://logicincs.github.io/) (*Logică pentru informatică*), 2026-2027, Faculty of Computer Science, Alexandru Ioan Cuza University of Iași: [in Romanian](https://logicincs.github.io/note_curs_lp.pdf), [in English](https://logicincs.github.io/notes_pl.pdf).

From these notes come the definitions of the height, the size, the subformulas and the complement of a formula, the rules of natural deduction, and the way a proof is written, in numbered lines. The notes also have the theory, the proofs of the theorems, and many exercises. They belong to their authors, who have no connection with Turbo Moisil, so any mistake on this page is ours.
