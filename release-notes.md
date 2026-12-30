## What is new

- **Many numbers on one line are read quickly again.** In 0.6.0, reading 40,000 numbers from a single line took almost a minute. Now it takes less than a second. If you have 0.6.0, please update.
- **Loops with integers are faster.** Programs with long loops usually need between a third and two thirds less time. Integers still have no limit: small ones are kept in 64 bits, and larger ones become big by themselves.
- **Writing to files is faster** too, when a program writes many lines.

Nothing has to change in your programs.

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
