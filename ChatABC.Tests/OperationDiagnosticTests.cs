using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using ChatABC.Models;
using ChatABC.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ChatABC.Tests;

[TestClass]
public sealed class OperationDiagnosticTests
{
    [TestMethod]
    public async Task ChangeApplyAndIdempotentRetryHaveDistinctCorrelationsAndObservedHashes()
    {
        using var fixture = new Fixture();
        var package = await fixture.PackageAsync(false);
        var service = new ChangePackageService(new NoGit());
        var request = fixture.ChangeRequest(package);
        var applied = await service.ApplyAsync(fixture.Workspace, request);
        Assert.AreEqual(ChangePackageStatus.Applied, applied.Status);
        var snapshot = Snapshot(applied.Markdown);
        StringAssert.Contains(snapshot, "STATUS: OK");
        StringAssert.Contains(snapshot, "OPERATION-STATUS: APPLIED");
        StringAssert.Contains(snapshot, "WORKSPACE-ID: " + fixture.Workspace.WorkspaceId);
        StringAssert.Contains(snapshot, "LAST-SUCCESSFUL-STAGE: RESULT");
        StringAssert.Contains(snapshot, "FAILED-STAGE: NOT AVAILABLE");
        StringAssert.Contains(snapshot, "COMPLETE: YES");
        StringAssert.Contains(snapshot, "TRUNCATED: NO");
        StringAssert.Contains(snapshot, "PACKAGE: " + package);
        StringAssert.Contains(snapshot, "TYPE: PACKAGE; PATH: " + package + "; SHA256: " + Hash(await File.ReadAllBytesAsync(package)));
        StringAssert.Contains(snapshot, "RESOLVED-TARGETS:");
        StringAssert.Contains(snapshot, "- File0.txt");
        StringAssert.Contains(snapshot, "TYPE: ZIP-PAYLOAD; PATH: File0.txt; SHA256: " + Hash(Fixture.NewBytes));
        StringAssert.Contains(snapshot, "TYPE: WORKSPACE-BEFORE; PATH: File0.txt; SHA256: " + Hash(Fixture.OldBytes));
        StringAssert.Contains(snapshot, "TYPE: WORKSPACE-AFTER; PATH: File0.txt; SHA256: " + Hash(Fixture.NewBytes));
        StringAssert.Contains(snapshot, "ERROR:\nNOT AVAILABLE");
        var timestamp = Regex.Match(snapshot, @"CAPTURED-AT: (.+)").Groups[1].Value.Trim();
        Assert.IsTrue(DateTimeOffset.TryParse(timestamp, out var captured));
        Assert.IsTrue(timestamp.EndsWith('Z') && DateTimeOffset.UtcNow - captured < TimeSpan.FromMinutes(1));
        var already = await service.ApplyAsync(fixture.Workspace, request);
        Assert.AreEqual(ChangePackageStatus.AlreadyApplied, already.Status);
        Assert.AreNotEqual(Correlation(applied.Markdown), Correlation(already.Markdown));
        Assert.AreEqual(1, Regex.Matches(applied.Markdown, "CORRELATION-ID:").Count);
        CollectionAssert.AreEqual(Fixture.NewBytes, await File.ReadAllBytesAsync(Path.Combine(fixture.Root, "File0.txt")));
    }

    [TestMethod]
    public async Task MissingPackageHasKnownReasonButNoInventedTargetsOrHashes()
    {
        using var fixture = new Fixture();
        var result = await new ChangePackageService(new NoGit()).ApplyAsync(fixture.Workspace,
            fixture.ChangeRequest(Path.Combine(fixture.Root, "Absent.chatabc-change.zip")));
        Assert.AreEqual(ChangePackageStatus.NotFound, result.Status);
        var snapshot = Snapshot(result.Markdown);
        StringAssert.Contains(snapshot, "STATUS: INVALID");
        StringAssert.Contains(snapshot, "CODE: NOT_FOUND");
        StringAssert.Contains(snapshot, "FAILED-STAGE: PREFLIGHT");
        StringAssert.Contains(snapshot, "EMPTY-REASON: FILE_NOT_FOUND");
        StringAssert.Contains(snapshot, "LAST-SUCCESSFUL-STAGE: NOT AVAILABLE");
        StringAssert.Contains(snapshot, "ITEMS-TOTAL: NOT AVAILABLE");
        StringAssert.Contains(snapshot, "COMPLETE: NO");
        Assert.IsFalse(Regex.IsMatch(snapshot, "SHA256: [A-Fa-f0-9]{64}"));
    }

