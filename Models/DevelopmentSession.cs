namespace ChatABC.Models;

public sealed record DevelopmentSession(
    int SchemaVersion,
    string DevelopmentSessionId,
    string CorrelationId,
    string WorkspaceId,
    string WorkspaceKey,
    string ProjectId,
    string BacklogItemId,
    string? Branch,
    string? BaseCommit,
    string BuildResult,
    string TestResult,
    int TestsPassed,
    int TestsFailed,
    DateTimeOffset UpdatedAt)
{
    public const int CurrentSchemaVersion = 1;
}
