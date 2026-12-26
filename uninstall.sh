#!/bin/sh
# Removes what install.sh has installed: ~/.local/bin/moisil, and the VS Code extension. Your programs stay.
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
elif "$code" --list-extensions | grep -qix "$extension"; then
    "$code" --uninstall-extension "$extension"
fi

echo "If you added ~/.local/bin to PATH only for moisil, you can remove that line from ~/.zprofile (or ~/.profile)"
