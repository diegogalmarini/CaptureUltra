param(
    [switch]$NoLaunch,
    [switch]$Rebuild
)

$ErrorActionPreference = "Stop"

$RootDir = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$DistDir = Join-Path $RootDir "dist\CapturUltra"
$DistExe = Join-Path $DistDir "CapturUltra.exe"
$InstallDir = Join-Path $env:LOCALAPPDATA "Programs\CapturUltra"
$InstalledExe = Join-Path $InstallDir "CapturUltra.exe"
$UninstallScript = Join-Path $InstallDir "uninstall.ps1"

if ($Rebuild -or -not (Test-Path $DistExe)) {
    & (Join-Path $PSScriptRoot "build.ps1")
}

Write-Host "Deteniendo instancias activas de CapturUltra (si las hubiera)..."
Get-Process -Name "CapturUltra" -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 400

if (Test-Path $InstallDir) {
    Remove-Item -Path $InstallDir -Recurse -Force
}
New-Item -ItemType Directory -Path $InstallDir -Force | Out-Null

Write-Host "Copiando archivos a $InstallDir..."
Copy-Item -Path (Join-Path $DistDir "*") -Destination $InstallDir -Recurse -Force
Copy-Item -Path (Join-Path $PSScriptRoot "uninstall.ps1") -Destination $UninstallScript -Force

# Acceso directo en Menú Inicio
$StartMenuDir = Join-Path $env:APPDATA "Microsoft\Windows\Start Menu\Programs"
$ShortcutPath = Join-Path $StartMenuDir "CapturUltra.lnk"
$WshShell = New-Object -ComObject WScript.Shell
$Shortcut = $WshShell.CreateShortcut($ShortcutPath)
$Shortcut.TargetPath = $InstalledExe
$Shortcut.Arguments = "--minimized"
$Shortcut.WorkingDirectory = $InstallDir
$Shortcut.IconLocation = "$InstalledExe,0"
$Shortcut.Description = "CapturUltra - Capturas de pantalla locales"
$Shortcut.Save()

# Registro de inicio automático con Windows (HKCU Run)
$RunKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run"
New-Item -Path $RunKey -Force | Out-Null
Set-ItemProperty -Path $RunKey -Name "CapturUltra" -Value "`"$InstalledExe`" --minimized"

# Entrada en Aplicaciones instaladas (HKCU Uninstall)
$UninstallKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\CapturUltra"
New-Item -Path $UninstallKey -Force | Out-Null
Set-ItemProperty -Path $UninstallKey -Name "DisplayName" -Value "CapturUltra"
Set-ItemProperty -Path $UninstallKey -Name "DisplayVersion" -Value "1.0.0"
Set-ItemProperty -Path $UninstallKey -Name "Publisher" -Value "CapturUltra Local"
Set-ItemProperty -Path $UninstallKey -Name "DisplayIcon" -Value "$InstalledExe,0"
Set-ItemProperty -Path $UninstallKey -Name "InstallLocation" -Value $InstallDir
Set-ItemProperty -Path $UninstallKey -Name "UninstallString" -Value "powershell.exe -NoProfile -ExecutionPolicy Bypass -File `"$UninstallScript`""
Set-ItemProperty -Path $UninstallKey -Name "NoModify" -Value 1 -Type DWord
Set-ItemProperty -Path $UninstallKey -Name "NoRepair" -Value 1 -Type DWord

Write-Host "CapturUltra instalado correctamente en $InstallDir"

if (-not $NoLaunch) {
    Write-Host "Iniciando CapturUltra en segundo plano..."
    Start-Process -FilePath $InstalledExe -ArgumentList "--minimized" -WorkingDirectory $InstallDir
    Start-Sleep -Milliseconds 800
}
