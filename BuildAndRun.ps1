$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location -LiteralPath $root

Write-Host "Restore ..." -ForegroundColor Cyan
dotnet restore .\ChatABC.slnx
if ($LASTEXITCODE -ne 0) { throw "Restore fehlgeschlagen." }

Write-Host "Debug-Build ..." -ForegroundColor Cyan
dotnet build .\ChatABC.slnx -c Debug --no-restore
if ($LASTEXITCODE -ne 0) { throw "Debug-Build fehlgeschlagen." }

Write-Host "Selbsttest ..." -ForegroundColor Cyan
& ".\bin\Debug\net10.0-windows\ChatABC.exe" --self-test
if ($LASTEXITCODE -ne 0) { throw "Selbsttest fehlgeschlagen." }

Write-Host "Release-Build ..." -ForegroundColor Cyan
dotnet build .\ChatABC.slnx -c Release --no-restore
if ($LASTEXITCODE -ne 0) { throw "Release-Build fehlgeschlagen." }

if (Get-Command git -ErrorAction SilentlyContinue) {
    $insideWorkTree = git rev-parse --is-inside-work-tree 2>$null
    if ($LASTEXITCODE -eq 0 -and $insideWorkTree -eq "true") {
        git diff --check
        if ($LASTEXITCODE -ne 0) { throw "git diff --check ist fehlgeschlagen." }
    }
}

Write-Host "Starte Debug-EXE ..." -ForegroundColor Green
& ".\bin\Debug\net10.0-windows\ChatABC.exe"
