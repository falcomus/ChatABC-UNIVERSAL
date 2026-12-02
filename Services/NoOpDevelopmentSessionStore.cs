using ChatABC.Models;

namespace ChatABC.Services;

public sealed class NoOpDevelopmentSessionStore : IDevelopmentSessionStore
{
    public Task<DevelopmentSession?> LoadLatestAsync(string workspaceId, string correlationId, CancellationToken cancellationToken = default) => Task.FromResult<DevelopmentSession?>(null);

    public Task SaveAsync(DevelopmentSession session, CancellationToken cancellationToken = default) => Task.CompletedTask;
}
