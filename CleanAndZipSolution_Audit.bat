@echo off
setlocal
title VIA Workbench - Audit ZIP erstellen

REM =====================================================================
REM  CleanAndZipSolution.bat
REM
REM  Dieses Script ins ROOT-Verzeichnis der Solution legen.
REM
REM  Es loescht NUR eindeutig regenerierbare Entwicklungs-/Build-Daten:
REM    - bin
REM    - obj
REM    - .vs
REM    - TestResults
REM    - BenchmarkDotNet.Artifacts
REM    - .TestResults
REM
REM  Zusaetzlich werden typische temporaere/Backup-Dateien nicht ins ZIP
REM  aufgenommen.
REM
REM  WICHTIG:
REM    - .git wird NICHT geloescht, aber NICHT mitgezippt.
REM    - Quellcode, Tests, docs, .gitignore, *.sln/*.slnx, *.csproj,
REM      Directory.Build.*, Directory.Packages.props, global.json,
REM      Ressourcen und Konfigurationen bleiben erhalten.
REM
REM  Das ZIP wird EINE EBENE UEBER der Solution abgelegt.
REM =====================================================================

set "ROOT=%~dp0"
if "%ROOT:~-1%"=="\" set "ROOT=%ROOT:~0,-1%"

echo.
echo ============================================================
echo VIA Workbench - Audit ZIP
echo ============================================================
echo.
echo Solution:
echo %ROOT%
echo.

echo [1/3] Loesche regenerierbare Verzeichnisse ...

powershell.exe -NoProfile -ExecutionPolicy Bypass -Command ^
  "$ErrorActionPreference = 'Stop';" ^
  "$root = [System.IO.Path]::GetFullPath('%ROOT%');" ^
  "$names = @('bin','obj','.vs','TestResults','.TestResults','BenchmarkDotNet.Artifacts');" ^
  "$dirs = Get-ChildItem -LiteralPath $root -Directory -Recurse -Force -ErrorAction SilentlyContinue |" ^
  "  Where-Object { $names -contains $_.Name } |" ^
  "  Sort-Object { $_.FullName.Length } -Descending;" ^
  "foreach ($dir in $dirs) {" ^
  "  Write-Host ('  Loesche: ' + $dir.FullName);" ^
  "  Remove-Item -LiteralPath $dir.FullName -Recurse -Force -ErrorAction Stop;" ^
  "}"

if errorlevel 1 (
    echo.
    echo FEHLER: Nicht alle regenerierbaren Ordner konnten geloescht werden.
    echo Eventuell laeuft Visual Studio oder ein Test-/Build-Prozess noch.
    pause
    exit /b 1
)

echo.
echo [2/3] Loesche typische temporaere Dateien ...

powershell.exe -NoProfile -ExecutionPolicy Bypass -Command ^
  "$ErrorActionPreference = 'Stop';" ^
  "$root = [System.IO.Path]::GetFullPath('%ROOT%');" ^
  "$patterns = @('*.user','*.suo','*.tmp','*.temp','*.bak','*.orig','*.rej','*.log');" ^
  "foreach ($pattern in $patterns) {" ^
  "  Get-ChildItem -LiteralPath $root -File -Recurse -Force -Filter $pattern -ErrorAction SilentlyContinue | ForEach-Object {" ^
  "    Write-Host ('  Loesche: ' + $_.FullName);" ^
  "    Remove-Item -LiteralPath $_.FullName -Force -ErrorAction Stop;" ^
  "  }" ^
  "}"

if errorlevel 1 (
    echo.
    echo FEHLER: Temporaere Dateien konnten nicht vollstaendig geloescht werden.
    pause
    exit /b 1
)

echo.
echo [3/3] Erstelle kompaktes Audit-ZIP ...

powershell.exe -NoProfile -ExecutionPolicy Bypass -Command ^
  "$ErrorActionPreference = 'Stop';" ^
  "$root = [System.IO.Path]::GetFullPath('%ROOT%');" ^
  "$parent = Split-Path -Parent $root;" ^
  "$name = Split-Path -Leaf $root;" ^
  "$stamp = Get-Date -Format 'yyyyMMdd-HHmmss';" ^
  "$zip = Join-Path $parent ($name + '_AUDIT_' + $stamp + '.zip');" ^
  "$staging = Join-Path $env:TEMP ('VIA_AUDIT_' + [guid]::NewGuid().ToString('N'));" ^
  "New-Item -ItemType Directory -Path $staging | Out-Null;" ^
  "try {" ^
  "  Get-ChildItem -LiteralPath $root -Force | Where-Object {" ^
  "    $_.Name -ne '.git' -and" ^
  "    $_.Name -ne '.vs' -and" ^
  "    $_.Name -notlike '*.zip'" ^
  "  } | ForEach-Object {" ^
  "    Copy-Item -LiteralPath $_.FullName -Destination $staging -Recurse -Force;" ^
  "  };" ^
  "  Compress-Archive -Path (Join-Path $staging '*') -DestinationPath $zip -CompressionLevel Optimal -Force;" ^
  "} finally {" ^
  "  if (Test-Path -LiteralPath $staging) {" ^
  "    Remove-Item -LiteralPath $staging -Recurse -Force -ErrorAction SilentlyContinue;" ^
  "  }" ^
  "}" ^
  "Write-Host '';" ^
  "Write-Host ('ZIP erstellt: ' + $zip);"

if errorlevel 1 (
    echo.
    echo FEHLER beim Erstellen des ZIP-Archivs.
    pause
    exit /b 1
)

echo.
echo ============================================================
echo Fertig.
echo Das ZIP enthaelt alles, was fuer den Audit relevant ist,
echo aber keine Build-/IDE-/Test-Cache-Daten und kein .git.
echo ============================================================
echo.
pause
