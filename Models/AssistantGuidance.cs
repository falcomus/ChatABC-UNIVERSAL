namespace ChatABC.Models;

public sealed record AssistantGuidance(
    string ProfileId,
    string ProfileVersion,
    string ProfileHash,
    string BuiltInMarkdown,
    string? ProjectMarkdown,
    string CombinedMarkdown,
    string? ProjectRulesPath)
{
    public bool HasProjectRules => !string.IsNullOrWhiteSpace(ProjectMarkdown);
}