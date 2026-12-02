using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ChatABC.Models;
using ChatABC.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ChatABC.Tests;

[TestClass]
public sealed class BlockPatchPackageTests
{
    private static readonly byte[] Old = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes("α\r\nold\nlast\r\n")).ToArray();
    private static readonly byte[] New = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes("α\r\nnew\nlast!\r\n")).ToArray();
    private static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));
    private static object Block(string operation, string oldText, string? newText = null) => new { operation, oldText, newText };
    private static object Patch(string path, byte[] original, byte[] target, params object[] blocks) => new
    {
        path, operation = "patch", oldSha256 = Hash(original), newSha256 = Hash(target), blocks
    };
    private static object FileChange(string path, string operation, byte[]? original, byte[]? target) => new
    {
        path, operation, oldSha256 = original is null ? null : Hash(original), newSha256 = target is null ? null : Hash(target)
    };
    private static object DefaultPatch(string path = "app.ts") => Patch(path, Old, New,
        Block("ReplaceBlock", "old", "new"), Block("InsertAfter", "last", "!"));

    [TestMethod]
    public async Task ManifestV3_RequiresMatchingApprovalWithProductionConstructor()
    {
        using var fixture = new Fixture();
        fixture.Write("app.ts", Old);
        var package = fixture.Package(3, [DefaultPatch()]);
        var service = new ChangePackageService(new NoGit());
        var status = await service.GetStatusAsync(fixture.Workspace, fixture.Request(package));
        Assert.AreEqual(ChangePackageStatus.Applicable, status.Status, status.Markdown);
        Assert.IsNotNull(status.Approval);
        StringAssert.Contains(status.Preview!, "Zeile 2");
        StringAssert.Contains(status.Preview!, "Einfügeposition Zeile 3");
        StringAssert.Contains(status.Preview!, "-1 / +2 Blockzeilen");
        Assert.AreEqual(ChangePackageStatus.ApprovalRequired, (await service.ApplyAsync(fixture.Workspace, fixture.Request(package))).Status);
        CollectionAssert.AreEqual(Old, fixture.Read("app.ts"));
        Assert.AreEqual(ChangePackageStatus.Applied, (await service.ApplyAsync(fixture.Workspace, fixture.Request(package), approval: status.Approval)).Status);
        CollectionAssert.AreEqual(New, fixture.Read("app.ts"));
    }

    [TestMethod]
    public async Task V3_MixedOperations_PreserveBytes_AndIdempotentRetry()
    {
        using var fixture = new Fixture();
        fixture.Write("app.ts", Old);
        fixture.Write("other.cs", Old);
        fixture.Write("modify.txt", Old);
        fixture.Write("delete.txt", Old);
        var package = fixture.Package(3, [DefaultPatch(), DefaultPatch("other.cs"),
            FileChange("modify.txt", "modify", Old, New), FileChange("new.txt", "create", null, New), FileChange("delete.txt", "delete", Old, null)],
            [("files/modify.txt", New), ("files/new.txt", New)]);
        var service = fixture.Service();
        var status = await service.GetStatusAsync(fixture.Workspace, fixture.Request(package));
        Assert.AreEqual(ChangePackageStatus.Applicable, status.Status, status.Markdown);
        Assert.AreEqual(5, status.ChangedFileCount);
        StringAssert.Contains(status.Markdown, "PATCH: 2");
        StringAssert.Contains(status.Markdown, Hash(Old).ToLowerInvariant());
        CollectionAssert.AreEqual(Old, fixture.Read("app.ts"));
        var applied = await service.ApplyAsync(fixture.Workspace, fixture.Request(package), approval: status.Approval);
        Assert.AreEqual(ChangePackageStatus.Applied, applied.Status, applied.Markdown);
        foreach (var path in new[] { "app.ts", "other.cs", "modify.txt", "new.txt" }) CollectionAssert.AreEqual(New, fixture.Read(path));
        Assert.IsFalse(File.Exists(fixture.PathFor("delete.txt")));
        Assert.AreEqual(ChangePackageStatus.AlreadyApplied, (await service.ApplyAsync(fixture.Workspace, fixture.Request(package))).Status);
        Assert.IsFalse(Directory.EnumerateFiles(fixture.Root, ".chatabc-*.tmp", SearchOption.AllDirectories).Any());
    }

    [TestMethod]
    [DataRow("missing")]
    [DataRow("ambiguous")]
    [DataRow("overlap")]
    [DataRow("wrong-target")]
    [DataRow("unknown-kind")]
    [DataRow("empty")]
    [DataRow("payload")]
    [DataRow("duplicate-entry")]
    [DataRow("zip-traversal")]
    [DataRow("legacy-patch")]
    [DataRow("wrong-original")]
    public async Task InvalidSecondPatch_RejectsWholePackageBeforeMutation(string scenario)
    {
        using var fixture = new Fixture();
        fixture.Write("app.ts", Old);
        var second = Encoding.UTF8.GetBytes("old old last");
        fixture.Write("second.txt", second);
        var target = Encoding.UTF8.GetBytes("new old last");
        object[] blocks = scenario switch
        {
            "missing" => [Block("ReplaceBlock", "absent", "new")],
            "ambiguous" => [Block("ReplaceBlock", "old", "new")],
            "overlap" => [Block("ReplaceBlock", "old old", "new old"), Block("DeleteBlock", "old last")],
            "unknown-kind" => [Block("Unknown", "old old", "new old")],
            "empty" => [],
            _ => [Block("ReplaceBlock", "old old", "new old")]
        };
        var patch = Patch("second.txt", scenario == "wrong-original" ? Old : second,
            scenario == "wrong-target" ? New : target, blocks);
        var extra = scenario switch
        {
            "payload" => new[] { ("files/second.txt", target) },
            "duplicate-entry" => new[] { ("manifest.json", target) },
            "zip-traversal" => new[] { ("../outside.txt", target) },
            _ => Array.Empty<(string, byte[])>()
        };
        var package = fixture.Package(scenario == "legacy-patch" ? 2 : 3, [DefaultPatch(), patch], extra);
        var result = await fixture.Service().ApplyAsync(fixture.Workspace, fixture.Request(package));
        Assert.AreEqual(scenario == "wrong-original" ? ChangePackageStatus.Conflict : ChangePackageStatus.InvalidPackage, result.Status, result.Markdown);
        CollectionAssert.AreEqual(Old, fixture.Read("app.ts"));
        CollectionAssert.AreEqual(second, fixture.Read("second.txt"));
    }

    [TestMethod]
    [DataRow("../outside.txt")]
    [DataRow(".env")]
    [DataRow(".git/config")]
    [DataRow("app.ts:stream")]
    [DataRow("app.ts.")]
    [DataRow("CON.txt")]
    [DataRow("app.ts/child.txt")]
    [DataRow("APP.TS")]
    public async Task V3_RejectsUnsafeOrConflictingPaths(string path)
    {
        using var fixture = new Fixture();
        fixture.Write("app.ts", Old);
        var package = fixture.Package(3, [DefaultPatch(), DefaultPatch(path)]);
        var result = await fixture.Service().ApplyAsync(fixture.Workspace, fixture.Request(package));
        Assert.AreEqual(ChangePackageStatus.InvalidPackage, result.Status, result.Markdown);
        CollectionAssert.AreEqual(Old, fixture.Read("app.ts"));
    }

    [TestMethod]
    public async Task BaselineChangesSecondFile_NoPackageWritesAndForeignBytesSurvive()
    {
        using var fixture = new Fixture();
        fixture.Write("app.ts", Old);
        fixture.Write("second.txt", Old);
        var package = fixture.Package(3, [DefaultPatch(), DefaultPatch("second.txt")]);
        var foreign = Encoding.UTF8.GetBytes("foreign changes");
        var service = fixture.Service(() => fixture.Write("second.txt", foreign));
        var result = await service.ApplyAsync(fixture.Workspace, fixture.Request(package), approval: await fixture.ApproveAsync(package));
        Assert.AreEqual(ChangePackageStatus.Conflict, result.Status, result.Markdown);
        StringAssert.Contains(result.Markdown, "SOURCE_STATE_CHANGED");
        CollectionAssert.AreEqual(Old, fixture.Read("app.ts"));
        CollectionAssert.AreEqual(foreign, fixture.Read("second.txt"));
    }

    [TestMethod]
    public async Task ApplyFailureOnSecondFile_RestoresFirstAndDoesNotOverwriteUnstartedTarget()
    {
        using var fixture = new Fixture();
        fixture.Write("app.ts", Old);
        fixture.Write("second.txt", Old);
        var package = fixture.Package(3, [DefaultPatch(), DefaultPatch("second.txt")]);
        var foreign = Encoding.UTF8.GetBytes("changed after freshness");
        var result = await fixture.Service().ApplyAsync(fixture.Workspace, fixture.Request(package),
            new InlineProgress(message => { if (message.Contains("Dateien werden angewendet", StringComparison.Ordinal)) fixture.Write("second.txt", foreign); }), approval: await fixture.ApproveAsync(package));
        Assert.AreEqual(ChangePackageStatus.VerificationFailed, result.Status, result.Markdown);
        StringAssert.Contains(result.Markdown, "Rollback erfolgreich");
        CollectionAssert.AreEqual(Old, fixture.Read("app.ts"));
        CollectionAssert.AreEqual(foreign, fixture.Read("second.txt"));
        Assert.IsFalse(Directory.EnumerateFiles(fixture.Root, ".chatabc-*.tmp").Any());
    }

    [TestMethod]
    public async Task FailedVerification_RestoresAllMixedOperationsByteExactly()
    {
        using var fixture = new Fixture();
        fixture.Write("package.json", Encoding.UTF8.GetBytes("""{"dependencies":{"react":"1"},"devDependencies":{"typescript":"1","vite":"1"},"scripts":{"typecheck":"tsc --noEmit","lint":"eslint src","test":"vitest run","build":"vite build"}}"""));
        fixture.Write("app.ts", Old);
        fixture.Write("second.txt", Old);
        fixture.Write("delete.txt", Old);
        var package = fixture.Package(3, [DefaultPatch(), FileChange("second.txt", "modify", Old, New),
            FileChange("nested/created/new.txt", "create", null, New), FileChange("delete.txt", "delete", Old, null)], [("files/second.txt", New), ("files/nested/created/new.txt", New)]);
        var service = fixture.Service();
        var called = false;
        service.NpmRunner = (_, _, _, _) => { called = true; return Task.FromResult(new ChangePackageService.CommandResult(false, "failed", false, 1)); };
        var result = await service.ApplyAsync(fixture.Workspace, fixture.Request(package), approval: await fixture.ApproveAsync(package));
        Assert.IsTrue(called, result.Markdown);
        Assert.AreEqual(ChangePackageStatus.VerificationFailed, result.Status, result.Markdown);
        StringAssert.Contains(result.Markdown, "Rollback erfolgreich");
        foreach (var path in new[] { "app.ts", "second.txt", "delete.txt" }) CollectionAssert.AreEqual(Old, fixture.Read(path));
        Assert.IsFalse(File.Exists(fixture.PathFor("nested/created/new.txt")));
        Assert.IsFalse(Directory.Exists(fixture.PathFor("nested")));
    }

    [TestMethod]
    public async Task FinalVerificationDetectsTargetMutationEvenWithoutNpm()
    {
        using var fixture = new Fixture();
        fixture.Write("app.ts", Old);
        var package = fixture.Package(3, [DefaultPatch()]);
        var result = await fixture.Service().ApplyAsync(fixture.Workspace, fixture.Request(package),
            new InlineProgress(message =>
            {
                if (message.Contains("Verifikation abgeschlossen", StringComparison.Ordinal))
                    fixture.Write("app.ts", Encoding.UTF8.GetBytes("verification modified target"));
            }), approval: await fixture.ApproveAsync(package));
        Assert.AreEqual(ChangePackageStatus.VerificationFailed, result.Status, result.Markdown);
        StringAssert.Contains(result.Markdown, "TARGET_STATE_MISMATCH");
        CollectionAssert.AreEqual(Old, fixture.Read("app.ts"));
    }

    [TestMethod]
    public async Task DuplicateJsonPropertiesAreRejected()
    {
        using var fixture = new Fixture();
        fixture.Write("app.ts", Old);
        var package = fixture.PathFor("duplicate.chatabc-change.zip");
        using (var zip = ZipFile.Open(package, ZipArchiveMode.Create))
        using (var writer = new StreamWriter(zip.CreateEntry("manifest.json").Open()))
            writer.Write("{\"schemaVersion\":2,\"SchemaVersion\":3,\"workspaceId\":\"ABC-PATCH\",\"files\":[]}");
        var result = await fixture.Service().ApplyAsync(fixture.Workspace, fixture.Request(package));
        Assert.AreEqual(ChangePackageStatus.InvalidPackage, result.Status, result.Markdown);
        StringAssert.Contains(result.Markdown, "mehrdeutige JSON-Eigenschaften");
        CollectionAssert.AreEqual(Old, fixture.Read("app.ts"));
    }

    [TestMethod]
    [DataRow("archive")]
    [DataRow("mode")]
    [DataRow("source")]
    public async Task ChangedAfterPreview_IsNotApplied(string change)
    {
        using var fixture = new Fixture();
        fixture.Write("app.ts", Old);
        var package = fixture.Package(3, [DefaultPatch()]);
        var approval = await fixture.ApproveAsync(package);
        var request = fixture.Request(package);
        var expected = Old;
        if (change == "archive")
        {
            var otherBytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes("α\r\nother\nlast\r\n")).ToArray();
            var replacement = fixture.Package(3, [Patch("app.ts", Old, otherBytes, Block("ReplaceBlock", "old", "other"))]);
            File.Copy(replacement, package, overwrite: true);
        }
        else if (change == "mode")
        {
            request = new ChangePackageProtocolRequest(ChangePackageProtocolRequestKind.ApplyChangePackage, package,
                fixture.Workspace.WorkspaceId, ChangePackageVerifyMode.Full, null);
        }
        else
        {
            expected = Encoding.UTF8.GetBytes("foreign changes");
            fixture.Write("app.ts", expected);
        }
        var result = await fixture.Service().ApplyAsync(fixture.Workspace, request, approval: approval);
        Assert.AreEqual(change == "source" ? ChangePackageStatus.Conflict : ChangePackageStatus.ApprovalRequired, result.Status, result.Markdown);
        CollectionAssert.AreEqual(expected, fixture.Read("app.ts"));
    }

    [TestMethod]
    public async Task V2_ApprovedPackageCannotBeSwapped()
    {
        using var fixture = new Fixture();
        fixture.Write("app.ts", Old);
        var package = fixture.Package(2, [FileChange("app.ts", "modify", Old, New)], [("files/app.ts", New)]);
        var approval = await fixture.ApproveAsync(package);
        var otherBytes = Encoding.UTF8.GetBytes("other content");
        var replacement = fixture.Package(2, [FileChange("app.ts", "modify", Old, otherBytes)], [("files/app.ts", otherBytes)]);
        File.Copy(replacement, package, overwrite: true);
        var result = await fixture.Service().ApplyAsync(fixture.Workspace, fixture.Request(package), approval: approval);
        Assert.AreEqual(ChangePackageStatus.ApprovalRequired, result.Status, result.Markdown);
        CollectionAssert.AreEqual(Old, fixture.Read("app.ts"));
    }

    private sealed class InlineProgress(Action<string> report) : IProgress<string>
    {
        public void Report(string value) => report(value);
    }

    private sealed class Fixture : IDisposable
    {
        public string Root { get; } = Path.Combine(Path.GetTempPath(), "ChatABC.Tests", Guid.NewGuid().ToString("N"));
        public WorkspaceProfile Workspace { get; }
        public Fixture()
        {
            Directory.CreateDirectory(Root);
            Workspace = new WorkspaceProfile("ABC-PATCH", "Patch", Root, null, null, DateTimeOffset.UtcNow);
        }
        public string PathFor(string relativePath) => Path.Combine(Root, relativePath);
        public void Write(string relativePath, byte[] bytes) => File.WriteAllBytes(PathFor(relativePath), bytes);
        public byte[] Read(string relativePath) => File.ReadAllBytes(PathFor(relativePath));
        public ChangePackageService Service(Action? onBaseline = null) => new(new NoGit(onBaseline));
        public async Task<ChangePackageApproval> ApproveAsync(string package)
        {
            var status = await Service().GetStatusAsync(Workspace, Request(package));
            Assert.AreEqual(ChangePackageStatus.Applicable, status.Status, status.Markdown);
            return status.Approval ?? throw new InvalidOperationException("Approval missing");
        }
        public ChangePackageProtocolRequest Request(string package) => new(ChangePackageProtocolRequestKind.ApplyChangePackage, package, Workspace.WorkspaceId, ChangePackageVerifyMode.Fast, null);
        public string Package(int schemaVersion, object[] files, (string Path, byte[] Bytes)[]? payloads = null)
        {
            var path = PathFor(Guid.NewGuid().ToString("N") + ".chatabc-change.zip");
            using var zip = ZipFile.Open(path, ZipArchiveMode.Create);
            using (var stream = zip.CreateEntry("manifest.json").Open())
                JsonSerializer.Serialize(stream, new { schemaVersion, workspaceId = Workspace.WorkspaceId, repository = Root, files });
            foreach (var payload in payloads ?? [])
            {
                using var stream = zip.CreateEntry(payload.Path).Open();
                stream.Write(payload.Bytes);
            }
            return path;
        }
        public void Dispose() => Directory.Delete(Root, true);
    }

    private sealed class NoGit(Action? onBaseline = null) : IGitStatusService
    {
        private Action? _onBaseline = onBaseline;
        public Task<string> GetStatusAsync(string workingDirectory, CancellationToken cancellationToken = default) => Task.FromResult(string.Empty);
        public Task<GitContextSummary?> GetContextSummaryAsync(string workingDirectory, CancellationToken cancellationToken = default)
        {
            Interlocked.Exchange(ref _onBaseline, null)?.Invoke();
            return Task.FromResult<GitContextSummary?>(null);
        }
        public Task<GitChangeContextResult> BuildChangeContextAsync(string workingDirectory, CancellationToken cancellationToken = default) =>
            Task.FromResult(new GitChangeContextResult(false, true, string.Empty, "Kein Git im Test."));
    }
}
