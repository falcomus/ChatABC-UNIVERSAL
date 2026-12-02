using System.Diagnostics;
using System.Text.RegularExpressions;
using ChatABC.Models;
using ChatABC.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ChatABC.Tests;

[TestClass]
public sealed class MultiInstanceTests
{
    [TestMethod]
    [DataRow("CURRENT-FILES")]
    [DataRow("READ-FILE")]
    [DataRow("WORKTREE-FILES")]
    [DataRow("SEARCH-INDEX")]
    [DataRow("SYMBOL-INDEX")]
    [DataRow("GIT-CHANGES")]
    [DataRow("PATCH-STATUS")]
    [DataRow("APPLY-CHANGE-PACKAGE")]
    [DataRow("UPDATE-STATUS")]
    [DataRow("APPLY-UPDATE")]
    [DataRow("CAPABILITIES")]
    [DataRow("OPERATION-CONTRACT")]
    [DataRow("FULL-SNAPSHOT")]
    public void RoutingIsRequiredBeforeOperationParsing(string operation)
    {
        var parser = new ChatProtocolRequestParser();
        var request = $"CHAT-ABC-REQUEST: {operation}";
        Assert.IsFalse(parser.IsAddressedToWorkspace(request, "ABC-A"));
        Assert.IsTrue(parser.IsAddressedToWorkspace(request + "\nWORKSPACE-ID: abc-a", "ABC-A"));
        Assert.IsFalse(parser.IsAddressedToWorkspace(request + "\nWORKSPACE-ID: ABC-A", "ABC-B"));
        Assert.IsFalse(parser.IsAddressedToWorkspace(request + "\nWORKSPACE-ID: ABC-A\nWORKSPACE-ID: ABC-B", "ABC-A"));
    }

    [TestMethod]
    public void BootstrapIsStableTargetedAndOnlyValidForOverview()
    {
        var parser = new ChatProtocolRequestParser();
        var request = WorkspaceRequestRouting.CreateBootstrapRequest("ABC-A");
        Assert.IsTrue(parser.IsAddressedToWorkspace(request, "ABC-A"));
        Assert.IsFalse(parser.IsAddressedToWorkspace(request, "ABC-B"));
        Assert.AreEqual(WorkspaceRequestRouting.GetBootstrapId("ABC-A"), WorkspaceRequestRouting.GetBootstrapId("abc-a"));
        Assert.IsFalse(parser.IsAddressedToWorkspace(request.Replace("PROJECT-OVERVIEW", "READ-FILE"), "ABC-A"));
        Assert.IsFalse(parser.IsAddressedToWorkspace(request + "\nWORKSPACE-ID: ABC-B", "ABC-A"));
        Assert.IsTrue(parser.TryParse(request, out var parsed));
        Assert.AreEqual(ChatProtocolRequestKind.ProjectOverview, parsed!.Kind);
    }

    [TestMethod]
    public void EveryGeneratedExampleHasAnExplicitTarget()
    {
        var workspace = Profile("ABC-A", Path.GetTempPath());
        AssistantGuidance? guidance = null;
        var texts = new List<string>();
        foreach (var level in Enum.GetValues<ChatCapabilityLevel>())
            texts.Add(ChatCapabilityManifestFormatter.Format(workspace, null, guidance, level));
        foreach (var operation in new[] { "READ_CODE", "CHANGE_PACKAGE", "SELF_UPDATE", "EXEC_SCRIPT", "GIT_DIAGNOSTICS" })
            texts.Add(ChatCapabilityManifestFormatter.FormatOperationContract(workspace, null, guidance, operation));
        foreach (var text in texts)
        {
            Assert.IsTrue(text.Contains("CHAT-ABC-CAPABILITIES: 16", StringComparison.Ordinal) || text.Contains("CHAT-ABC-OPERATION-CONTRACT: 16", StringComparison.Ordinal));
            StringAssert.Contains(text, "vollständig still");
            foreach (Match example in Regex.Matches(text.Replace("\r\n", "\n"), @"^CHAT-ABC-REQUEST: ([^\n]+)\n([^\n]+)", RegexOptions.Multiline))
            {
                var target = example.Groups[2].Value;
                if (example.Groups[1].Value == "LIST-WORKSPACES")
                {
                    Assert.IsTrue(ChatProtocolRequestParser.IsDiscoveryRequest("CHAT-ABC-REQUEST: LIST-WORKSPACES"));
                    Assert.AreEqual("```", target);
                    continue;
                }
                Assert.IsTrue(target == "WORKSPACE-ID: ABC-A" ||
                    target == "WORKSPACE-ID: <aus LIST-WORKSPACES übernehmen>" ||
                    target == "WORKSPACE-ID: <aus LIST-WORKSPACES oder PROJECT-OVERVIEW übernehmen>" ||
                    target == "BOOTSTRAP-ID: " + WorkspaceRequestRouting.GetBootstrapId("ABC-A"), example.Value);
            }
        }
    }

