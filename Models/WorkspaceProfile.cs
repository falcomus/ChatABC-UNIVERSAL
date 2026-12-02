using System.Text.Json.Serialization;

namespace ChatABC.Models;

public sealed record WorkspaceProfile(
    string WorkspaceId,
    string DisplayName,
    string RootPath,
    string? PreferredSolutionPath,
    string? WorkspaceKey,
    DateTimeOffset LastUsedAt)
{
    [JsonIgnore]
    public bool IsAvailable => Directory.Exists(RootPath);

    [JsonIgnore]
    public string AvailabilityText => IsAvailable ? "Verfügbar" : "Nicht erreichbar";

    [JsonIgnore]
    public string SolutionDisplayName => string.IsNullOrWhiteSpace(PreferredSolutionPath)
        ? "Keine bevorzugte Solution"
        : Path.GetFileName(PreferredSolutionPath);
}
