## What is new

- **Faster programs.** Loops and recursion are 3 to 7 times faster than in 0.4.0.
- **Better errors.** All the mistakes are shown at once, with their lines, and an error during the run also tells which functions were called. A forgotten `;` is shown where it is missing.
- **Constants**, `const int LIMIT = 100;`, and numbers like `1_000_000`.
- **Classes** can have a function `check()`, which refuses wrong values when an object is created, and `toString()`, used by `print`. Both are optional. A field can have a value in the class, `int mark = 1;`, and then `Student("Dan")` is enough.
- **Equations of degree 3** are solved exactly, even without rational solutions.
- New functions: `makeList(n, 0)`, for a list with a known size, `mod`, whose result is never negative, `clear`, and `remove` for lists. `copyOf` also copies the lists inside a list.
- Names from other languages are explained: `Unknown function strlen. In Turbo Moisil, use len`.
- `moisil --version` tells which version you have.
- **In VS Code:** warnings about variables that are never used, what each function does when the mouse is over it, and a message when there is a new version.

**If you already have programs in Turbo Moisil,** two things are different: `const` is a reserved word, so a variable cannot have this name, and if a class has a function `check(): void` or `toString(): string`, it is called by itself.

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
