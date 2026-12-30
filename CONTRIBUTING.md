# Contributing

Everybody can contribute: a mistake that you report, a clearer explanation, an example or new code. For something large, like a new rule of the language, please open an [issue](https://github.com/lucadani7/TurboMoisil/issues) first, so that we can agree on it before you work.

You do not need any of the following to write programs in Turbo Moisil. For that, see [Installing](README.md#installing).

## What you need

The [.NET 11 SDK](https://dotnet.microsoft.com/download), or a newer one.

**The editor does not matter.** The project has only standard .NET files, so it works the same in all of these, as long as they know .NET 11:

| Editor | Version | How to open the project |
|---|---|---|
| [JetBrains Rider](https://www.jetbrains.com/rider/), on Windows, macOS and Linux | 2026.3 or newer | open `TurboMoisil.slnx` |
| [Visual Studio](https://visualstudio.microsoft.com), on Windows | 2026, version 18.12 or newer | open `TurboMoisil.slnx` |
| [VS Code](https://code.visualstudio.com), on Windows, macOS and Linux | with the extension C# Dev Kit | open the folder |
| Any text editor and a terminal | | see the commands below |

Turbo Moisil was written in Rider.

## Commands

In the folder of the repository:

```
dotnet test
dotnet run --project TurboMoisil -- program.moi
```

The first runs all the tests, and the second runs a program with your changes. `./install.sh`, or `install.ps1` on Windows, puts your version in the place of the installed `moisil`, so VS Code uses it too.

## Where things are

| Folder | What it has |
|---|---|
| `TurboMoisil/Language` | the lexer, the parser, the type checker, the messages and the texts of `help` |
| `TurboMoisil/Runtime` | the interpreter and the values |
| `TurboMoisil/Algorithms` | the classic algorithms |
| `TurboMoisil/Symbolic` | the exact mathematics |
| `TurboMoisil/Examples` | programs in Turbo Moisil, which the tests run |
| `TurboMoisil.Tests` | the tests |
| `docs` | the documentation, whose examples are also run by the tests |
| `vscode` | the extension for VS Code, in JavaScript |

## A new built-in function

1. Write its signature in `Language/TypeChecker.Builtins.cs`.
2. Write what it does in `Runtime/Builtins.cs`. A longer algorithm goes in `Algorithms`.
3. Explain it in `Language/FunctionHelp.Entries.cs`, with an example and its result, and add it to a domain in `Language/FunctionHelp.Domains.cs`.
4. Write the page of the functions again: `dotnet run --project TurboMoisil -- --docs > docs/functions.md`
5. Add tests.

If you forget the third or the fourth step, a test tells you.

A new word of the language goes in `Language/Words.cs`, and its page is written by `dotnet run --project TurboMoisil -- --docs keywords > docs/keywords.md`.

On these pages, a new function or word appears with *Work in progress...*, because no release has it yet. Its version is written before the release.

## Before a pull request

- `dotnet test` must pass.
- New behavior has a test. For a mistake that you repair, the test fails without your change.
- Code, comments, messages and documentation are in English, in simple words, because many users are pupils.
- An error message says what is wrong and, if possible, what to write instead. The messages are in `Language/Messages.cs`.
- What you contribute is under the same [license](LICENSE) as the project, Apache 2.0.
