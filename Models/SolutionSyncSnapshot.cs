namespace ChatABC.Models;

public sealed record SyncFileFingerprint(string RelativePath, string Sha256);

public sealed record SolutionSyncSnapshot(
    int SchemaVersion,
    string SnapshotId,
    string WorkspaceId,
    string? Branch,
    string? Commit,
    DateTimeOffset CreatedAt,
    IReadOnlyList<SyncFileFingerprint> Files)
{
    public const int CurrentSchemaVersion = 1;
}

public sealed record SolutionSyncDelta(
    SolutionSyncSnapshot Baseline,
    IReadOnlyList<WorkspaceFile> AddedOrChangedFiles,
    IReadOnlyList<string> DeletedFiles);
