#!/bin/sh
# Builds Turbo Moisil as one program that does not need .NET, and installs it as ~/.local/bin/moisil
set -e
cd "$(dirname "$0")"

case "$(uname -s)-$(uname -m)" in
    Darwin-arm64) runtime=osx-arm64 ;;
    Darwin-x86_64) runtime=osx-x64 ;;
    Linux-x86_64) runtime=linux-x64 ;;
    Linux-aarch64) runtime=linux-arm64 ;;
    *) echo "This system is not supported by install.sh" >&2; exit 1 ;;
esac

output=TurboMoisil/bin/install
dotnet publish TurboMoisil/TurboMoisil.csproj -c Release -r "$runtime" --self-contained \
    -p:PublishSingleFile=true -p:DebugType=embedded -o "$output"

folder="$HOME/.local/bin"
mkdir -p "$folder"
# Remove the old one first: macOS does not start a signed program that was overwritten
rm -f "$folder/moisil"
cp "$output/TurboMoisil" "$folder/moisil"
echo "Installed $folder/moisil"

case ":$PATH:" in
    *":$folder:"*) ;;
    *)
        echo "To use the command moisil in a terminal, add this line to ~/.zprofile (or ~/.profile) and open a new terminal:"
        # shellcheck disable=SC2016
        echo '  export PATH="$HOME/.local/bin:$PATH"'
        ;;
esac