    [TestMethod]
    public async Task SafeUpdateFailurePreservesOriginalFailedStageAfterRealRollback()
    {
        using var fixture = new Fixture();
        var package = await fixture.PackageAsync(true);
        var result = await fixture.UpdateService().ApplyAsync(fixture.Workspace,
            fixture.UpdateRequest(package, ChangePackageVerifyMode.Full));
        Assert.AreEqual(UpdatePackageStatus.FailedRolledBack, result.Status);
        var snapshot = Snapshot(result.Markdown);
        StringAssert.Contains(snapshot, "STATUS: FAILED");
        StringAssert.Contains(snapshot, "FAILED-STAGE: BUILD-TARGET");
        StringAssert.Contains(snapshot, "LAST-SUCCESSFUL-STAGE: ROLLBACK");
        StringAssert.Contains(snapshot, "CODE: VERIFICATION_FAILED");
        StringAssert.Contains(snapshot, "TYPE: ZIP-MANIFEST; PATH: manifest.json; SHA256:");
        StringAssert.Contains(snapshot, Hash(Fixture.OldBytes));
        StringAssert.Contains(snapshot, Hash(Fixture.NewBytes));
        CollectionAssert.AreEqual(Fixture.OldBytes, await File.ReadAllBytesAsync(Path.Combine(fixture.Root, "File0.txt")));
    }

    [TestMethod]
    public async Task SafeUpdateLaunchFailureIsPartialWithWarningNotAnApplyError()
    {
        using var fixture = new Fixture();
        var package = await fixture.PackageAsync(true, launch: true);
        var service = new UpdatePackageService(new NoGit(), Path.Combine(fixture.Root, "NoDownloads"),
            new FixedLocator(Path.Combine(fixture.Root, "App.exe")), new FailingLauncher(), _ => false);
        var result = await service.ApplyAsync(fixture.Workspace, fixture.UpdateRequest(package));
        Assert.AreEqual(UpdatePackageStatus.SuccessLaunchFailed, result.Status);
        var snapshot = Snapshot(result.Markdown);
        StringAssert.Contains(snapshot, "STATUS: PARTIAL");
        StringAssert.Contains(snapshot, "OPERATION-STATUS: SUCCESS_LAUNCH_FAILED");
        StringAssert.Contains(snapshot, "FAILED-STAGE: POST-APPLY-LAUNCH");
        StringAssert.Contains(snapshot, "POST_APPLY_LAUNCH_FAILED");
        StringAssert.Contains(snapshot, "ERROR:\nNOT AVAILABLE");
        Assert.IsFalse(snapshot.Contains("launch-secret", StringComparison.Ordinal));
        CollectionAssert.AreEqual(Fixture.NewBytes, await File.ReadAllBytesAsync(Path.Combine(fixture.Root, "File0.txt")));
    }

    [TestMethod]
    public async Task LargeRealPackageIsAppliedFullyButDiagnosticListsAreBounded()
    {
        using var fixture = new Fixture();
        var count = OperationDiagnosticSnapshot.ListLimit + 3;
        var package = await fixture.PackageAsync(false, count);
        var result = await new ChangePackageService(new NoGit()).ApplyAsync(fixture.Workspace, fixture.ChangeRequest(package));
        Assert.AreEqual(ChangePackageStatus.Applied, result.Status);
        var snapshot = Snapshot(result.Markdown);
        StringAssert.Contains(snapshot, "COMPLETE: NO");
        StringAssert.Contains(snapshot, "TRUNCATED: YES");
        StringAssert.Contains(snapshot, "ITEMS-TOTAL: " + count);
        StringAssert.Contains(snapshot, "ITEMS-INCLUDED: " + OperationDiagnosticSnapshot.ListLimit);
        Assert.IsFalse(snapshot.Contains("- File14.txt", StringComparison.Ordinal));
        CollectionAssert.AreEqual(Fixture.NewBytes, await File.ReadAllBytesAsync(Path.Combine(fixture.Root, "File14.txt")));
    }

