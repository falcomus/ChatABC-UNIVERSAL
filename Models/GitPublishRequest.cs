namespace ChatABC.Models;

/// <summary>Strict, declarative input for the only Git-mutating workflow.</summary>
public sealed record GitPublishRequest(
    string WorkspaceId,
    IReadOnlyList<string> Files,
    string CommitMessage,
    string RemoteName,
    string TargetBranch);

public enum GitPublishStatus
{
    PreviewReady,
    Blocked,
    Cancelled,
    Committed,
    Pushed,
    CommittedNotPushed,
    Failed
}

public sealed record GitPublishPreview(
    bool IsAllowed,
    string WorkspaceId,
    string RepositoryRoot,
    string Branch,
    string Head,
    string RemoteName,
    string RemoteUrl,
    string TargetBranch,
    IReadOnlyList<string> Files,
    IReadOnlyList<string> Warnings,
    string Fingerprint,
    string Message);

public sealed record GitPublishResult(
    GitPublishStatus Status,
    string Message,
    string? CommitId,
    GitPublishPreview? Preview,
    IReadOnlyList<string> GitOutput)
{
    public string ToMarkdown() => string.Join(Environment.NewLine, new[]
    {
        "CHAT-ABC-RESULT: GIT_PUBLISH",
        $"STATUS: {Status.ToString().ToUpperInvariant()}",
        $"MESSAGE: {Message}",
        $"WORKSPACE-ID: {Preview?.WorkspaceId ?? "NOT AVAILABLE"}",
        $"REPOSITORY-ROOT: {Preview?.RepositoryRoot ?? "NOT AVAILABLE"}",
        $"BRANCH: {Preview?.Branch ?? "NOT AVAILABLE"}",
        $"COMMIT-ID: {CommitId ?? "NOT AVAILABLE"}",
        $"REMOTE: {Preview?.RemoteName ?? "NOT AVAILABLE"}",
        $"REMOTE-URL: {Preview?.RemoteUrl ?? "NOT AVAILABLE"}",
        $"TARGET-BRANCH: {Preview?.TargetBranch ?? "NOT AVAILABLE"}",
        "FILES:",
        Preview is null ? "NOT AVAILABLE" : string.Join(Environment.NewLine, Preview.Files.Select(file => "- " + file)),
        "WARNINGS:",
        Preview is null || Preview.Warnings.Count == 0 ? "- none" : string.Join(Environment.NewLine, Preview.Warnings.Select(warning => "- " + warning)),
        "GIT-OUTPUT:",
        GitOutput.Count == 0 ? "NOT AVAILABLE" : string.Join(Environment.NewLine, GitOutput.Select(Sanitize))
    });

    private static string Sanitize(string value)
    {
        var scheme = value.IndexOf("://", StringComparison.Ordinal);
        var at = scheme >= 0 ? value.IndexOf('@', scheme + 3) : -1;
        return at >= 0 ? value[..(scheme + 3)] + "[REDACTED]@" + value[(at + 1)..] : value;
    }
}
