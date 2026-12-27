# FileExplorerFix installer.
#   powershell -ExecutionPolicy Bypass -File install.ps1
#   powershell -ExecutionPolicy Bypass -File install.ps1 -Uninstall
param([switch]$Uninstall)

$ErrorActionPreference = 'Stop'
$src   = Join-Path $PSScriptRoot 'FileExplorerFix.exe'
$dir   = Join-Path $env:LOCALAPPDATA 'Programs\FileExplorerFix'
$dst   = Join-Path $dir 'FileExplorerFix.exe'
$tb    = Join-Path $env:APPDATA 'Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar'
$bak   = Join-Path $env:APPDATA 'topbar-taskband\backup'
$order = Join-Path $env:APPDATA 'topbar-pin-order.txt'
$runKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
$wsh   = New-Object -ComObject WScript.Shell

function Restart-Topbar {
    $bar = Get-Process topbar -ErrorAction SilentlyContinue | Select-Object -First 1
    if (-not $bar) { return }
    $path = $bar.Path
    $bar | Stop-Process -Force
    Start-Sleep -Milliseconds 800
    if ($path -and (Test-Path $path)) { Start-Process $path }
    Start-Sleep -Seconds 1
}

function Get-Target($lnk) {
    try { return $wsh.CreateShortcut($lnk).TargetPath } catch { return '' }
}

function Set-Pin($lnk) {
    $w = $wsh.CreateShortcut($lnk)
    $w.TargetPath = $dst
    $w.Arguments = ''
    $w.WorkingDirectory = $dir
    $w.IconLocation = '%windir%\explorer.exe,0'
    $w.WindowStyle = 1
    $w.Save()
}

function Find-Pins {
    $found = @()
    if (-not (Test-Path $tb)) { return $found }
    foreach ($f in Get-ChildItem -Path $tb -Filter *.lnk -ErrorAction SilentlyContinue) {
        $t = Get-Target $f.FullName
        if ($t -and ((Split-Path $t -Leaf) -ieq 'explorer.exe' -or $t -ieq $dst)) { $found += $f.FullName }
    }
    return $found
}

if ($Uninstall) {
    Get-Process FileExplorerFix -ErrorAction SilentlyContinue | Stop-Process -Force
    Remove-ItemProperty -Path $runKey -Name 'FileExplorerFix' -ErrorAction SilentlyContinue
    foreach ($dirPath in @($tb, $bak)) {
        if (-not (Test-Path $dirPath)) { continue }
        foreach ($orig in Get-ChildItem -Path $dirPath -Filter *.orig -ErrorAction SilentlyContinue) {
            $lnk = $orig.FullName.Substring(0, $orig.FullName.Length - 5)
            Move-Item -Path $orig.FullName -Destination $lnk -Force
            Write-Host "Restored: $lnk"
        }
        foreach ($f in Get-ChildItem -Path $dirPath -Filter *.lnk -ErrorAction SilentlyContinue) {
            if ((Get-Target $f.FullName) -ieq $dst) {
                # pin was created by this installer and has no original: remove it
                Remove-Item $f.FullName -Force
                if ($order -and (Test-Path $order)) {
                    $lines = @(Get-Content $order | Where-Object { $_ -ne $f.Name })
                    Set-Content -Path $order -Value $lines -Encoding ASCII
                }
                Write-Host "Removed pin: $($f.FullName)"
            }
        }
    }
    if (Test-Path $dir) { Remove-Item $dir -Recurse -Force }
    Restart-Topbar
    Write-Host 'FileExplorerFix removed. The File Explorer pin is back to the original shortcut.'
    return
}

if (-not (Test-Path $src)) { throw "FileExplorerFix.exe not found next to install.ps1. Build it with build.bat first." }

Get-Process FileExplorerFix -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 300
New-Item -ItemType Directory -Force -Path $dir | Out-Null
Copy-Item $src $dst -Force

$pins = @(Find-Pins)
if ($pins.Count -eq 0) {
    # no File Explorer pin: create one with the standard name the bar uses
    New-Item -ItemType Directory -Force -Path $tb | Out-Null
    $newPin = Join-Path $tb 'File Explorer.lnk'
    Set-Pin $newPin
    $pins = @($newPin)
    if ($order -and (Test-Path $order)) {
        $lines = @(Get-Content $order)
        if ($lines -notcontains 'File Explorer.lnk') {
            Set-Content -Path $order -Value (@('File Explorer.lnk') + $lines) -Encoding ASCII
        }
    }
    Write-Host "Created pin: $newPin"
}

foreach ($pin in $pins) {
    $name = Split-Path $pin -Leaf
    $backupPin = Join-Path $bak $name
    foreach ($target in @($pin, $backupPin)) {
        if (-not (Test-Path $target)) { continue }
        $cur = Get-Target $target
        if ($cur -ieq $dst) { Write-Host "Already set: $target"; continue }
        $orig = "$target.orig"
        if (-not (Test-Path $orig)) { Copy-Item $target $orig -Force }
        Set-Pin $target
        Write-Host "Patched: $target"
    }
}

Restart-Topbar
# run the watchdog at sign-in and start it right now
Set-ItemProperty -Path $runKey -Name 'FileExplorerFix' -Value ('"' + $dst + '" --watch --always')
Start-Process -FilePath $dst -ArgumentList '--watch', '--always' -WindowStyle Hidden
Write-Host "Installed: $dst"
Write-Host 'Now the File Explorer pin on the WinRust bar opens Explorer maximized.'
Write-Host 'If the bar was not running, start it from the WinRust installer or sign out and back in.'
Write-Host 'Uninstall: powershell -ExecutionPolicy Bypass -File install.ps1 -Uninstall'
