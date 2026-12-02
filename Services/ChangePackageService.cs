using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ChatABC.Models;

namespace ChatABC.Services;

internal enum ChangePackageStatus
{
    Applicable,
    Applied,
    AlreadyApplied,
    Conflict,
    NotFound,
    WrongWorkspace,
    InvalidPackage,
    VerificationFailed,
    ApprovalRequired
}

internal sealed record ChangePackageExecutionResult(
    ChangePackageStatus Status,
    string Markdown,
    string? DebugExecutablePath = null,
    ChangePackageVerifyMode? PackageVerifyMode = null,
    int? ChangedFileCount = null,
    ChangePackageApproval? Approval = null,
    string? Preview = null);

internal sealed record ChangePackageApproval(string PackageSha256, string WorkspaceId, string RootPath, ChangePackageVerifyMode VerifyMode);

internal sealed record FullVerificationExecutionResult(
    bool IsSuccess,
    string Markdown);

internal sealed partial class ChangePackageService
{
    private static readonly TimeSpan VerificationProcessTimeout = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan SelfTestTimeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan ProcessTerminationTimeout = TimeSpan.FromSeconds(2);
    private static readonly bool ReleaseBuildEnabled = false;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IGitStatusService _gitStatusService;
    internal Func<string, string, string, CancellationToken, Task<CommandResult>>? NpmRunner { get; set; }

    public ChangePackageService(IGitStatusService gitStatusService)
    {
        _gitStatusService = gitStatusService;
    }

    internal async Task<FullVerificationExecutionResult> RunFullVerificationAsync(
        WorkspaceProfile workspace,
        IProgress<string>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(workspace);

        var tempRoot = Path.Combine(
            Path.GetTempPath(),
            "ChatABC",
            "full-verification",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempRoot);

        var report = new List<string>
        {
            "CHAT-ABC-RESULT: FULL",
            "STATUS: PENDING",
            $"WORKSPACE-ID: {workspace.WorkspaceId}",
            $"WORKSPACE: {workspace.DisplayName}",
            $"REPOSITORY-ROOT: {workspace.RootPath}",
            string.Empty,
            "DETAILS:"
        };
        var hasFailure = false;

        static string ExitCodeText(CommandResult result) =>
            result.ExitCode?.ToString() ?? "(nicht verfügbar)";

        static void AddStep(
            List<string> lines,
            string name,
            string status,
            string message,
            string? command = null,
            string? exitCode = null,
            string? output = null)
        {
            lines.Add(string.Empty);
            lines.Add($"STEP: {name}");
            lines.Add($"STATUS: {status}");
            if (!string.IsNullOrWhiteSpace(command))
            {
                lines.Add($"COMMAND: {command}");
            }
            if (!string.IsNullOrWhiteSpace(exitCode))
            {
                lines.Add($"EXITCODE: {exitCode}");
            }
            lines.Add($"MESSAGE: {message}");
            if (!string.IsNullOrWhiteSpace(output))
            {
                lines.Add("OUTPUT:");
                lines.Add(output);
            }
        }

        try
        {
            string? buildTarget = null;
            try
            {
                if (!TryResolveBuildTargetForVerification(workspace, out buildTarget, out var notApplicableReason))
                {
                    AddStep(report, "DEBUG_BUILD", "NOT APPLICABLE", notApplicableReason!);
                    AddStep(
                        report,
                        "SOLUTION_TESTS",
                        "NOT APPLICABLE",
                        "Workspace besitzt keinen .NET-Build-Einstieg; ein Solution-Testlauf ist für dieses Projekt nicht anwendbar.");
                    AddStep(
                        report,
                        "RELEASE_BUILD",
                        "NOT APPLICABLE",
                        "Release-Builds sind vorerst deaktiviert und werden nicht ausgeführt.");
                    AddStep(
                        report,
                        "SELFTEST",
                        "NOT APPLICABLE",
                        "Ohne .NET-Debug-Artefakt ist kein deklarierter App-Selftest anwendbar.");
                }
            }
            catch (Exception exception) when (
                exception is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException)
            {
                hasFailure = true;
                AddStep(
                    report,
                    "DEBUG_BUILD",
                    "FAIL",
                    $"Workspace-Build-Einstieg konnte nicht eindeutig ermittelt werden: {exception.Message}");
                AddStep(
                    report,
                    "SOLUTION_TESTS",
                    "NOT APPLICABLE",
                    "Ohne eindeutig ermittelten Build-/Solution-Einstieg kann kein vollständiger Solution-Testlauf gestartet werden.");
                AddStep(
                    report,
                    "RELEASE_BUILD",
                    "NOT APPLICABLE",
                    "Release-Builds sind vorerst deaktiviert und werden nicht ausgeführt.");
                AddStep(
                    report,
                    "SELFTEST",
                    "NOT APPLICABLE",
                    "Ohne erfolgreich erzeugtes Debug-Artefakt kann kein deklarierter Selftest geprüft werden.");
            }

            CommandResult? debug = null;
            string? debugArtifacts = null;

            if (buildTarget is not null)
            {
                var displayTarget = Path.GetRelativePath(workspace.RootPath, buildTarget);
                report.Add(string.Empty);
                report.Add($"BUILD-TARGET: {displayTarget}");

                debugArtifacts = Path.Combine(tempRoot, "debug");
                var debugArgs = new[]
                {
                    "build",
                    buildTarget,
                    "-c",
                    "Debug",
                    "--nologo",
                    "--artifacts-path",
                    debugArtifacts
                };
                progress?.Report("FULL · Debug-Build läuft …");
                debug = await RunProcessAsync(
                    "dotnet",
                    debugArgs,
                    Path.GetDirectoryName(buildTarget)!,
                    cancellationToken,
                    VerificationProcessTimeout);
                AddStep(
                    report,
                    "DEBUG_BUILD",
                    debug.IsSuccess ? "PASS" : "FAIL",
                    debug.IsSuccess ? "Debug-Build erfolgreich." : "Debug-Build fehlgeschlagen.",
                    FormatCommandLine("dotnet", debugArgs),
                    ExitCodeText(debug),
                    debug.Message);
                hasFailure |= !debug.IsSuccess;

                progress?.Report("FULL · Solution-Testlauf läuft …");
                var testResultsRoot = Path.Combine(tempRoot, "test-results");
                Directory.CreateDirectory(testResultsRoot);
                try
                {
                    var testInvocation = WorkspaceCommandRunner.CreateTestInvocation(
                        workspace.RootPath,
                        buildTarget,
                        "Debug",
                        Path.Combine(tempRoot, "tests"),
                        testResultsRoot);

                    var sdk = await RunProcessAsync(
                        "dotnet",
                        new[] { "--version" },
                        testInvocation.WorkingDirectory,
                        cancellationToken,
                        VerificationProcessTimeout);

                    if (!sdk.IsSuccess)
                    {
                        hasFailure = true;
                        AddStep(
                            report,
                            "SOLUTION_TESTS",
                            "FAIL",
                            ".NET-SDK-Version konnte vor dem Testlauf nicht zuverlässig ermittelt werden.",
                            FormatCommandLine("dotnet", new[] { "--version" }),
                            ExitCodeText(sdk),
                            sdk.Message);
                    }
                    else
                    {
                        var tests = await RunProcessAsync(
                            "dotnet",
                            testInvocation.Arguments,
                            testInvocation.WorkingDirectory,
                            cancellationToken,
                            VerificationProcessTimeout);

                        string testStatus;
                        string testMessage;
                        if (!tests.IsSuccess)
                        {
                            testStatus = "FAIL";
                            testMessage = "Vollständiger Solution-Testlauf fehlgeschlagen.";
                            hasFailure = true;
                        }
                        else if (testInvocation.UsesMicrosoftTestingPlatform)
                        {
                            testStatus = "PASS";
                            testMessage = "Vollständiger Solution-Testlauf über Microsoft Testing Platform erfolgreich.";
                        }
                        else
                        {
                            var summary = ReadTestResultSummary(testResultsRoot);
                            if (summary.Total == 0)
                            {
                                testStatus = "NOT APPLICABLE";
                                testMessage = "Test-Runner lief erfolgreich, aber es wurde kein TRX-Testfall nachgewiesen.";
                            }
                            else if (summary.Failed > 0)
                            {
                                testStatus = "FAIL";
                                testMessage =
                                    $"{summary.Passed}/{summary.Total} bestanden, {summary.Failed} fehlgeschlagen, {summary.Skipped} nicht ausgeführt.";
                                hasFailure = true;
                            }
                            else
                            {
                                testStatus = "PASS";
                                testMessage =
                                    $"{summary.Passed}/{summary.Total} bestanden, {summary.Failed} fehlgeschlagen, {summary.Skipped} nicht ausgeführt.";
                            }
                        }

                        AddStep(
                            report,
                            "SOLUTION_TESTS",
                            testStatus,
                            $"{testMessage} Runner: {testInvocation.RunnerName}. SDK: {sdk.Message}.",
                            FormatCommandLine("dotnet", testInvocation.Arguments),
                            ExitCodeText(tests),
                            tests.Message);
                    }
                }
                catch (Exception exception) when (
                    exception is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException)
                {
                    hasFailure = true;
                    AddStep(
                        report,
                        "SOLUTION_TESTS",
                        "FAIL",
                        $"Testaufruf konnte nicht vorbereitet werden: {exception.Message}");
                }

                if (ReleaseBuildEnabled)
                {
                    var releaseArgs = new[]
                    {
                        "build",
                        buildTarget,
                        "-c",
                        "Release",
                        "--nologo",
                        "--artifacts-path",
                        Path.Combine(tempRoot, "release")
                    };
                    progress?.Report("FULL · Release-Build läuft …");
                    var release = await RunProcessAsync(
                        "dotnet",
                        releaseArgs,
                        Path.GetDirectoryName(buildTarget)!,
                        cancellationToken,
                        VerificationProcessTimeout);
                    AddStep(
                        report,
                        "RELEASE_BUILD",
                        release.IsSuccess ? "PASS" : "FAIL",
                        release.IsSuccess ? "Release-Build erfolgreich." : "Release-Build fehlgeschlagen.",
                        FormatCommandLine("dotnet", releaseArgs),
                        ExitCodeText(release),
                        release.Message);
                    hasFailure |= !release.IsSuccess;
                }
                else
                {
                    AddStep(
                        report,
                        "RELEASE_BUILD",
                        "NOT APPLICABLE",
                        "Release-Builds sind vorerst deaktiviert und werden nicht ausgeführt.");
                }

                if (debug is null || !debug.IsSuccess || debugArtifacts is null)
                {
                    AddStep(
                        report,
                        "SELFTEST",
                        "NOT APPLICABLE",
                        "Debug-Build war nicht erfolgreich; dadurch steht kein verifiziertes Debug-Artefakt für einen Selftest bereit.");
                }
                else
                {
                    var preferredExecutableName = Path.GetFileNameWithoutExtension(buildTarget);
                    var debugExe = new DebugExecutableLocator().FindUniqueInArtifacts(
                        workspace.RootPath,
                        Path.Combine(debugArtifacts, "bin"),
                        preferredExecutableName);

                    if (debugExe is null)
                    {
                        AddStep(
                            report,
                            "SELFTEST",
                            "NOT APPLICABLE",
                            "Kein eindeutiges Debug-App-Artefakt für einen Selftest gefunden.");
                    }
                    else if (!ArtifactDeclaresSelfTest(debugExe))
                    {
                        AddStep(
                            report,
                            "SELFTEST",
                            "NOT APPLICABLE",
                            $"Das Debug-Artefakt '{Path.GetFileName(debugExe)}' deklariert keinen '--self-test'-Vertrag.");
                    }
                    else
                    {
                        progress?.Report("FULL · Selftest läuft …");
                        var selfTestFile = string.Equals(
                            Path.GetExtension(debugExe),
                            ".dll",
                            StringComparison.OrdinalIgnoreCase)
                            ? "dotnet"
                            : debugExe;
                        var selfTestArgs = string.Equals(
                            Path.GetExtension(debugExe),
                            ".dll",
                            StringComparison.OrdinalIgnoreCase)
                            ? new[] { debugExe, "--self-test" }
                            : new[] { "--self-test" };

                        var selfTest = await RunProcessAsync(
                            selfTestFile,
                            selfTestArgs,
                            workspace.RootPath,
                            cancellationToken,
                            SelfTestTimeout);
                        AddStep(
                            report,
                            "SELFTEST",
                            selfTest.IsSuccess ? "PASS" : "FAIL",
                            selfTest.IsSuccess
                                ? $"Deklarierter Selftest für '{Path.GetFileName(debugExe)}' erfolgreich."
                                : $"Deklarierter Selftest für '{Path.GetFileName(debugExe)}' fehlgeschlagen.",
                            FormatCommandLine(selfTestFile, selfTestArgs),
                            ExitCodeText(selfTest),
                            selfTest.Message);
                        hasFailure |= !selfTest.IsSuccess;
                    }
                }
            }

            var npm = await NpmVerificationService.VerifyAsync(workspace.RootPath, progress, cancellationToken, NpmRunner);
            AddStep(report, "NPM_CHECK", npm.Applicable ? (npm.Success ? "PASS" : "FAIL") : "NOT APPLICABLE", npm.Details);
            hasFailure |= !npm.Success;

            progress?.Report("FULL · git diff --check läuft …");
            var git = await _gitStatusService.GetContextSummaryAsync(
                workspace.RootPath,
                cancellationToken);
            if (git is null)
            {
                AddStep(
                    report,
                    "GIT_DIFF_CHECK",
                    "NOT APPLICABLE",
                    "Workspace ist kein Git-Repository.");
            }
            else
            {
                var diffCheck = await RunGitDiffCheckAsync(
                    workspace.RootPath,
                    Array.Empty<ManifestFileChange>(),
                    cancellationToken);
                var diagnostics = ExtractDiffCheckDiagnostics(diffCheck.Message);
                var notices = ExtractLineEndingNotices(diffCheck.Message);
                var diffSuccess = diffCheck.IsSuccess && diagnostics.Count == 0;

                var message = diagnostics.Count > 0
                    ? $"{diagnostics.Count} git-diff-check-Fehler gefunden."
                    : diffCheck.IsSuccess
                        ? notices.Count > 0
                            ? $"Keine diff-check-Fehler; {notices.Count} Line-Ending-Hinweis(e) wurden nur diagnostisch gemeldet."
                            : "git diff --check ohne Befund."
                        : "git diff --check konnte nicht erfolgreich ausgeführt werden.";

                AddStep(
                    report,
                    "GIT_DIFF_CHECK",
                    diffSuccess ? "PASS" : "FAIL",
                    message,
                    FormatCommandLine("git", new[] { "diff", "--check", "--" }),
                    ExitCodeText(diffCheck),
                    diffCheck.Message);
                hasFailure |= !diffSuccess;
            }

            progress?.Report("FULL · Verifikation abgeschlossen.");

            var finalStatus = hasFailure ? "FAIL" : "PASS";
            var finalMessage = hasFailure
                ? "Mindestens ein notwendiger Prüfschritt ist fehlgeschlagen. Es wurden keine Reparaturen oder Git-Mutationen durchgeführt."
                : npm.Applicable
                    ? "Alle anwendbaren Prüfschritte wurden erfolgreich abgeschlossen. npm-Skripte können Build-Artefakte oder andere Nebeneffekte erzeugen; es wurden keine Git-Mutationen durchgeführt."
                    : "Alle anwendbaren Prüfschritte wurden erfolgreich abgeschlossen. Es wurden keine Dateien verändert und keine Git-Mutationen durchgeführt.";

            report[1] = $"STATUS: {finalStatus}";
            report.Insert(5, $"MESSAGE: {finalMessage}");

            return new FullVerificationExecutionResult(
                !hasFailure,
                string.Join(Environment.NewLine, report));
        }
        finally
        {
            try
            {
                Directory.Delete(tempRoot, recursive: true);
            }
            catch
            {
            }
        }
    }

