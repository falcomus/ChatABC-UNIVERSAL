namespace ChatABC.Models;

public sealed record WorkspaceCatalog(
    int SchemaVersion,
    string? ActiveWorkspaceId,
    IReadOnlyList<WorkspaceProfile> Workspaces)
{
    public const int CurrentSchemaVersion = 1;

    public static WorkspaceCatalog Empty { get; } =
        new(CurrentSchemaVersion, null, Array.Empty<WorkspaceProfile>());
}
