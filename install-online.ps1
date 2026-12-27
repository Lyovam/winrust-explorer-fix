# Online installer for FileExplorerFix.
# Downloads FileExplorerFix.exe and install.ps1 from GitHub and runs the installer.
#   irm https://raw.githubusercontent.com/Lyovam/winrust-explorer-fix/main/install-online.ps1 | iex
# Uninstall (after a normal install): run install.ps1 -Uninstall from %LOCALAPPDATA%\Programs\FileExplorerFix
$ErrorActionPreference = 'Stop'
$base = 'https://raw.githubusercontent.com/Lyovam/winrust-explorer-fix/main'
$tmp = Join-Path $env:TEMP ('FileExplorerFix-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force -Path $tmp | Out-Null
try {
    Invoke-WebRequest "$base/FileExplorerFix.exe" -OutFile (Join-Path $tmp 'FileExplorerFix.exe') -UseBasicParsing
    Invoke-WebRequest "$base/install.ps1" -OutFile (Join-Path $tmp 'install.ps1') -UseBasicParsing
    $p = Start-Process powershell -ArgumentList @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', (Join-Path $tmp 'install.ps1')) -Wait -PassThru -NoNewWindow
    Write-Host "Installer exit code: $($p.ExitCode)"
}
finally {
    Remove-Item $tmp -Recurse -Force -ErrorAction SilentlyContinue
}
