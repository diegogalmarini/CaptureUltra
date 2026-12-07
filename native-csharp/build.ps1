$ErrorActionPreference = "Stop"

$Csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $Csc)) {
    throw "No se encontró csc.exe en $Csc"
}

$RootDir = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$SrcDir = Join-Path $PSScriptRoot "src"
$DistDir = Join-Path $PSScriptRoot "dist"
$OutExe = Join-Path $DistDir "CaptureUltra.exe"
$IconPath = Join-Path $RootDir "assets\capturultra.ico"
$ManifestPath = Join-Path $PSScriptRoot "app.manifest"

if (-not (Test-Path $DistDir)) {
    New-Item -ItemType Directory -Path $DistDir -Force | Out-Null
}

$Fw = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$Wm = "C:\Windows\System32\WinMetadata"

$SourceFiles = Get-ChildItem -Path $SrcDir -Filter "*.cs" | ForEach-Object { $_.FullName }

$ArgsList = @(
    "/nologo",
    "/target:winexe",
    "/platform:x64",
    "/optimize+",
    "/utf8output",
    "/out:$OutExe",
    "/win32icon:$IconPath",
    "/win32manifest:$ManifestPath",
    "/r:$Fw\System.dll",
    "/r:$Fw\System.Core.dll",
    "/r:$Fw\System.Drawing.dll",
    "/r:$Fw\System.Windows.Forms.dll",
    "/r:$Fw\System.Web.Extensions.dll",
    "/r:$Fw\System.Runtime.dll",
    "/r:$Fw\System.Threading.Tasks.dll",
    "/r:$Fw\System.Runtime.InteropServices.WindowsRuntime.dll",
    "/r:$Wm\Windows.Foundation.winmd",
    "/r:$Wm\Windows.Globalization.winmd",
    "/r:$Wm\Windows.Graphics.winmd",
    "/r:$Wm\Windows.Media.winmd",
    "/r:$Wm\Windows.Storage.winmd"
) + $SourceFiles

Write-Host "Compilando versión nativa C# de CaptureUltra..."
& $Csc @ArgsList
if ($LASTEXITCODE -ne 0) {
    throw "csc.exe falló con código $LASTEXITCODE"
}

$Hash = (Get-FileHash -Path $OutExe -Algorithm SHA256).Hash.ToLowerInvariant()
$HashLine = "$Hash *CaptureUltra.exe"
Set-Content -Path "$OutExe.sha256" -Value $HashLine -Encoding ASCII

$Info = Get-Item $OutExe
Write-Host ("Compilado correctamente: {0} ({1:N1} KB) SHA256={2}" -f $OutExe, ($Info.Length / 1KB), $Hash)