    public async Task<ChangePackageExecutionResult> GetStatusAsync(
        WorkspaceProfile workspace,
        ChangePackageProtocolRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(request);

        var preflight = await PreflightAsync(workspace, request, cancellationToken);
        try
        {
            var result = await ResultAsync(preflight.Status, workspace, preflight.Message, preflight.Details, cancellationToken, isStatusRequest: true);
            return result with
            {
                PackageVerifyMode = preflight.Package?.VerifyMode,
                ChangedFileCount = preflight.Package?.Files.Count,
                Approval = preflight.Status == ChangePackageStatus.Applicable && preflight.Package is not null
                    ? preflight.Package.CreateApproval(workspace, request.Kind == ChangePackageProtocolRequestKind.PatchStatus
                        ? preflight.Package.VerifyMode : request.VerifyMode) : null,
                Preview = preflight.Package?.Preview
            };
        }
        finally
        {
            preflight.Package?.Dispose();
        }
    }

    public async Task<ChangePackageExecutionResult> ApplyAsync(
        WorkspaceProfile workspace,
        ChangePackageProtocolRequest request,
        IProgress<string>? progress = null,
        CancellationToken cancellationToken = default,
        ChangePackageApproval? approval = null,
        bool requireApproval = false)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(request);
        var diagnostic = new OperationDiagnosticSnapshot(workspace, "APPLY-CHANGE-PACKAGE", request.PackagePath);
        var result = await ApplyCoreAsync(workspace, request, diagnostic, progress, cancellationToken, approval, requireApproval);
        var semantic = result.Status is ChangePackageStatus.Applied or ChangePackageStatus.AlreadyApplied ? "OK"
            : result.Status == ChangePackageStatus.VerificationFailed ? "FAILED" : "INVALID";
        return result with { Markdown = diagnostic.AppendTo(result.Markdown, ToProtocolStatus(result.Status), semantic) };
    }

    private async Task<ChangePackageExecutionResult> ApplyCoreAsync(
        WorkspaceProfile workspace,
        ChangePackageProtocolRequest request,
        OperationDiagnosticSnapshot diagnostic,
        IProgress<string>? progress,
        CancellationToken cancellationToken,
        ChangePackageApproval? approval,
        bool requireApproval)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(request);

        progress?.Report("Change Package · Preflight …");
        diagnostic.Begin("PREFLIGHT");
        var preflight = await PreflightAsync(workspace, request, cancellationToken, diagnostic);
        if (preflight.Status is ChangePackageStatus.Applicable or ChangePackageStatus.AlreadyApplied) diagnostic.Succeed();
        if (preflight.Status == ChangePackageStatus.AlreadyApplied)
        {
            try
            {
                return await ResultAsync(
                    ChangePackageStatus.AlreadyApplied,
                    workspace,
                    "Change Package ist bereits vollständig angewendet. Es wurde nichts verändert.",
                    preflight.Details,
                    cancellationToken);
            }
            finally
            {
                preflight.Package?.Dispose();
            }
        }

        if (preflight.Status != ChangePackageStatus.Applicable || preflight.Package is null)
        {
            return await ResultAsync(preflight.Status, workspace, preflight.Message, preflight.Details, cancellationToken);
        }

        // The freshly extracted archive is the exact byte stream approved by the user.
        // Manifest v3 cannot be applied through an unconfirmed service call.
        if ((preflight.Package.SchemaVersion == 3 || requireApproval || approval is not null) &&
            approval != preflight.Package.CreateApproval(workspace, request.VerifyMode))
        {
            preflight.Package.Dispose();
            diagnostic.Begin("APPROVAL");
            diagnostic.Fail("APPROVAL_MISMATCH", "No matching approval for this package, workspace and verification mode.");
            return await ResultAsync(ChangePackageStatus.ApprovalRequired, workspace,
                "Paket, Workspace oder Verifikationsmodus wurde nicht in diesem Zustand bestätigt. Keine Datei wurde angewendet.",
                preflight.Details, cancellationToken);
        }

        var backups = new List<FileBackup>();
        var createdDirectories = new List<string>();
        var stagingFiles = new List<string>();
        try
        {
            var npmBefore = await NpmVerificationService.DiscoverAsync(workspace.RootPath, cancellationToken);
            progress?.Report("Change Package · Verifikations-Baseline wird erfasst …");
            diagnostic.Begin("BASELINE");
            var verificationBaseline = await CaptureVerificationBaselineAsync(
                workspace,
                preflight.Package.Files,
                preflight.Package.ExtractionRoot,
                request.VerifyMode,
                cancellationToken);

            diagnostic.Succeed();
            diagnostic.Begin("FRESHNESS");
            // Baseline processes may change files. Check the entire original
            // state and all materialized target bytes again before any write.
            foreach (var file in preflight.Package.Files)
            {
                var targetPath = ResolveWorkspacePath(workspace.RootPath, file.Path);
                var state = await EvaluateFileStateAsync(file, targetPath, cancellationToken);
                if (state.Status != FileStateStatus.Source)
                {
                    diagnostic.Fail("SOURCE_STATE_CHANGED", "The source state changed after preflight.");
                    return await ResultAsync(ChangePackageStatus.Conflict, workspace,
                        $"Ausgangszustand nach Preflight verändert: '{file.Path}'. Keine Datei wurde angewendet.",
                        preflight.Details, cancellationToken);
                }
                if (file.Operation != FileChangeOperation.Delete)
                {
                    var payloadPath = ResolvePayloadPath(preflight.Package.ExtractionRoot, file.Path);
                    if (!HashEquals(await HashFileAsync(payloadPath, cancellationToken), file.NewSha256!))
                        throw new InvalidDataException($"Vorbereiteter Zielhash stimmt nicht für '{file.Path}'.");
                }
            }
            diagnostic.Succeed();
            diagnostic.Begin("BACKUP/APPLY");
            progress?.Report("Change Package · Dateien werden angewendet …");
            foreach (var file in preflight.Package.Files)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var targetPath = ResolveWorkspacePath(workspace.RootPath, file.Path);
                byte[]? bytes = null;
                if (file.Operation != FileChangeOperation.Delete)
                {
                    bytes = await File.ReadAllBytesAsync(ResolvePayloadPath(preflight.Package.ExtractionRoot, file.Path), cancellationToken);
                    if (!HashEquals(HashBytes(bytes), file.NewSha256!))
                        throw new InvalidDataException($"Vorbereiteter Zielhash stimmt nicht für '{file.Path}'.");
                }

                // A staged file in the same directory avoids partial writes and
                // writing through hard links. Recheck the original immediately
                // before replacing/deleting its directory entry.
                string? stagedPath = null;
                try
                {
                    if (bytes is not null)
                    {
                        if (file.Operation == FileChangeOperation.Create)
                            EnsureTargetDirectories(workspace.RootPath, file.Path, createdDirectories);
                        stagedPath = await StageFileAsync(targetPath, bytes, cancellationToken, stagingFiles);
                    }
                    targetPath = ResolveWorkspacePath(workspace.RootPath, file.Path);
                    var originalBytes = await ReadExpectedSourceAsync(file, targetPath, cancellationToken);
                    cancellationToken.ThrowIfCancellationRequested();
                    switch (file.Operation)
                    {
                        case FileChangeOperation.Create:
                            File.Move(stagedPath!, targetPath, overwrite: false);
                            break;
                        case FileChangeOperation.Modify:
                        case FileChangeOperation.Patch:
                            try
                            {
                                File.Replace(stagedPath!, targetPath, null);
                            }
                            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                            {
                                // Windows ReplaceFile can fail after displacing the old
                                // directory entry. Roll back a missing or installed target;
                                // never overwrite an unrelated observed file on this path.
                                bool restore;
                                try
                                {
                                    targetPath = ResolveWorkspacePath(workspace.RootPath, file.Path);
                                    restore = !File.Exists(targetPath) && !Directory.Exists(targetPath) ||
                                        File.Exists(targetPath) && HashEquals(await HashFileAsync(targetPath, CancellationToken.None), file.NewSha256!);
                                }
                                catch (Exception checkException) when (checkException is IOException or UnauthorizedAccessException or InvalidDataException)
                                {
                                    // Do not claim a clean rollback when the displaced
                                    // original cannot be inspected or restored safely.
                                    restore = true;
                                }
                                if (restore) backups.Add(new FileBackup(file, true, originalBytes));
                                throw;
                            }
                            break;
                        case FileChangeOperation.Delete:
                            File.Delete(targetPath);
                            break;
                        default:
                            throw new InvalidDataException($"Unbekannte Operation für '{file.Path}'.");
                    }
                    // Only mutations that actually succeeded are rollback targets.
                    backups.Add(new FileBackup(file, originalBytes is not null, originalBytes));
                }
                finally
                {
                    if (stagedPath is not null)
                    {
                        DeleteStagedFile(workspace.RootPath, stagedPath);
                        stagingFiles.Remove(stagedPath);
                    }
                }
            }

            progress?.Report("Change Package · Zielzustand wird geprüft …");
            diagnostic.Succeed();
            diagnostic.Begin("TARGET-HASHES");
            var targetVerification = await VerifyTargetStateAsync(workspace.RootPath, preflight.Package.Files, cancellationToken, diagnostic);
            if (!targetVerification.IsSuccess)
            {
                diagnostic.Fail("TARGET_STATE_MISMATCH", targetVerification.Message);
                diagnostic.Begin("ROLLBACK");
                var rollback = await RestoreAsync(workspace.RootPath, backups, createdDirectories, stagingFiles, CancellationToken.None);
                if (rollback.IsSuccess) diagnostic.Succeed();
                else diagnostic.RollbackFailed();
                return await ResultAsync(
                    ChangePackageStatus.VerificationFailed,
                    workspace,
                    $"Zielzustand konnte nicht verifiziert werden. {rollback.Message}",
                    FormatFailureDetails(
                        rollback.IsSuccess ? "TARGET_STATE_MISMATCH" : "ROLLBACK_FAILED",
                        targetVerification.Details,
                        rollback),
                    CancellationToken.None);
            }

            diagnostic.Succeed();
            diagnostic.Begin("VERIFICATION");
            var verification = await VerifyBuildAndTestsAsync(
                workspace,
                preflight.Package.ExtractionRoot,
                preflight.Package.Files,
                request.VerifyMode,
                verificationBaseline,
                npmBefore,
                progress,
                cancellationToken,
                diagnostic);
            if (!verification.IsSuccess)
            {
                diagnostic.Fail(verification.FailureReason ?? "VERIFICATION_FAILED", verification.Message);
                diagnostic.Begin("ROLLBACK");
                var rollback = await RestoreAsync(workspace.RootPath, backups, createdDirectories, stagingFiles, CancellationToken.None);
                if (rollback.IsSuccess) diagnostic.Succeed();
                else diagnostic.RollbackFailed();
                return await ResultAsync(
                    ChangePackageStatus.VerificationFailed,
                    workspace,
                    $"Verifikation fehlgeschlagen: {verification.Message} {rollback.Message}",
                    FormatFailureDetails(
                        rollback.IsSuccess ? verification.FailureReason ?? "VERIFICATION_FAILED" : "ROLLBACK_FAILED",
                        verification.Details,
                        rollback),
                    CancellationToken.None);
            }

            diagnostic.Succeed();
            diagnostic.Begin("FINAL-TARGET-HASHES");
            var finalTarget = await VerifyTargetStateAsync(workspace.RootPath, preflight.Package.Files, cancellationToken, diagnostic);
            if (!finalTarget.IsSuccess)
            {
                diagnostic.Fail("TARGET_STATE_MISMATCH", finalTarget.Message);
                diagnostic.Begin("ROLLBACK");
                var rollback = await RestoreAsync(workspace.RootPath, backups, createdDirectories, stagingFiles, CancellationToken.None);
                if (rollback.IsSuccess) diagnostic.Succeed();
                else diagnostic.RollbackFailed();
                return await ResultAsync(ChangePackageStatus.VerificationFailed, workspace,
                    $"Zielzustand nach Verifikation verändert. {rollback.Message}",
                    FormatFailureDetails(rollback.IsSuccess ? "TARGET_STATE_MISMATCH" : "ROLLBACK_FAILED", finalTarget.Details, rollback),
                    CancellationToken.None);
            }
            diagnostic.Succeed();
            var applied = await ResultAsync(
                ChangePackageStatus.Applied,
                workspace,
                verification.HasTestFailures
                    ? "Change Package wurde angewendet. Build und Integrität sind verifiziert; Tests enthalten Fehler oder Regressionen und die Anwendung ist daher nicht vollständig verifiziert."
                    : "Change Package wurde anhand des tatsächlichen Dateizustands angewendet und verifiziert. Git-Branch, HEAD, Staging und Working-Tree-Cleanliness waren keine Apply-Voraussetzung.",
                string.Join(Environment.NewLine, preflight.Details, verification.Details, finalTarget.Details),
                cancellationToken);
            return applied with { DebugExecutablePath = verification.DebugExecutablePath };
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException or JsonException or OperationCanceledException or ArgumentException or NotSupportedException)
        {
            diagnostic.Fail("APPLY_ERROR", "The existing apply phase raised " + exception.GetType().Name + ".");
            diagnostic.Begin("ROLLBACK");
            var rollback = await RestoreAsync(workspace.RootPath, backups, createdDirectories, stagingFiles, CancellationToken.None);
            if (rollback.IsSuccess) diagnostic.Succeed();
            else diagnostic.RollbackFailed();
            return await ResultAsync(
                ChangePackageStatus.VerificationFailed,
                workspace,
                $"Apply fehlgeschlagen: {exception.Message} {rollback.Message}",
                FormatFailureDetails(
                    rollback.IsSuccess ? "APPLY_ERROR" : "ROLLBACK_FAILED",
                    null,
                    rollback),
                CancellationToken.None);
        }
        finally
        {
            preflight.Package.Dispose();
        }
    }

    private async Task<PreflightResult> PreflightAsync(
        WorkspaceProfile workspace,
        ChangePackageProtocolRequest request,
        CancellationToken cancellationToken,
        OperationDiagnosticSnapshot? diagnostic = null)
    {
        if (!request.IsValid)
        {
            return PreflightResult.Fail(ChangePackageStatus.InvalidPackage, request.ValidationError ?? "Ungültige Anforderung.");
        }

        if (!string.IsNullOrWhiteSpace(request.WorkspaceId) &&
            !string.Equals(request.WorkspaceId, workspace.WorkspaceId, StringComparison.OrdinalIgnoreCase))
        {
            return PreflightResult.Fail(
                ChangePackageStatus.WrongWorkspace,
                $"Request erwartet Workspace-ID '{request.WorkspaceId}', aktiv ist '{workspace.WorkspaceId}'.");
        }

        string packagePath;
        try
        {
            packagePath = ResolveArtifactPath(request.PackagePath!);
        }
        catch (Exception exception)
        {
            return PreflightResult.Fail(ChangePackageStatus.NotFound, $"Change-Package-Pfad ist ungültig: {exception.Message}");
        }

        if (!File.Exists(packagePath))
        {
            diagnostic?.Empty("FILE_NOT_FOUND");
            return PreflightResult.Fail(ChangePackageStatus.NotFound, $"Change Package wurde nicht gefunden: {packagePath}");
        }

        var tempRoot = Path.Combine(Path.GetTempPath(), "ChatABC", "change-package", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempRoot);

        try
        {
            HashSet<string> archiveEntryNames;
            string packageSha256;
            // Hash and extract the same open stream, not two independent path reads.
            using (var stream = new FileStream(packagePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                packageSha256 = Convert.ToHexString(await System.Security.Cryptography.SHA256.HashDataAsync(stream, cancellationToken)).ToLowerInvariant();
                stream.Position = 0;
                using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
                diagnostic?.PackageSource(packagePath, packageSha256);
                archiveEntryNames = archive.Entries
                    .Where(entry => !entry.FullName.EndsWith('/') && !entry.FullName.EndsWith('\\'))
                    .Select(entry => entry.FullName)
                    .ToHashSet(StringComparer.Ordinal);
                ExtractSafe(archive, tempRoot);
            }

            var manifestPath = Path.Combine(tempRoot, "manifest.json");
            if (!File.Exists(manifestPath))
            {
                return PreflightResult.FailAndCleanup(ChangePackageStatus.InvalidPackage, "Change Package enthält keine manifest.json.", tempRoot);
            }

            using var manifestDocument = JsonDocument.Parse(await File.ReadAllTextAsync(manifestPath, cancellationToken));
            RejectDuplicateProperties(manifestDocument.RootElement);
            var manifest = manifestDocument.RootElement.Deserialize<ChangePackageManifest>(JsonOptions);
            if (manifest?.SchemaVersion == 3)
            {
                var strictOptions = new JsonSerializerOptions(JsonOptions)
                {
                    UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow
                };
                manifest = manifestDocument.RootElement.Deserialize<ChangePackageManifest>(strictOptions);
            }
            diagnostic?.Source("ZIP-MANIFEST", "manifest.json");
            if (manifest is null)
            {
                return PreflightResult.FailAndCleanup(ChangePackageStatus.InvalidPackage, "manifest.json ist leer.", tempRoot);
            }

            var manifestError = ValidateManifest(manifest, workspace);
            if (manifest.Files is { Count: 0 }) diagnostic?.Empty("NO_ITEMS");
            if (manifestError is not null)
            {
                return PreflightResult.FailAndCleanup(manifestError.Value.Status, manifestError.Value.Message, tempRoot);
            }

            ChangePackageVerifyMode packageVerifyMode;
            try
            {
                packageVerifyMode = ResolveManifestVerifyMode(manifest.VerifyMode);
            }
            catch (InvalidDataException exception)
            {
                return PreflightResult.FailAndCleanup(ChangePackageStatus.InvalidPackage, exception.Message, tempRoot);
            }

            var normalizedFiles = new List<ManifestFileChange>();
            var seenPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in manifest.Files!)
            {
                if (item is null || string.IsNullOrWhiteSpace(item.Path))
                    throw new InvalidDataException("Manifest enthält einen leeren Dateieintrag oder Pfad.");
                var normalizedPath = NormalizeRelativePath(item.Path);
                if (SensitiveFilePolicy.IsBlocked(normalizedPath))
                {
                    return PreflightResult.FailAndCleanup(
                        ChangePackageStatus.InvalidPackage,
                        $"Manifest-Ziel '{normalizedPath}' ist als sensible Datei gesperrt.",
                        tempRoot);
                }

                if (!seenPaths.Add(normalizedPath))
                {
                    return PreflightResult.FailAndCleanup(ChangePackageStatus.InvalidPackage, $"Manifest enthält '{normalizedPath}' mehrfach.", tempRoot);
                }

                if (!TryParseOperation(item.Operation, out var operation))
                {
                    return PreflightResult.FailAndCleanup(ChangePackageStatus.InvalidPackage, $"Ungültige Operation '{item.Operation}' für '{normalizedPath}'.", tempRoot);
                }

                if (manifest.SchemaVersion == 2 && (operation == FileChangeOperation.Patch || item.Blocks is not null))
                    throw new InvalidDataException("Blockoperationen benötigen schemaVersion 3.");
                var blocks = ParseBlocks(item, operation);
                var file = new ManifestFileChange(
                    normalizedPath,
                    operation,
                    NormalizeHash(item.OldSha256),
                    NormalizeHash(item.NewSha256),
                    blocks);

                var contractError = ValidateFileContract(file);
                if (contractError is not null)
                {
                    return PreflightResult.FailAndCleanup(ChangePackageStatus.InvalidPackage, contractError, tempRoot);
                }

                if (operation is FileChangeOperation.Create or FileChangeOperation.Modify)
                {
                    var payloadPath = ResolvePayloadPath(tempRoot, normalizedPath);
                    if (!File.Exists(payloadPath))
                    {
                        return PreflightResult.FailAndCleanup(
                            ChangePackageStatus.InvalidPackage,
                            DescribeMissingPayload(normalizedPath, archiveEntryNames),
                            tempRoot);
                    }

                    var payloadHash = await HashFileAsync(payloadPath, cancellationToken);
                    diagnostic?.Source("ZIP-PAYLOAD", normalizedPath, payloadHash);
                    if (!HashEquals(payloadHash, file.NewSha256!))
                    {
                        return PreflightResult.FailAndCleanup(ChangePackageStatus.InvalidPackage, $"Payload-Hash stimmt für '{normalizedPath}' nicht mit newSha256 überein.", tempRoot);
                    }
                }

                normalizedFiles.Add(file);
            }

            // A file cannot also be a parent directory of another package target.
            foreach (var file in normalizedFiles)
            {
                var parent = file.Path;
                while (parent.Contains('/'))
                {
                    parent = parent[..parent.LastIndexOf('/')];
                    if (seenPaths.Contains(parent))
                        throw new InvalidDataException($"Widersprüchliche Dateipfade: '{parent}' und '{file.Path}'.");
                }
            }
            if (manifest.SchemaVersion == 3)
            {
                var expectedEntries = normalizedFiles
                    .Where(file => file.Operation is FileChangeOperation.Create or FileChangeOperation.Modify)
                    .Select(file => "files/" + file.Path).Append("manifest.json")
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);
                if (!expectedEntries.SetEquals(archiveEntryNames.Select(name => name.Replace('\\', '/'))))
                    throw new InvalidDataException("Manifest v3 enthält fehlende oder nicht deklarierte ZIP-Payloads.");
            }

            var states = new List<FileStateEvaluation>();
            var previews = new List<PackageFilePreview>();
            foreach (var file in normalizedFiles)
            {
                var targetPath = ResolveWorkspacePath(workspace.RootPath, file.Path);
                diagnostic?.Target(file.Path);
                var state = await EvaluateFileStateAsync(file, targetPath, cancellationToken, diagnostic);
                states.Add(state);
                if (state.Status == FileStateStatus.Source && file.Operation == FileChangeOperation.Patch)
                {
                    var original = await File.ReadAllBytesAsync(targetPath, cancellationToken);
                    var patch = BlockPatchEngine.Apply(original, file.OldSha256!, file.NewSha256!, file.Blocks!);
                    var payloadPath = ResolvePayloadPath(tempRoot, file.Path);
                    Directory.CreateDirectory(Path.GetDirectoryName(payloadPath)!);
                    // The computed target uses the existing payload/apply path;
                    // it never comes from a supplied full-file patch payload.
                    await File.WriteAllBytesAsync(payloadPath, patch.TargetBytes, cancellationToken);
                    diagnostic?.SourceBytes("PATCH-TARGET", file.Path, patch.TargetBytes);
                    previews.Add(BuildBlockPreview(file, original, patch));
                }
                else if (state.Status == FileStateStatus.Source)
                {
                    var original = await ReadExpectedSourceAsync(file, targetPath, cancellationToken);
                    var target = file.Operation == FileChangeOperation.Delete ? null :
                        await File.ReadAllBytesAsync(ResolvePayloadPath(tempRoot, file.Path), cancellationToken);
                    if (target is not null && !HashEquals(HashBytes(target), file.NewSha256!))
                        throw new InvalidDataException($"Vorbereiteter Zielhash stimmt nicht für '{file.Path}'.");
                    previews.Add(BuildFilePreview(file, original, target));
                }
            }
            diagnostic?.TargetsComplete();

            var details = string.Join(Environment.NewLine, states.Select(state =>
                $"{state.File.Path}: {state.Status} – {state.Message}" +
                (state.File.Operation == FileChangeOperation.Patch
                    ? $" | PATCH: {state.File.Blocks!.Count} | oldSha256: {state.File.OldSha256} | newSha256: {state.File.NewSha256}" +
                        (state.Status == FileStateStatus.Target ? " | Ankerprüfung nicht möglich: Zielzustand liegt bereits vor." : string.Empty)
                    : string.Empty)));
            var summary = string.Join(Environment.NewLine, previews.Select(preview => preview.Summary));
            var previewText = string.Join(Environment.NewLine + Environment.NewLine, previews.Select(preview => preview.Detail));
            details = $"PACKAGE-SHA256: {packageSha256}" + Environment.NewLine + details;
            if (previews.Count > 0) details += Environment.NewLine + "ÄNDERUNGSVORSCHAU:" + Environment.NewLine + summary;
            if (states.All(state => state.Status == FileStateStatus.Target))
            {
                return PreflightResult.Success(
                    ChangePackageStatus.AlreadyApplied,
                    "Alle Zielpfade entsprechen bereits dem manifestierten Zielzustand.",
                    details,
                    new PreparedPackage(tempRoot, normalizedFiles, packageVerifyMode, manifest.SchemaVersion, packageSha256, previewText));
            }

            if (states.All(state => state.Status == FileStateStatus.Source))
            {
                return PreflightResult.Success(
                    ChangePackageStatus.Applicable,
                    "Alle Zielpfade entsprechen exakt dem manifestierten Ausgangszustand.",
                    details,
                    new PreparedPackage(tempRoot, normalizedFiles, packageVerifyMode, manifest.SchemaVersion, packageSha256, previewText));
            }

            var conflict = states.FirstOrDefault(state => state.Status == FileStateStatus.Conflict);
            var conflictMessage = conflict is not null
                ? $"Konflikt bei '{conflict.File.Path}': {conflict.Message}"
                : "Package ist nur teilweise im Ausgangs- bzw. Zielzustand. Gemischte Zustände werden nicht automatisch fortgesetzt.";
            return PreflightResult.FailAndCleanup(
                ChangePackageStatus.Conflict,
                conflictMessage,
                tempRoot,
                details);
        }
        catch (OperationCanceledException)
        {
            try { Directory.Delete(tempRoot, recursive: true); } catch { }
            throw;
        }
        catch (Exception exception) when (exception is InvalidDataException or IOException or UnauthorizedAccessException or JsonException or ArgumentException or NotSupportedException)
        {
            return PreflightResult.FailAndCleanup(ChangePackageStatus.InvalidPackage, $"Change Package ist ungültig: {exception.Message}", tempRoot);
        }
    }

    internal static ChangePackageVerifyMode ResolveManifestVerifyMode(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return ChangePackageVerifyMode.Fast;

        return value.Trim().ToUpperInvariant() switch
        {
            "FAST" => ChangePackageVerifyMode.Fast,
            "FULL" => ChangePackageVerifyMode.Full,
            _ => throw new InvalidDataException("manifest.json: verifyMode muss FAST oder FULL sein.")
        };
    }

    private (ChangePackageStatus Status, string Message)? ValidateManifest(
        ChangePackageManifest manifest,
        WorkspaceProfile workspace)
    {
        if (manifest.SchemaVersion is not (2 or 3))
        {
            return (ChangePackageStatus.InvalidPackage, $"Nicht unterstützte schemaVersion '{manifest.SchemaVersion}'. Erwartet wird 2 oder 3.");
        }

        if (string.IsNullOrWhiteSpace(manifest.WorkspaceId) ||
            !string.Equals(manifest.WorkspaceId, workspace.WorkspaceId, StringComparison.OrdinalIgnoreCase))
        {
            return (ChangePackageStatus.WrongWorkspace, "Manifest-Workspace-ID passt nicht zum aktiven Workspace.");
        }

        if (!string.IsNullOrWhiteSpace(manifest.Repository))
        {
            try
            {
                if (!WorkspaceGuard.PathsEqual(manifest.Repository, workspace.RootPath))
                {
                    return (ChangePackageStatus.WrongWorkspace, "Manifest-Repository passt nicht zum aktiven Workspace.");
                }
            }
            catch (Exception exception)
            {
                return (ChangePackageStatus.WrongWorkspace, $"Manifest-Repository ist ungültig: {exception.Message}");
            }
        }

        if (manifest.Files is null || manifest.Files.Count == 0)
        {
            return (ChangePackageStatus.InvalidPackage, "Manifest benötigt mindestens einen files-Eintrag.");
        }

        return null;
    }

    private static string? ValidateFileContract(ManifestFileChange file) => file.Operation switch
    {
        FileChangeOperation.Create when file.OldSha256 is not null => $"Create '{file.Path}' muss oldSha256 = null verwenden.",
        FileChangeOperation.Create when file.NewSha256 is null => $"Create '{file.Path}' benötigt newSha256.",
        FileChangeOperation.Modify when file.OldSha256 is null || file.NewSha256 is null => $"Modify '{file.Path}' benötigt oldSha256 und newSha256.",
        FileChangeOperation.Patch when file.OldSha256 is null || file.NewSha256 is null => $"Patch '{file.Path}' benötigt oldSha256 und newSha256.",
        FileChangeOperation.Patch when HashEquals(file.OldSha256!, file.NewSha256!) => $"Patch '{file.Path}' muss unterschiedliche Ausgangs- und Zielhashes haben.",
        FileChangeOperation.Delete when file.OldSha256 is null => $"Delete '{file.Path}' benötigt oldSha256.",
        FileChangeOperation.Delete when file.NewSha256 is not null => $"Delete '{file.Path}' muss newSha256 = null verwenden.",
        _ => null
    };

    private static IReadOnlyList<BlockPatchOperation>? ParseBlocks(ChangePackageFile item, FileChangeOperation operation)
    {
        if (operation != FileChangeOperation.Patch)
        {
            if (item.Blocks is not null) throw new InvalidDataException("Nur patch darf blocks enthalten.");
            return null;
        }
        if (item.Blocks is not { Count: > 0 }) throw new InvalidDataException("Patch benötigt mindestens eine Blockoperation.");
        var result = new List<BlockPatchOperation>(item.Blocks.Count);
        foreach (var block in item.Blocks)
        {
            if (block is null || string.IsNullOrEmpty(block.OldText) || block.OldText.Contains('\0') ||
                block.NewText?.Contains('\0') == true)
                throw new InvalidDataException("Blockoperation benötigt einen gültigen, nicht leeren Anker.");
            var kind = block.Operation switch
            {
                "ReplaceBlock" => BlockPatchKind.ReplaceBlock,
                "InsertBefore" => BlockPatchKind.InsertBefore,
                "InsertAfter" => BlockPatchKind.InsertAfter,
                "DeleteBlock" => BlockPatchKind.DeleteBlock,
                _ => throw new InvalidDataException("Unbekannte Blockoperation.")
            };
            if (kind == BlockPatchKind.DeleteBlock ? !string.IsNullOrEmpty(block.NewText)
                : string.IsNullOrEmpty(block.NewText) || (kind == BlockPatchKind.ReplaceBlock && block.OldText == block.NewText))
                throw new InvalidDataException("Ungültiger Ersatztext der Blockoperation.");
            result.Add(new BlockPatchOperation(kind, block.OldText, block.NewText));
        }
        return result.AsReadOnly();
    }

    private static void RejectDuplicateProperties(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var property in element.EnumerateObject())
            {
                if (!names.Add(property.Name)) throw new InvalidDataException("Manifest enthält mehrdeutige JSON-Eigenschaften.");
                RejectDuplicateProperties(property.Value);
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
            foreach (var item in element.EnumerateArray()) RejectDuplicateProperties(item);
    }

    private static async Task<FileStateEvaluation> EvaluateFileStateAsync(
        ManifestFileChange file,
        string targetPath,
        CancellationToken cancellationToken,
        OperationDiagnosticSnapshot? diagnostic = null)
    {
        if (Directory.Exists(targetPath)) return new(file, FileStateStatus.Conflict, "Zielpfad ist ein Verzeichnis.");
        var exists = File.Exists(targetPath);
        if (file.Operation == FileChangeOperation.Create)
        {
            if (!exists) return new(file, FileStateStatus.Source, "Datei fehlt wie erwartet.");
            var hash = await HashFileAsync(targetPath, cancellationToken);
            diagnostic?.Source("WORKSPACE-BEFORE", file.Path, hash);
            return HashEquals(hash, file.NewSha256!)
                ? new(file, FileStateStatus.Target, "Datei existiert bereits mit Zielhash.")
                : new(file, FileStateStatus.Conflict, $"Datei existiert mit anderem Hash ({hash}).");
        }

        if (file.Operation == FileChangeOperation.Delete)
        {
            if (!exists) return new(file, FileStateStatus.Target, "Datei fehlt bereits.");
            var hash = await HashFileAsync(targetPath, cancellationToken);
            diagnostic?.Source("WORKSPACE-BEFORE", file.Path, hash);
            return HashEquals(hash, file.OldSha256!)
                ? new(file, FileStateStatus.Source, "Datei besitzt den erwarteten Ausgangshash.")
                : new(file, FileStateStatus.Conflict, $"Datei besitzt einen anderen Hash ({hash}).");
        }

        if (!exists)
        {
            return new(file, FileStateStatus.Conflict, "Modify-Zieldatei fehlt.");
        }

        var currentHash = await HashFileAsync(targetPath, cancellationToken);
        diagnostic?.Source("WORKSPACE-BEFORE", file.Path, currentHash);
        if (HashEquals(currentHash, file.NewSha256!))
        {
            return new(file, FileStateStatus.Target, "Datei besitzt bereits den Zielhash.");
        }

        return HashEquals(currentHash, file.OldSha256!)
            ? new(file, FileStateStatus.Source, "Datei besitzt den erwarteten Ausgangshash.")
            : new(file, FileStateStatus.Conflict, $"Datei besitzt weder oldSha256 noch newSha256 ({currentHash}).");
    }

    private static async Task<VerificationResult> VerifyTargetStateAsync(
        string workspaceRoot,
        IReadOnlyList<ManifestFileChange> files,
        CancellationToken cancellationToken,
        OperationDiagnosticSnapshot? diagnostic = null)
    {
        var details = new List<string>();
        foreach (var file in files)
        {
            var targetPath = ResolveWorkspacePath(workspaceRoot, file.Path);
            if (file.Operation == FileChangeOperation.Delete)
            {
                if (File.Exists(targetPath))
                {
                    return new(false, $"Delete-Ziel '{file.Path}' existiert nach Apply noch.", string.Join(Environment.NewLine, details));
                }
                details.Add($"{file.Path}: gelöscht – OK");
                continue;
            }

            if (!File.Exists(targetPath))
            {
                return new(false, $"Zieldatei '{file.Path}' fehlt nach Apply.", string.Join(Environment.NewLine, details));
            }

            var hash = await HashFileAsync(targetPath, cancellationToken);
            diagnostic?.Source("WORKSPACE-AFTER", file.Path, hash);
            if (!HashEquals(hash, file.NewSha256!))
            {
                return new(false, $"Zielhash von '{file.Path}' stimmt nach Apply nicht.", string.Join(Environment.NewLine, details));
            }
            details.Add($"{file.Path}: {hash} – OK");
        }

        return new(true, "Alle Zielpfade entsprechen dem Manifest.", string.Join(Environment.NewLine, details));
    }

    private async Task<VerificationResult> VerifyBuildAndTestsAsync(
        WorkspaceProfile workspace,
        string tempRoot,
        IReadOnlyList<ManifestFileChange> files,
        ChangePackageVerifyMode verifyMode,
        VerificationBaseline baseline,
        IReadOnlyList<NpmVerificationService.Project> npmBefore,
        IProgress<string>? progress,
        CancellationToken cancellationToken,
        OperationDiagnosticSnapshot? diagnostic = null)
    {
        var details = new List<string>
        {
            $"VERIFY-MODE: {verifyMode.ToString().ToUpperInvariant()}"
        };
        details.AddRange(baseline.Details);
        var hasTestFailures = false;

        string? buildTarget = null;
        try
        {
            if (!TryResolveBuildTargetForVerification(workspace, out buildTarget, out var notApplicableReason))
            {
                details.Add($"Build-Ziel: NOT APPLICABLE – {notApplicableReason}");
                details.Add("Debug: NOT APPLICABLE – Workspace besitzt keinen .NET-Build-Einstieg.");
                details.Add("POST_CHANGE_RESTORE: NOT APPLICABLE");
                details.Add("Tests: NOT APPLICABLE – ohne .NET-Build-/Test-Infrastruktur ist kein dotnet-Testlauf anwendbar.");
                details.Add("TEST_BUILD: NOT APPLICABLE");
                details.Add("Release: NOT APPLICABLE – Release-Builds sind vorerst deaktiviert und werden nicht ausgeführt.");
                details.Add("Selftest: NOT APPLICABLE – ohne .NET-Debug-Artefakt ist kein deklarierter App-Selftest anwendbar.");
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException)
        {
            details.Add($"Build-Ziel: FEHLER – {exception.Message}");
            return new(false, "Workspace-Build-Einstieg konnte nicht eindeutig ermittelt werden.", string.Join(Environment.NewLine, details), FailureReason: "BUILD_TARGET_INVALID");
        }

        var verificationArtifacts = baseline.VerificationArtifactsPath;
        if (buildTarget is not null)
        {
            var displayTarget = Path.GetRelativePath(workspace.RootPath, buildTarget);
            details.Add($"Build-Ziel: {displayTarget}");

            var canReuseBaselineRestore =
                baseline.DebugBuildSucceeded &&
                string.Equals(baseline.BuildTarget, buildTarget, StringComparison.OrdinalIgnoreCase) &&
                !files.Any(file => IsRestoreRelevantChange(file.Path));
            details.Add($"POST_CHANGE_RESTORE: {(canReuseBaselineRestore ? "REUSED_BASELINE" : "REQUIRED")}");

            var debugArguments = new List<string>
            {
                "build",
                buildTarget,
                "-c",
                "Debug",
                "--nologo",
                "--artifacts-path",
                verificationArtifacts
            };
            if (canReuseBaselineRestore)
            {
                debugArguments.Add("--no-restore");
            }

            progress?.Report("Change Package · Debug-Build läuft …");
            diagnostic?.Begin("DEBUG-BUILD");
            var debug = await RunProcessAsync(
                "dotnet",
                debugArguments,
                Path.GetDirectoryName(buildTarget)!,
                cancellationToken,
                VerificationProcessTimeout);
            var debugWarnings = ExtractCompilerWarnings(debug.Message);
            var newDebugWarnings = GetNewDiagnostics(baseline.DebugWarnings, debugWarnings);
            if (debugWarnings.Count > 0) diagnostic?.Warning($"DEBUG_BUILD_WARNINGS: {debugWarnings.Count}; NEW: {newDebugWarnings.Count}.");
            details.Add($"Debug: {(debug.IsSuccess ? "OK" : "FEHLER")} – {debug.Message}");
            AddWarningComparison(details, "Debug", baseline.DebugWarnings, debugWarnings, newDebugWarnings);
            if (!debug.IsSuccess)
            {
                return new(false, "Debug-Build fehlgeschlagen.", string.Join(Environment.NewLine, details), FailureReason: "DEBUG_BUILD_FAILED");
            }
            if (newDebugWarnings.Count > 0)
            {
                return new(false, "Der Patch verursacht neue Compilerwarnungen im Debug-Build.", string.Join(Environment.NewLine, details), FailureReason: "NEW_COMPILER_WARNING");
            }

            progress?.Report("Change Package · Tests laufen …");
            diagnostic?.Succeed();
            diagnostic?.Begin("TESTS");
            var testResultsRoot = Path.Combine(tempRoot, "test-results");
            Directory.CreateDirectory(testResultsRoot);

            DotNetTestInvocation testInvocation;
            try
            {
                testInvocation = WorkspaceCommandRunner.CreateTestInvocation(
                    workspace.RootPath,
                    buildTarget,
                    "Debug",
                    verificationArtifacts,
                    testResultsRoot,
                    noBuild: true,
                    noRestore: true);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException)
            {
                details.Add($"Test-Setup: FEHLER – {exception.Message}");
                return new(false, "Testaufruf konnte nicht vorbereitet werden.", string.Join(Environment.NewLine, details), FailureReason: "TEST_SETUP_FAILED");
            }

            details.Add($"Test-Working-Directory: {testInvocation.WorkingDirectory}");
            details.Add($"global.json: {(testInvocation.GlobalJsonPath is null ? "(nicht gefunden)" : testInvocation.GlobalJsonPath)}");
            details.Add($"Test-Runner: {testInvocation.RunnerName}");
            details.Add("TEST_BUILD: REUSED_POST_CHANGE_BUILD");

            try
            {
                var sdkVersion = await RunProcessAsync(
                    "dotnet",
                    new[] { "--version" },
                    testInvocation.WorkingDirectory,
                    cancellationToken,
                    VerificationProcessTimeout);
                details.Add($".NET SDK: {(sdkVersion.IsSuccess ? sdkVersion.Message : $"FEHLER – {sdkVersion.Message}")}");
                if (!sdkVersion.IsSuccess)
                {
                    return new(false, ".NET-SDK-Version konnte nicht ermittelt werden.", string.Join(Environment.NewLine, details), FailureReason: "SDK_LOOKUP_FAILED");
                }

                details.Add($"Test-Befehl: {FormatCommandLine("dotnet", testInvocation.Arguments)}");
                details.Add(
                    "Test-Argumente: " +
                    string.Join(
                        " | ",
                        testInvocation.Arguments.Select((argument, index) => $"[{index}]={QuoteCommandArgument(argument)}")));

                var tests = await RunProcessAsync(
                    "dotnet",
                    testInvocation.Arguments,
                    testInvocation.WorkingDirectory,
                    cancellationToken,
                    VerificationProcessTimeout);

                if (testInvocation.UsesMicrosoftTestingPlatform)
                {
                    if (!tests.IsSuccess)
                    {
                        var (_, failed) = WorkspaceCommandRunner.ParseTestCounts(tests.Message);
                        if (failed == 0)
                        {
                            details.Add($"Tests: FEHLER – MTP-Lauf technisch nicht auswertbar; Exitcode {tests.ExitCode?.ToString() ?? "(nicht verfügbar)"} – {tests.Message}");
                            return new(false, "Testlauf ist technisch fehlgeschlagen und nicht als reiner Testfehler auswertbar.", string.Join(Environment.NewLine, details), FailureReason: "TESTS_TECHNICAL_FAILURE");
                        }

                        hasTestFailures = true;
                        details.Add($"Tests: FEHLER – Microsoft Testing Platform meldet {failed} fehlgeschlagene Test(s); Patch bleibt angewendet, ist aber nicht vollständig verifiziert. Exitcode {tests.ExitCode?.ToString() ?? "(nicht verfügbar)"}.");
                        details.Add("TEST-COMPARISON: NOT COMPARABLE – MTP lieferte keine unterstützten Einzeltestergebnisse; mögliche Regressionen können nicht einzeln zugeordnet werden.");
                    }
                    else
                    {
                        details.Add($"Tests: OK – Microsoft Testing Platform, Exitcode {tests.ExitCode ?? 0}; mindestens ein Test wurde ausgeführt.");
                    }
                }
                else
                {
                    var afterTests = ReadTestRunSnapshot(testResultsRoot, testInvocation.RunnerName);
                    var baselineTests = baseline.Tests;
                    if (baselineTests is null && tests.IsSuccess && IsNoTestResultContract(afterTests))
                    {
                        details.Add("Tests: NOT APPLICABLE – der erfolgreiche Runner hat keine Testfälle deklariert.");
                    }
                    else if (!afterTests.IsComplete)
                    {
                        details.Add($"Tests: FEHLER – {(afterTests.Error ?? "Testergebnisse sind unvollständig.")}");
                        return new(false, "Testlauf ist technisch unvollständig und nicht sicher auswertbar.", string.Join(Environment.NewLine, details), FailureReason: "TESTS_TECHNICAL_FAILURE");
                    }
                    else
                    {
                        var comparison = baselineTests is null
                            ? TestComparison.NotComparable(baseline.TestBaselineError ?? "Baseline-Testergebnisse fehlen.")
                            : CompareTestRuns(baselineTests, afterTests);
                        if (baselineTests is not null)
                        {
                            details.Add($"BASELINE-TESTS: Passed {baselineTests.Passed}; Failed {baselineTests.Failed}; Skipped {baselineTests.Skipped}.");
                        }
                        details.Add($"AFTER-PATCH-TESTS: Passed {afterTests.Passed}; Failed {afterTests.Failed}; Skipped {afterTests.Skipped}.");
                        details.Add($"TEST-COMPARISON: Comparable {(comparison.IsComparable ? "YES" : "NO")}; Existing failures {comparison.ExistingFailures.Count}; New failures {comparison.NewFailures.Count}; Changed failures {comparison.ChangedFailures.Count}; Changed outcomes {comparison.ChangedOutcomes.Count}.");
                        if (!comparison.IsComparable || !comparison.IsSafe)
                        {
                            if (!string.IsNullOrWhiteSpace(comparison.Reason)) details.Add($"TEST-COMPARISON-REASON: {comparison.Reason}");
                            foreach (var identity in comparison.NewFailures) details.Add($"NEW_TEST_FAILURE: {identity}");
                            foreach (var identity in comparison.ChangedFailures) details.Add($"CHANGED_TEST_FAILURE: {identity}");
                            foreach (var identity in comparison.ChangedOutcomes) details.Add($"CHANGED_TEST_OUTCOME: {identity}");
                        }
                        if (!tests.IsSuccess && !IsTestFailureOnly(afterTests))
                        {
                            details.Add($"Tests: FEHLER – Exitcode {tests.ExitCode?.ToString() ?? "(nicht verfügbar)"} ohne nachgewiesenen Testfehler – {tests.Message}");
                            return new(false, "Testprozess ist technisch fehlgeschlagen.", string.Join(Environment.NewLine, details), FailureReason: "TESTS_TECHNICAL_FAILURE");
                        }
                        hasTestFailures |= afterTests.Failed > 0;
                        details.Add(afterTests.Failed == 0
                            ? "Tests: OK – keine fehlgeschlagenen Tests im Post-Change-Lauf."
                            : $"Tests: FEHLER – {afterTests.Failed} fehlgeschlagene Test(s); Patch bleibt angewendet, ist aber nicht vollständig verifiziert.");
                    }
                }
            }
            finally
            {
                CleanupTemporaryRunnerDirectory(testInvocation);
            }

            if (verifyMode == ChangePackageVerifyMode.Full && ReleaseBuildEnabled)
            {
                progress?.Report("Change Package · Release-Build läuft …");
                var release = await RunProcessAsync(
                    "dotnet",
                    new[] { "build", buildTarget, "-c", "Release", "--nologo", "--artifacts-path", Path.Combine(tempRoot, "release") },
                    Path.GetDirectoryName(buildTarget)!,
                    cancellationToken,
                    VerificationProcessTimeout);
                var releaseWarnings = ExtractCompilerWarnings(release.Message);
                var newReleaseWarnings = GetNewDiagnostics(baseline.ReleaseWarnings, releaseWarnings);
                details.Add($"Release: {(release.IsSuccess ? "OK" : "FEHLER")} – {release.Message}");
                AddWarningComparison(details, "Release", baseline.ReleaseWarnings, releaseWarnings, newReleaseWarnings);
                if (!release.IsSuccess)
                {
                    return new(false, "Release-Build fehlgeschlagen.", string.Join(Environment.NewLine, details), FailureReason: "RELEASE_BUILD_FAILED");
                }
                if (newReleaseWarnings.Count > 0)
                {
                    return new(false, "Der Patch verursacht neue Compilerwarnungen im Release-Build.", string.Join(Environment.NewLine, details), FailureReason: "NEW_COMPILER_WARNING");
                }
            }
            else
            {
                details.Add("Release: NOT APPLICABLE – Release-Builds sind vorerst deaktiviert und werden nicht ausgeführt.");
            }

            var debugBinRoot = Path.Combine(verificationArtifacts, "bin");
            diagnostic?.Succeed();
            var preferredExecutableName = Path.GetFileNameWithoutExtension(buildTarget);
            var debugExe = new DebugExecutableLocator().FindUniqueInArtifacts(
                workspace.RootPath,
                debugBinRoot,
                preferredExecutableName);
            if (debugExe is null)
            {
                details.Add("Selftest: NOT APPLICABLE – kein eindeutiges Debug-App-Artefakt gefunden; Tests und Debug-Build bleiben davon unberührt.");
            }
            else
            {
                details.Add($"Selftest-Ziel: {Path.GetFileName(debugExe)}");
                if (!ArtifactDeclaresSelfTest(debugExe))
                {
                    details.Add("Selftest: NOT APPLICABLE – das gebaute App-Artefakt deklariert keinen '--self-test'-Vertrag; dies ist kein Fehler.");
                }
                else
                {
                    progress?.Report("Change Package · Selftest läuft …");
                    diagnostic?.Begin("SELFTEST");
                    var selfTest = string.Equals(Path.GetExtension(debugExe), ".dll", StringComparison.OrdinalIgnoreCase)
                        ? await RunProcessAsync("dotnet", new[] { debugExe, "--self-test" }, workspace.RootPath, cancellationToken, SelfTestTimeout)
                        : await RunProcessAsync(debugExe, new[] { "--self-test" }, workspace.RootPath, cancellationToken, SelfTestTimeout);
                    details.Add($"Selftest: {(selfTest.IsSuccess ? "OK" : "FEHLER")} – {selfTest.Message}");
                    if (!selfTest.IsSuccess)
                    {
                        return new(false, "Selftest fehlgeschlagen.", string.Join(Environment.NewLine, details), FailureReason: "SELFTEST_FAILED");
                    }
                    diagnostic?.Succeed();
                }
            }
        }

        var npmAfter = await NpmVerificationService.DiscoverAsync(workspace.RootPath, cancellationToken);
        if (npmBefore.Any(old => !npmAfter.Any(current =>
            string.Equals(old.PackagePath, current.PackagePath, StringComparison.OrdinalIgnoreCase) &&
            (!(old.React || old.TypeScript || old.Vite) || current.React || current.TypeScript || current.Vite))))
            return new(false, "npm-Projektkonfiguration wurde entfernt oder ist nicht mehr erkennbar.", string.Join(Environment.NewLine, details), FailureReason: "NPM_PROJECT_REMOVED");
        var npm = await NpmVerificationService.VerifyAsync(workspace.RootPath, progress, cancellationToken, NpmRunner);
        details.Add(npm.Details);
        if (!npm.Success)
            return new(false, "npm-Verifikation fehlgeschlagen oder unvollständig.", string.Join(Environment.NewLine, details), FailureReason: "NPM_VERIFICATION_FAILED");
        if (npm.Applicable)
        {
            var targetCheck = await VerifyTargetStateAsync(workspace.RootPath, files, cancellationToken, diagnostic);
            if (!targetCheck.IsSuccess)
                return new(false, "Zielzustand nach npm-Verifikation verändert.", targetCheck.Details, FailureReason: "NPM_TARGET_CHANGED");
        }

        progress?.Report("Change Package · Abschlussprüfung läuft …");
        var git = await _gitStatusService.GetContextSummaryAsync(workspace.RootPath, cancellationToken);
        if (git is null)
        {
            details.Add("git diff --check: NOT APPLICABLE – Workspace ist kein Git-Repository; dies ist kein Apply-Fehler.");
        }
        else
        {
            diagnostic?.Begin("DIFF-CHECK");
            var diffCheck = await RunGitDiffCheckAsync(workspace.RootPath, files, cancellationToken);
            var currentDiffDiagnostics = ExtractDiffCheckDiagnostics(diffCheck.Message);
            var newDiffDiagnostics = GetNewDiagnostics(baseline.DiffCheckDiagnostics, currentDiffDiagnostics);
            var lineEndingNotices = ExtractLineEndingNotices(diffCheck.Message);
            if (baseline.DiffCheckDiagnostics.Count > 0) diagnostic?.Warning($"BASELINE_DIFF_CHECK_WARNINGS: {baseline.DiffCheckDiagnostics.Count}.");
            if (lineEndingNotices.Count > 0) diagnostic?.Warning($"LINE_ENDING_NOTICES: {lineEndingNotices.Count}.");

            details.Add($"git diff --check (Package-Ziele): {(newDiffDiagnostics.Count == 0 ? "OK" : "FEHLER")} – {currentDiffDiagnostics.Count} Treffer, davon {newDiffDiagnostics.Count} neu.");
            foreach (var diffDiagnostic in baseline.DiffCheckDiagnostics)
            {
                details.Add($"BASELINE_WARNING [git diff --check]: {diffDiagnostic}");
            }
            foreach (var notice in lineEndingNotices)
            {
                details.Add($"INFO [Line Ending]: {notice}");
            }
            foreach (var diffDiagnostic in newDiffDiagnostics)
            {
                details.Add($"NEW_ERROR [git diff --check]: {diffDiagnostic}");
            }

            if (newDiffDiagnostics.Count > 0)
            {
                return new(false, "Der Patch verursacht neue git-diff-check-Fehler in seinen Zieldateien.", string.Join(Environment.NewLine, details), FailureReason: "NEW_DIFF_CHECK_ERROR");
            }

            if (!diffCheck.IsSuccess && currentDiffDiagnostics.Count == 0 && lineEndingNotices.Count == 0)
            {
                details.Add($"git diff --check: Befehlsfehler – {diffCheck.Message}");
                return new(false, "git diff --check konnte für die Package-Ziele nicht zuverlässig ausgeführt werden.", string.Join(Environment.NewLine, details), FailureReason: "DIFF_CHECK_COMMAND_FAILED");
            }
            diagnostic?.Succeed();
        }

        string? debugExecutablePath = null;
        if (verifyMode == ChangePackageVerifyMode.Full && buildTarget is not null)
        {
            progress?.Report("Change Package · Debug-App wird für den Start vorbereitet …");
            diagnostic?.Begin("LAUNCH-BUILD");
            var launchBuild = await RunProcessAsync(
                "dotnet",
                new[] { "build", buildTarget, "-c", "Debug", "--nologo" },
                Path.GetDirectoryName(buildTarget)!,
                cancellationToken,
                VerificationProcessTimeout);
            if (launchBuild.IsSuccess)
            {
                diagnostic?.Succeed();
                debugExecutablePath = new DebugExecutableLocator().FindUnique(workspace.RootPath);
                details.Add(debugExecutablePath is null
                    ? "App-Start: NICHT VERFÜGBAR – keine eindeutige Debug-App im Workspace gefunden."
                    : $"App-Start: BEREIT – {Path.GetRelativePath(workspace.RootPath, debugExecutablePath)}");
            }
            else
            {
                diagnostic?.StageWarning("LAUNCH_BUILD_FAILED: Apply remains successful; no Debug app is prepared.");
                details.Add($"App-Start: NICHT VERFÜGBAR – Debug-Startbuild fehlgeschlagen: {launchBuild.Message}");
            }
        }

        progress?.Report("Change Package · Verifikation abgeschlossen.");
        return new(
            true,
            hasTestFailures
                ? "Build und Integritätsprüfungen erfolgreich; Testfehler wurden dokumentiert."
                : "Alle anwendbaren Verifikationsschritte erfolgreich.",
            string.Join(Environment.NewLine, details),
            debugExecutablePath,
            HasTestFailures: hasTestFailures);
    }

    private async Task<VerificationBaseline> CaptureVerificationBaselineAsync(
        WorkspaceProfile workspace,
        IReadOnlyList<ManifestFileChange> files,
        string tempRoot,
        ChangePackageVerifyMode verifyMode,
        CancellationToken cancellationToken)
    {
        var details = new List<string>
        {
            "BASELINE_CACHE: MISS"
        };
        var debugWarnings = Array.Empty<string>();
        var releaseWarnings = Array.Empty<string>();
        var diffDiagnostics = Array.Empty<string>();
        var verificationArtifacts = Path.Combine(tempRoot, "verification-artifacts");
        string? baselineBuildTarget = null;
        var baselineDebugBuildSucceeded = false;
        TestRunSnapshot? baselineTests = null;
        string? testBaselineError = null;

        try
        {
            if (TryResolveBuildTargetForVerification(workspace, out var buildTarget, out var notApplicableReason))
            {
                baselineBuildTarget = buildTarget;
                var debug = await RunProcessAsync(
                    "dotnet",
                    new[] { "build", buildTarget!, "-c", "Debug", "--nologo", "--artifacts-path", verificationArtifacts },
                    Path.GetDirectoryName(buildTarget!)!,
                    cancellationToken,
                    VerificationProcessTimeout);
                baselineDebugBuildSucceeded = debug.IsSuccess;
                debugWarnings = ExtractCompilerWarnings(debug.Message).ToArray();
                details.Add($"Baseline Debug: {(debug.IsSuccess ? "OK" : "nicht grün")} – {debugWarnings.Length} Compilerwarnung(en) erfasst.");

                if (!debug.IsSuccess)
                {
                    testBaselineError = "Der Baseline-Debug-Build war nicht erfolgreich; ein vergleichbarer Testlauf ist nicht möglich.";
                    details.Add($"Baseline Tests: FEHLER – {testBaselineError}");
                }
                else
                {
                    var baselineTestResults = Path.Combine(tempRoot, "baseline-test-results");
                    Directory.CreateDirectory(baselineTestResults);
                    DotNetTestInvocation? testInvocation;
                    try
                    {
                        testInvocation = WorkspaceCommandRunner.CreateTestInvocation(
                            workspace.RootPath,
                            buildTarget!,
                            "Debug",
                            verificationArtifacts,
                            baselineTestResults,
                            noBuild: true,
                            noRestore: true);
                    }
                    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException)
                    {
                        testBaselineError = $"Testaufruf konnte nicht vorbereitet werden: {exception.Message}";
                        details.Add($"Baseline Tests: FEHLER – {testBaselineError}");
                        testInvocation = null;
                    }

                    if (testInvocation is not null)
                    {
                        try
                        {
                            var baselineTestRun = await RunProcessAsync(
                                "dotnet",
                                testInvocation.Arguments,
                                testInvocation.WorkingDirectory,
                                cancellationToken,
                                VerificationProcessTimeout);
                            baselineTests = ReadTestRunSnapshot(baselineTestResults, testInvocation.RunnerName);
                            if (testInvocation.UsesMicrosoftTestingPlatform && baselineTestRun.IsSuccess)
                            {
                                // MTP did not expose an individual result format here, but
                                // a successful baseline has no known failure to grandfather.
                                baselineTests = null;
                                details.Add("Baseline Tests: OK – Microsoft Testing Platform erfolgreich; keine vergleichbaren bekannten Fehler vorhanden.");
                            }
                            else if (baselineTestRun.IsSuccess && IsNoTestResultContract(baselineTests))
                            {
                                // Preserve the established NOT APPLICABLE behaviour for
                                // solutions that genuinely have no test-result contract.
                                baselineTests = null;
                                details.Add("Baseline Tests: NOT APPLICABLE – der erfolgreiche Runner hat keine Testfälle deklariert.");
                            }
                            else if (!baselineTests.IsComplete)
                            {
                                testBaselineError = baselineTests.Error;
                                details.Add($"Baseline Tests: FEHLER – {testBaselineError}");
                            }
                            else
                            {
                                details.Add($"Baseline Tests: {baselineTests.Passed}/{baselineTests.Tests.Count} bestanden, {baselineTests.Failed} fehlgeschlagen, {baselineTests.Skipped} übersprungen. Runner: {baselineTests.RunnerName}.");
                            }
                        }
                        finally
                        {
                            CleanupTemporaryRunnerDirectory(testInvocation);
                        }
                    }
                }

                if (verifyMode == ChangePackageVerifyMode.Full)
                {
                    if (ReleaseBuildEnabled)
                    {
                        var release = await RunProcessAsync(
                            "dotnet",
                            new[] { "build", buildTarget!, "-c", "Release", "--nologo", "--artifacts-path", Path.Combine(verificationArtifacts, "release") },
                            Path.GetDirectoryName(buildTarget!)!,
                            cancellationToken,
                            VerificationProcessTimeout);
                        releaseWarnings = ExtractCompilerWarnings(release.Message).ToArray();
                        details.Add($"Baseline Release: {(release.IsSuccess ? "OK" : "nicht grün")} – {releaseWarnings.Length} Compilerwarnung(en) erfasst.");
                    }
                    else
                    {
                        details.Add("Baseline Release: NOT APPLICABLE – Release-Builds sind vorerst deaktiviert.");
                    }
                }
            }
            else
            {
                details.Add($"Baseline Debug: NOT APPLICABLE – {notApplicableReason}");
                details.Add("Baseline Release: NOT APPLICABLE – Release-Builds sind vorerst deaktiviert.");
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException)
        {
            details.Add($"Baseline Compilerwarnungen: INFO – konnte nicht vollständig erfasst werden: {exception.Message}");
        }

        var git = await _gitStatusService.GetContextSummaryAsync(workspace.RootPath, cancellationToken);
        if (git is null)
        {
            details.Add("Baseline git diff --check: NOT APPLICABLE – kein Git-Repository.");
        }
        else
        {
            var diffCheck = await RunGitDiffCheckAsync(workspace.RootPath, files, cancellationToken);
            diffDiagnostics = ExtractDiffCheckDiagnostics(diffCheck.Message).ToArray();
            details.Add($"Baseline git diff --check (Package-Ziele): {diffDiagnostics.Length} vorhandene Treffer.");
            foreach (var notice in ExtractLineEndingNotices(diffCheck.Message))
            {
                details.Add($"INFO [Line Ending, Baseline]: {notice}");
            }
        }

        return new VerificationBaseline(
            debugWarnings,
            releaseWarnings,
            diffDiagnostics,
            details,
            verificationArtifacts,
            baselineBuildTarget,
            baselineDebugBuildSucceeded,
            baselineTests,
            testBaselineError);
    }

    internal static bool IsRestoreRelevantChange(string relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath)) return true;

        var fileName = Path.GetFileName(relativePath);
        var extension = Path.GetExtension(fileName);
        if (extension.Equals(".csproj", StringComparison.OrdinalIgnoreCase) ||
            extension.Equals(".fsproj", StringComparison.OrdinalIgnoreCase) ||
            extension.Equals(".vbproj", StringComparison.OrdinalIgnoreCase) ||
            extension.Equals(".props", StringComparison.OrdinalIgnoreCase) ||
            extension.Equals(".targets", StringComparison.OrdinalIgnoreCase) ||
            extension.Equals(".sln", StringComparison.OrdinalIgnoreCase) ||
            extension.Equals(".slnx", StringComparison.OrdinalIgnoreCase) ||
            extension.Equals(".slnf", StringComparison.OrdinalIgnoreCase) ||
            extension.Equals(".proj", StringComparison.OrdinalIgnoreCase) ||
            extension.Equals(".projitems", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return fileName.Equals("NuGet.config", StringComparison.OrdinalIgnoreCase) ||
               fileName.Equals("global.json", StringComparison.OrdinalIgnoreCase) ||
               fileName.Equals("packages.lock.json", StringComparison.OrdinalIgnoreCase);
    }

    private static void CleanupTemporaryRunnerDirectory(DotNetTestInvocation invocation)
    {
        if (invocation.TemporaryRunnerDirectory is null) return;
        try { Directory.Delete(invocation.TemporaryRunnerDirectory, recursive: true); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    private static async Task<CommandResult> RunGitDiffCheckAsync(
        string workspaceRoot,
        IReadOnlyList<ManifestFileChange> files,
        CancellationToken cancellationToken)
    {
        var arguments = new List<string> { "diff", "--check", "--" };
        arguments.AddRange(files.Select(file => file.Path.Replace('/', Path.DirectorySeparatorChar)));
        return await RunProcessAsync("git", arguments, workspaceRoot, cancellationToken, VerificationProcessTimeout);
    }

    internal static IReadOnlyList<string> ExtractCompilerWarnings(string output)
    {
        if (string.IsNullOrWhiteSpace(output)) return Array.Empty<string>();
        var result = new List<string>();
        foreach (var rawLine in output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var line = rawLine.Trim();
            if (!Regex.IsMatch(line, @":\s*(?:warning|warnung)\s+[A-Za-z]+\d+\s*:", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
            {
                continue;
            }

            line = Regex.Replace(line, @"\(\d+(?:,\d+){1,3}\)", "(#)", RegexOptions.CultureInvariant);
            line = Regex.Replace(
                line,
                @"(?<project>[^\\/:*?""<>|\s\[\]]+?)_[A-Za-z0-9]+_wpftmp\.csproj",
                "${project}_wpftmp.csproj",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            line = Regex.Replace(line, @"\s+\[[^\]]+\]\s*$", string.Empty, RegexOptions.CultureInvariant);
            result.Add(Regex.Replace(line, @"\s+", " ").Trim());
        }
        return result;
    }

    internal static IReadOnlyList<string> ExtractDiffCheckDiagnostics(string output)
    {
        if (string.IsNullOrWhiteSpace(output)) return Array.Empty<string>();
        var result = new List<string>();
        foreach (var rawLine in output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var line = rawLine.TrimEnd();
            if (IsLineEndingNotice(line) || line.StartsWith("Exitcode", StringComparison.OrdinalIgnoreCase) || line.StartsWith("Exitcode:", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var match = Regex.Match(line, @"^(?<path>.+?):(?<line>\d+):\s*(?<message>.+)$", RegexOptions.CultureInvariant);
            if (!match.Success) continue;
            result.Add($"{match.Groups["path"].Value}:#:{match.Groups["message"].Value.Trim()}");
        }
        return result;
    }

    internal static IReadOnlyList<string> ExtractLineEndingNotices(string output)
    {
        if (string.IsNullOrWhiteSpace(output)) return Array.Empty<string>();
        return output
            .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Trim())
            .Where(IsLineEndingNotice)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static bool IsLineEndingNotice(string line) =>
        line.Contains("LF will be replaced by CRLF", StringComparison.OrdinalIgnoreCase) ||
        line.Contains("CRLF will be replaced by LF", StringComparison.OrdinalIgnoreCase);

    internal static IReadOnlyList<string> GetNewDiagnostics(
        IReadOnlyList<string> baseline,
        IReadOnlyList<string> current)
    {
        var counts = baseline
            .GroupBy(item => item, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.Count(), StringComparer.OrdinalIgnoreCase);
        var result = new List<string>();
        foreach (var item in current)
        {
            if (counts.TryGetValue(item, out var count) && count > 0)
            {
                counts[item] = count - 1;
            }
            else
            {
                result.Add(item);
            }
        }
        return result;
    }

    private static void AddWarningComparison(
        ICollection<string> details,
        string configuration,
        IReadOnlyList<string> baseline,
        IReadOnlyList<string> current,
        IReadOnlyList<string> newlyIntroduced)
    {
        details.Add($"{configuration} Compilerwarnungen: Baseline {baseline.Count}, aktuell {current.Count}, neu {newlyIntroduced.Count}.");
        foreach (var warning in baseline)
        {
            details.Add($"BASELINE_WARNING [{configuration}]: {warning}");
        }
        foreach (var warning in newlyIntroduced)
        {
            details.Add($"NEW_WARNING [{configuration}]: {warning}");
        }
    }

    private static string FormatFailureDetails(string reason, string? details, RollbackResult rollback)
    {
        var builder = new StringBuilder();
        builder.AppendLine($"FAILURE-REASON: {reason}");
        if (!string.IsNullOrWhiteSpace(details)) builder.AppendLine(details.Trim());
        builder.AppendLine($"ROLLBACK: {(rollback.IsSuccess ? "OK" : "FEHLER")} – {rollback.Message}");
        return builder.ToString().TrimEnd();
    }

    internal static TestResultSummary ReadTestResultSummary(string resultsRoot)
    {
        if (!Directory.Exists(resultsRoot)) return new(0, 0, 0, 0);

        var total = 0;
        var passed = 0;
        var failed = 0;
        foreach (var path in Directory.EnumerateFiles(resultsRoot, "*.trx", SearchOption.AllDirectories))
        {
            var document = XDocument.Load(path, LoadOptions.None);
            var counters = document.Descendants().FirstOrDefault(element => element.Name.LocalName == "Counters");
            if (counters is null) continue;
            total += ParseCounter(counters, "total");
            passed += ParseCounter(counters, "passed");
            failed += ParseCounter(counters, "failed");
        }

        return new(total, passed, failed, Math.Max(0, total - passed - failed));
    }

    internal static TestRunSnapshot ReadTestRunSnapshot(string resultsRoot, string runnerName)
    {
        if (runnerName.Contains("Microsoft.Testing.Platform", StringComparison.OrdinalIgnoreCase))
        {
            return TestRunSnapshot.Incomplete(
                runnerName,
                "Microsoft Testing Platform liefert in dieser Konfiguration keine unterstützten Einzeltestergebnisse.");
        }

        if (!Directory.Exists(resultsRoot))
        {
            return TestRunSnapshot.Incomplete(runnerName, "Das Test-Ergebnisverzeichnis wurde nicht erzeugt.");
        }

        var resultFiles = Directory.EnumerateFiles(resultsRoot, "*.trx", SearchOption.AllDirectories).ToArray();
        if (resultFiles.Length == 0)
        {
            return TestRunSnapshot.Incomplete(runnerName, "Der Test-Runner hat keine TRX-Einzeltestergebnisse erzeugt.");
        }

        var tests = new List<TestCaseResult>();
        var identities = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            foreach (var path in resultFiles)
            {
                var document = XDocument.Load(path, LoadOptions.None);
                var counters = document.Descendants().FirstOrDefault(element => element.Name.LocalName == "Counters");
                var entries = document.Descendants()
                    .Where(element => element.Name.LocalName == "UnitTestResult")
                    .ToArray();
                if (counters is null || entries.Length != ParseCounter(counters, "total"))
                {
                    return TestRunSnapshot.Incomplete(runnerName, $"TRX-Datei ist unvollständig oder widersprüchlich: {Path.GetFileName(path)}.");
                }

                foreach (var entry in entries)
                {
                    var identity = entry.Attribute("testId")?.Value;
                    if (string.IsNullOrWhiteSpace(identity)) identity = entry.Attribute("testName")?.Value;
                    var outcome = entry.Attribute("outcome")?.Value;
                    if (string.IsNullOrWhiteSpace(identity) || string.IsNullOrWhiteSpace(outcome))
                    {
                        return TestRunSnapshot.Incomplete(runnerName, $"TRX-Testfall ohne stabile Identität oder Status: {Path.GetFileName(path)}.");
                    }
                    if (!identities.Add(identity))
                    {
                        return TestRunSnapshot.Incomplete(runnerName, $"TRX enthält die Testidentität mehrfach: {identity}.");
                    }

                    var errorInfo = entry.Descendants().FirstOrDefault(element => element.Name.LocalName == "ErrorInfo");
                    var error = errorInfo is null
                        ? null
                        : string.Join("\n", errorInfo.Descendants().Select(element => element.Value));
                    tests.Add(new TestCaseResult(identity, outcome.Trim(), NormalizeTestFailure(error)));
                }
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Xml.XmlException)
        {
            return TestRunSnapshot.Incomplete(runnerName, $"TRX-Ergebnisse konnten nicht vollständig gelesen werden: {exception.Message}");
        }

        return new TestRunSnapshot(runnerName, true, null, tests);
    }

    internal static TestComparison CompareTestRuns(TestRunSnapshot baseline, TestRunSnapshot current)
    {
        if (!baseline.IsComplete || !current.IsComplete)
        {
            return TestComparison.NotComparable(baseline.Error ?? current.Error ?? "Testergebnisse sind unvollständig.");
        }
        if (!string.Equals(baseline.RunnerName, current.RunnerName, StringComparison.OrdinalIgnoreCase))
        {
            return TestComparison.NotComparable("Der Test-Runner unterscheidet sich zwischen Baseline und Post-Change-Lauf.");
        }

        var baselineById = baseline.Tests.ToDictionary(test => test.Identity, StringComparer.OrdinalIgnoreCase);
        var currentById = current.Tests.ToDictionary(test => test.Identity, StringComparer.OrdinalIgnoreCase);
        if (!baselineById.Keys.ToHashSet(StringComparer.OrdinalIgnoreCase)
            .SetEquals(currentById.Keys))
        {
            return TestComparison.NotComparable("Die Testidentitäten sind zwischen Baseline und Post-Change-Lauf nicht identisch.");
        }

        var existingFailures = new List<string>();
        var newFailures = new List<string>();
        var changedFailures = new List<string>();
        var changedOutcomes = new List<string>();
        foreach (var baselineTest in baseline.Tests)
        {
            var currentTest = currentById[baselineTest.Identity];
            var baselineFailed = IsFailureOutcome(baselineTest.Outcome);
            var currentFailed = IsFailureOutcome(currentTest.Outcome);
            if (currentFailed)
            {
                if (!baselineFailed)
                {
                    newFailures.Add(currentTest.Identity);
                }
                else if (!string.Equals(baselineTest.Error, currentTest.Error, StringComparison.Ordinal))
                {
                    changedFailures.Add(currentTest.Identity);
                }
                else
                {
                    existingFailures.Add(currentTest.Identity);
                }
                continue;
            }

            if (baselineFailed && string.Equals(currentTest.Outcome, "Passed", StringComparison.OrdinalIgnoreCase))
            {
                continue; // A known failure that is now green is an improvement.
            }

            if (!string.Equals(baselineTest.Outcome, currentTest.Outcome, StringComparison.OrdinalIgnoreCase))
            {
                changedOutcomes.Add(currentTest.Identity);
            }
        }

        return new TestComparison(
            IsComparable: true,
            IsSafe: newFailures.Count == 0 && changedFailures.Count == 0 && changedOutcomes.Count == 0,
            Reason: null,
            ExistingFailures: existingFailures,
            NewFailures: newFailures,
            ChangedFailures: changedFailures,
            ChangedOutcomes: changedOutcomes);
    }

    private static bool IsFailureOutcome(string outcome) =>
        outcome.Equals("Failed", StringComparison.OrdinalIgnoreCase) ||
        outcome.Equals("Error", StringComparison.OrdinalIgnoreCase) ||
        outcome.Equals("Timeout", StringComparison.OrdinalIgnoreCase) ||
        outcome.Equals("Aborted", StringComparison.OrdinalIgnoreCase);

    private static bool IsNoTestResultContract(TestRunSnapshot snapshot) =>
        !snapshot.IsComplete &&
        snapshot.Error?.Contains("keine TRX-Einzeltestergebnisse", StringComparison.OrdinalIgnoreCase) == true;

    internal static bool IsTestFailureOnly(TestRunSnapshot snapshot) =>
        snapshot.IsComplete && snapshot.Failed > 0;

    private static string NormalizeTestFailure(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : Regex.Replace(value, @"\s+", " ", RegexOptions.CultureInvariant).Trim();

    internal static bool ArtifactDeclaresSelfTest(string executablePath)
    {
        if (string.IsNullOrWhiteSpace(executablePath)) return false;

        var candidates = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { executablePath };
        if (!string.Equals(Path.GetExtension(executablePath), ".dll", StringComparison.OrdinalIgnoreCase))
        {
            candidates.Add(Path.ChangeExtension(executablePath, ".dll"));
        }

        var utf8Marker = Encoding.UTF8.GetBytes("--self-test");
        var utf16Marker = Encoding.Unicode.GetBytes("--self-test");
        foreach (var candidate in candidates.Where(File.Exists))
        {
            var bytes = File.ReadAllBytes(candidate);
            if (ContainsSequence(bytes, utf8Marker) || ContainsSequence(bytes, utf16Marker)) return true;
        }
        return false;
    }

    private static int ParseCounter(XElement counters, string name) =>
        int.TryParse(counters.Attribute(name)?.Value, out var value) ? value : 0;

    private static bool ContainsSequence(ReadOnlySpan<byte> source, ReadOnlySpan<byte> value)
    {
        if (value.Length == 0 || source.Length < value.Length) return false;
        for (var index = 0; index <= source.Length - value.Length; index++)
        {
            if (source.Slice(index, value.Length).SequenceEqual(value)) return true;
        }
        return false;
    }

    internal static string ResolveBuildTargetForVerification(WorkspaceProfile workspace)
    {
        if (TryResolveBuildTargetForVerification(workspace, out var buildTarget, out var notApplicableReason))
        {
            return buildTarget!;
        }

        throw new InvalidDataException(notApplicableReason ?? "Workspace besitzt keinen anwendbaren .NET-Build-Einstieg.");
    }

    internal static bool TryResolveBuildTargetForVerification(
        WorkspaceProfile workspace,
        out string? buildTarget,
        out string? notApplicableReason)
    {
        ArgumentNullException.ThrowIfNull(workspace);

        buildTarget = null;
        notApplicableReason = null;
        var workspaceRoot = Path.GetFullPath(workspace.RootPath);
        if (!Directory.Exists(workspaceRoot))
        {
            throw new InvalidDataException($"Workspace ist nicht erreichbar: {workspaceRoot}");
        }

        for (var ancestor = new DirectoryInfo(workspaceRoot); ancestor is not null; ancestor = ancestor.Parent)
            if ((ancestor.Attributes & FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException("Reparse Point im Workspace-Pfad: " + ancestor.FullName);

        // Use the same pruned source traversal as PROJECT-OVERVIEW, not just the repository root.
        static bool IsSolution(string path) => Path.GetExtension(path) is var extension &&
            (extension.Equals(".sln", StringComparison.OrdinalIgnoreCase) || extension.Equals(".slnx", StringComparison.OrdinalIgnoreCase));
        static bool IsProject(string path) => new[] { ".csproj", ".fsproj", ".vbproj" }
            .Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);
        var candidates = FileIndexService.EnumerateSourceFiles(workspaceRoot, ignoreInaccessible: false)
            .Where(path => (IsSolution(path) || IsProject(path)) && !SensitiveFilePolicy.IsBlocked(path))
            .ToArray();

        if (!string.IsNullOrWhiteSpace(workspace.PreferredSolutionPath))
        {
            var preferredPath = Path.IsPathRooted(workspace.PreferredSolutionPath)
                ? Path.GetFullPath(workspace.PreferredSolutionPath)
                : Path.GetFullPath(Path.Combine(workspaceRoot, workspace.PreferredSolutionPath));
            EnsurePathWithinWorkspace(workspaceRoot, preferredPath);
            if (!candidates.Contains(preferredPath, StringComparer.OrdinalIgnoreCase))
            {
                throw new InvalidDataException($"Bevorzugter Build-Einstieg wurde nicht gefunden: {preferredPath}");
            }

            buildTarget = preferredPath;
            return true;
        }

        var solutionCandidates = candidates.Where(IsSolution).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (solutionCandidates.Length == 1)
        {
            buildTarget = Path.GetFullPath(solutionCandidates[0]);
            return true;
        }
        if (solutionCandidates.Length > 1)
        {
            throw new InvalidDataException("Workspace enthält mehrere mögliche Solution-Einstiege und keine bevorzugte Solution.");
        }

        var projectCandidates = candidates.Where(IsProject).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (projectCandidates.Length == 1)
        {
            buildTarget = Path.GetFullPath(projectCandidates[0]);
            return true;
        }
        if (projectCandidates.Length > 1)
        {
            throw new InvalidDataException("Workspace enthält mehrere mögliche Projekt-Build-Einstiege und keine bevorzugte Solution.");
        }

        notApplicableReason = "Workspace besitzt keinen .NET-Solution-/Projekt-Build-Einstieg; .NET-Build ist für dieses Projekt nicht anwendbar.";
        return false;
    }

    private static void EnsurePathWithinWorkspace(string workspaceRoot, string path)
    {
        var normalizedRoot = Path.GetFullPath(workspaceRoot)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var normalizedPath = Path.GetFullPath(path);
        if (!normalizedPath.StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException($"Build-Einstieg liegt außerhalb des Workspace: {normalizedPath}");
        }
    }

    private async Task<ChangePackageExecutionResult> ResultAsync(
        ChangePackageStatus status,
        WorkspaceProfile workspace,
        string message,
        string? details,
        CancellationToken cancellationToken,
        bool isStatusRequest = false)
    {
        GitContextSummary? git = null;
        try { git = await _gitStatusService.GetContextSummaryAsync(workspace.RootPath, cancellationToken); } catch { }

        var builder = new StringBuilder();
        builder.AppendLine($"CHAT-ABC-RESULT: {(isStatusRequest ? "PATCH-STATUS" : "APPLY-CHANGE-PACKAGE")}");
        builder.AppendLine($"STATUS: {ToProtocolStatus(status)}");
        builder.AppendLine($"WORKSPACE-ID: {workspace.WorkspaceId}");
        builder.AppendLine($"WORKSPACE: {workspace.DisplayName}");
        if (git is not null)
        {
            builder.AppendLine($"GIT-BRANCH: {git.Branch}");
            builder.AppendLine($"GIT-COMMIT: {git.Commit}");
        }
        builder.AppendLine($"MESSAGE: {message.Replace("\r", " ").Replace("\n", " ").Trim()}");
        if (!string.IsNullOrWhiteSpace(details))
        {
            builder.AppendLine();
            builder.AppendLine("DETAILS:");
            builder.AppendLine(details.Trim());
        }
        return new(status, builder.ToString().TrimEnd());
    }

    private static string ToProtocolStatus(ChangePackageStatus status) => status switch
    {
        ChangePackageStatus.Applicable => "APPLICABLE",
        ChangePackageStatus.Applied => "APPLIED",
        ChangePackageStatus.AlreadyApplied => "ALREADY_APPLIED",
        ChangePackageStatus.Conflict => "CONFLICT",
        ChangePackageStatus.NotFound => "NOT_FOUND",
        ChangePackageStatus.WrongWorkspace => "WRONG_WORKSPACE",
        ChangePackageStatus.InvalidPackage => "INVALID_PACKAGE",
        ChangePackageStatus.VerificationFailed => "VERIFICATION_FAILED",
        ChangePackageStatus.ApprovalRequired => "APPROVAL_REQUIRED",
        _ => status.ToString().ToUpperInvariant()
    };

    private static bool TryParseOperation(string? value, out FileChangeOperation operation)
    {
        operation = value?.Trim().ToLowerInvariant() switch
        {
            "create" => FileChangeOperation.Create,
            "modify" => FileChangeOperation.Modify,
            "delete" => FileChangeOperation.Delete,
            "patch" => FileChangeOperation.Patch,
            _ => default
        };
        return value?.Trim().ToLowerInvariant() is "create" or "modify" or "delete" or "patch";
    }

    private static string DescribeMissingPayload(string relativePath, IReadOnlySet<string> archiveEntryNames)
    {
        var expected = "files/" + relativePath;
        var message = $"Payload fehlt für '{relativePath}'. Erwarteter ZIP-Eintrag: '{expected}'.";
        string? found = null;
        string? hint = null;

        if (archiveEntryNames.Contains(relativePath))
        {
            found = relativePath;
            hint = "Der vorgeschriebene Ordner 'files/' fehlt. Payload unter 'files/<Manifestpfad>' neu verpacken; Manifestpfad und Payload-Bytes unverändert lassen.";
        }
        else if (archiveEntryNames.Contains("files/" + expected))
        {
            found = "files/" + expected;
            hint = "Der Ordner 'files/' ist doppelt vorhanden. Payload unter 'files/<Manifestpfad>' neu verpacken.";
        }
        else
        {
            // Only diagnose alternative names. Never accept or normalize them as a valid payload.
            found = archiveEntryNames.FirstOrDefault(entry =>
                string.Equals(entry, expected, StringComparison.OrdinalIgnoreCase));
            if (found is not null)
                hint = "Groß-/Kleinschreibung des ZIP-Eintrags stimmt nicht exakt überein.";
            else
            {
                found = archiveEntryNames.FirstOrDefault(entry =>
                    string.Equals(entry.Replace('\\', '/'), expected, StringComparison.Ordinal));
                if (found is not null)
                    hint = "ZIP-Eintrag verwendet Backslashes statt '/'.";
            }
        }

        if (found is not null)
            message += $" Gefunden: '{found}'. {hint}";
        else
            message += " Kein passender Payload-Eintrag im Paket gefunden. ZIP-Inhalt und Manifestpfad prüfen.";

        return message;
    }

    private static string? NormalizeHash(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var normalized = value.Trim().ToLowerInvariant();
        if (normalized.Length != 64 || normalized.Any(character => !Uri.IsHexDigit(character))) throw new InvalidDataException($"Ungültiger SHA-256-Wert '{value}'.");
        return normalized;
    }

    private static string ResolveArtifactPath(string value)
    {
        var path = value.Trim().Trim('"');
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (path.StartsWith("$HOME\\", StringComparison.OrdinalIgnoreCase) || path.StartsWith("$HOME/", StringComparison.OrdinalIgnoreCase)) path = Path.Combine(home, path[6..]);
        else if (path.StartsWith("~\\", StringComparison.Ordinal) || path.StartsWith("~/", StringComparison.Ordinal)) path = Path.Combine(home, path[2..]);
        path = Environment.ExpandEnvironmentVariables(path);
        if (!Path.IsPathRooted(path)) path = Path.Combine(home, "Downloads", path);
        return Path.GetFullPath(path);
    }

    internal static async Task<CommandResult> RunProcessAsync(
        string fileName,
        IReadOnlyList<string> arguments,
        string workingDirectory,
        CancellationToken cancellationToken,
        TimeSpan timeout,
        bool npmOutput = false)
    {
        if (timeout <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(timeout));

        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = fileName,
                WorkingDirectory = workingDirectory,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            }
        };
        if (npmOutput)
        {
            process.StartInfo.StandardOutputEncoding = Encoding.UTF8;
            process.StartInfo.StandardErrorEncoding = Encoding.UTF8;
            process.StartInfo.Environment["NO_COLOR"] = "1";
            process.StartInfo.Environment["FORCE_COLOR"] = "0";
        }
        foreach (var argument in arguments) process.StartInfo.ArgumentList.Add(argument);
        try
        {
            process.Start();
            var outputTask = process.StandardOutput.ReadToEndAsync();
            var errorTask = process.StandardError.ReadToEndAsync();
            using var timeoutCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCancellation.CancelAfter(timeout);

            try
            {
                await process.WaitForExitAsync(timeoutCancellation.Token);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                await TerminateProcessAsync(process);
                return new(
                    false,
                    $"Zeitlimit von {FormatTimeout(timeout)} überschritten; Prozess wurde beendet.",
                    true,
                    null);
            }

            var output = (await outputTask).Trim();
            var error = (await errorTask).Trim();
            if (npmOutput)
            {
                output = CleanTerminalOutput(output);
                error = CleanTerminalOutput(error);
            }
            var outputParts = new[] { output, error }
                .Where(part => !string.IsNullOrWhiteSpace(part))
                .ToArray();
            var message = outputParts.Length == 0
                ? $"Exitcode {process.ExitCode}"
                : string.Join(Environment.NewLine, outputParts);
            if (process.ExitCode != 0 &&
                !message.Contains(
                    $"Exitcode {process.ExitCode}",
                    StringComparison.OrdinalIgnoreCase))
            {
                message += Environment.NewLine + $"Exitcode: {process.ExitCode}";
            }

            return new(
                process.ExitCode == 0,
                message,
                false,
                process.ExitCode);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            await TerminateProcessAsync(process);
            return new(
                false,
                "Vorgang wurde abgebrochen; Prozess wurde beendet.",
                false,
                null);
        }
        catch (Exception exception)
        {
            await TerminateProcessAsync(process);
            return new(false, exception.Message, false, null);
        }
    }

    internal static string CleanTerminalOutput(string value) =>
        Regex.Replace(value, @"\x1B\][^\x07\x1B]*(?:\x07|\x1B\\)|\x1B\[[0-?]*[ -/]*[@-~]|\x1B[@-_]", string.Empty, RegexOptions.CultureInvariant);

    private static async Task TerminateProcessAsync(Process process)
    {
        try
        {
            if (process.HasExited) return;
            process.Kill(entireProcessTree: true);
            using var terminationCancellation = new CancellationTokenSource(ProcessTerminationTimeout);
            try
            {
                await process.WaitForExitAsync(terminationCancellation.Token);
            }
            catch (OperationCanceledException)
            {
            }
        }
        catch (InvalidOperationException)
        {
        }
        catch (System.ComponentModel.Win32Exception)
        {
        }
    }

    internal static string FormatCommandLine(
        string fileName,
        IReadOnlyList<string> arguments) =>
        string.Join(
            " ",
            new[] { QuoteCommandArgument(fileName) }
                .Concat(arguments.Select(QuoteCommandArgument)));

    private static string QuoteCommandArgument(string argument)
    {
        if (argument.Length == 0)
        {
            return "\"\"";
        }

        if (!argument.Any(character => char.IsWhiteSpace(character) || character == '"'))
        {
            return argument;
        }

        return "\"" + argument.Replace("\"", "\\\"", StringComparison.Ordinal) + "\"";
    }

    private static string FormatTimeout(TimeSpan timeout) => timeout.TotalMinutes >= 1
        ? $"{timeout.TotalMinutes:0.#} Minute(n)"
        : $"{timeout.TotalSeconds:0.#} Sekunde(n)";

    private sealed class ChangePackageManifest
    {
        public int SchemaVersion { get; set; }
        public string? WorkspaceId { get; set; }
        public string? Repository { get; set; }
        public string? PackageName { get; set; }
        public string? VerifyMode { get; set; }
        public List<ChangePackageFile>? Files { get; set; }
    }

    private sealed class ChangePackageFile
    {
        public string? Path { get; set; }
        public string? Operation { get; set; }
        public string? OldSha256 { get; set; }
        public string? NewSha256 { get; set; }
        public List<ManifestBlock>? Blocks { get; set; }
    }

    private sealed class ManifestBlock
    {
        public string? Operation { get; set; }
        public string? OldText { get; set; }
        public string? NewText { get; set; }
    }

    private enum FileChangeOperation { Create, Modify, Delete, Patch }
    private enum FileStateStatus { Source, Target, Conflict }
    private sealed record ManifestFileChange(string Path, FileChangeOperation Operation, string? OldSha256, string? NewSha256, IReadOnlyList<BlockPatchOperation>? Blocks);
    private sealed record FileStateEvaluation(ManifestFileChange File, FileStateStatus Status, string Message);
    private sealed record FileBackup(ManifestFileChange File, bool Existed, byte[]? Bytes);
    private sealed record VerificationBaseline(
        IReadOnlyList<string> DebugWarnings,
        IReadOnlyList<string> ReleaseWarnings,
        IReadOnlyList<string> DiffCheckDiagnostics,
        IReadOnlyList<string> Details,
        string VerificationArtifactsPath,
        string? BuildTarget,
        bool DebugBuildSucceeded,
        TestRunSnapshot? Tests,
        string? TestBaselineError);
    internal sealed record TestResultSummary(int Total, int Passed, int Failed, int Skipped);
    internal sealed record TestCaseResult(string Identity, string Outcome, string Error);
    internal sealed record TestRunSnapshot(
        string RunnerName,
        bool IsComplete,
        string? Error,
        IReadOnlyList<TestCaseResult> Tests)
    {
        internal static TestRunSnapshot Incomplete(string runnerName, string error) =>
            new(runnerName, false, error, Array.Empty<TestCaseResult>());

        internal int Passed => Tests.Count(test => test.Outcome.Equals("Passed", StringComparison.OrdinalIgnoreCase));
        internal int Failed => Tests.Count(test => IsFailureOutcome(test.Outcome));
        internal int Skipped => Tests.Count - Passed - Failed;
    }
    internal sealed record TestComparison(
        bool IsComparable,
        bool IsSafe,
        string? Reason,
        IReadOnlyList<string> ExistingFailures,
        IReadOnlyList<string> NewFailures,
        IReadOnlyList<string> ChangedFailures,
        IReadOnlyList<string> ChangedOutcomes)
    {
        internal static TestComparison NotComparable(string reason) =>
            new(false, false, reason, Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>());
    }
    private sealed record VerificationResult(
        bool IsSuccess,
        string Message,
        string Details,
        string? DebugExecutablePath = null,
        string? FailureReason = null,
        bool HasTestFailures = false);
    private sealed record RollbackResult(bool IsSuccess, string Message);
    internal sealed record CommandResult(
        bool IsSuccess,
        string Message,
        bool TimedOut,
        int? ExitCode);

    private sealed class PreparedPackage : IDisposable
    {
        public PreparedPackage(
            string extractionRoot,
            IReadOnlyList<ManifestFileChange> files,
            ChangePackageVerifyMode verifyMode,
            int schemaVersion, string packageSha256, string preview)
        {
            ExtractionRoot = extractionRoot;
            Files = files;
            VerifyMode = verifyMode;
            SchemaVersion = schemaVersion;
            PackageSha256 = packageSha256;
            Preview = preview;
        }
        public int SchemaVersion { get; }
        public string PackageSha256 { get; }
        public string Preview { get; }
        public ChangePackageApproval CreateApproval(WorkspaceProfile workspace, ChangePackageVerifyMode mode) =>
            new(PackageSha256, workspace.WorkspaceId, workspace.RootPath, mode);
        public string ExtractionRoot { get; }
        public IReadOnlyList<ManifestFileChange> Files { get; }
        public ChangePackageVerifyMode VerifyMode { get; }
        public void Dispose() { try { Directory.Delete(ExtractionRoot, recursive: true); } catch { } }
    }

    private sealed record PreflightResult(ChangePackageStatus Status, string Message, string? Details, PreparedPackage? Package)
    {
        public static PreflightResult Success(ChangePackageStatus status, string message, string? details, PreparedPackage package) => new(status, message, details, package);
        public static PreflightResult Fail(ChangePackageStatus status, string message, string? details = null) => new(status, message, details, null);
        public static PreflightResult FailAndCleanup(ChangePackageStatus status, string message, string tempRoot, string? details = null)
        {
            try { Directory.Delete(tempRoot, recursive: true); } catch { }
            return new(status, message, details, null);
        }
    }
}
