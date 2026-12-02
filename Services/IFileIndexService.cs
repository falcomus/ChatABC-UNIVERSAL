using ChatABC.Models;

namespace ChatABC.Services;

public interface IFileIndexService
{
    Task<WorkspaceIndex> BuildAsync(string rootPath, CancellationToken cancellationToken = default);

    string? TryFindWorkspaceRoot(string startPath);
}
