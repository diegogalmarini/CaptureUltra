$ErrorActionPreference = "Stop"

$InstallDir = Join-Path $env:LOCALAPPDATA "Programs\CapturUltra"
$ShortcutPath = Join-Path $env:APPDATA "Microsoft\Windows\Start Menu\Programs\CapturUltra.lnk"
$RunKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run"
$UninstallKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\CapturUltra"

Write-Host "Cerrando CapturUltra..."
Get-Process -Name "CapturUltra" -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 400

if (Test-Path $RunKey) {
    Remove-ItemProperty -Path $RunKey -Name "CapturUltra" -ErrorAction SilentlyContinue
}
if (Test-Path $UninstallKey) {
    Remove-Item -Path $UninstallKey -Force -ErrorAction SilentlyContinue
}
if (Test-Path $ShortcutPath) {
    Remove-Item -Path $ShortcutPath -Force -ErrorAction SilentlyContinue
}

# Si este script se ejecuta desde dentro de $InstallDir, programar borrado tras salir
$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
if (Test-Path $InstallDir) {
    if ($ScriptDir -ieq $InstallDir) {
        Start-Process -WindowStyle Hidden -FilePath "cmd.exe" -ArgumentList "/c ping 127.0.0.1 -n 3 > nul & rmdir /s /q `"$InstallDir`""
    } else {
        Remove-Item -Path $InstallDir -Recurse -Force -ErrorAction SilentlyContinue
    }
}

Write-Host "CapturUltra desinstalado. Tus capturas guardadas no se han eliminado."
