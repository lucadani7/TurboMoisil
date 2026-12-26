# Turbo Moisil for VS Code

Colors, errors while you type, completion, signatures and a Run button (F5) for `.moi` programs.

## Installing

The GitHub releases have ready-made programs and this extension as `turbo-moisil.vsix`. To install from the source code instead:

1. In the main folder of the repository, build and install the program `moisil`. This needs the .NET SDK.
   - macOS and Linux: `./install.sh`
   - Windows: `powershell -ExecutionPolicy Bypass -File install.ps1`
2. In VS Code, open the Command Palette, choose **Developer: Install Extension from Location...** and pick this folder.
3. Open a `.moi` file.

If the extension does not find `moisil`, write its full path in the setting `turboMoisil.path`.

## Colors in Rider

In **Settings | Editor | TextMate Bundles**, add this folder.
