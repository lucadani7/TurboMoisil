#!/bin/sh
# Installs the latest release of Turbo Moisil on macOS and Linux, or updates it:
#   curl -fsSL https://raw.githubusercontent.com/lucadani7/TurboMoisil/main/get.sh | sh
# It downloads one program to ~/.local/bin/moisil, adds this folder to PATH, and installs the VS Code extension.
set -e

fail() {
    echo "Turbo Moisil was not installed: $1" >&2
    exit 1
}

add_to_path() {
    case ":$PATH:" in
        *":$folder:"*) return ;;
    esac
    case "$(uname -s)" in
        Darwin) profile="$HOME/.zprofile"; when="open a new one" ;;
        *) profile="$HOME/.profile"; when="log in again" ;;
    esac
    line='export PATH="$HOME/.local/bin:$PATH"'
    if ! grep -qsF "$line" "$profile"; then
        printf '\n# Added for Turbo Moisil\n%s\n' "$line" >> "$profile"
        echo "Added ~/.local/bin to PATH, in $profile"
    fi
    echo "To use the command moisil in a terminal, $when"
}

install_extension() {
    hasCode=yes
    # On a Mac, the command code is often only inside the application
    code=$(command -v code || true)
    for application in "/Applications/Visual Studio Code.app" "$HOME/Applications/Visual Studio Code.app"; do
        if [ -z "$code" ] && [ -x "$application/Contents/Resources/app/bin/code" ]; then
            code="$application/Contents/Resources/app/bin/code"
        fi
    done
    if [ -z "$code" ]; then
        hasCode=no
    elif "$code" --install-extension lucadani7.turbo-moisil --force < /dev/null > /dev/null 2>&1; then
        echo "Installed the extension for VS Code"
    else
        echo "The extension for VS Code was not installed. Search for Turbo Moisil in the Extensions view"
    fi
}

# In a function, so that nothing runs if only a part of this file arrives
main() {
    case "$(uname -s)-$(uname -m)" in
        Darwin-arm64) file=moisil-macos-arm64 ;;
        Darwin-x86_64) file=moisil-macos-x64 ;;
        Linux-x86_64) file=moisil-linux-x64 ;;
        Linux-aarch64 | Linux-arm64) file=moisil-linux-arm64 ;;
        *) fail "there is no program for $(uname -s) on $(uname -m)" ;;
    esac

    folder="$HOME/.local/bin"
    mkdir -p "$folder"
    new="$folder/.moisil-new"
    trap 'rm -f "$new"' EXIT
    echo "Downloading $file..."
    curl -fL --progress-bar -o "$new" "https://github.com/lucadani7/TurboMoisil/releases/latest/download/$file" \
        || fail "the download did not work. Check the Internet connection and try again"
    chmod +x "$new"

    # The old version is replaced only by one that works here
    "$new" --functions > /dev/null 2>&1 < /dev/null || fail "the downloaded program does not start on this system"
    mv -f "$new" "$folder/moisil"
    echo "Installed $folder/moisil"

    install_extension
    add_to_path
    if [ "$hasCode" = yes ]; then
        echo "Done. In VS Code, create a file named hello.moi, and press F5 to run it"
    else
        echo "Done. Write a program in any text editor, for example hello.moi, and run it with: moisil hello.moi"
        echo "Colors, errors while you type and a Run button need VS Code: https://code.visualstudio.com"
        echo "If you install it, search for Turbo Moisil in the Extensions view, or run this again"
    fi
}

main
