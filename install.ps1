# Builds Turbo Moisil as one program that does not need .NET, and installs it as moisil.exe
$ErrorActionPreference = 'Stop'

$runtime = if ($env:PROCESSOR_ARCHITECTURE -eq 'ARM64') { 'win-arm64' } else { 'win-x64' }
$project = Join-Path $PSScriptRoot 'TurboMoisil\TurboMoisil.csproj'
$output = Join-Path $PSScriptRoot 'TurboMoisil\bin\install'

dotnet publish $project -c Release -r $runtime --self-contained '-p:PublishSingleFile=true' '-p:DebugType=embedded' -o $output
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$folder = Join-Path $env:LOCALAPPDATA 'Programs\TurboMoisil'
New-Item -ItemType Directory -Force -Path $folder | Out-Null
Copy-Item -Force (Join-Path $output 'TurboMoisil.exe') (Join-Path $folder 'moisil.exe')
Write-Host "Installed $folder\moisil.exe"

if (($env:Path -split ';') -notcontains $folder) {
    Write-Host 'To use the command moisil in a terminal, search for "Edit environment variables for your account" in Start,'
    Write-Host "add this folder to Path, and open a new terminal: $folder"
}
