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
