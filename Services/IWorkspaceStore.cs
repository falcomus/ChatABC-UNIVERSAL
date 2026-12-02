using ChatABC.Models;

namespace ChatABC.Services;

public interface IWorkspaceStore
{
    string StoragePath { get; }

    Task<WorkspaceCatalog> LoadAsync(CancellationToken cancellationToken = default);

    Task SaveAsync(WorkspaceCatalog catalog, CancellationToken cancellationToken = default);
}
