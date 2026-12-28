#!/bin/sh
# Removes what get.sh or install.sh has installed: ~/.local/bin/moisil, and the VS Code extension. Your programs stay.
#   curl -fsSL https://raw.githubusercontent.com/lucadani7/TurboMoisil/main/uninstall.sh | sh
set -e

program="$HOME/.local/bin/moisil"
if [ -e "$program" ]; then
    rm "$program"
    echo "Removed $program"
else
    echo "Turbo Moisil is not installed in $program"
fi

extension=lucadani7.turbo-moisil
# On a Mac, the command code is often only inside the application
code=$(command -v code || true)
for application in "/Applications/Visual Studio Code.app" "$HOME/Applications/Visual Studio Code.app"; do
    if [ -z "$code" ] && [ -x "$application/Contents/Resources/app/bin/code" ]; then
        code="$application/Contents/Resources/app/bin/code"
    fi
done
if [ -z "$code" ]; then
    echo "VS Code was not found. If you use the extension, uninstall it from the Extensions view"
elif "$code" --list-extensions < /dev/null | grep -qix "$extension"; then
    # Without the warnings that VS Code prints about its own code
    if "$code" --uninstall-extension "$extension" < /dev/null > /dev/null 2>&1; then
        echo "Removed the extension for VS Code"
    else
        echo "The extension for VS Code was not removed. Uninstall Turbo Moisil from the Extensions view"
    fi
fi

# The line that get.sh added to PATH, unless other programs use the same folder by now
mark='# Added for Turbo Moisil'
for profile in "$HOME/.zprofile" "$HOME/.profile"; do
    grep -qsF "$mark" "$profile" || continue
    if [ -n "$(ls -A "$HOME/.local/bin" 2> /dev/null)" ]; then
        echo "Other programs are in ~/.local/bin, so it stays in PATH, in $profile"
    else
        copy=$(mktemp)
        # Written back into the same file, which keeps its permissions
        awk -v mark="$mark" '$0 == mark { getline; next } { print }' "$profile" > "$copy" && cat "$copy" > "$profile"
        rm "$copy"
        echo "Removed ~/.local/bin from PATH, in $profile"
    fi
done
