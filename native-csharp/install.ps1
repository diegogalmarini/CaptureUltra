param(
    [switch]$NoLaunch,
    [switch]$Rebuild
)

$ErrorActionPreference = "Stop"

$RootDir = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$DistExe = Join-Path $PSScriptRoot "dist\CaptureUltra.exe"
$InstallDir = Join-Path $env:LOCALAPPDATA "Programs\CaptureUltra"
$InstalledExe = Join-Path $InstallDir "CaptureUltra.exe"
$UninstallScript = Join-Path $InstallDir "uninstall.ps1"

$AssetIco = Join-Path $RootDir "assets\capturultra.ico"
$AssetPng = Join-Path $RootDir "assets\capturultra.png"
$LocalIco = Join-Path $PSScriptRoot "captureultra-pulpo.ico"
$LocalPng = Join-Path $PSScriptRoot "captureultra-pulpo.png"
$InstalledIco = Join-Path $InstallDir "captureultra-pulpo.ico"
$InstalledPng = Join-Path $InstallDir "captureultra-pulpo.png"
$AppUserModelId = "CaptureUltra.App"

if ($Rebuild -or (-not (Test-Path $DistExe) -and (Test-Path (Join-Path $PSScriptRoot "build.ps1")))) {
    & (Join-Path $PSScriptRoot "build.ps1")
}
if (-not (Test-Path $DistExe) -and (Test-Path (Join-Path $PSScriptRoot "CaptureUltra.exe"))) {
    $DistExe = Join-Path $PSScriptRoot "CaptureUltra.exe"
}
if (-not (Test-Path $DistExe)) {
    throw "No se encontró CaptureUltra.exe para instalar."
}

Write-Host "Deteniendo instancias previas de CaptureUltra / CapturUltra..."
Get-Process -Name "CaptureUltra", "CapturUltra" -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 300

# Limpieza automática de posible instalación anterior llamada CapturUltra
$LegacyDir = Join-Path $env:LOCALAPPDATA "Programs\CapturUltra"
$LegacyLnk = Join-Path $env:APPDATA "Microsoft\Windows\Start Menu\Programs\CapturUltra.lnk"
if (Test-Path $LegacyDir) { Remove-Item -Path $LegacyDir -Recurse -Force -ErrorAction SilentlyContinue }
if (Test-Path $LegacyLnk) { Remove-Item -Path $LegacyLnk -Force -ErrorAction SilentlyContinue }
Remove-ItemProperty -Path "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run" -Name "CapturUltra" -ErrorAction SilentlyContinue
Remove-Item -Path "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\CapturUltra" -Force -ErrorAction SilentlyContinue
Remove-Item -Path "HKCU:\Software\Classes\AppUserModelId\CapturUltra.Pulpo" -Force -ErrorAction SilentlyContinue

if (Test-Path $InstallDir) {
    Remove-Item -Path $InstallDir -Recurse -Force
}
New-Item -ItemType Directory -Path $InstallDir -Force | Out-Null

Copy-Item -Path $DistExe -Destination $InstalledExe -Force
Copy-Item -Path (Join-Path $PSScriptRoot "uninstall.ps1") -Destination $UninstallScript -Force

if (Test-Path $AssetIco) {
    Copy-Item -Path $AssetIco -Destination $InstalledIco -Force
} elseif (Test-Path $LocalIco) {
    Copy-Item -Path $LocalIco -Destination $InstalledIco -Force
}
if (Test-Path $AssetPng) {
    Copy-Item -Path $AssetPng -Destination $InstalledPng -Force
} elseif (Test-Path $LocalPng) {
    Copy-Item -Path $LocalPng -Destination $InstalledPng -Force
}

$IconLoc = if (Test-Path $InstalledIco) { "$InstalledIco,0" } else { "$InstalledExe,0" }

