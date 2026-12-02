using System.Diagnostics;
using System.Text;
using System.Text.Json;
using ChatABC.Models;

namespace ChatABC.Services;

internal sealed record WorkspaceInstanceRegistration(
    string InstanceId, int ProcessId, long ProcessStartedAtUtcTicks,
    string? WorkspaceId, string? WorkspaceName, string? WorkspaceRoot, bool ReceivesRequests = true);

// Local runtime metadata only. The live kernel handle and process incarnation,
// not timestamps/heartbeats, prove that a registration is still alive.
internal sealed class WorkspaceDiscoveryRegistry : IDisposable
{
    private readonly string _directory;
    private readonly string _registrationPath;
    private readonly string _claimPath;
    private readonly Mutex _liveHandle;
    private readonly WorkspaceInstanceRegistration _identity;
    private WorkspaceInstanceRegistration _published;
    private bool _disposed;
    internal string InstanceId => _identity.InstanceId;

    internal WorkspaceDiscoveryRegistry(string? directory = null)
    {
        using var process = Process.GetCurrentProcess();
        _directory = Path.GetFullPath(directory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ChatABC", "runtime", "session-" + process.SessionId)).TrimEnd('\\', '/');
        var id = "INSTANCE-" + Guid.NewGuid().ToString("N");
        _identity = new(id, process.Id, process.StartTime.ToUniversalTime().Ticks, null, null, null);
        _published = _identity;
        _registrationPath = Path.Combine(_directory, id + ".json");
        _claimPath = Path.Combine(_directory, "discovery-claim.json");
        _liveHandle = new Mutex(false, LiveHandleName(id), out var created);
        if (!created) throw new InvalidOperationException("Discovery-Instanzkennung ist bereits belegt.");
        try
        {
            WithGate(() =>
            {
                Directory.CreateDirectory(_directory);
                // All previous handles gone => a new runtime generation. This
                // also safely resets clipboard sequences after logoff/reboot.
                if (ReadLiveInstances().Count == 0) WriteAtomic(_claimPath, new DiscoveryClaim(null));
                WriteAtomic(_registrationPath, _published);
                return true;
            });
        }
        catch { _liveHandle.Dispose(); throw; }
    }

    internal void Publish(WorkspaceProfile workspace, WorkspaceInstanceLease lease)
    {
        if (!lease.IsHeld || !string.Equals(lease.WorkspaceId, workspace.WorkspaceId, StringComparison.OrdinalIgnoreCase) ||
            !WorkspaceGuard.PathsEqual(lease.RootPath, workspace.RootPath))
            throw new InvalidOperationException("Discovery-Veröffentlichung benötigt die eigene aktive Workspace-Sperre.");
        WithGate(() =>
        {
            var next = _published with
            {
                WorkspaceId = workspace.WorkspaceId,
                WorkspaceName = workspace.DisplayName,
                WorkspaceRoot = lease.RootPath
            };
            WriteAtomic(_registrationPath, next);
            _published = next;
            return true;
        });
    }

    internal void SetListening(bool enabled) => WithGate(() =>
    {
        var next = _published with { ReceivesRequests = enabled };
        WriteAtomic(_registrationPath, next);
        _published = next;
        return true;
    });

    internal IReadOnlyList<WorkspaceInstanceRegistration> ListActive() =>
        WithGate(() => ActiveWorkspaces(ReadLiveInstances()));

    internal bool TryClaimDiscovery(uint clipboardSequence, out IReadOnlyList<WorkspaceInstanceRegistration> workspaces)
    {
        IReadOnlyList<WorkspaceInstanceRegistration> snapshot = Array.Empty<WorkspaceInstanceRegistration>();
        var claimed = WithGate(() =>
        {
            var instances = ReadLiveInstances();
            // Unbound but live instances can answer discovery too; they are not
            // themselves advertised as available workspaces.
            if (instances.FirstOrDefault(record => record.ReceivesRequests)?.InstanceId != InstanceId) return false;
            var claim = JsonSerializer.Deserialize<DiscoveryClaim>(File.ReadAllText(_claimPath))
                ?? throw new InvalidDataException("Discovery-Antwortstatus ist ungültig.");
            if (claim.Sequence is { } previous && unchecked((int)(clipboardSequence - previous)) <= 0) return false;
            snapshot = ActiveWorkspaces(instances);
            // Persist the claim under the same OS gate before any clipboard
            // write. A late listener cannot re-answer after leader exit.
            WriteAtomic(_claimPath, new DiscoveryClaim(clipboardSequence));
            return true;
        });
        workspaces = snapshot;
        return claimed;
    }

    private List<WorkspaceInstanceRegistration> ReadLiveInstances()
    {
        var registrations = new List<WorkspaceInstanceRegistration>();
        if (!Directory.Exists(_directory)) return registrations;
        foreach (var path in Directory.EnumerateFiles(_directory, "INSTANCE-*.json"))
        {
            try
            {
                var record = JsonSerializer.Deserialize<WorkspaceInstanceRegistration>(File.ReadAllText(path));
                if (record is null || Path.GetFileName(path) != record.InstanceId + ".json" ||
                    !Guid.TryParseExact(record.InstanceId["INSTANCE-".Length..], "N", out _) ||
                    !HandleExists(LiveHandleName(record.InstanceId))) continue;
                using var process = Process.GetProcessById(record.ProcessId);
                if (!process.HasExited && process.StartTime.ToUniversalTime().Ticks == record.ProcessStartedAtUtcTicks)
                    registrations.Add(record);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException or
                ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
            {
                // Stale/corrupt entries are ignored, never promoted on age alone.
            }
        }
        return registrations.OrderBy(record => record.InstanceId, StringComparer.Ordinal).ToList();
    }

    private static IReadOnlyList<WorkspaceInstanceRegistration> ActiveWorkspaces(IEnumerable<WorkspaceInstanceRegistration> instances) =>
        instances.Where(record => record.ReceivesRequests && !string.IsNullOrWhiteSpace(record.WorkspaceId) &&
            !string.IsNullOrWhiteSpace(record.WorkspaceName) && !string.IsNullOrWhiteSpace(record.WorkspaceRoot) &&
            HandleExists(WorkspaceInstanceLease.GetName("Workspace", record.WorkspaceId)) &&
            HandleExists(WorkspaceInstanceLease.GetName("WorkspaceRoot", record.WorkspaceRoot)))
            .ToArray();

    private static string LiveHandleName(string id) => WorkspaceInstanceLease.GetName("Instance", id);
    private static bool HandleExists(string name)
    {
        if (!Mutex.TryOpenExisting(name, out var mutex)) return false;
        mutex.Dispose();
        return true;
    }

    private T WithGate<T>(Func<T> action)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        using var gate = new Mutex(false, WorkspaceInstanceLease.GetName("Discovery", _directory));
        var acquired = false;
        try
        {
            try { acquired = gate.WaitOne(TimeSpan.FromSeconds(10)); }
            catch (AbandonedMutexException) { acquired = true; }
            if (!acquired) throw new IOException("Discovery-Registrierung ist belegt. Bitte erneut versuchen.");
            return action();
        }
        finally { if (acquired) gate.ReleaseMutex(); }
    }

    private static void WriteAtomic<T>(string path, T value)
    {
        var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, JsonSerializer.Serialize(value), new UTF8Encoding(false));
            File.Move(temporary, path, true);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }

