## What is new

- **Statistics.** `mean`, `median`, `quartiles`, `variance`, `correlation`, `linearRegression` and others, with exact results: the standard deviation of `[7, 9, 10, 4, 10]` is `sqrt(130) / 5`. After `showSteps()`, most of them explain what they calculate. [More about statistics](https://github.com/lucadani7/TurboMoisil/blob/main/docs/README.md#statistics)
- **Probability.** The new type `distribution` is a random variable, like a die: `probability(die + die, 7)` is `1/6`. There are binomial, geometric, hypergeometric, Poisson, normal and exponential distributions, and also your own tables. `bayes` tells how sure a test really is. [More about probability](https://github.com/lucadani7/TurboMoisil/blob/main/docs/README.md#probability)
- **`percent`.** 19% is `percent(19)`, exactly.
- **`lukamoi`: a `bool` with a third value, `possible`.** The name comes from Łukasiewicz, who proposed the third value, and Moisil, who made an algebra for it. [Who they were, and what happens to the laws of logic](https://github.com/lucadani7/TurboMoisil/blob/main/docs/lukamoi.md)

## What may need a change in your programs

Nothing. The new names, like `mean` and `possible`, can still be names in your programs, and then yours are used.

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
