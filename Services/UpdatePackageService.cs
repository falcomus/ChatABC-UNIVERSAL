using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ChatABC.Models;

namespace ChatABC.Services;

internal enum UpdatePackageStatus
{
    Applicable,
    Conflict,
    AlreadyApplied,
    Failed,
    FailedRolledBack,
    FailedRollbackIncomplete,
    Success,
    SuccessLaunchFailed,
    NotFound,
    WrongWorkspace,
    WrongBranch
}

internal sealed record UpdatePackageExecutionResult(
    UpdatePackageStatus Status,
    string Markdown,
    bool LaunchWorkspaceApp = false);

/// <summary>
/// Applies a chatabc-update/v1 package as a checked full-file state transfer.
/// It never invokes a Git mutation and only writes manifest targets after the
/// entire package preflight succeeded.
/// </summary>
internal sealed class UpdatePackageService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IGitStatusService _gitStatusService;
    private readonly string _downloadsPath;
    private readonly IDebugExecutableLocator _debugExecutableLocator;
    private readonly IApplicationLauncher _applicationLauncher;
    private readonly Func<string, bool> _isApplicationRunning;

    public UpdatePackageService(
        IGitStatusService gitStatusService,
        string? downloadsPath = null,
        IDebugExecutableLocator? debugExecutableLocator = null,
        IApplicationLauncher? applicationLauncher = null,
        Func<string, bool>? isApplicationRunning = null)
    {
        _gitStatusService = gitStatusService;
        _downloadsPath = Path.GetFullPath(downloadsPath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "Downloads"));
        _debugExecutableLocator = debugExecutableLocator ?? new DebugExecutableLocator();
        _applicationLauncher = applicationLauncher ?? new ApplicationLauncher();
        _isApplicationRunning = isApplicationRunning ?? IsApplicationRunning;
    }

    public async Task<UpdatePackageExecutionResult> GetStatusAsync(
        WorkspaceProfile workspace,
        UpdatePackageProtocolRequest request,
        CancellationToken cancellationToken = default)
    {
        var preflight = await PreflightAsync(workspace, request, cancellationToken);
        return Result(
            preflight.Status,
            workspace,
            preflight.Git,
            preflight.Message,
            preflight.Details,
            preflight.PackagePath,
            isStatusRequest: true,
            launchWorkspaceApp: preflight.Manifest?.PostApply?.LaunchWorkspaceApp == true);
    }

    public async Task<UpdatePackageExecutionResult> ApplyAsync(
        WorkspaceProfile workspace,
        UpdatePackageProtocolRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(request);
        var diagnostic = new OperationDiagnosticSnapshot(workspace, "APPLY-UPDATE", request.PackagePath);
        var result = await ApplyCoreAsync(workspace, request, diagnostic, cancellationToken);
        var semantic = result.Status is UpdatePackageStatus.Success or UpdatePackageStatus.AlreadyApplied ? "OK"
            : result.Status == UpdatePackageStatus.SuccessLaunchFailed ? "PARTIAL"
            : result.Status is UpdatePackageStatus.Failed or UpdatePackageStatus.FailedRolledBack or UpdatePackageStatus.FailedRollbackIncomplete ? "FAILED" : "INVALID";
        return result with { Markdown = diagnostic.AppendTo(result.Markdown, ToProtocolStatus(result.Status), semantic) };
    }

    private async Task<UpdatePackageExecutionResult> ApplyCoreAsync(
        WorkspaceProfile workspace,
        UpdatePackageProtocolRequest request,
        OperationDiagnosticSnapshot diagnostic,
        CancellationToken cancellationToken)
    {
        diagnostic.Begin("PREFLIGHT");
        var preflight = await PreflightAsync(workspace, request, cancellationToken, diagnostic);
        if (preflight.Status is UpdatePackageStatus.Applicable or UpdatePackageStatus.AlreadyApplied) diagnostic.Succeed();
        if (preflight.Status == UpdatePackageStatus.AlreadyApplied)
        {
            var deletion = TryDeleteProcessedDownloadPackage(preflight.PackagePath);
            return Result(
                UpdatePackageStatus.AlreadyApplied,
                workspace,
                preflight.Git,
                deletion ?? "Update-Paket war bereits vollständig angewendet; keine Datei wurde erneut verändert.",
                preflight.Details,
                preflight.PackagePath);
        }

        if (preflight.Status != UpdatePackageStatus.Applicable ||
            preflight.Manifest is null ||
            preflight.Files is null ||
            preflight.PackagePath is null)
        {
            return Result(preflight.Status, workspace, preflight.Git, preflight.Message, preflight.Details, preflight.PackagePath);
        }

        var backupRoot = Path.Combine(Path.GetTempPath(), "ChatABC", "safe-update-backup", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(backupRoot);
        var backups = new List<FileBackup>();
        try
        {
            diagnostic.Begin("BACKUP");
            foreach (var file in preflight.Files)
            {
                var backupPath = Path.Combine(backupRoot, file.RelativePath.Replace('/', Path.DirectorySeparatorChar));
                var existed = File.Exists(file.TargetPath);
                if (existed)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(backupPath)!);
                    File.Copy(file.TargetPath, backupPath, overwrite: true);
                }
                backups.Add(new FileBackup(file, backupPath, existed));
            }

            diagnostic.Succeed();
            diagnostic.Begin("APPLY");
            foreach (var file in preflight.Files)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (file.IsDelete)
                {
                    File.Delete(file.TargetPath);
                    continue;
                }

                var tempTarget = file.TargetPath + ".chatabc-update-" + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(file.TargetPath)!);
                    await File.WriteAllBytesAsync(tempTarget, file.Content!, cancellationToken);
                    if (!HashEquals(await HashFileAsync(tempTarget, cancellationToken), file.Manifest.NewSha256!))
                    {
                        throw new InvalidDataException($"Temporäre Datei für '{file.RelativePath}' hat nicht den erwarteten Ziel-Hash.");
                    }
                    File.Move(tempTarget, file.TargetPath, overwrite: true);
                }
                finally
                {
                    try { if (File.Exists(tempTarget)) File.Delete(tempTarget); } catch { }
                }
            }

            diagnostic.Succeed();
            diagnostic.Begin("TARGET-HASHES");
            var verification = await VerifyAsync(
                workspace.RootPath,
                preflight.Files,
                request.VerifyMode,
                preflight.Git,
                cancellationToken,
                diagnostic);
            if (!verification.IsSuccess)
            {
                diagnostic.Fail("VERIFICATION_FAILED", verification.Message);
                diagnostic.Begin("ROLLBACK");
                var rollback = await RestoreAsync(backups, cancellationToken);
                if (rollback.IsSuccess) diagnostic.Succeed();
                else diagnostic.RollbackFailed();
                return Result(
                    rollback.IsSuccess ? UpdatePackageStatus.FailedRolledBack : UpdatePackageStatus.FailedRollbackIncomplete,
                    workspace,
                    await _gitStatusService.GetContextSummaryAsync(workspace.RootPath, cancellationToken),
                    $"Verifikation fehlgeschlagen: {verification.Message}. {rollback.Message}",
                    verification.Details,
                    preflight.PackagePath);
            }

            diagnostic.Succeed();
            if (preflight.LaunchExecutablePath is not null) diagnostic.Begin("POST-APPLY-LAUNCH");
            var launch = TryLaunchWorkspaceApplication(workspace.RootPath, preflight.LaunchExecutablePath, preflight.Files);
            if (launch.Status is PostApplyLaunchStatus.Started or PostApplyLaunchStatus.AlreadyRunning) diagnostic.Succeed();
            if (launch.Status == PostApplyLaunchStatus.Failed)
                diagnostic.StageWarning("POST_APPLY_LAUNCH_FAILED: The file update succeeded, but the requested app start failed.");
            var deletion = TryDeleteProcessedDownloadPackage(preflight.PackagePath);
            var postApplyDetails = verification.Details + Environment.NewLine + launch.Details;
            var message = $"Safe-ZIP wurde mit VERIFY {request.VerifyMode.ToString().ToUpperInvariant()} erfolgreich angewendet.";
            if (!string.IsNullOrWhiteSpace(deletion)) message += " " + deletion;
            if (launch.Status == PostApplyLaunchStatus.Failed)
            {
                return Result(
                    UpdatePackageStatus.SuccessLaunchFailed,
                    workspace,
                    await _gitStatusService.GetContextSummaryAsync(workspace.RootPath, cancellationToken),
                    message + " Der angeforderte Workspace-App-Start ist danach fehlgeschlagen; das Update bleibt erfolgreich angewendet.",
                    postApplyDetails,
                    preflight.PackagePath);
            }

            return Result(
                UpdatePackageStatus.Success,
                workspace,
                await _gitStatusService.GetContextSummaryAsync(workspace.RootPath, cancellationToken),
                message + " Kein Commit, Merge, Push, Reset, Checkout, Stash oder Branchwechsel wurde ausgeführt.",
                postApplyDetails,
                preflight.PackagePath);
        }
        catch (Exception exception)
        {
            diagnostic.Fail("APPLY_ERROR", "The existing apply phase raised " + exception.GetType().Name + ".");
            diagnostic.Begin("ROLLBACK");
            var rollback = await RestoreAsync(backups, cancellationToken);
            if (rollback.IsSuccess) diagnostic.Succeed();
            else diagnostic.RollbackFailed();
            return Result(
                rollback.IsSuccess ? UpdatePackageStatus.FailedRolledBack : UpdatePackageStatus.FailedRollbackIncomplete,
                workspace,
                await _gitStatusService.GetContextSummaryAsync(workspace.RootPath, cancellationToken),
                $"Schreibphase fehlgeschlagen: {exception.Message}. {rollback.Message}",
                null,
                preflight.PackagePath);
        }
        finally
        {
            try { Directory.Delete(backupRoot, recursive: true); } catch { }
        }
    }

    private async Task<PreflightResult> PreflightAsync(
        WorkspaceProfile workspace,
        UpdatePackageProtocolRequest request,
        CancellationToken cancellationToken,
        OperationDiagnosticSnapshot? diagnostic = null)
    {
        if (!request.IsValid)
        {
            return PreflightResult.Fail(UpdatePackageStatus.Conflict, request.ValidationError ?? "Ungültiger Update-Request.");
        }

        var git = await _gitStatusService.GetContextSummaryAsync(workspace.RootPath, cancellationToken);

        if (!string.IsNullOrWhiteSpace(request.WorkspaceId) &&
            !string.Equals(request.WorkspaceId, workspace.WorkspaceId, StringComparison.OrdinalIgnoreCase))
        {
            return PreflightResult.Fail(UpdatePackageStatus.WrongWorkspace, $"Request erwartet Workspace-ID '{request.WorkspaceId}', aktiv ist '{workspace.WorkspaceId}'.", git);
        }

        string packagePath;
        try { packagePath = ResolvePackagePath(request.PackagePath!); }
        catch (Exception exception) { return PreflightResult.Fail(UpdatePackageStatus.NotFound, $"Update-Paketpfad ist ungültig: {exception.Message}", git); }
        if (!File.Exists(packagePath))
        {
            diagnostic?.Empty("FILE_NOT_FOUND");
            return PreflightResult.Fail(UpdatePackageStatus.NotFound, $"Update-Paket wurde nicht gefunden: {packagePath}", git, packagePath);
        }
        if (!packagePath.EndsWith(".chatabc-update.zip", StringComparison.OrdinalIgnoreCase))
        {
            return PreflightResult.Fail(UpdatePackageStatus.Conflict, "Safe-ZIP benötigt die Endung .chatabc-update.zip.", git, packagePath);
        }

        try
        {
            using var archive = ZipFile.OpenRead(packagePath);
            diagnostic?.PackageSource(packagePath);
            var manifestEntry = archive.Entries.SingleOrDefault(entry => string.Equals(entry.FullName, "manifest.json", StringComparison.OrdinalIgnoreCase));
            if (manifestEntry is null)
            {
                return PreflightResult.Fail(UpdatePackageStatus.Conflict, "Safe-ZIP enthält keine manifest.json.", git, packagePath);
            }
            if (archive.Entries.Count(entry => string.Equals(entry.FullName, "manifest.json", StringComparison.OrdinalIgnoreCase)) != 1)
            {
                return PreflightResult.Fail(UpdatePackageStatus.Conflict, "Safe-ZIP enthält manifest.json mehrfach.", git, packagePath);
            }

            var manifestBytes = await ReadEntryAsync(manifestEntry, cancellationToken);
            diagnostic?.SourceBytes("ZIP-MANIFEST", "manifest.json", manifestBytes);
            using var manifestDocument = JsonDocument.Parse(manifestBytes);
            var manifest = JsonSerializer.Deserialize<UpdatePackageManifest>(manifestBytes, JsonOptions)
                ?? throw new InvalidDataException("manifest.json ist leer.");

            var postApplyError = ValidatePostApply(manifestDocument.RootElement, manifest);
            if (postApplyError is not null)
            {
                return PreflightResult.Fail(UpdatePackageStatus.Conflict, postApplyError, git, packagePath);
            }

            var manifestError = ValidateManifest(manifest, workspace, git);
            if (manifest.Files is { Count: 0 }) diagnostic?.Empty("NO_ITEMS");
            if (manifestError is not null)
            {
                return PreflightResult.Fail(manifestError.Value.Status, manifestError.Value.Message, git, packagePath);
            }

            var manifestFiles = manifest.Files!;
            var normalizedManifestPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in manifestFiles)
            {
                var pathError = TryNormalizeRelativePath(item.Path, out var relativePath);
                if (pathError is not null)
                {
                    return PreflightResult.Fail(UpdatePackageStatus.Conflict, $"Manifest-Pfad ist ungültig: {pathError}", git, packagePath);
                }
                if (!normalizedManifestPaths.Add(relativePath!))
                {
                    return PreflightResult.Fail(UpdatePackageStatus.Conflict, $"Manifest enthält den Zielpfad '{relativePath}' mehrfach.", git, packagePath);
                }
                item.Path = relativePath;
            }

            var zipFiles = new Dictionary<string, ZipArchiveEntry>(StringComparer.OrdinalIgnoreCase);
            foreach (var entry in archive.Entries)
            {
                if (string.Equals(entry.FullName, "manifest.json", StringComparison.OrdinalIgnoreCase)) continue;
                if (entry.FullName.EndsWith("/", StringComparison.Ordinal) || entry.FullName.EndsWith("\\", StringComparison.Ordinal)) continue;
                if (IsSymlink(entry))
                {
                    return PreflightResult.Fail(UpdatePackageStatus.Conflict, $"Safe-ZIP enthält einen Symlink: '{entry.FullName}'.", git, packagePath);
                }
                if (!entry.FullName.StartsWith("files/", StringComparison.OrdinalIgnoreCase))
                {
                    return PreflightResult.Fail(UpdatePackageStatus.Conflict, $"Zusätzliche ZIP-Datei außerhalb files/: '{entry.FullName}'.", git, packagePath);
                }
                var pathError = TryNormalizeRelativePath(entry.FullName[6..], out var relativePath);
                if (pathError is not null || !zipFiles.TryAdd(relativePath!, entry))
                {
                    return PreflightResult.Fail(UpdatePackageStatus.Conflict, $"ZIP-Zielpfad ist ungültig oder doppelt: '{entry.FullName}'.", git, packagePath);
                }
            }

            var prepared = new List<PreparedUpdateFile>();
            var allNew = true;
            foreach (var item in manifestFiles)
            {
                var isDelete = string.Equals(item.Operation, "delete", StringComparison.OrdinalIgnoreCase);
                if (isDelete)
                {
                    if (!manifest.AllowDelete)
                    {
                        return PreflightResult.Fail(UpdatePackageStatus.Conflict, $"Delete für '{item.Path}' ist nicht erlaubt.", git, packagePath);
                    }
                    if (zipFiles.ContainsKey(item.Path!))
                    {
                        return PreflightResult.Fail(UpdatePackageStatus.Conflict, $"Delete-Ziel '{item.Path}' darf keine Datei unter files/ enthalten.", git, packagePath);
                    }
                }
                else if (!zipFiles.TryGetValue(item.Path!, out _))
                {
                    return PreflightResult.Fail(UpdatePackageStatus.Conflict, $"Manifest-Datei '{item.Path}' fehlt im ZIP.", git, packagePath);
                }

                var targetPath = Path.GetFullPath(Path.Combine(workspace.RootPath, item.Path!.Replace('/', Path.DirectorySeparatorChar)));
                if (!IsWithinRoot(targetPath, workspace.RootPath) || HasLinkedPathSegment(workspace.RootPath, targetPath))
                {
                    return PreflightResult.Fail(UpdatePackageStatus.Conflict, $"Zielpfad '{item.Path}' verlässt den Workspace oder enthält einen Symlink.", git, packagePath);
                }

                diagnostic?.Target(item.Path!);
                var targetExists = File.Exists(targetPath);
                if (!targetExists && !isDelete && !manifest.AllowCreate)
                {
                    return PreflightResult.Fail(UpdatePackageStatus.Conflict, $"Zieldatei '{item.Path}' fehlt; allowCreate ist nicht gesetzt.", git, packagePath);
                }
                var oldHash = targetExists ? await HashFileAsync(targetPath, cancellationToken) : null;
                if (targetExists) diagnostic?.Source("WORKSPACE-BEFORE", item.Path!, oldHash);

                byte[]? content = null;
                if (!isDelete)
                {
                    if (string.IsNullOrWhiteSpace(item.NewSha256))
                    {
                        return PreflightResult.Fail(UpdatePackageStatus.Conflict, $"Manifest benötigt newSha256 für '{item.Path}'.", git, packagePath);
                    }
                    content = await ReadEntryAsync(zipFiles[item.Path!], cancellationToken);
                    var zipHash = HashBytes(content);
                    diagnostic?.Source("ZIP-PAYLOAD", item.Path!, zipHash);
                    if (!HashEquals(zipHash, item.NewSha256))
                    {
                        return PreflightResult.Fail(UpdatePackageStatus.Conflict, $"ZIP-Datei '{item.Path}' stimmt nicht mit newSha256 überein. EXPECTED-SHA256: {item.NewSha256}; ACTUAL-SHA256: {zipHash}.", git, packagePath);
                    }
                    var isAlreadyApplied = targetExists && HashEquals(oldHash!, item.NewSha256);
                    if (!isAlreadyApplied)
                    {
                        if (targetExists && string.IsNullOrWhiteSpace(item.ExpectedSha256))
                        {
                            return PreflightResult.Fail(UpdatePackageStatus.Conflict, $"Manifest benötigt expectedSha256 für '{item.Path}'.", git, packagePath);
                        }
                        if (targetExists && !HashEquals(oldHash!, item.ExpectedSha256!))
                        {
                            return PreflightResult.Fail(UpdatePackageStatus.Conflict,
                                $"Zieldatei '{item.Path}' wurde seit Paketerstellung geändert. EXPECTED-SHA256: {item.ExpectedSha256}; ACTUAL-SHA256: {oldHash}. Nothing was modified.",
                                git, packagePath);
                        }
                        allNew = false;
                    }
                }
                else
                {
                    if (targetExists)
                    {
                        if (string.IsNullOrWhiteSpace(item.ExpectedSha256) || !HashEquals(oldHash!, item.ExpectedSha256))
                        {
                            return PreflightResult.Fail(UpdatePackageStatus.Conflict,
                                $"Delete-Zieldatei '{item.Path}' wurde seit Paketerstellung geändert. Nothing was modified.",
                                git, packagePath);
                        }
                        allNew = false;
                    }
                }
                prepared.Add(new PreparedUpdateFile(item, item.Path!, targetPath, isDelete, content));
            }

            if (zipFiles.Keys.Any(path => !normalizedManifestPaths.Contains(path)))
            {
                var extra = zipFiles.Keys.First(path => !normalizedManifestPaths.Contains(path));
                return PreflightResult.Fail(UpdatePackageStatus.Conflict, $"ZIP-Datei '{extra}' steht nicht im Manifest.", git, packagePath);
            }
            diagnostic?.TargetsComplete();

            var launchWorkspaceApp = manifest.PostApply?.LaunchWorkspaceApp == true;
            var launchTargets = prepared.Select(file => file.TargetPath).ToArray();
            var launchExecutablePath = launchWorkspaceApp
                ? _debugExecutableLocator.FindUniqueForTargets(workspace.RootPath, launchTargets)
                : null;
            if (launchWorkspaceApp && !allNew && launchExecutablePath is null)
            {
                return PreflightResult.Fail(
                    UpdatePackageStatus.Conflict,
                    "Post-Apply-Workspace-Launch wurde angefordert, aber für die bereits validierten Manifest-Ziele gibt es keine eindeutig bestimmte vorhandene Debug-EXE." + Environment.NewLine +
                    _debugExecutableLocator.DescribeCandidates(workspace.RootPath, launchTargets),
                    git,
                    packagePath);
            }

            var details = BuildDetails(manifest, prepared, git, launchWorkspaceApp, launchExecutablePath);
            return new PreflightResult(allNew ? UpdatePackageStatus.AlreadyApplied : UpdatePackageStatus.Applicable,
                allNew ? "Alle Ziel-Dateien entsprechen bereits vollständig den newSha256-Werten." : "Alle Workspace-, Branch-, Pfad- und Hash-Prüfungen sind grün. Es wurde nichts verändert.",
                git, packagePath, manifest, prepared, details, launchExecutablePath);
        }
        catch (InvalidDataException exception)
        {
            return PreflightResult.Fail(UpdatePackageStatus.Conflict, $"Safe-ZIP ist ungültig: {exception.Message}", git, packagePath);
        }
        catch (JsonException exception)
        {
            return PreflightResult.Fail(UpdatePackageStatus.Conflict, $"manifest.json ist ungültig: {exception.Message}", git, packagePath);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            return PreflightResult.Fail(UpdatePackageStatus.Conflict, $"Safe-ZIP konnte nicht geprüft werden: {exception.Message}", git, packagePath);
        }
    }

    private static (UpdatePackageStatus Status, string Message)? ValidateManifest(UpdatePackageManifest manifest, WorkspaceProfile workspace, GitContextSummary? git)
    {
        if (!string.Equals(manifest.Format, "chatabc-update/v1", StringComparison.OrdinalIgnoreCase)) return (UpdatePackageStatus.Conflict, "Manifest format muss chatabc-update/v1 sein.");
        if (string.IsNullOrWhiteSpace(manifest.WorkspaceId) || !string.Equals(manifest.WorkspaceId, workspace.WorkspaceId, StringComparison.OrdinalIgnoreCase)) return (UpdatePackageStatus.WrongWorkspace, "Manifest-Workspace-ID passt nicht zum aktiven Workspace.");
        if (string.IsNullOrWhiteSpace(manifest.Repository) || !RepositoryMatches(manifest.Repository, workspace)) return (UpdatePackageStatus.WrongWorkspace, "Manifest-Repository passt nicht zum aktiven Workspace.");
        if (git is not null)
        {
            if (string.IsNullOrWhiteSpace(manifest.ExpectedBranch))
            {
                return (UpdatePackageStatus.WrongBranch, "Manifest enthält keinen erwarteten Arbeitsbranch.");
            }
            if (IsProtectedBranch(manifest.ExpectedBranch))
            {
                return (UpdatePackageStatus.WrongBranch, $"Manifest-Branch '{manifest.ExpectedBranch}' ist als geschützter Branch für Änderungen nicht zulässig; ein Arbeitsbranch ist erforderlich.");
            }
            if (IsProtectedBranch(git.Branch))
            {
                return (UpdatePackageStatus.WrongBranch, $"Aktiver Branch '{git.Branch}' ist als geschützter Branch für Änderungen nicht zulässig; erwartet wird Arbeitsbranch '{manifest.ExpectedBranch}'.");
            }
            if (!string.Equals(manifest.ExpectedBranch, git.Branch, StringComparison.Ordinal))
            {
                return (UpdatePackageStatus.WrongBranch, $"Manifest-Branch '{manifest.ExpectedBranch}' passt nicht zum aktiven Branch '{git.Branch}'.");
            }
        }
        if (manifest.Files is null || manifest.Files.Count == 0) return (UpdatePackageStatus.Conflict, "Manifest benötigt mindestens eine Datei.");
        return null;
    }

    private static bool IsProtectedBranch(string branch) =>
        branch.Equals("main", StringComparison.OrdinalIgnoreCase) ||
        branch.Equals("master", StringComparison.OrdinalIgnoreCase);

    private static string? ValidatePostApply(JsonElement root, UpdatePackageManifest manifest)
    {
        var declarations = root.EnumerateObject()
            .Where(property => string.Equals(property.Name, "postApply", StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (declarations.Count == 0) return null;
        if (declarations.Count != 1 || declarations[0].Value.ValueKind != JsonValueKind.Object)
        {
            return "postApply muss genau ein Objekt mit launchWorkspaceApp sein.";
        }

        var properties = declarations[0].Value.EnumerateObject().ToList();
        if (properties.Count != 1 || !string.Equals(properties[0].Name, "launchWorkspaceApp", StringComparison.OrdinalIgnoreCase))
        {
            return "postApply darf ausschließlich die boolesche Angabe launchWorkspaceApp enthalten; Commands, EXE-Pfade und zusätzliche Daten sind verboten.";
        }
        if (properties[0].Value.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
        {
            return "postApply.launchWorkspaceApp muss ein boolescher Wert sein.";
        }

        manifest.PostApply = new UpdatePackagePostApply(properties[0].Value.GetBoolean());
        return null;
    }

    private static async Task<VerificationResult> VerifyAsync(string workspaceRoot, IReadOnlyList<PreparedUpdateFile> files, ChangePackageVerifyMode mode, GitContextSummary? git, CancellationToken cancellationToken, OperationDiagnosticSnapshot? diagnostic = null)
    {
        var details = new List<string> { $"VERIFY: {mode.ToString().ToUpperInvariant()}" };
        foreach (var file in files)
        {
            if (file.IsDelete)
            {
                if (File.Exists(file.TargetPath)) return new(false, $"Delete-Ziel '{file.RelativePath}' existiert nach Apply noch.", string.Join(Environment.NewLine, details));
            }
            else
            {
                var hash = await HashFileAsync(file.TargetPath, cancellationToken);
                diagnostic?.Source("WORKSPACE-AFTER", file.RelativePath, hash);
                if (!HashEquals(hash, file.Manifest.NewSha256!))
                    return new(false, $"Ziel-Hash von '{file.RelativePath}' stimmt nach Apply nicht.", string.Join(Environment.NewLine, details));
            }
        }
        details.Add("Ziel-Hashes: OK.");
        diagnostic?.Succeed();

        if (git is not null)
        {
            diagnostic?.Begin("DIFF-CHECK");
            var diffCheck = await RunProcessAsync("git", new[] { "diff", "--check", "--" }.Concat(files.Select(file => file.RelativePath)).ToArray(), workspaceRoot, cancellationToken);
            details.Add($"git diff --check (Ziele): {(diffCheck.IsSuccess ? "OK" : "FEHLER")} – {diffCheck.Message}");
            if (!diffCheck.IsSuccess) return new(false, "git diff --check für die Zielpfade fehlgeschlagen.", string.Join(Environment.NewLine, details));
            diagnostic?.Succeed();
        }
        else
        {
            details.Add("git diff --check: ÜBERSPRUNGEN – Workspace ist kein Git-Repository.");
        }

        if (mode == ChangePackageVerifyMode.Fast) return new(true, "FAST-Verifikation erfolgreich.", string.Join(Environment.NewLine, details));

        diagnostic?.Begin("BUILD-TARGET");
        var project = Directory.EnumerateFiles(workspaceRoot, "*.csproj", SearchOption.TopDirectoryOnly).OrderBy(path => path, StringComparer.OrdinalIgnoreCase).FirstOrDefault();
        if (project is null) return new(false, "FULL-Verifikation benötigt eine Projektdatei im Workspace-Root.", string.Join(Environment.NewLine, details));
        diagnostic?.Succeed();
        foreach (var configuration in new[] { "Debug", "Release" })
        {
            diagnostic?.Begin(configuration.ToUpperInvariant() + "-BUILD");
            var build = await RunProcessAsync("dotnet", new[] { "build", project, "-c", configuration, "--nologo" }, workspaceRoot, cancellationToken);
            details.Add($"{configuration}-Build: {(build.IsSuccess ? "OK" : "FEHLER")} – {build.Message}");
            if (!build.IsSuccess) return new(false, $"{configuration}-Build fehlgeschlagen.", string.Join(Environment.NewLine, details));
            diagnostic?.Succeed();
        }
        var testProject = Path.Combine(workspaceRoot, "ChatABC.Tests", "ChatABC.Tests.csproj");
        if (File.Exists(testProject))
        {
            diagnostic?.Begin("TESTS");
            var test = await RunProcessAsync("dotnet", new[] { "test", testProject, "-c", "Debug", "--nologo" }, workspaceRoot, cancellationToken);
            details.Add($"Tests: {(test.IsSuccess ? "OK" : "FEHLER")} – {test.Message}");
            if (!test.IsSuccess) return new(false, "Tests fehlgeschlagen.", string.Join(Environment.NewLine, details));
            diagnostic?.Succeed();
        }
        else details.Add("Tests: ÜBERSPRUNGEN – kein bekannter Testprojektvertrag im Workspace.");

        diagnostic?.Begin("FINAL-TARGET-HASHES");
        foreach (var file in files.Where(file => !file.IsDelete))
        {
            var hash = await HashFileAsync(file.TargetPath, cancellationToken);
            diagnostic?.Source("WORKSPACE-FINAL", file.RelativePath, hash);
            if (!HashEquals(hash, file.Manifest.NewSha256!)) return new(false, $"Ziel-Hash von '{file.RelativePath}' änderte sich während FULL-Verifikation.", string.Join(Environment.NewLine, details));
        }
        return new(true, "FULL-Verifikation erfolgreich.", string.Join(Environment.NewLine, details));
    }

    private static async Task<RollbackResult> RestoreAsync(IReadOnlyList<FileBackup> backups, CancellationToken cancellationToken)
    {
        if (backups.Count == 0) return new(true, "Kein Ziel war geschrieben; Rollback nicht erforderlich.");
        foreach (var backup in backups.Reverse())
        {
            try
            {
                if (!backup.Existed)
                {
                    if (File.Exists(backup.File.TargetPath)) File.Delete(backup.File.TargetPath);
                    continue;
                }
                Directory.CreateDirectory(Path.GetDirectoryName(backup.File.TargetPath)!);
                File.Copy(backup.BackupPath, backup.File.TargetPath, overwrite: true);
                if (!HashEquals(await HashFileAsync(backup.File.TargetPath, cancellationToken), backup.File.Manifest.ExpectedSha256!)) return new(false, $"Rollback unvollständig: '{backup.File.RelativePath}' hat nicht mehr den Ausgangs-Hash.");
            }
            catch (Exception exception) { return new(false, $"Rollback unvollständig bei '{backup.File.RelativePath}': {exception.Message}"); }
        }
        return new(true, $"Rollback erfolgreich; {backups.Count} Ziel-Datei(en) wiederhergestellt.");
    }

    private string? TryDeleteProcessedDownloadPackage(string? packagePath)
    {
        if (string.IsNullOrWhiteSpace(packagePath) || !IsDownloadsPackage(packagePath)) return null;
        try { File.Delete(packagePath); return "Paket wurde erfolgreich verarbeitet und aus Downloads gelöscht."; }
        catch (Exception exception) { return $"Paket wurde erfolgreich verarbeitet, konnte aber nicht aus Downloads gelöscht werden: {exception.Message}"; }
    }

    private PostApplyLaunchResult TryLaunchWorkspaceApplication(
        string workspaceRoot,
        string? preflightExecutablePath,
        IReadOnlyList<PreparedUpdateFile> files)
    {
        if (string.IsNullOrWhiteSpace(preflightExecutablePath))
        {
            return new(PostApplyLaunchStatus.NotRequested, "POST-APPLY-LAUNCH: nicht angefordert.");
        }

        var currentExecutablePath = _debugExecutableLocator.FindUniqueForTargets(
            workspaceRoot,
            files.Select(file => file.TargetPath).ToArray());
        if (currentExecutablePath is null || !WorkspaceGuard.PathsEqual(currentExecutablePath, preflightExecutablePath))
        {
            return new(PostApplyLaunchStatus.Failed, "POST-APPLY-LAUNCH: FEHLER – die zuvor eindeutig bestimmte Workspace-App ist vor dem Start nicht mehr eindeutig verfügbar.");
        }

        if (_isApplicationRunning(currentExecutablePath))
        {
            return new(PostApplyLaunchStatus.AlreadyRunning, $"POST-APPLY-LAUNCH: ÜBERSPRUNGEN – {Path.GetFileName(currentExecutablePath)} läuft bereits und wurde nicht beendet oder neu gestartet.");
        }

        try
        {
            _applicationLauncher.Launch(currentExecutablePath);
            return new(PostApplyLaunchStatus.Started, $"POST-APPLY-LAUNCH: GESTARTET – {Path.GetFileName(currentExecutablePath)}.");
        }
        catch (Exception exception)
        {
            return new(PostApplyLaunchStatus.Failed, $"POST-APPLY-LAUNCH: FEHLER – {exception.Message}");
        }
    }

    private static bool IsApplicationRunning(string executablePath)
    {
        var name = Path.GetFileNameWithoutExtension(executablePath);
        foreach (var process in Process.GetProcessesByName(name))
        {
            using (process)
            {
                try
                {
                    if (WorkspaceGuard.PathsEqual(process.MainModule?.FileName ?? string.Empty, executablePath))
                    {
                        return true;
                    }
                }
                catch (Exception exception) when (exception is InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException)
                {
                    // A protected or exited process is not evidence that this exact workspace app is running.
                }
            }
        }
        return false;
    }

    private bool IsDownloadsPackage(string path)
    {
        var downloads = _downloadsPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var fullPath = Path.GetFullPath(path);
        return fullPath.StartsWith(downloads, StringComparison.OrdinalIgnoreCase) && fullPath.EndsWith(".chatabc-update.zip", StringComparison.OrdinalIgnoreCase);
    }

    private static string ResolvePackagePath(string value)
    {
        var path = value.Trim().Trim('"');
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (path.StartsWith("$HOME\\", StringComparison.OrdinalIgnoreCase) || path.StartsWith("$HOME/", StringComparison.OrdinalIgnoreCase)) path = Path.Combine(home, path[6..]);
        else if (path.StartsWith("~\\", StringComparison.OrdinalIgnoreCase) || path.StartsWith("~/", StringComparison.OrdinalIgnoreCase)) path = Path.Combine(home, path[2..]);
        path = Environment.ExpandEnvironmentVariables(path);
        return Path.GetFullPath(Path.IsPathRooted(path) ? path : Path.Combine(home, "Downloads", path));
    }

    private static bool RepositoryMatches(string value, WorkspaceProfile workspace)
    {
        try { if (WorkspaceGuard.PathsEqual(value, workspace.RootPath)) return true; }
        catch { }
        return string.Equals(value.Trim(), workspace.DisplayName.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    private static string? TryNormalizeRelativePath(string? value, out string? normalized)
    {
        normalized = null;
        if (string.IsNullOrWhiteSpace(value)) return "Pfad fehlt.";
        var candidate = value.Trim().Replace('\\', '/');
        if (Path.IsPathRooted(candidate) || candidate.StartsWith('/') || candidate.Contains(':')) return $"'{value}' ist absolut.";
        var segments = candidate.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length == 0 || segments.Any(segment => segment is "." or "..")) return $"'{value}' enthält unzulässige Pfadsegmente.";
        normalized = string.Join('/', segments);
        return null;
    }

    private static bool IsWithinRoot(string target, string root)
    {
        var normalizedRoot = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        return target.StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase);
    }

    private static bool HasLinkedPathSegment(string root, string target)
    {
        var current = Path.GetDirectoryName(target);
        var normalizedRoot = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        while (!string.IsNullOrWhiteSpace(current) && current.StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase))
        {
            var info = new DirectoryInfo(current);
            if (info.LinkTarget is not null) return true;
            if (WorkspaceGuard.PathsEqual(current, normalizedRoot)) break;
            current = Directory.GetParent(current)?.FullName;
        }
        return File.Exists(target) && new FileInfo(target).LinkTarget is not null;
    }

    private static bool IsSymlink(ZipArchiveEntry entry) => ((entry.ExternalAttributes >> 16) & 0xF000) == 0xA000;
    private static async Task<byte[]> ReadEntryAsync(ZipArchiveEntry entry, CancellationToken token) { await using var stream = entry.Open(); using var memory = new MemoryStream(); await stream.CopyToAsync(memory, token); return memory.ToArray(); }
    private static async Task<string> HashFileAsync(string path, CancellationToken token) { await using var stream = File.OpenRead(path); return Convert.ToHexString(await SHA256.HashDataAsync(stream, token)); }
    private static string HashBytes(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));
    private static bool HashEquals(string left, string right) => string.Equals(left.Trim(), right.Trim(), StringComparison.OrdinalIgnoreCase);

    private static async Task<CommandResult> RunProcessAsync(string fileName, IReadOnlyList<string> args, string directory, CancellationToken token)
    {
        using var process = new Process { StartInfo = new ProcessStartInfo { FileName = fileName, WorkingDirectory = directory, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true } };
        foreach (var arg in args) process.StartInfo.ArgumentList.Add(arg);
        try { process.Start(); var outputTask = process.StandardOutput.ReadToEndAsync(token); var errorTask = process.StandardError.ReadToEndAsync(token); await process.WaitForExitAsync(token); var output = (await outputTask).Trim(); var error = (await errorTask).Trim(); return new(process.ExitCode == 0, string.IsNullOrWhiteSpace(output) ? (string.IsNullOrWhiteSpace(error) ? $"Exitcode {process.ExitCode}" : error) : output); }
        catch (Exception exception) { return new(false, exception.Message); }
    }

    private static string BuildDetails(UpdatePackageManifest manifest, IReadOnlyList<PreparedUpdateFile> files, GitContextSummary? git, bool launchWorkspaceApp, string? launchExecutablePath) => string.Join(Environment.NewLine, new[] { $"PACKAGE-ID: {manifest.PackageId ?? "(nicht angegeben)"}", $"DESCRIPTION: {manifest.Description ?? "(keine)"}", $"BRANCH: {git?.Branch ?? "(kein Git-Repository)"}", $"POST-APPLY-LAUNCH: {(!launchWorkspaceApp ? "nicht angefordert" : launchExecutablePath is null ? "angefordert · nicht verfügbar" : "angefordert · verfügbar · " + Path.GetFileName(launchExecutablePath))}", $"FILES: {files.Count}", $"FOREIGN-WORKTREE-FILES: {(git is null ? "(nicht verfügbar)" : CountForeignStatusFiles(git.ShortStatus, files))}", "TARGETS:", string.Join(Environment.NewLine, files.Select(file => $"- {file.RelativePath} · {(file.IsDelete ? "DELETE" : File.Exists(file.TargetPath) ? "REPLACE" : "CREATE")}")) });
    private static int CountForeignStatusFiles(string status, IReadOnlyList<PreparedUpdateFile> files) => status.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Count(line => !line.StartsWith("##", StringComparison.Ordinal) && !files.Any(file => line.Contains(file.RelativePath, StringComparison.OrdinalIgnoreCase)));

    private static UpdatePackageExecutionResult Result(UpdatePackageStatus status, WorkspaceProfile workspace, GitContextSummary? git, string message, string? details, string? packagePath, bool isStatusRequest = false, bool launchWorkspaceApp = false)
    {
        var builder = new StringBuilder();
        builder.AppendLine("CHAT-ABC-RESULT: " + (isStatusRequest ? "UPDATE-STATUS" : "APPLY-UPDATE"));
        builder.AppendLine($"STATUS: {ToProtocolStatus(status)}");
        builder.AppendLine($"WORKSPACE-ID: {workspace.WorkspaceId}"); builder.AppendLine($"WORKSPACE: {workspace.DisplayName}"); builder.AppendLine($"BRANCH: {git?.Branch ?? "(nicht verfügbar)"}");
        if (!string.IsNullOrWhiteSpace(packagePath)) builder.AppendLine($"PACKAGE: {packagePath}");
        builder.AppendLine($"MESSAGE: {message.Replace("\r", " ").Replace("\n", " ").Trim()}");
        if (!string.IsNullOrWhiteSpace(details)) { builder.AppendLine(); builder.AppendLine("DETAILS:"); builder.AppendLine(details.Trim()); }
        return new UpdatePackageExecutionResult(status, builder.ToString().TrimEnd(), launchWorkspaceApp);
    }
    private static string ToProtocolStatus(UpdatePackageStatus status) => status switch { UpdatePackageStatus.FailedRolledBack => "FAILED_ROLLED_BACK", UpdatePackageStatus.FailedRollbackIncomplete => "FAILED_ROLLBACK_INCOMPLETE", UpdatePackageStatus.SuccessLaunchFailed => "SUCCESS_LAUNCH_FAILED", _ => status.ToString().ToUpperInvariant() };

    private sealed class UpdatePackageManifest { public string? Format { get; set; } public string? WorkspaceId { get; set; } public string? Repository { get; set; } public string? ExpectedBranch { get; set; } public string? PackageId { get; set; } public string? Description { get; set; } public string? Verify { get; set; } public bool AllowCreate { get; set; } public bool AllowDelete { get; set; } public UpdatePackagePostApply? PostApply { get; set; } public List<UpdatePackageFile>? Files { get; set; } }
    private sealed record UpdatePackagePostApply(bool LaunchWorkspaceApp);
    private sealed class UpdatePackageFile { public string? Path { get; set; } public string? ExpectedSha256 { get; set; } public string? NewSha256 { get; set; } public string? Operation { get; set; } }
    private sealed record PreparedUpdateFile(UpdatePackageFile Manifest, string RelativePath, string TargetPath, bool IsDelete, byte[]? Content);
    private sealed record FileBackup(PreparedUpdateFile File, string BackupPath, bool Existed);
    private sealed record CommandResult(bool IsSuccess, string Message);
    private sealed record VerificationResult(bool IsSuccess, string Message, string Details);
    private sealed record RollbackResult(bool IsSuccess, string Message);
    private enum PostApplyLaunchStatus { NotRequested, Started, AlreadyRunning, Failed }
    private sealed record PostApplyLaunchResult(PostApplyLaunchStatus Status, string Details);
    private sealed record PreflightResult(UpdatePackageStatus Status, string Message, GitContextSummary? Git, string? PackagePath, UpdatePackageManifest? Manifest, IReadOnlyList<PreparedUpdateFile>? Files, string? Details, string? LaunchExecutablePath = null)
    { public static PreflightResult Fail(UpdatePackageStatus status, string message, GitContextSummary? git = null, string? packagePath = null) => new(status, message, git, packagePath, null, null, null); }
}