    [TestMethod]
    public void SnapshotFiltersSensitiveAndForeignPathsWithoutDumpingRawRequest()
    {
        using var fixture = new Fixture();
        var diagnostic = new OperationDiagnosticSnapshot(fixture.Workspace, "APPLY-UPDATE", "token=clipboard-secret");
        diagnostic.Begin("PREFLIGHT");
        diagnostic.Source("WORKSPACE-BEFORE", ".env", new string('a', 64));
        diagnostic.Target("../Foreign.txt");
        diagnostic.Source("WORKSPACE-BEFORE", "Safe.txt", "not-a-real-hash");
        var snapshot = Snapshot(diagnostic.AppendTo("original-result", "CONFLICT", "INVALID"));
        Assert.IsFalse(snapshot.Contains("clipboard-secret", StringComparison.Ordinal));
        Assert.IsFalse(snapshot.Contains("Foreign.txt", StringComparison.Ordinal));
        Assert.IsFalse(snapshot.Contains(".env", StringComparison.Ordinal));
        Assert.IsFalse(snapshot.Contains(new string('A', 64), StringComparison.Ordinal));
        StringAssert.Contains(snapshot, "PATH: Safe.txt; SHA256: NOT AVAILABLE");
        StringAssert.Contains(snapshot, "SOURCES-STATUS: FILTERED");
        StringAssert.Contains(snapshot, "DIRECT-DEPENDENCIES: NOT AVAILABLE");
    }

    [TestMethod]
    public void CaptureFailureDoesNotChangeSuccessfulResultAndMarksDiagnosisIncomplete()
    {
        var workspace = new WorkspaceProfile("ABC-test", "Test", "\0", null, null, DateTimeOffset.UtcNow);
        var diagnostic = new OperationDiagnosticSnapshot(workspace, "APPLY-UPDATE", null);
        diagnostic.Target("File.txt");
        var output = diagnostic.AppendTo("successful-original", "SUCCESS", "OK");
        StringAssert.StartsWith(output, "successful-original");
        StringAssert.Contains(output, "COMPLETE: NO");
        StringAssert.Contains(output, "DIAGNOSTIC_CAPTURE_INCOMPLETE");
        StringAssert.Contains(Snapshot(output), "ERROR:\nNOT AVAILABLE");
    }

    [TestMethod]
    public async Task EmptyManifestIsInvalidWithKnownEmptyReasonNotAFabricatedEmptySuccess()
    {
        using var fixture = new Fixture();
        var package = await fixture.PackageAsync(false, 0);
        var result = await new ChangePackageService(new NoGit()).ApplyAsync(fixture.Workspace, fixture.ChangeRequest(package));
        Assert.AreEqual(ChangePackageStatus.InvalidPackage, result.Status);
        var snapshot = Snapshot(result.Markdown);
        StringAssert.Contains(snapshot, "STATUS: INVALID");
        StringAssert.Contains(snapshot, "EMPTY-REASON: NO_ITEMS");
        StringAssert.Contains(snapshot, "FAILED-STAGE: PREFLIGHT");
    }

    [TestMethod]
    public void FailedRollbackIsAnErrorAndNeverMarkedAsSuccessfulStage()
    {
        using var fixture = new Fixture();
        var diagnostic = new OperationDiagnosticSnapshot(fixture.Workspace, "APPLY-UPDATE", null);
        diagnostic.Begin("APPLY");
        diagnostic.Succeed();
        diagnostic.Begin("TARGET-HASHES");
        diagnostic.Fail("VERIFICATION_FAILED", "Target verification failed.");
        diagnostic.Begin("ROLLBACK");
        diagnostic.RollbackFailed();
        diagnostic.Succeed();
        var snapshot = Snapshot(diagnostic.AppendTo("existing-failure", "FAILED_ROLLBACK_INCOMPLETE", "FAILED"));
        StringAssert.Contains(snapshot, "FAILED-STAGE: ROLLBACK");
        StringAssert.Contains(snapshot, "CODE: ROLLBACK_FAILED");
        StringAssert.Contains(snapshot, "LAST-SUCCESSFUL-STAGE: APPLY");
        StringAssert.Contains(snapshot, "WARNINGS:");
    }

    [TestMethod]
    public void TrainingAndBothContractsUseV16AndExplainAdditiveDiagnostics()
    {
        using var fixture = new Fixture();
        var outputs = Enum.GetValues<ChatCapabilityLevel>().Select(level =>
            ChatCapabilityManifestFormatter.Format(fixture.Workspace, null, null, level)).Concat(
            new[] { "CHANGE_PACKAGE", "SELF_UPDATE" }.Select(operation =>
                ChatCapabilityManifestFormatter.FormatOperationContract(fixture.Workspace, null, null, operation)));
        foreach (var output in outputs)
        {
            StringAssert.Contains(output, "CHAT-ABC-CAPABILITIES: 16");
            StringAssert.Contains(output, "DIAGNOSTIC-SNAPSHOT");
            StringAssert.Contains(output, "CORRELATION-ID ist nur technische Zuordnung");
            StringAssert.Contains(output, "NOT AVAILABLE bedeutet nicht erhoben, nicht leer");
            StringAssert.Contains(output, "ITEMS-TOTAL/ITEMS-INCLUDED");
        }
    }

