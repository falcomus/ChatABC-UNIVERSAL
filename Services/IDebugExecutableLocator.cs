namespace ChatABC.Services;

public interface IDebugExecutableLocator
{
    string? FindUnique(string workspacePath);

    string? FindUniqueForTargets(string workspacePath, IReadOnlyCollection<string> targetPaths) =>
        FindUnique(workspacePath);

    string DescribeCandidates(string workspacePath, IReadOnlyCollection<string> targetPaths) =>
        "Keine Locator-Diagnose verfügbar.";
}
