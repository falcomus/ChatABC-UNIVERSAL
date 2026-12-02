using ChatABC.Models;

namespace ChatABC.Services;

public interface ISolutionSyncStore
{
    Task<SolutionSyncSnapshot?> LoadAsync(string workspaceId, CancellationToken cancellationToken = default);

    Task SaveAsync(SolutionSyncSnapshot snapshot, CancellationToken cancellationToken = default);
}