    [TestMethod]
    public void InitialBootstrapExampleUsesDiscoveryWithoutCircularOverviewReference()
    {
        foreach (var workspace in new WorkspaceProfile?[] { null, Profile("ABC-A", Path.GetTempPath()) })
        foreach (var level in Enum.GetValues<ChatCapabilityLevel>())
        {
            var text = ChatCapabilityManifestFormatter.Format(workspace, null, null, level)
                .Replace("\r\n", "\n", StringComparison.Ordinal);
            StringAssert.Contains(text, "CHAT-ABC-CAPABILITIES: 16");
            var start = text.IndexOf("### Bootstrap bei neuem oder noch nicht frisch verifiziertem Workspace", StringComparison.Ordinal);
            var end = text.IndexOf("### Operation Contracts", start, StringComparison.Ordinal);
            var bootstrap = text[start..end];
            StringAssert.Contains(bootstrap, "CHAT-ABC-REQUEST: PROJECT-OVERVIEW\nWORKSPACE-ID: <aus LIST-WORKSPACES übernehmen>");
            Assert.IsFalse(bootstrap.Contains("<aus LIST-WORKSPACES oder PROJECT-OVERVIEW übernehmen>", StringComparison.Ordinal));
            StringAssert.Contains(text, "CHAT-ABC-REQUEST: FULL\nWORKSPACE-ID: <aus LIST-WORKSPACES oder PROJECT-OVERVIEW übernehmen>");
        }
    }

    [TestMethod]
    public void LeaseIsProcessWideAndReleasedWithoutThreadAffinity()
    {
        var id = "ABC-" + Guid.NewGuid().ToString("N");
        var root = Path.Combine(Path.GetTempPath(), id);
        var lease = WorkspaceInstanceLease.TryAcquire(id, root);
        Assert.IsNotNull(lease);
        try
        {
            Assert.IsNull(WorkspaceInstanceLease.TryAcquire(id.ToLowerInvariant(), root));
            Assert.IsNull(WorkspaceInstanceLease.TryAcquire(id + "OTHER", root));
            Assert.AreEqual(1, ProbeNamedMutex(WorkspaceInstanceLease.GetName("Workspace", id)));
            Assert.AreEqual(0, ProbeNamedMutex(WorkspaceInstanceLease.GetName("Workspace", id + "OTHER")));
            Task.Run(lease.Dispose).GetAwaiter().GetResult();
            Assert.AreEqual(0, ProbeNamedMutex(WorkspaceInstanceLease.GetName("Workspace", id)));
            using var reacquired = WorkspaceInstanceLease.TryAcquire(id, root);
            Assert.IsNotNull(reacquired);
        }
        finally { lease.Dispose(); }
    }

    [TestMethod]
    public void OperatingSystemReleasesLeaseOnProcessExit()
    {
        var name = WorkspaceInstanceLease.GetName("Workspace", Guid.NewGuid().ToString("N"));
        using var child = StartPowerShell($"$created = $false; $lease = [Threading.Mutex]::new($false, '{name}', [ref]$created); [Console]::WriteLine('READY'); [Console]::ReadLine() | Out-Null; [Environment]::Exit(7)");
        try
        {
            Assert.IsTrue(child.StandardOutput.ReadLineAsync().Wait(TimeSpan.FromSeconds(15)), "Mutex-Probe muss bereit sein.");
            Assert.AreEqual(1, ProbeNamedMutex(name));
        }
        finally
        {
            child.StandardInput.WriteLine("EXIT");
            child.StandardInput.Close();
            Assert.IsTrue(child.WaitForExit(15000));
        }
        Assert.AreEqual(7, child.ExitCode);
        Assert.AreEqual(0, ProbeNamedMutex(name));
    }

    [TestMethod]
    public async Task CatalogMergesConcurrentAddsAndPreservesConcurrentEdits()
    {
        var root = NewTestRoot();
        try
        {
            var path = Path.Combine(root, "workspaces.v1.json");
            var a = new JsonWorkspaceStore(path);
            var b = new JsonWorkspaceStore(path);
            await Task.WhenAll(a.LoadAsync(), b.LoadAsync());
            var profileA = Profile("ABC-A", Path.Combine(root, "A"));
            var profileB = Profile("ABC-B", Path.Combine(root, "B"));
            await Task.WhenAll(a.SaveAsync(Catalog(profileA)), b.SaveAsync(Catalog(profileB)));
            Assert.HasCount(2, (await a.LoadAsync()).Workspaces);
            var initial = await b.LoadAsync();
            var edited = initial.Workspaces.Select(profile => profile.WorkspaceId == "ABC-A" ? profile with { DisplayName = "Renamed by B" } : profile).ToArray();
            await b.SaveAsync(new WorkspaceCatalog(1, "ABC-B", edited));
            // A's stale, unchanged A must not overwrite B's edit when A adds C.
            var c = Profile("ABC-C", Path.Combine(root, "C"));
            await a.SaveAsync(new WorkspaceCatalog(1, "ABC-C", initial.Workspaces.Append(c).ToArray()));
            var final = await a.LoadAsync();
            Assert.HasCount(3, final.Workspaces);
            Assert.AreEqual("Renamed by B", final.Workspaces.Single(profile => profile.WorkspaceId == "ABC-A").DisplayName);
            Assert.AreEqual(1, final.SchemaVersion);
            Assert.AreEqual("ABC-C", final.ActiveWorkspaceId);
            Assert.HasCount(0, Directory.GetFiles(root, "*.tmp"));
        }
        finally { Directory.Delete(root, true); }
    }

