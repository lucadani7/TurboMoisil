# Removes what get.ps1 or install.ps1 has installed: moisil.exe, its folder from Path, and the VS Code extension. Your programs stay.
#   irm https://raw.githubusercontent.com/lucadani7/TurboMoisil/main/uninstall.ps1 | iex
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
# The command code can be missing from Path, although VS Code is installed
$code = (Get-Command code -ErrorAction SilentlyContinue | Select-Object -First 1).Source
foreach ($place in "$env:LOCALAPPDATA\Programs", $env:ProgramFiles) {
    $candidate = "$place\Microsoft VS Code\bin\code.cmd"
    if (-not $code -and (Test-Path $candidate)) { $code = $candidate }
}
if (-not $code) {
    Write-Host 'VS Code was not found. If you use the extension, uninstall it from the Extensions view'
} elseif ((& $code --list-extensions) -contains $extension) {
    & $code --uninstall-extension $extension
}

if (($env:Path -split ';') -contains $folder) {
    # Read without replacing names like %USERPROFILE%, which other programs may have written there
    $key = [Microsoft.Win32.Registry]::CurrentUser.OpenSubKey('Environment', $true)
    $path = [string]$key.GetValue('Path', '', [Microsoft.Win32.RegistryValueOptions]::DoNotExpandEnvironmentNames)
    $rest = ($path -split ';') -ne $folder
    if (@($path -split ';').Count -ne @($rest).Count) {
        $key.SetValue('Path', $rest -join ';', [Microsoft.Win32.RegistryValueKind]::ExpandString)
        # Tells Windows that the variables have changed
        [Environment]::SetEnvironmentVariable('TurboMoisilInstalled', $null, 'User')
        Write-Host "Removed $folder from Path"
    }
    $key.Close()
}
