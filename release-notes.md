## What is new

This version is about **explanations**, ours and yours. The results of limits, equations and integrals were already exact, but their steps jumped over many things. [The whole page, with examples](https://github.com/lucadani7/TurboMoisil/blob/main/docs/steps.md)

- **Limits.** After `showSteps()`, the solution without L'Hôpital and the one with it are separate, so you can follow the one that you have learned. There are also conjugates, a comparison of what grows faster, and both sides of a point when they differ.
- **Equations with sines, cosines and tangents.** Each step tells why it is allowed: where the two angles come from, why you can divide by the cosine, and which solutions are lost because of a fraction.
- **Equations with logarithms.** The conditions are written first, and each solution is compared with them. The new function `lg` is the logarithm with the base 10.
- **Integrals.** Integration by parts shows all its parts, absolute values are integrated on parts of the interval, and odd functions between `-a` and `a` give 0 at once, even if they have no simple antiderivative.
- **Absolute values.** `abs(x)` stays `abs(x)` in the results, and its derivative tells where there is a corner.
- **`<summary>`.** Write what your function does between `<summary>` and `</summary>`, above it, on as many lines as you need. `help` shows it, and so does VS Code. [When to use it, and when `//`](https://github.com/lucadani7/TurboMoisil/blob/main/docs/README.md#comment-or-summary)
- **For other values.** After you run a program, its functions may be called once more with other values, so that you see results that you did not expect. Nobody says that something is wrong: [what it shows, and when](https://github.com/lucadani7/TurboMoisil/blob/main/docs/README.md#for-other-values)

## What may need a change in your programs

- **Two cases with the same value in a `switch`** are now an error, which shows both lines. Until now, the second one was never run, and nothing told you.
- **Some results are written in another way:** `1 - cos(x)` instead of `-cos(x) + 1`, `abs(x)` instead of `sqrt(x ** 2)`, and `log(x, 3)` instead of `ln(x) / ln(3)`. This matters only if you compare them as texts.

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
