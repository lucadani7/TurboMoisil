# Installing Turbo Moisil

The [main page](../README.md#installing) has the short way: one line in a terminal. This page tells what that line does, how to undo it, and how to install without it.

## What the installer does

[get.sh](../get.sh), for Mac and Linux, and [get.ps1](../get.ps1), for Windows, are short, so you can read them before you run them. They:

1. download the program from the [latest release](https://github.com/lucadani7/TurboMoisil/releases/latest)
2. check that it starts, and put it in `~/.local/bin` or in `%LOCALAPPDATA%\Programs\TurboMoisil`
3. install the extension, if VS Code is on the computer
4. add the folder of the program to `PATH`, so that `moisil hello.moi` works in a new terminal

They do not need an administrator, and change nothing else. If something does not work, the version that you had stays.

## If the system blocks the program

Turbo Moisil is not signed: a signature that Windows and macOS trust is made with a certificate, which the project does not have yet. With the installer there should be no question about it, but some computers block every program without a signature:

- **Windows 11 with Smart App Control:** a message says that a part of the program was blocked. You can see if it is on in **Windows Security | App & browser control**.
- **An antivirus, or the rules of a school or a company:** ask the person who takes care of the computer to allow `moisil`.

We do not recommend turning off a protection only for Turbo Moisil. Please open an [issue](https://github.com/lucadani7/TurboMoisil/issues) instead: if this happens to many people, a signature becomes more important.

## Uninstalling

**Windows,** in PowerShell:

```
irm https://raw.githubusercontent.com/lucadani7/TurboMoisil/main/uninstall.ps1 | iex
```

**Mac and Linux:**

```
curl -fsSL https://raw.githubusercontent.com/lucadani7/TurboMoisil/main/uninstall.sh | sh
```

This removes the program, the extension, and the folder from `PATH`. Your own programs are not deleted.

## By hand

Download the file for your system from the [latest release](https://github.com/lucadani7/TurboMoisil/releases/latest):

| System | File |
|---|---|
| Windows | `moisil-windows-x64.exe` |
| Mac with an Apple processor (M1 or newer) | `moisil-macos-arm64` |
| Mac with an Intel processor | `moisil-macos-x64` |
| Linux | `moisil-linux-x64`, or `moisil-linux-arm64` for an ARM processor |

Then put it where the extension looks for it.

**Windows,** in PowerShell:

```
mkdir -Force "$env:LOCALAPPDATA\Programs\TurboMoisil"
mv "$HOME\Downloads\moisil-windows-x64.exe" "$env:LOCALAPPDATA\Programs\TurboMoisil\moisil.exe"
```

**Mac and Linux,** with the name of your file instead of `moisil-macos-arm64`:

```
mkdir -p ~/.local/bin
mv ~/Downloads/moisil-macos-arm64 ~/.local/bin/moisil
chmod +x ~/.local/bin/moisil
```

The program is not signed, so the first start may show a warning if it was downloaded with a browser. On Windows, choose **More info** and **Run anyway**. On a Mac, open **System Settings | Privacy & Security** and choose **Open Anyway**.

In VS Code, open **Extensions**, search for **Turbo Moisil** and choose **Install**. It is also in the [Marketplace](https://marketplace.visualstudio.com/items?itemName=lucadani7.turbo-moisil).

To write only `moisil hello.moi` in a terminal, add the folder to `PATH`:

- **Windows:** search for **Edit environment variables for your account** in Start, and add `%LOCALAPPDATA%\Programs\TurboMoisil` to **Path**.
- **Mac:** `echo 'export PATH="$HOME/.local/bin:$PATH"' >> ~/.zprofile`
- **Linux:** `echo 'export PATH="$HOME/.local/bin:$PATH"' >> ~/.profile`

## From the source code

This is only for those who want to change Turbo Moisil itself. It needs the [.NET 11 SDK](https://dotnet.microsoft.com/download) or newer. In the folder of the repository:

- Mac and Linux: `./install.sh`
- Windows: `powershell -ExecutionPolicy Bypass -File install.ps1`

More for contributors is in [CONTRIBUTING.md](../CONTRIBUTING.md).