    [TestMethod]
    public async Task CatalogRejectsConflictingEditsWithoutLosingCommittedData()
    {
        var root = NewTestRoot();
        try
        {
            var path = Path.Combine(root, "workspaces.v1.json");
            var a = new JsonWorkspaceStore(path);
            var b = new JsonWorkspaceStore(path);
            var profile = Profile("ABC-A", Path.Combine(root, "A"));
            await a.SaveAsync(Catalog(profile));
            await b.LoadAsync();
            await a.SaveAsync(Catalog(profile with { DisplayName = "A edit" }));
            await Assert.ThrowsAsync<IOException>(() => b.SaveAsync(Catalog(profile with { DisplayName = "B edit" })));
            Assert.AreEqual("A edit", (await b.LoadAsync()).Workspaces.Single().DisplayName);
        }
        finally { Directory.Delete(root, true); }
    }

    [TestMethod]
    public async Task CatalogDeletionDoesNotLoseAnotherInstancesAddedWorkspace()
    {
        var root = NewTestRoot();
        try
        {
            var path = Path.Combine(root, "workspaces.v1.json");
            var a = new JsonWorkspaceStore(path);
            var b = new JsonWorkspaceStore(path);
            var profileA = Profile("ABC-A", Path.Combine(root, "A"));
            var profileB = Profile("ABC-B", Path.Combine(root, "B"));
            await a.SaveAsync(Catalog(profileA));
            await b.LoadAsync();
            await a.SaveAsync(new WorkspaceCatalog(1, "ABC-B", new[] { profileA, profileB }));
            await b.SaveAsync(WorkspaceCatalog.Empty);
            Assert.AreEqual("ABC-B", (await b.LoadAsync()).Workspaces.Single().WorkspaceId);
        }
        finally { Directory.Delete(root, true); }
    }

    [TestMethod]
    public void ExecScriptTargetHeadersMustBeCompleteAndUnique()
    {
        var root = NewTestRoot();
        try
        {
            var path = Path.Combine(root, "Routing.ps1");
            var headers = $"# ChatABC-WorkspaceId: ABC-A\n# ChatABC-WorkspaceRoot: {root}\n# ChatABC-Branch: test\n";
            var parser = new ExecScriptParser(root);
            var request = $"CHAT-ABC-EXEC-SCRIPT:\npowershell.exe -NoProfile -ExecutionPolicy Bypass -File \"{path}\"";
            File.WriteAllText(path, headers + "Write-Host 'ok'");
            Assert.IsTrue(parser.TryParse(request, out var parsed, out _));
            Assert.IsTrue(WorkspaceRequestRouting.OwnsScript(parsed!, Profile("ABC-A", root)));
            foreach (var duplicate in new[] { "# ChatABC-WorkspaceId: ABC-A", "# ChatABC-WorkspaceRoot: " + root, "# ChatABC-Branch: test" })
            {
                File.WriteAllText(path, headers + duplicate + "\nWrite-Host 'duplicate'");
                Assert.IsTrue(parser.TryParse(request, out parsed, out _));
                Assert.IsFalse(WorkspaceRequestRouting.OwnsScript(parsed!, Profile("ABC-A", root)));
            }
        }
        finally { Directory.Delete(root, true); }
    }

    private static WorkspaceProfile Profile(string id, string root) => new(id, id, root, null, null, DateTimeOffset.UnixEpoch);
    private static WorkspaceCatalog Catalog(WorkspaceProfile profile) => new(1, profile.WorkspaceId, new[] { profile });
    private static string NewTestRoot()
    {
        var root = Path.Combine(Path.GetTempPath(), "ChatABC-MultiInstance-Test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        return root;
    }

    private static Process StartPowerShell(string command)
    {
        var info = new ProcessStartInfo("powershell.exe") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = true };
        info.ArgumentList.Add("-NoProfile");
        info.ArgumentList.Add("-NonInteractive");
        info.ArgumentList.Add("-Command");
        info.ArgumentList.Add(command);
        return Process.Start(info)!;
    }

    private static int ProbeNamedMutex(string name)
    {
        using var child = StartPowerShell($"$created = $false; $lease = [Threading.Mutex]::new($false, '{name}', [ref]$created); $lease.Dispose(); if ($created) {{ exit 0 }} else {{ exit 1 }}");
        Assert.IsTrue(child.WaitForExit(15000), "Prozessübergreifende Mutex-Probe muss enden.");
        return child.ExitCode;
    }
}