    internal static string Format(IReadOnlyList<WorkspaceInstanceRegistration> workspaces)
    {
        var builder = new StringBuilder();
        builder.AppendLine("CHAT-ABC-RESULT: WORKSPACES");
        builder.AppendLine("STATUS: OK");
        builder.AppendLine($"COUNT: {workspaces.Count}");
        foreach (var workspace in workspaces)
        {
            builder.AppendLine();
            builder.AppendLine("WORKSPACE:");
            builder.AppendLine($"INSTANCE-ID: {workspace.InstanceId}");
            builder.AppendLine($"WORKSPACE-ID: {workspace.WorkspaceId}");
            builder.AppendLine($"WORKSPACE-NAME: {WorkspaceTargetFormatter.SingleLine(workspace.WorkspaceName!)}");
            builder.AppendLine($"WORKSPACE-ROOT: {WorkspaceTargetFormatter.SingleLine(workspace.WorkspaceRoot!)}");
            builder.AppendLine($"PROCESS-ID: {workspace.ProcessId}");
        }
        return builder.ToString().TrimEnd();
    }

    internal static string FormatMarkdown(IReadOnlyList<WorkspaceInstanceRegistration> workspaces)
    {
        var content = Format(workspaces);
        var fence = "```";
        while (content.Contains(fence, StringComparison.Ordinal)) fence += "`";
        return "# Chat ABC · verfügbare Workspaces" + Environment.NewLine + Environment.NewLine +
               fence + "text" + Environment.NewLine + content + Environment.NewLine + fence + Environment.NewLine;
    }

    public void Dispose()
    {
        if (_disposed) return;
        try { WithGate(() => { File.Delete(_registrationPath); return true; }); }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        { Trace.TraceWarning("Discovery-Abmeldung: " + exception.Message); }
        finally { _disposed = true; _liveHandle.Dispose(); }
    }

    private sealed record DiscoveryClaim(uint? Sequence);
}
