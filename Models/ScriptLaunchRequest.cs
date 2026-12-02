namespace ChatABC.Models;

public sealed record ScriptLaunchRequest(
    string ScriptPath,
    string ScriptName,
    string SourcePattern,
    string? ExpectedWorkspaceId = null,
    string? ExpectedWorkspaceRoot = null,
    string? ExpectedBranch = null);