    private static string Snapshot(string markdown) => markdown[markdown.IndexOf("DIAGNOSTIC-SNAPSHOT:", StringComparison.Ordinal)..].Replace("\r\n", "\n", StringComparison.Ordinal);
    private static string Correlation(string markdown) => Regex.Match(markdown, @"CORRELATION-ID: ([a-f0-9]{32})").Groups[1].Value;
    private static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));
    private sealed class NoGit : IGitStatusService
    {
        public Task<GitContextSummary?> GetContextSummaryAsync(string workspacePath, CancellationToken cancellationToken = default) => Task.FromResult<GitContextSummary?>(null);
        public Task<string> GetStatusAsync(string workspacePath, CancellationToken cancellationToken = default) => Task.FromResult("No Git repository.");
        public Task<GitChangeContextResult> BuildChangeContextAsync(string workspacePath, CancellationToken cancellationToken = default) => Task.FromResult(new GitChangeContextResult(false, true, string.Empty, "No Git repository."));
    }
    private sealed class FixedLocator(string path) : IDebugExecutableLocator { public string? FindUnique(string workspacePath) => path; }
    private sealed class FailingLauncher : IApplicationLauncher { public void Launch(string executablePath) => throw new IOException("launch-secret"); }

    private sealed class Fixture : IDisposable
    {
        internal static readonly byte[] OldBytes = Encoding.UTF8.GetBytes("original\n");
        internal static readonly byte[] NewBytes = Encoding.UTF8.GetBytes("changed\n");
        internal string Root { get; } = Path.Combine(Path.GetTempPath(), "ChatABC-DiagnosticTest-" + Guid.NewGuid().ToString("N"));
        internal WorkspaceProfile Workspace { get; }
        internal Fixture()
        {
            Directory.CreateDirectory(Root);
            Workspace = new WorkspaceProfile("ABC-" + Guid.NewGuid().ToString("N"), "Diagnostic test", Root, null, null, DateTimeOffset.UtcNow);
        }
        internal ChangePackageProtocolRequest ChangeRequest(string package) => new(ChangePackageProtocolRequestKind.ApplyChangePackage, package, Workspace.WorkspaceId, ChangePackageVerifyMode.Fast, null);
        internal UpdatePackageProtocolRequest UpdateRequest(string package, ChangePackageVerifyMode verify = ChangePackageVerifyMode.Fast) => new(UpdatePackageProtocolRequestKind.ApplyUpdate, package, Workspace.WorkspaceId, verify, null);
        internal UpdatePackageService UpdateService() => new(new NoGit(), Path.Combine(Root, "NoDownloads"));
        internal async Task<string> PackageAsync(bool update, int count = 1, bool launch = false)
        {
            var path = Path.Combine(Root, Guid.NewGuid().ToString("N") + (update ? ".chatabc-update.zip" : ".chatabc-change.zip"));
            var files = new List<object>();
            for (var i = 0; i < count; i++)
            {
                var relative = $"File{i}.txt";
                await File.WriteAllBytesAsync(Path.Combine(Root, relative), OldBytes);
                files.Add(update ? new { path = relative, expectedSha256 = Hash(OldBytes), newSha256 = Hash(NewBytes) }
                    : (object)new { path = relative, operation = "modify", oldSha256 = Hash(OldBytes), newSha256 = Hash(NewBytes) });
            }
            object manifest = update ? new { format = "chatabc-update/v1", workspaceId = Workspace.WorkspaceId, repository = Root, files, postApply = new { launchWorkspaceApp = launch } }
                : new { schemaVersion = 2, workspaceId = Workspace.WorkspaceId, files };
            using var archive = ZipFile.Open(path, ZipArchiveMode.Create);
            await using (var stream = archive.CreateEntry("manifest.json").Open()) await JsonSerializer.SerializeAsync(stream, manifest);
            for (var i = 0; i < count; i++)
            {
                await using var stream = archive.CreateEntry($"files/File{i}.txt").Open();
                await stream.WriteAsync(NewBytes);
            }
            return path;
        }
        public void Dispose() => Directory.Delete(Root, true);
    }
}
