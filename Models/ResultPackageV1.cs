namespace ChatABC.Models;

public sealed record ResultPackageV1(
    string Schema,
    string CorrelationId,
    string ProjectId,
    string BacklogItemId,
    string DevelopmentSessionId,
    string WorkspaceKey,
    string Branch,
    string BaseCommit,
    int ChangedFileCount,
    string BuildResult,
    int TestsPassed,
    int TestsFailed,
    string SuggestedTransition,
    string Summary)
{
    public const string SchemaName = "Hierax.Projects.ResultPackage/v1";
}
