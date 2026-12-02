using System.Security.Cryptography;
using ChatABC.Models;

namespace ChatABC.Services;

public sealed class SolutionSyncService
{
    private readonly ISolutionSyncStore _store;

    public SolutionSyncService(ISolutionSyncStore store) => _store = store;

    public async Task<SolutionSyncSnapshot> CreateBaselineAsync(WorkspaceProfile workspace, WorkspaceIndex index, GitContextSummary? git, CancellationToken cancellationToken = default)
    {
        var fingerprints = await GetFingerprintsAsync(index.Files, cancellationToken);
        var snapshot = new SolutionSyncSnapshot(
            SolutionSyncSnapshot.CurrentSchemaVersion,
            $"{workspace.WorkspaceKey ?? workspace.WorkspaceId}-{DateTimeOffset.UtcNow:yyyyMMddHHmmss}",
            workspace.WorkspaceId, git?.Branch, git?.Commit, DateTimeOffset.UtcNow, fingerprints);
        await _store.SaveAsync(snapshot, cancellationToken);
        return snapshot;
    }

    public async Task<SolutionSyncDelta?> GetDeltaAsync(WorkspaceProfile workspace, WorkspaceIndex index, CancellationToken cancellationToken = default)
    {
        var baseline = await _store.LoadAsync(workspace.WorkspaceId, cancellationToken);
        if (baseline is null) return null;
        var current = await GetFingerprintsAsync(index.Files, cancellationToken);
        var baselineByPath = baseline.Files.ToDictionary(file => file.RelativePath, StringComparer.OrdinalIgnoreCase);
        var changed = current.Where(file => !baselineByPath.TryGetValue(file.RelativePath, out var before) || !string.Equals(before.Sha256, file.Sha256, StringComparison.OrdinalIgnoreCase))
            .Select(file => index.FilesByRelativePath[file.RelativePath]).ToList();
        var currentPaths = current.Select(file => file.RelativePath).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var deleted = baseline.Files.Where(file => !currentPaths.Contains(file.RelativePath)).Select(file => file.RelativePath).ToList();
        return new SolutionSyncDelta(baseline, changed, deleted);
    }

    private static async Task<IReadOnlyList<SyncFileFingerprint>> GetFingerprintsAsync(IEnumerable<WorkspaceFile> files, CancellationToken cancellationToken)
    {
        var result = new List<SyncFileFingerprint>();
        foreach (var file in files)
        {
            await using var stream = File.OpenRead(file.AbsolutePath);
            var hash = await SHA256.HashDataAsync(stream, cancellationToken);
            result.Add(new SyncFileFingerprint(file.RelativePath, Convert.ToHexString(hash).ToLowerInvariant()));
        }
        return result;
    }
}
