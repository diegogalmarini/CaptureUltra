$ErrorActionPreference = "Stop"

$RootDir = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$PythonExe = Join-Path $RootDir ".venv\Scripts\python.exe"
$IconPath = Join-Path $RootDir "assets\capturultra.ico"
$MainPath = Join-Path $RootDir "main.py"

if (-not (Test-Path $PythonExe)) {
    throw "No se encontró el entorno virtual en $PythonExe"
}

if (-not (Test-Path $IconPath)) {
    Write-Host "Generando icono capturultra.ico..."
    & $PythonExe (Join-Path $RootDir "scripts\generate_icon.py")
}

Write-Host "Compilando CapturUltra.exe con PyInstaller..."
Push-Location $RootDir
try {
    & $PythonExe -m PyInstaller `
        --noconfirm `
        --clean `
        --windowed `
        --onedir `
        --name "CapturUltra" `
        --icon $IconPath `
        --add-data "$IconPath;assets" `
        --exclude-module "PySide6.QtWebEngineCore" `
        --exclude-module "PySide6.QtWebEngineWidgets" `
        --exclude-module "PySide6.QtWebEngineQuick" `
        --exclude-module "PySide6.QtPdf" `
        --exclude-module "PySide6.QtPdfWidgets" `
        --exclude-module "PySide6.Qt3DCore" `
        --exclude-module "PySide6.Qt3DRender" `
        --exclude-module "PySide6.QtMultimedia" `
        $MainPath

    if ($LASTEXITCODE -ne 0) {
        throw "PyInstaller falló con código $LASTEXITCODE"
    }
}
finally {
    Pop-Location
}

$ExeOut = Join-Path $RootDir "dist\CapturUltra\CapturUltra.exe"
if (-not (Test-Path $ExeOut)) {
    throw "No se generó $ExeOut"
}
Write-Host "Compilación completada: $ExeOut"
