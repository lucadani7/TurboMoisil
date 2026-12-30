## What is new

- **Files.** `readFrom("bac.txt")` makes `readInt` and the others read from a file, `readLines` gives all its lines, `printTo("bac.out", x)` writes, and `fileExists` tells if a file is there. Nothing has to be closed, and a program can use only [the files from its own folder](https://github.com/lucadani7/TurboMoisil/blob/main/docs/README.md#files).
- **Prime numbers.** `showFactors(360)` prints `360 = (2 ** 3) * (3 ** 2) * 5`, `primesRange(980, 1000)` gives the primes between two numbers, and the steps of `primes` tell why the sieve can stop.
- **How long does it take?** `timeInSeconds()` is like `System.currentTimeMillis()` in Java, but in seconds. With [`printTable`](https://github.com/lucadani7/TurboMoisil/blob/main/docs/README.md#how-long-does-it-take), a race between algorithms fits in a few lines.
- **No half answers.** For `7 * 3`, `readInt()` used to read only the `7`. Now it is an error, which tells how to read a calculation.
- **The documentation** has the first version of each function, and a page with [all the words of the language](https://github.com/lucadani7/TurboMoisil/blob/main/docs/keywords.md).

## What may need a change in your programs

- `factorize(360)` gives a map, `{2: 3, 3: 2, 5: 1}`, and not a list, `[2, 2, 2, 3, 3, 5]`. If you only print the factors, `showFactors(360)` is simpler.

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
