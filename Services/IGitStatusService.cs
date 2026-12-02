using ChatABC.Models;

namespace ChatABC.Services;

public interface IGitStatusService
{
    Task<string> GetStatusAsync(string workingDirectory, CancellationToken cancellationToken = default);

    Task<GitContextSummary?> GetContextSummaryAsync(
        string workingDirectory,
        CancellationToken cancellationToken = default);

    Task<GitChangeContextResult> BuildChangeContextAsync(
        string workingDirectory,
        CancellationToken cancellationToken = default);
}
