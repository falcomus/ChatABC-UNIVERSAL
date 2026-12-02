using System.Text.Json;
using ChatABC.Models;

namespace ChatABC.Services;

public sealed class JsonDevelopmentSessionStore : IDevelopmentSessionStore
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web) { WriteIndented = true };
    private readonly string _directory;

    public JsonDevelopmentSessionStore(string? directory = null) => _directory = Path.GetFullPath(directory ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ChatABC", "sessions-v1"));

    public async Task<DevelopmentSession?> LoadLatestAsync(string workspaceId, string correlationId, CancellationToken cancellationToken = default)
    {
        if (!Directory.Exists(_directory)) return null;
        var sessions = new List<DevelopmentSession>();
        foreach (var path in Directory.EnumerateFiles(_directory, "*.json", SearchOption.TopDirectoryOnly))
        {
            try
            {
                var session = JsonSerializer.Deserialize<DevelopmentSession>(await File.ReadAllTextAsync(path, cancellationToken), Options);
                if (session is not null && session.SchemaVersion == DevelopmentSession.CurrentSchemaVersion &&
                    string.Equals(session.WorkspaceId, workspaceId, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(session.CorrelationId, correlationId, StringComparison.OrdinalIgnoreCase)) sessions.Add(session);
            }
            catch (JsonException) { }
        }
        return sessions.OrderByDescending(session => session.UpdatedAt).FirstOrDefault();
    }

    public async Task SaveAsync(DevelopmentSession session, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (session.SchemaVersion != DevelopmentSession.CurrentSchemaVersion || string.IsNullOrWhiteSpace(session.DevelopmentSessionId))
            throw new InvalidDataException("Development Session besitzt kein unterstütztes Schema oder keine Session-ID.");
        Directory.CreateDirectory(_directory);
        var fileName = string.Concat(session.DevelopmentSessionId.Where(char.IsLetterOrDigit));
        await File.WriteAllTextAsync(Path.Combine(_directory, $"{fileName}.json"), JsonSerializer.Serialize(session, Options), cancellationToken);
    }
}
