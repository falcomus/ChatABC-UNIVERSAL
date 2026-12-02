using System.Diagnostics;
using System.Text.Json;
using ChatABC.Models;
using ChatABC.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ChatABC.Tests;

[TestClass]
public sealed class WorkspaceDiscoveryTests
{
    [TestMethod]
    public void RegistryTracksActiveLocksSwitchAndExit()
    {
        using var fixture = new Fixture();
        using var a = new WorkspaceDiscoveryRegistry(fixture.Root);
        using var b = new WorkspaceDiscoveryRegistry(fixture.Root);
        var profileA = fixture.Profile("A");
        var profileB = fixture.Profile("B");
        var profileC = fixture.Profile("C");
        using var leaseA = WorkspaceInstanceLease.TryAcquire(profileA.WorkspaceId, profileA.RootPath)!;
        using var leaseB = WorkspaceInstanceLease.TryAcquire(profileB.WorkspaceId, profileB.RootPath)!;
        using var leaseC = WorkspaceInstanceLease.TryAcquire(profileC.WorkspaceId, profileC.RootPath)!;
        a.Publish(profileA, leaseA);
        b.Publish(profileB, leaseB);
        Assert.HasCount(2, a.ListActive());
        Assert.Throws<InvalidOperationException>(() => a.Publish(profileC, leaseA));
        Assert.AreEqual(profileA.WorkspaceId, a.ListActive().Single(record => record.InstanceId == a.InstanceId).WorkspaceId);
        a.Publish(profileC, leaseC);
        leaseA.Dispose();
        Assert.AreEqual(profileC.WorkspaceId, a.ListActive().Single(record => record.InstanceId == a.InstanceId).WorkspaceId);
        b.Dispose();
        Assert.HasCount(1, a.ListActive());
        leaseC.Dispose();
        Assert.HasCount(0, a.ListActive());
    }

    [TestMethod]
    public void StaleAndCorruptRecordsCannotImpersonateLiveInstances()
    {
        using var fixture = new Fixture();
        using var a = new WorkspaceDiscoveryRegistry(fixture.Root);
        var profile = fixture.Profile("A");
        using var lease = WorkspaceInstanceLease.TryAcquire(profile.WorkspaceId, profile.RootPath)!;
        a.Publish(profile, lease);
        var path = Path.Combine(fixture.Root, a.InstanceId + ".json");
        var record = JsonSerializer.Deserialize<WorkspaceInstanceRegistration>(File.ReadAllText(path))!;
        File.WriteAllText(path, JsonSerializer.Serialize(record with { ProcessStartedAtUtcTicks = record.ProcessStartedAtUtcTicks + 1 }));
        Assert.HasCount(0, a.ListActive()); // PID alone must not be sufficient.
        a.Publish(profile, lease);
        var staleId = "INSTANCE-" + Guid.NewGuid().ToString("N");
        File.WriteAllText(Path.Combine(fixture.Root, staleId + ".json"), JsonSerializer.Serialize(record with { InstanceId = staleId }));
        File.WriteAllText(Path.Combine(fixture.Root, "INSTANCE-corrupt.json"), "{broken");
        Assert.HasCount(1, a.ListActive()); // Live instance handle is mandatory too.
    }

    [TestMethod]
    public async Task ThreeListenersClaimExactlyOneAnswerAndNeverReclaimAnOldSequence()
    {
        using var fixture = new Fixture();
        using var a = new WorkspaceDiscoveryRegistry(fixture.Root);
        using var b = new WorkspaceDiscoveryRegistry(fixture.Root);
        using var c = new WorkspaceDiscoveryRegistry(fixture.Root);
        var listeners = new[] { a, b, c };
        var claims = await Task.WhenAll(listeners.Select(listener => Task.Run(() => listener.TryClaimDiscovery(100, out _))));
        Assert.AreEqual(1, claims.Count(claimed => claimed));
        var leader = listeners.OrderBy(listener => listener.InstanceId, StringComparer.Ordinal).First();
        leader.Dispose();
        var remaining = listeners.Where(listener => !ReferenceEquals(listener, leader)).ToArray();
        Assert.AreEqual(0, remaining.Count(listener => listener.TryClaimDiscovery(100, out _)));
        Assert.AreEqual(1, remaining.Count(listener => listener.TryClaimDiscovery(101, out _)));
        Assert.AreEqual(0, remaining.Count(listener => listener.TryClaimDiscovery(99, out _)));
        foreach (var listener in remaining) listener.Dispose();
        using var restarted = new WorkspaceDiscoveryRegistry(fixture.Root);
        Assert.IsTrue(restarted.TryClaimDiscovery(1, out var empty));
        Assert.HasCount(0, empty); // New runtime generation resets OS sequence state.
    }

