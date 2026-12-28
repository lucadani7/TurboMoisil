## What is new

- **Faster programs.** Loops and recursion are 3 to 7 times faster than in 0.4.0.
- **Better errors.** All the mistakes are shown at once, with their lines, and an error during the run also tells which functions were called. A forgotten `;` is shown where it is missing.
- **Constants**, `const int LIMIT = 100;`, and numbers like `1_000_000`.
- **Classes** can have a function `check()`, which refuses wrong values when an object is created, and `toString()`, used by `print`. Both are optional. A field can have a value in the class, `int mark = 1;`, and then `Student("Dan")` is enough.
- **Equations of degree 3** are solved exactly, even without rational solutions.
- New functions: `mod`, whose result is never negative, `clear`, and `remove` for lists. `copyOf` also copies the lists inside a list.
- Names from other languages are explained: `Unknown function strlen. In Turbo Moisil, use len`.
- `moisil --version` tells which version you have.
- **In VS Code:** warnings about variables that are never used, what each function does when the mouse is over it, and a message when there is a new version.

If a program does not start any more: `const` is now a reserved word, so a variable cannot have this name. If a class already has a function `check(): void` or `toString(): string`, it is now called by itself.

## Program

Download the file for your system. It does not need .NET.

| System | File |
|---|---|
| Windows | `moisil-windows-x64.exe` |
| Mac with an Apple processor | `moisil-macos-arm64` |
| Mac with an Intel processor | `moisil-macos-x64` |
| Linux | `moisil-linux-x64` or `moisil-linux-arm64` |

**Windows:** rename the file to `moisil.exe` and move it to `%LOCALAPPDATA%\Programs\TurboMoisil`.

**Mac and Linux:** in the folder with the file, with its name instead of `moisil-macos-arm64`:

```
mkdir -p ~/.local/bin
mv moisil-macos-arm64 ~/.local/bin/moisil
chmod +x ~/.local/bin/moisil
```

The programs are not signed, so Windows and macOS may show a warning at the first start. On a Mac, you can then allow the program in **System Settings | Privacy & Security**.

To run a program: `~/.local/bin/moisil program.moi`, or just `moisil program.moi` if the folder is in `PATH`.

## VS Code extension

In VS Code, search for **Turbo Moisil** in the Extensions view, or get it from the [Marketplace](https://marketplace.visualstudio.com/items?itemName=lucadani7.turbo-moisil).

Without the Marketplace, download `turbo-moisil.vsix`, open the Command Palette and choose **Extensions: Install from VSIX...**.

## Uninstalling

- **Windows:** delete the folder `%LOCALAPPDATA%\Programs\TurboMoisil`, and remove it from `Path` if you added it.
- **Mac and Linux:** `rm ~/.local/bin/moisil`
- **VS Code extension:** in the Extensions view, find Turbo Moisil and choose **Uninstall**.
