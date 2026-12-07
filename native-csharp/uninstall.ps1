$ErrorActionPreference = "Stop"

$InstallDir = Join-Path $env:LOCALAPPDATA "Programs\CaptureUltra"
$ShortcutPath = Join-Path $env:APPDATA "Microsoft\Windows\Start Menu\Programs\CaptureUltra.lnk"
$RunKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run"
$UninstallKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\CaptureUltra"
$AumidKey = "HKCU:\Software\Classes\AppUserModelId\CaptureUltra.App"

Write-Host "Cerrando CaptureUltra..."
Get-Process -Name "CaptureUltra", "CapturUltra" -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 300

if (Test-Path $RunKey) {
    Remove-ItemProperty -Path $RunKey -Name "CaptureUltra" -ErrorAction SilentlyContinue
    Remove-ItemProperty -Path $RunKey -Name "CapturUltra" -ErrorAction SilentlyContinue
}
foreach ($key in @(
    $UninstallKey,
    $AumidKey,
    "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\CapturUltra",
    "HKCU:\Software\Classes\AppUserModelId\CapturUltra.Pulpo"
)) {
    if (Test-Path $key) {
        Remove-Item -Path $key -Force -ErrorAction SilentlyContinue
    }
}
foreach ($lnk in @(
    $ShortcutPath,
    (Join-Path $env:APPDATA "Microsoft\Windows\Start Menu\Programs\CapturUltra.lnk")
)) {
    if (Test-Path $lnk) {
        Remove-Item -Path $lnk -Force -ErrorAction SilentlyContinue
    }
}

$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
if (Test-Path $InstallDir) {
    if ($ScriptDir -ieq $InstallDir) {
        Start-Process -WindowStyle Hidden -FilePath "cmd.exe" -ArgumentList "/c ping 127.0.0.1 -n 3 > nul & rmdir /s /q `"$InstallDir`""
    } else {
        Remove-Item -Path $InstallDir -Recurse -Force -ErrorAction SilentlyContinue
    }
}

$LegacyDir = Join-Path $env:LOCALAPPDATA "Programs\CapturUltra"
if (Test-Path $LegacyDir) {
    Remove-Item -Path $LegacyDir -Recurse -Force -ErrorAction SilentlyContinue
}

Write-Host "CaptureUltra desinstalado. Tus capturas guardadas no se han eliminado."
