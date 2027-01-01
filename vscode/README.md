# Turbo Moisil for VS Code

[Turbo Moisil](https://github.com/lucadani7/TurboMoisil) is a programming language with the classic algorithms and exact mathematics already built in, for pupils, students and contests.

This extension adds, for `.moi` programs:

- colors
- errors while you type, and warnings about variables that are never used
- completion and signatures for all the functions, the built-in ones and yours
- what a function does, when the mouse is over it: the built-in ones with an example, and yours with their `<summary>`
- a message when there is a new version of `moisil`
- a Run button, or F5

## Getting started

1. Install the program `moisil` for Windows, macOS or Linux, with these [steps](https://github.com/lucadani7/TurboMoisil#installing). You do not need .NET.
2. Open or create a file whose name ends with `.moi`:

   ```
   function main(): void {
       symbol x;
       print(solve(x ** 2 - 5 * x + 6, 0, x, R));
   }
   ```

3. Press F5. The answer is `[2, 3]`.

Without `moisil`, only the colors, the snippets and the words of the program work. If it is installed but not found, write its full path in the setting `turboMoisil.path`.

Once a day, the extension asks GitHub for the number of the latest version. It sends nothing about you or your programs, and installs nothing. To stop it, turn off the setting `turboMoisil.checkForUpdates`.

The [documentation](https://github.com/lucadani7/TurboMoisil/tree/main/docs) explains the language and all its functions, with examples.

## From the source code

In the main folder of the [repository](https://github.com/lucadani7/TurboMoisil), `./install.sh` (macOS and Linux) or `powershell -ExecutionPolicy Bypass -File install.ps1` (Windows) builds and installs `moisil`. This needs the .NET SDK. Then open the Command Palette, choose **Developer: Install Extension from Location...** and pick the folder `vscode`.

## Colors in Rider

In **Settings | Editor | TextMate Bundles**, add the folder `vscode`.
