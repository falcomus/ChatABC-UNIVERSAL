using System.Text.Json;
using ChatABC.Models;

namespace ChatABC.Services;

public sealed class JsonSolutionSyncStore : ISolutionSyncStore
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web) { WriteIndented = true };
    private readonly string _directory;

    public JsonSolutionSyncStore(string? directory = null)
    {
        _directory = Path.GetFullPath(directory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ChatABC", "sync-v1"));
    }

    public async Task<SolutionSyncSnapshot?> LoadAsync(string workspaceId, CancellationToken cancellationToken = default)
    {
        var path = GetPath(workspaceId);
        if (!File.Exists(path)) return null;
        try
        {
            var snapshot = JsonSerializer.Deserialize<SolutionSyncSnapshot>(await File.ReadAllTextAsync(path, cancellationToken), Options);
            if (snapshot is null || snapshot.SchemaVersion != SolutionSyncSnapshot.CurrentSchemaVersion ||
                !string.Equals(snapshot.WorkspaceId, workspaceId, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Synchronisations-Baseline ist ungültig oder gehört zu einem anderen Workspace.");
            return snapshot;
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException("Synchronisations-Baseline enthält kein gültiges JSON.", exception);
        }
    }

    public async Task SaveAsync(SolutionSyncSnapshot snapshot, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (snapshot.SchemaVersion != SolutionSyncSnapshot.CurrentSchemaVersion || string.IsNullOrWhiteSpace(snapshot.WorkspaceId))
            throw new InvalidDataException("Synchronisations-Baseline besitzt kein unterstütztes Schema oder keine Workspace-ID.");
        Directory.CreateDirectory(_directory);
        await File.WriteAllTextAsync(GetPath(snapshot.WorkspaceId), JsonSerializer.Serialize(snapshot, Options), cancellationToken);
    }

    private string GetPath(string workspaceId) => Path.Combine(_directory, $"{string.Concat(workspaceId.Where(char.IsLetterOrDigit))}.json");
}
