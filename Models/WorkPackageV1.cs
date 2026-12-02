namespace ChatABC.Models;

public sealed record WorkPackageV1(
    string Schema,
    string CorrelationId,
    string ProjectId,
    string BacklogItemId,
    string WorkspaceKey,
    string Title,
    string Requirement,
    IReadOnlyList<string>? Decisions = null,
    string? DefinitionOfDone = null,
    IReadOnlyList<string>? OpenQuestions = null,
    IReadOnlyList<string>? DocumentReferences = null)
{
    public const string SchemaName = "Hierax.Projects.WorkPackage/v1";
}
