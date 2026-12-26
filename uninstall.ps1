# Removes what install.ps1 has installed: moisil.exe, and the VS Code extension. Your programs stay.
$ErrorActionPreference = 'Stop'

$folder = Join-Path $env:LOCALAPPDATA 'Programs\TurboMoisil'
$program = Join-Path $folder 'moisil.exe'
if (Test-Path $program) {
    Remove-Item $program
    Write-Host "Removed $program"
    # Keep the folder if there is anything else in it
    if (-not (Get-ChildItem -Force $folder)) { Remove-Item $folder }
} else {
    Write-Host "Turbo Moisil is not installed in $program"
}

$extension = 'lucadani7.turbo-moisil'
if (-not (Get-Command code -ErrorAction SilentlyContinue)) {
    Write-Host 'VS Code was not found. If you use the extension, uninstall it from the Extensions view'
} elseif ((code --list-extensions) -contains $extension) {
    code --uninstall-extension $extension
}

if (($env:Path -split ';') -contains $folder) {
    Write-Host 'Search for "Edit environment variables for your account" in Start,'
    Write-Host "and remove this folder from Path: $folder"
}