    [TestMethod]
    public void DisabledListenerCannotBlockDiscoveryOrAdvertiseAnUnavailableTarget()
    {
        using var fixture = new Fixture();
        using var a = new WorkspaceDiscoveryRegistry(fixture.Root);
        using var b = new WorkspaceDiscoveryRegistry(fixture.Root);
        var profile = fixture.Profile("A");
        using var lease = WorkspaceInstanceLease.TryAcquire(profile.WorkspaceId, profile.RootPath)!;
        a.Publish(profile, lease);
        a.SetListening(false);
        Assert.HasCount(0, b.ListActive());
        Assert.IsFalse(a.TryClaimDiscovery(100, out _));
        Assert.IsTrue(b.TryClaimDiscovery(100, out _));
        a.SetListening(true);
        Assert.HasCount(1, b.ListActive());
    }

    [TestMethod]
    public void DiscoverySyntaxAndOutputAreMachineReadableWithoutAWorkspaceSelection()
    {
        var parser = new ChatProtocolRequestParser();
        Assert.IsTrue(ChatProtocolRequestParser.IsDiscoveryRequest("CHAT-ABC-REQUEST: LIST-WORKSPACES"));
        Assert.IsTrue(parser.TryParse("CHAT-ABC-REQUEST: LIST-WORKSPACES", out var parsed));
        Assert.AreEqual(ChatProtocolRequestKind.ListWorkspaces, parsed!.Kind);
        Assert.IsTrue(parsed.IsValid);
        Assert.IsFalse(ChatProtocolRequestParser.IsDiscoveryRequest("CHAT-ABC-REQUEST: LIST-WORKSPACES\nWORKSPACE-ID: ABC-A"));
        Assert.IsTrue(parser.TryParse("CHAT-ABC-REQUEST: LIST-WORKSPACES\nWORKSPACE-ID: ABC-A", out parsed));
        Assert.IsFalse(parsed!.IsValid);
        var text = WorkspaceDiscoveryRegistry.Format(new[] { new WorkspaceInstanceRegistration("INSTANCE-test", 42, 1, "ABC-A", "Display\nName", @"C:\A") });
        StringAssert.StartsWith(text, "CHAT-ABC-RESULT: WORKSPACES");
        StringAssert.Contains(text, "STATUS: OK");
        StringAssert.Contains(text, "COUNT: 1");
        StringAssert.Contains(text, "INSTANCE-ID: INSTANCE-test");
        StringAssert.Contains(text, "WORKSPACE-ID: ABC-A");
        StringAssert.Contains(text, "WORKSPACE-NAME: Display Name");
        StringAssert.Contains(text, "WORKSPACE-ROOT: C:\\A");
        StringAssert.Contains(text, "PROCESS-ID: 42");
    }

    [TestMethod]
    public void MarkdownHandoffPreservesAllDiscoveryDataIncludingEmptyLists()
    {
        var records = new[]
        {
            new WorkspaceInstanceRegistration("INSTANCE-a", 42, 1, "ABC-A", "A ```", @"C:\A"),
            new WorkspaceInstanceRegistration("INSTANCE-b", 43, 1, "ABC-B", "B", @"C:\B")
        };
        var markdown = WorkspaceDiscoveryRegistry.FormatMarkdown(records);
        StringAssert.StartsWith(markdown, "# Chat ABC · verfügbare Workspaces");
        StringAssert.Contains(markdown, WorkspaceDiscoveryRegistry.Format(records));
        StringAssert.Contains(markdown, "````text");
        StringAssert.Contains(markdown, "COUNT: 2");
        Assert.AreEqual(2, markdown.Split("WORKSPACE:" + Environment.NewLine, StringSplitOptions.None).Length - 1);
        StringAssert.Contains(WorkspaceDiscoveryRegistry.FormatMarkdown(Array.Empty<WorkspaceInstanceRegistration>()), "COUNT: 0");
    }

