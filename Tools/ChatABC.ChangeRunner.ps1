#requires -Version 7.0
[CmdletBinding()]
param(
    [Parameter(Position = 0)]
    [string]$PackagePath,

    [switch]$SelfTest,

    [switch]$SkipLaunch
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Fail([string]$Message) {
    throw $Message
}

function Normalize-Root([string]$Path) {
    return [IO.Path]::GetFullPath($Path).TrimEnd('\', '/')
}

function Paths-Equal([string]$Left, [string]$Right) {
    return [StringComparer]::OrdinalIgnoreCase.Equals(
        (Normalize-Root $Left),
        (Normalize-Root $Right))
}

function Get-Sha256([string]$Path) {
    return (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()
}

function Assert-SafeRelativePath([string]$RelativePath) {
    if ([string]::IsNullOrWhiteSpace($RelativePath) -or
        [IO.Path]::IsPathRooted($RelativePath)) {
        Fail "Unsicherer relativer Pfad: '$RelativePath'."
    }

    $parts = $RelativePath.Replace('\', '/').Split(
        '/',
        [StringSplitOptions]::RemoveEmptyEntries)

    if ($parts.Count -eq 0 -or $parts | Where-Object { $_ -in @('.', '..') }) {
        Fail "Unsicherer relativer Pfad: '$RelativePath'."
    }
}

function Resolve-InRoot([string]$Root, [string]$RelativePath) {
    Assert-SafeRelativePath $RelativePath

    $full = [IO.Path]::GetFullPath(
        (Join-Path $Root ($RelativePath.Replace('/', [IO.Path]::DirectorySeparatorChar))))

    $rootPrefix = (Normalize-Root $Root) + [IO.Path]::DirectorySeparatorChar
    if (-not $full.StartsWith($rootPrefix, [StringComparison]::OrdinalIgnoreCase)) {
        Fail "Pfad liegt außerhalb des erlaubten Roots: '$RelativePath'."
    }

    return $full
}

function Read-Manifest([string]$ManifestPath) {
    if (-not (Test-Path -LiteralPath $ManifestPath -PathType Leaf)) {
        Fail "Manifest fehlt: $ManifestPath"
    }

    $manifest = Get-Content -LiteralPath $ManifestPath -Raw | ConvertFrom-Json

    foreach ($name in @(
        'schema',
        'workspaceId',
        'workspaceRoot',
        'expectedBranch',
        'expectedHead',
        'solution',
        'debugExe',
        'selfTestLog',
        'allowedFiles',
        'expectedFiles',
        'replacementFiles')) {
        if ($null -eq $manifest.$name) {
            Fail "Manifest-Feld fehlt: $name"
        }
    }

    if ($manifest.schema -ne 'chatabc.change-package/v2') {
        Fail "Unbekanntes Manifest-Schema: '$($manifest.schema)'."
    }

    return $manifest
}

function Normalize-RelativePath([string]$RelativePath) {
    Assert-SafeRelativePath $RelativePath
    return $RelativePath.Replace('\', '/')
}

function Assert-ExactFileSet(
    [string[]]$Actual,
    [object[]]$Expected,
    [string]$ErrorMessage) {

    $actualNormalized = @(
        $Actual |
        ForEach-Object { Normalize-RelativePath ([string]$_) } |
        Sort-Object -Unique
    )

    $expectedNormalized = @(
        $Expected |
        ForEach-Object { Normalize-RelativePath ([string]$_) } |
        Sort-Object -Unique
    )

    if ($actualNormalized.Count -ne $expectedNormalized.Count) {
        Fail $ErrorMessage
    }

    for ($index = 0; $index -lt $actualNormalized.Count; $index++) {
        if (-not [StringComparer]::OrdinalIgnoreCase.Equals(
            $actualNormalized[$index],
            $expectedNormalized[$index])) {
            Fail $ErrorMessage
        }
    }
}

function Get-PackageFilePaths([string]$FilesRoot) {
    if (-not (Test-Path -LiteralPath $FilesRoot -PathType Container)) {
        Fail "Paketverzeichnis 'files' fehlt: $FilesRoot"
    }

    $normalizedRoot = Normalize-Root $FilesRoot
    $prefixLength = $normalizedRoot.Length + 1

    return @(
        Get-ChildItem -LiteralPath $normalizedRoot -Recurse -File |
        ForEach-Object {
            if (($_.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) {
                Fail "Reparse-Point ist im Change-Paket nicht erlaubt: '$($_.FullName)'."
            }

            Normalize-RelativePath $_.FullName.Substring($prefixLength)
        } |
        Sort-Object -Unique
    )
}

function Assert-ExpectedFiles([string]$Root, [object[]]$ExpectedFiles) {
    $seen = [Collections.Generic.HashSet[string]]::new(
        [StringComparer]::OrdinalIgnoreCase)

    foreach ($item in $ExpectedFiles) {
        if ($null -eq $item.path -or $null -eq $item.exists) {
            Fail 'expectedFiles enthält einen unvollständigen Eintrag.'
        }

        $relative = Normalize-RelativePath ([string]$item.path)
        if (-not $seen.Add($relative)) {
            Fail "expectedFiles enthält den Pfad mehrfach: '$relative'."
        }

        $path = Resolve-InRoot $Root $relative
        $exists = Test-Path -LiteralPath $path -PathType Leaf

        if ([bool]$item.exists -ne $exists) {
            Fail "Dateizustand weicht ab: '$relative'."
        }

        if ($exists) {
            if ([string]::IsNullOrWhiteSpace([string]$item.sha256)) {
                Fail "SHA-256 fehlt für '$relative'."
            }

            $actualHash = Get-Sha256 $path
            if (-not [StringComparer]::OrdinalIgnoreCase.Equals(
                $actualHash,
                [string]$item.sha256)) {
                Fail "Datei wurde seit Paketerstellung geändert: '$relative'."
            }
        }
    }
}

function Assert-ReplacementFiles(
    [string]$FilesRoot,
    [object[]]$ReplacementFiles,
    [object[]]$AllowedFiles) {

    $replacementPaths = [Collections.Generic.List[string]]::new()
    $seen = [Collections.Generic.HashSet[string]]::new(
        [StringComparer]::OrdinalIgnoreCase)

    foreach ($item in $ReplacementFiles) {
        if ($null -eq $item.path -or
            [string]::IsNullOrWhiteSpace([string]$item.sha256)) {
            Fail 'replacementFiles enthält einen unvollständigen Eintrag.'
        }

        $relative = Normalize-RelativePath ([string]$item.path)
        if (-not $seen.Add($relative)) {
            Fail "replacementFiles enthält den Pfad mehrfach: '$relative'."
        }

        $source = Resolve-InRoot $FilesRoot $relative
        if (-not (Test-Path -LiteralPath $source -PathType Leaf)) {
            Fail "Paketdatei fehlt: '$relative'."
        }

        $actualHash = Get-Sha256 $source
        if (-not [StringComparer]::OrdinalIgnoreCase.Equals(
            $actualHash,
            [string]$item.sha256)) {
            Fail "SHA-256 der Paketdatei stimmt nicht: '$relative'."
        }

        $replacementPaths.Add($relative)
    }

    Assert-ExactFileSet `
        @($replacementPaths) `
        @($AllowedFiles) `
        'replacementFiles weicht von allowedFiles ab.'
}

function Backup-Targets(
    [string]$Root,
    [string[]]$RelativePaths,
    [string]$BackupRoot) {

    $items = [Collections.Generic.List[object]]::new()
    $seen = [Collections.Generic.HashSet[string]]::new(
        [StringComparer]::OrdinalIgnoreCase)

    foreach ($relativeValue in $RelativePaths) {
        $relative = Normalize-RelativePath $relativeValue
        if (-not $seen.Add($relative)) {
            Fail "Zieldatei ist mehrfach angegeben: '$relative'."
        }

        $target = Resolve-InRoot $Root $relative
        $exists = Test-Path -LiteralPath $target -PathType Leaf
        $backup = Resolve-InRoot $BackupRoot $relative

        if ($exists) {
            New-Item -ItemType Directory -Force -Path (Split-Path $backup) | Out-Null
            [IO.File]::Copy($target, $backup, $true)
        }

        $items.Add([pscustomobject]@{
            RelativePath = $relative
            Target = $target
            Backup = $backup
            Existed = $exists
        })
    }

    return @($items)
}

function Copy-ReplacementFiles(
    [string]$Root,
    [string]$FilesRoot,
    [string[]]$RelativePaths) {

    foreach ($relative in $RelativePaths) {
        $source = Resolve-InRoot $FilesRoot $relative
        $target = Resolve-InRoot $Root $relative

        New-Item -ItemType Directory -Force -Path (Split-Path $target) | Out-Null
        [IO.File]::Copy($source, $target, $true)

        if ((Get-Sha256 $source) -ne (Get-Sha256 $target)) {
            Fail "Bytegenaue Übernahme fehlgeschlagen: '$relative'."
        }
    }
}

function Restore-Targets([object[]]$Items, [string]$Root) {
    foreach ($item in $Items) {
        if ([bool]$item.Existed) {
            New-Item -ItemType Directory -Force -Path (Split-Path $item.Target) | Out-Null
            [IO.File]::Copy($item.Backup, $item.Target, $true)
        }
        elseif (Test-Path -LiteralPath $item.Target) {
            Remove-Item -LiteralPath $item.Target -Force
        }
    }

    foreach ($item in ($Items | Sort-Object { $_.Target.Length } -Descending)) {
        $directory = Split-Path $item.Target
        while (-not (Paths-Equal $directory $Root) -and
               (Test-Path -LiteralPath $directory -PathType Container) -and
               -not (Get-ChildItem -LiteralPath $directory -Force | Select-Object -First 1)) {
            Remove-Item -LiteralPath $directory -Force
            $directory = Split-Path $directory
        }
    }
}

function Invoke-Checked([string]$Title, [scriptblock]$Action) {
    Write-Host "=== $Title ==="
    & $Action
    if ($LASTEXITCODE -ne 0) {
        Fail "$Title fehlgeschlagen."
    }
}

function Find-DebugExe([string]$Root, [string]$RelativePath) {
    $path = Resolve-InRoot $Root $RelativePath
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) {
        Fail "Debug-EXE fehlt: '$RelativePath'."
    }

    return $path
}

function Invoke-Package([string]$ResolvedPackagePath, [switch]$NoLaunch) {
    if (-not (Test-Path -LiteralPath $ResolvedPackagePath -PathType Container)) {
        Fail "Change-Paketordner fehlt: $ResolvedPackagePath"
    }

    $manifestPath = Join-Path $ResolvedPackagePath 'change.json'
    $filesRoot = Join-Path $ResolvedPackagePath 'files'
    $manifest = Read-Manifest $manifestPath

    $root = (& git rev-parse --show-toplevel 2>$null).Trim()
    if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($root)) {
        Fail 'Kein Git-Repository erkannt.'
    }

    if (-not (Paths-Equal $root ([string]$manifest.workspaceRoot))) {
        Fail "Repository-Root ist '$root'. Erwartet wurde '$($manifest.workspaceRoot)'."
    }

    $branch = (& git branch --show-current).Trim()
    if ($LASTEXITCODE -ne 0) {
        Fail 'Git-Branch konnte nicht gelesen werden.'
    }

    if ($branch -in @('main', 'master')) {
        Fail 'Fachliche Änderungen dürfen nicht direkt auf main/master ausgeführt werden.'
    }

    if ($branch -ne [string]$manifest.expectedBranch) {
        Fail "Aktiver Branch ist '$branch'. Erwartet wurde '$($manifest.expectedBranch)'."
    }

    $head = (& git rev-parse HEAD).Trim()
    if ($LASTEXITCODE -ne 0 -or $head -ne [string]$manifest.expectedHead) {
        Fail "HEAD ist '$head'. Erwartet wurde '$($manifest.expectedHead)'."
    }

    $packageFiles = Get-PackageFilePaths $filesRoot
    Assert-ExactFileSet `
        $packageFiles `
        @($manifest.allowedFiles) `
        'Paket-Dateiliste weicht von allowedFiles ab.'

    Assert-ExpectedFiles $root @($manifest.expectedFiles)
    Assert-ReplacementFiles `
        $filesRoot `
        @($manifest.replacementFiles) `
        @($manifest.allowedFiles)

    $relativePaths = @(
        $manifest.allowedFiles |
        ForEach-Object { Normalize-RelativePath ([string]$_) }
    )

    $backupRoot = Join-Path $env:TEMP (
        'ChatABC.ChangeRunner\' +
        (Get-Date -Format 'yyyyMMdd-HHmmss') +
        '-' +
        [Guid]::NewGuid().ToString('N'))

    New-Item -ItemType Directory -Force -Path $backupRoot | Out-Null
    $backupItems = Backup-Targets $root $relativePaths $backupRoot
    $applied = $false

    try {
        Copy-ReplacementFiles $root $filesRoot $relativePaths
        $applied = $true

        Push-Location $root
        try {
            Invoke-Checked 'git diff --check' { git diff --check }

            $solution = Resolve-InRoot $root ([string]$manifest.solution)
            Invoke-Checked 'Debug-Build' {
                dotnet build $solution -c Debug --no-incremental --nologo
            }
            Invoke-Checked 'Release-Build' {
                dotnet build $solution -c Release --no-incremental --nologo
            }
            Invoke-Checked 'Tests' {
                dotnet test $solution -c Debug --no-build --nologo
            }

            $debugExe = Find-DebugExe $root ([string]$manifest.debugExe)
            $selfTestLog = Resolve-InRoot $root ([string]$manifest.selfTestLog)
            if (Test-Path -LiteralPath $selfTestLog -PathType Leaf) {
                Remove-Item -LiteralPath $selfTestLog -Force
            }

            Write-Host '=== Selbsttest ==='
            $selfTestProcess = Start-Process `
                -FilePath $debugExe `
                -ArgumentList '--self-test' `
                -Wait `
                -PassThru

            if ($selfTestProcess.ExitCode -ne 0) {
                Fail "Selbsttest fehlgeschlagen (ExitCode $($selfTestProcess.ExitCode))."
            }

            if (-not (Test-Path -LiteralPath $selfTestLog -PathType Leaf)) {
                Fail "Selbsttest-Protokoll fehlt: '$($manifest.selfTestLog)'."
            }

            $log = Get-Content -LiteralPath $selfTestLog -Raw
            if ($log -notmatch 'ERGEBNIS: Phase-1-Selbsttest erfolgreich\.') {
                Fail "Selbsttest meldet keinen erfolgreichen Abschluss: '$($manifest.selfTestLog)'."
            }

            Invoke-Checked 'Abschließendes git diff --check' { git diff --check }

            if (-not $NoLaunch) {
                Start-Process -FilePath $debugExe
            }
        }
        finally {
            Pop-Location
        }

        Write-Host ''
        Write-Host 'Change-Paket v2 erfolgreich angewendet und geprüft.'
        Write-Host "Backup außerhalb des Repositorys: $backupRoot"
    }
    catch {
        if ($applied) {
            Write-Warning 'Fehler erkannt. Nur die Dateien dieses Pakets werden zurückgenommen.'
            Restore-Targets $backupItems $root
        }

        throw
    }
}

function Invoke-RunnerSelfTest {
    $temp = Join-Path $env:TEMP (
        'ChatABC.ChangeRunner.V2.SelfTest.' +
        [Guid]::NewGuid().ToString('N'))

    $root = Join-Path $temp 'root'
    $package = Join-Path $temp 'package'
    $filesRoot = Join-Path $package 'files'
    $backup = Join-Path $temp 'backup'

    New-Item -ItemType Directory -Force -Path $root, $filesRoot, $backup | Out-Null

    try {
        $existing = Resolve-InRoot $root 'Folder/Existing.txt'
        $newTarget = Resolve-InRoot $root 'Folder/New.txt'
        $existingSource = Resolve-InRoot $filesRoot 'Folder/Existing.txt'
        $newSource = Resolve-InRoot $filesRoot 'Folder/New.txt'

        New-Item -ItemType Directory -Force -Path (Split-Path $existing) | Out-Null
        New-Item -ItemType Directory -Force -Path (Split-Path $existingSource) | Out-Null

        [IO.File]::WriteAllBytes($existing, [byte[]](65, 13, 10, 66, 13, 10))
        [IO.File]::WriteAllBytes($existingSource, [byte[]](67, 10, 68, 10))
        [IO.File]::WriteAllBytes($newSource, [byte[]](0, 1, 2, 255))

        $items = Backup-Targets $root @(
            'Folder/Existing.txt',
            'Folder/New.txt'
        ) $backup

        Copy-ReplacementFiles $root $filesRoot @(
            'Folder/Existing.txt',
            'Folder/New.txt'
        )

        if ((Get-Sha256 $existing) -ne (Get-Sha256 $existingSource) -or
            (Get-Sha256 $newTarget) -ne (Get-Sha256 $newSource)) {
            Fail 'SelfTest: Voll-Dateien wurden nicht bytegenau übernommen.'
        }

        Restore-Targets $items $root

        $expected = [byte[]](65, 13, 10, 66, 13, 10)
        $actual = [IO.File]::ReadAllBytes($existing)
        if (-not [Linq.Enumerable]::SequenceEqual[byte]($expected, $actual)) {
            Fail 'SelfTest: bestehende Datei wurde nicht bytegenau wiederhergestellt.'
        }

        if (Test-Path -LiteralPath $newTarget) {
            Fail 'SelfTest: neue Datei wurde bei der Rücknahme nicht entfernt.'
        }

        try {
            Resolve-InRoot $root '..\Outside.txt' | Out-Null
            Fail 'SelfTest: unsicherer Pfad wurde akzeptiert.'
        }
        catch {
            if ($_.Exception.Message -like 'SelfTest:*') {
                throw
            }
        }

        Write-Host 'ChangeRunner-v2-Selbsttest erfolgreich.'
    }
    finally {
        if (Test-Path -LiteralPath $temp) {
            Remove-Item -LiteralPath $temp -Recurse -Force
        }
    }
}

if ($SelfTest) {
    Invoke-RunnerSelfTest
    exit 0
}

if ([string]::IsNullOrWhiteSpace($PackagePath)) {
    Fail 'Aufruf: ChatABC.ChangeRunner.ps1 <Change-Paketordner> oder -SelfTest'
}

Invoke-Package (Normalize-Root $PackagePath) -NoLaunch:$SkipLaunch