# Acceso directo en Menú Inicio
$StartMenuDir = Join-Path $env:APPDATA "Microsoft\Windows\Start Menu\Programs"
$ShortcutPath = Join-Path $StartMenuDir "CaptureUltra.lnk"
$WshShell = New-Object -ComObject WScript.Shell
$Shortcut = $WshShell.CreateShortcut($ShortcutPath)
$Shortcut.TargetPath = $InstalledExe
$Shortcut.Arguments = "--minimized"
$Shortcut.WorkingDirectory = $InstallDir
$Shortcut.IconLocation = $IconLoc
$Shortcut.Description = "CaptureUltra - Capturas de pantalla locales con OCR y difuminado"
$Shortcut.Save()

# Inicio automático con Windows (HKCU Run)
$RunKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run"
New-Item -Path $RunKey -Force | Out-Null
Set-ItemProperty -Path $RunKey -Name "CaptureUltra" -Value "`"$InstalledExe`" --minimized"

# Identidad AppUserModelId para notificaciones e icono limpio en Windows 11
$AumidKey = "HKCU:\Software\Classes\AppUserModelId\$AppUserModelId"
New-Item -Path $AumidKey -Force | Out-Null
Set-ItemProperty -Path $AumidKey -Name "DisplayName" -Value "CaptureUltra"
if (Test-Path $InstalledPng) {
    Set-ItemProperty -Path $AumidKey -Name "IconUri" -Value $InstalledPng
}
Set-ItemProperty -Path $AumidKey -Name "IconBackgroundColor" -Value "0"

# Entrada en Aplicaciones instaladas (HKCU Uninstall)
$UninstallKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\CaptureUltra"
New-Item -Path $UninstallKey -Force | Out-Null
Set-ItemProperty -Path $UninstallKey -Name "DisplayName" -Value "CaptureUltra"
Set-ItemProperty -Path $UninstallKey -Name "DisplayVersion" -Value "1.0.3"
Set-ItemProperty -Path $UninstallKey -Name "Publisher" -Value "CaptureUltra"
Set-ItemProperty -Path $UninstallKey -Name "URLInfoAbout" -Value "https://captureultra.com"
Set-ItemProperty -Path $UninstallKey -Name "DisplayIcon" -Value $IconLoc
Set-ItemProperty -Path $UninstallKey -Name "InstallLocation" -Value $InstallDir
Set-ItemProperty -Path $UninstallKey -Name "UninstallString" -Value "powershell.exe -NoProfile -ExecutionPolicy Bypass -File `"$UninstallScript`""
Set-ItemProperty -Path $UninstallKey -Name "NoModify" -Value 1 -Type DWord
Set-ItemProperty -Path $UninstallKey -Name "NoRepair" -Value 1 -Type DWord

# Refrescar caché de iconos de Windows Shell
try {
    Add-Type -Namespace CaptureUltraShell -Name NativeMethods -MemberDefinition @'
[System.Runtime.InteropServices.DllImport("shell32.dll")]
public static extern void SHChangeNotify(int wEventId, int uFlags, System.IntPtr dwItem1, System.IntPtr dwItem2);
'@ -ErrorAction SilentlyContinue
    [CaptureUltraShell.NativeMethods]::SHChangeNotify(0x08000000, 0x0000, [IntPtr]::Zero, [IntPtr]::Zero)
} catch { }
try {
    $ie4u = Join-Path $env:WINDIR "System32\ie4uinit.exe"
    if (Test-Path $ie4u) {
        Start-Process -FilePath $ie4u -ArgumentList "-show" -WindowStyle Hidden -ErrorAction SilentlyContinue
    }
} catch { }

$SizeKb = (Get-Item $InstalledExe).Length / 1KB
Write-Host ("CaptureUltra instalado en {0} ({1:N1} KB)" -f $InstalledExe, $SizeKb)

if (-not $NoLaunch) {
    Write-Host "Iniciando CaptureUltra en segundo plano..."
    Start-Process -FilePath $InstalledExe -ArgumentList "--minimized" -WorkingDirectory $InstallDir
    Start-Sleep -Milliseconds 700
}
