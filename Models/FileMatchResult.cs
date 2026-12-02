namespace ChatABC.Models;

public sealed record FileMatchResult(
    string RequestedPath,
    FileMatchStatus Status,
    WorkspaceFile? File,
    IReadOnlyList<WorkspaceFile> Candidates);
