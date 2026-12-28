# Installs the latest release of Turbo Moisil on Windows, or updates it. In PowerShell:
#   irm https://raw.githubusercontent.com/lucadani7/TurboMoisil/main/get.ps1 | iex
# It downloads one program, moisil.exe, adds its folder to Path, and installs the VS Code extension.

# In a function, so that nothing here stays in the terminal, and nothing runs if only a part of this file arrives
function Install-TurboMoisil {
    $ErrorActionPreference = 'Stop'
    $ProgressPreference = 'SilentlyContinue' # the progress bar makes old versions of PowerShell very slow
    [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12

    $folder = Join-Path $env:LOCALAPPDATA 'Programs\TurboMoisil'
    $program = Join-Path $folder 'moisil.exe'
    $new = Join-Path $folder 'moisil-new.exe'
    New-Item -ItemType Directory -Force -Path $folder | Out-Null
    try {
        Write-Host 'Downloading moisil-windows-x64.exe...'
        Invoke-WebRequest -UseBasicParsing -Uri 'https://github.com/lucadani7/TurboMoisil/releases/latest/download/moisil-windows-x64.exe' -OutFile $new

        # The old version is replaced only by one that works here
        & $new --functions | Out-Null
        if ($LASTEXITCODE -ne 0) { throw 'the downloaded program does not start on this system' }
        Move-Item -Force $new $program
        Write-Host "Installed $program"
    } catch {
        Write-Host "Turbo Moisil was not installed: $($_.Exception.Message)" -ForegroundColor Red
        Write-Host 'Check the Internet connection, close the programs that use moisil, and try again'
        return
    } finally {
        if (Test-Path $new) { Remove-Item $new }
    }

    # The command code can be missing from Path, although VS Code is installed
    $code = (Get-Command code -ErrorAction SilentlyContinue | Select-Object -First 1).Source
    foreach ($place in "$env:LOCALAPPDATA\Programs", $env:ProgramFiles) {
        $candidate = "$place\Microsoft VS Code\bin\code.cmd"
        if (-not $code -and (Test-Path $candidate)) { $code = $candidate }
    }
    if ($code) {
        & $code --install-extension lucadani7.turbo-moisil --force | Out-Null
        if ($LASTEXITCODE -eq 0) { Write-Host 'Installed the extension for VS Code' }
        else { Write-Host 'The extension for VS Code was not installed. Search for Turbo Moisil in the Extensions view' }
    }

    if (($env:Path -split ';') -notcontains $folder) {
        # Read without replacing names like %USERPROFILE%, which other programs may have written there
        $key = [Microsoft.Win32.Registry]::CurrentUser.OpenSubKey('Environment', $true)
        $path = [string]$key.GetValue('Path', '', [Microsoft.Win32.RegistryValueOptions]::DoNotExpandEnvironmentNames)
        if (($path -split ';') -notcontains $folder) {
            $key.SetValue('Path', (@($path.TrimEnd(';'), $folder) -ne '') -join ';', [Microsoft.Win32.RegistryValueKind]::ExpandString)
            # Tells Windows that the variables have changed
            [Environment]::SetEnvironmentVariable('TurboMoisilInstalled', $null, 'User')
            Write-Host "Added $folder to Path"
        }
        $key.Close()
        $env:Path = "$env:Path;$folder"
    }
    if ($code) {
        Write-Host 'Done. In VS Code, create a file named hello.moi, and press F5 to run it'
    } else {
        Write-Host 'Done. Write a program in any text editor, for example hello.moi, and run it with: moisil hello.moi'
        Write-Host 'Colors, errors while you type and a Run button need VS Code: https://code.visualstudio.com'
        Write-Host 'If you install it, search for Turbo Moisil in the Extensions view, or run this again'
    }
}

Install-TurboMoisil
