## What is new

This version is about **logic for computer science**, for a course of propositional logic. [The whole page, with examples](https://github.com/lucadani7/TurboMoisil/blob/main/docs/logic.md)

- **Formulas.** The new type `formula` is made from symbols: `implies(p && !q, r)`. `truthTable` writes the truth table, `isTautology`, `isSatisfiable` and `isConsequence` answer the usual questions, and `syntaxTree` draws the formula as a tree.
- **Normal forms and resolution.** `toCnf` and `toDnf` show each transformation after `showSteps()`, and `resolution` writes a proof in numbered lines, or tells for what values the conclusion is false.
- **Natural deduction.** Write your own proof inside `proof { ... }`, and it is checked before the program runs. A wrong line tells what is wrong with it: another rule, another order, or something that cannot be proved at all.
- **`checkProof`, for teachers.** It checks proofs from texts or files, and a wrong one does not stop the program. [When to use each](https://github.com/lucadani7/TurboMoisil/blob/main/docs/logic.md#natural-deduction)

The page follows the lecture notes of the course [Logic for Computer Science](https://logicincs.github.io/) from Alexandru Ioan Cuza University of Iași.

## What may need a change in your programs

Almost nothing. The new names, like `proof` and `complement`, can still be names in your programs, and then yours are used. Only `implies` changed: from two `bool` values it now gives a `bool`, not a `lukamoi`. If a variable made with `var x = implies(a, b);` must become `possible` later, write `lukamoi x = implies(a, b);`.

## Installing, or updating

**Windows,** in PowerShell:

```
irm https://raw.githubusercontent.com/lucadani7/TurboMoisil/main/get.ps1 | iex
```

**Mac and Linux,** in a terminal:

```
curl -fsSL https://raw.githubusercontent.com/lucadani7/TurboMoisil/main/get.sh | sh
```

That is all. The line for your system downloads the program, puts it in its place, and installs the extension if you have VS Code. You do not have to download anything from this page.

If you do not want to use that line, take the file for your system from **Assets**, at the end of this page, and follow the steps for [installing by hand](https://github.com/lucadani7/TurboMoisil/blob/main/docs/installing.md#by-hand).