    [TestMethod]
    public void TrainingSeparatesDiscoveryFromOverviewAndAllowsGuardedWrites()
    {
        var workspace = new WorkspaceProfile("ABC-runtime", "Runtime", Path.GetTempPath(), null, null, DateTimeOffset.UnixEpoch);
        var text = ChatCapabilityManifestFormatter.Format(workspace, null);
        StringAssert.Contains(text, "CHAT-ABC-CAPABILITIES: 16");
        StringAssert.Contains(text, "CHAT-ABC-REQUEST: LIST-WORKSPACES");
        StringAssert.Contains(text, "read-only Discovery-Request");
        StringAssert.Contains(text, "ChatABC-Workspaces.md");
        StringAssert.Contains(text, "kompakten MD-/Datei-Handoff");
        StringAssert.Contains(text, "nicht der vollständige Discovery-Rohtext");
        StringAssert.Contains(text, "mutierender Operationen");
        StringAssert.Contains(text, "Backup-/Rollback- und Verification-Prüfungen");
        StringAssert.Contains(text, "keine Routingadresse");
        StringAssert.Contains(text, "kein globaler Primary Workspace");
        Assert.IsFalse(text[text.IndexOf("## CORE", StringComparison.Ordinal)..].Contains("ABC-runtime", StringComparison.Ordinal));
        StringAssert.Contains(WorkspaceTargetFormatter.FormatMarkdown(workspace, null), "WORKSPACE-ID: ABC-runtime");
        StringAssert.Contains(WorkspaceTargetFormatter.FormatMarkdown(workspace, null), "WORKSPACE-NAME: Runtime");
    }

    [TestMethod]
    public void RealProcessExitInvalidatesItsRegistrationEvenIfTheFileRemains()
    {
        using var fixture = new Fixture();
        using var reader = new WorkspaceDiscoveryRegistry(fixture.Root);
        var profile = fixture.Profile("Child");
        var instanceId = "INSTANCE-" + Guid.NewGuid().ToString("N");
        var path = Path.Combine(fixture.Root, instanceId + ".json");
        var command = $"$i = [Threading.Mutex]::new($false, '{WorkspaceInstanceLease.GetName("Instance", instanceId)}'); " +
            $"$w = [Threading.Mutex]::new($false, '{WorkspaceInstanceLease.GetName("Workspace", profile.WorkspaceId)}'); " +
            $"$r = [Threading.Mutex]::new($false, '{WorkspaceInstanceLease.GetName("WorkspaceRoot", profile.RootPath)}'); " +
            "$p = [Diagnostics.Process]::GetCurrentProcess(); " +
            $"$record = @{{InstanceId='{instanceId}'; ProcessId=$p.Id; ProcessStartedAtUtcTicks=$p.StartTime.ToUniversalTime().Ticks; WorkspaceId='{profile.WorkspaceId}'; WorkspaceName='Child'; WorkspaceRoot='{profile.RootPath.Replace("'", "''")}'; ReceivesRequests=$true}}; " +
            $"[IO.File]::WriteAllText('{path.Replace("'", "''")}', ($record | ConvertTo-Json -Compress)); " +
            "[Console]::WriteLine('READY'); [Console]::ReadLine() | Out-Null; [Environment]::Exit(7)";
        var info = new ProcessStartInfo("powershell.exe") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true };
        info.ArgumentList.Add("-NoProfile");
        info.ArgumentList.Add("-NonInteractive");
        info.ArgumentList.Add("-Command");
        info.ArgumentList.Add(command);
        using var child = Process.Start(info)!;
        try
        {
            var ready = child.StandardOutput.ReadLineAsync();
            Assert.IsTrue(ready.Wait(TimeSpan.FromSeconds(15)));
            Assert.AreEqual("READY", ready.Result);
            Assert.AreEqual(profile.WorkspaceId, reader.ListActive().Single().WorkspaceId);
        }
        finally
        {
            child.StandardInput.WriteLine("EXIT");
            child.StandardInput.Close();
            Assert.IsTrue(child.WaitForExit(15000));
        }
        Assert.AreEqual(7, child.ExitCode);
        Assert.IsTrue(File.Exists(path));
        Assert.HasCount(0, reader.ListActive());
    }

    private sealed class Fixture : IDisposable
    {
        internal string Root { get; } = Path.Combine(Path.GetTempPath(), "ChatABC-Discovery-Test-" + Guid.NewGuid().ToString("N"));
        internal Fixture() => Directory.CreateDirectory(Root);
        internal WorkspaceProfile Profile(string name) => new("ABC-" + Guid.NewGuid().ToString("N"), name, Path.Combine(Root, name), null, null, DateTimeOffset.UnixEpoch);
        public void Dispose() => Directory.Delete(Root, true);
    }
}
