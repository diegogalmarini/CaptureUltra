$ErrorActionPreference = "Stop"

$Csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $Csc)) {
    throw "No se encontró csc.exe en $Csc"
}

$RootDir = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$VersionFile = Join-Path $RootDir "VERSION"
$AppVersion = if (Test-Path $VersionFile) { (Get-Content $VersionFile -Raw).Trim() } else { "1.1.2" }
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
$TempAsmInfo = Join-Path $env:TEMP ("CaptureUltra_AsmInfo_" + [Guid]::NewGuid().ToString("N") + ".cs")

try {
    @"
using System.Reflection;
[assembly: AssemblyProduct("CaptureUltra")]
[assembly: AssemblyVersion("$AppVersion.0")]
[assembly: AssemblyFileVersion("$AppVersion.0")]
[assembly: AssemblyInformationalVersion("$AppVersion")]
"@ | Set-Content -Path $TempAsmInfo -Encoding UTF8

    $ArgsList = @(
        "/nologo",
        "/target:winexe",
        "/platform:x64",
        "/optimize+",
        "/utf8output",
        "/codepage:65001",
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
    ) + $SourceFiles + @($TempAsmInfo)

    Write-Host "Compilando versión nativa C# de CaptureUltra v$AppVersion..."
    & $Csc @ArgsList
    if ($LASTEXITCODE -ne 0) {
        throw "csc.exe falló con código $LASTEXITCODE"
    }
} finally {
    if (Test-Path $TempAsmInfo) {
        Remove-Item $TempAsmInfo -Force -ErrorAction SilentlyContinue
    }
}

$Hash = (Get-FileHash -Path $OutExe -Algorithm SHA256).Hash.ToLowerInvariant()
$HashLine = "$Hash *CaptureUltra.exe"
Set-Content -Path "$OutExe.sha256" -Value $HashLine -Encoding ASCII

$Info = Get-Item $OutExe
Write-Host ("Compilado correctamente: {0} ({1:N1} KB) SHA256={2}" -f $OutExe, ($Info.Length / 1KB), $Hash)
