using ChatABC.Models;

namespace ChatABC.Services;

public sealed record ContextDirectorySkippedEntry(string Path, string Reason);

public sealed record ContextDirectoryExportMetadata(
    IReadOnlyList<string> RequestedDirectories,
    IReadOnlyList<string> ResolvedFiles,
    IReadOnlyList<ContextDirectorySkippedEntry> SkippedEntries,
    int FileCount,
    long TotalBytes);

public interface IContextExportService
{
    Task<string> BuildAsync(
        WorkspaceProfile workspace,
        string originalRequest,
        IReadOnlyList<WorkspaceFile> files,
        CancellationToken cancellationToken = default);

    Task<string> CreateMarkdownPackageAsync(
        WorkspaceProfile workspace,
        string originalRequest,
        IReadOnlyList<WorkspaceFile> files,
        CancellationToken cancellationToken = default);

    Task<string> CreateZipPackageAsync(
        WorkspaceProfile workspace,
        string originalRequest,
        IReadOnlyList<WorkspaceFile> files,
        string decisionReason,
        CancellationToken cancellationToken = default);

    Task<string> CreateZipPackageAsync(
        WorkspaceProfile workspace,
        string originalRequest,
        IReadOnlyList<WorkspaceFile> files,
        string decisionReason,
        ContextDirectoryExportMetadata directoryMetadata,
        CancellationToken cancellationToken = default);

    Task<string?> ExportFullSolutionSnapshotAsync(
        WorkspaceProfile workspace,
        WorkspaceIndex index,
        GitContextSummary? git,
        AssistantGuidance? guidance,
        CancellationToken cancellationToken = default);

    Task<string?> ExportAsync(
        WorkspaceProfile workspace,
        string originalRequest,
        IReadOnlyList<WorkspaceFile> files,
        CancellationToken cancellationToken = default);
}
