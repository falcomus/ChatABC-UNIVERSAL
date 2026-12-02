namespace ChatABC.Models;

public enum ChatProtocolRequestKind
{
    CurrentFiles,
    ProjectOverview,
    SearchIndex,
    SymbolIndex,
    FindSymbol,
    FindReferences,
    GitChanges,
    ChangesSinceSync,
    Vs2AiContext,
    AdvancedCapabilities,
    ExpertCapabilities,
    OperationContract,
    PrepareOperation,
    GitPublish,
    FullVerification,
    ListWorkspaces
}

public enum ChatProtocolOutputMode { Auto, Markdown, Zip }

public sealed record ChatProtocolRequest(ChatProtocolRequestKind Kind, string? Query, string? WorkspaceId)
{
    public string? Operation { get; init; }
    public string? Directories { get; init; }
    public string? CommitMessage { get; init; }
    public string? RemoteName { get; init; }
    public string? TargetBranch { get; init; }
    public ChatProtocolOutputMode Output { get; init; } = ChatProtocolOutputMode.Auto;

    public string? ValidationError { get; init; }

    public bool IsValid => string.IsNullOrWhiteSpace(ValidationError);
}
