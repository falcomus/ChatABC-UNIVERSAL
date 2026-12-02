using ChatABC.Models;

namespace ChatABC.Services;

public interface IDevelopmentSessionStore
{
    Task<DevelopmentSession?> LoadLatestAsync(string workspaceId, string correlationId, CancellationToken cancellationToken = default);

    Task SaveAsync(DevelopmentSession session, CancellationToken cancellationToken = default);
}
