## What is new

- **A shorter `switch`.** A case with one statement needs no braces: `case 6, 7 -> print("weekend");`.
- **Better errors** for those who come from other languages: `case 5:`, `foreach (x in v)` and `for (int x in v)` now tell what to write instead.
- The guide explains that `for (x in v)` creates the variable `x` itself.
- Uninstalling on Mac and Linux no longer shows the warnings of VS Code.

Your programs from 0.5.0 work without any change. What came with 0.5.0, like faster programs, constants and equations of degree 3, is on [its own page](https://github.com/lucadani7/TurboMoisil/releases/tag/v0.5.0).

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
