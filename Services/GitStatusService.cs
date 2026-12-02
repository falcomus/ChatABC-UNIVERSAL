using System.Diagnostics;
using System.Text;
using ChatABC.Models;

namespace ChatABC.Services;

public sealed class GitStatusService : IGitStatusService
{
    private static readonly TimeSpan CommandTimeout = TimeSpan.FromSeconds(5);

    public async Task<string> GetStatusAsync(string workingDirectory, CancellationToken cancellationToken = default)
    {
        if (!Directory.Exists(workingDirectory)) return "Workspace-Verzeichnis ist nicht verfügbar.";

        var status = await RunReadOnlyAsync("status --short --branch --untracked-files=all", workingDirectory, cancellationToken);
        var diffStat = await RunReadOnlyAsync("diff --stat", workingDirectory, cancellationToken);

        var builder = new StringBuilder();
        builder.AppendLine("git status --short --branch --untracked-files=all");
        builder.AppendLine(status);
        builder.AppendLine();
        builder.AppendLine("git diff --stat");
        builder.AppendLine(diffStat);
        return builder.ToString().Trim();
    }

    public async Task<GitContextSummary?> GetContextSummaryAsync(
        string workingDirectory,
        CancellationToken cancellationToken = default)
    {
        if (!Directory.Exists(workingDirectory))
        {
            return null;
        }

        var repositoryCheck = await RunReadOnlyAsync(
            "rev-parse --is-inside-work-tree",
            workingDirectory,
            cancellationToken);

        if (!string.Equals(repositoryCheck, "true", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var branch = await RunReadOnlyAsync("branch --show-current", workingDirectory, cancellationToken);
        var commit = await RunReadOnlyAsync("rev-parse HEAD", workingDirectory, cancellationToken);
        var shortStatus = await RunReadOnlyAsync("status --short --branch --untracked-files=all", workingDirectory, cancellationToken);
        var statusLines = shortStatus.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        var isClean = statusLines.Length <= 1 &&
                      statusLines.All(line => line.StartsWith("##", StringComparison.Ordinal));

        return new GitContextSummary(
            string.IsNullOrWhiteSpace(branch) || branch == "Keine Änderungen." ? "(detached HEAD)" : branch,
            commit,
            isClean,
            shortStatus);
    }

    public async Task<GitChangeContextResult> BuildChangeContextAsync(
        string workingDirectory,
        CancellationToken cancellationToken = default)
    {
        if (!Directory.Exists(workingDirectory))
        {
            return new GitChangeContextResult(false, true, string.Empty, "Workspace-Verzeichnis ist nicht verfügbar.");
        }

        var repositoryCheck = await RunReadOnlyAsync(
            "rev-parse --is-inside-work-tree",
            workingDirectory,
            cancellationToken);
        if (!string.Equals(repositoryCheck, "true", StringComparison.OrdinalIgnoreCase))
        {
            return new GitChangeContextResult(false, true, string.Empty, "Der Workspace ist kein Git-Repository.");
        }

        var branch = await RunReadOnlyAsync("branch --show-current", workingDirectory, cancellationToken);
        var commit = await RunReadOnlyAsync("rev-parse HEAD", workingDirectory, cancellationToken);
        var status = await RunReadOnlyAsync("status --short --branch --untracked-files=all", workingDirectory, cancellationToken);
        var diffStat = await RunReadOnlyAsync("diff --stat", workingDirectory, cancellationToken);
        var diff = await RunReadOnlyAsync("diff", workingDirectory, cancellationToken);
        var stagedDiff = await RunReadOnlyAsync("diff --cached", workingDirectory, cancellationToken);
        var unstagedNames = await RunReadOnlyAsync("diff --name-only", workingDirectory, cancellationToken);
        var stagedNames = await RunReadOnlyAsync("diff --cached --name-only", workingDirectory, cancellationToken);
        var affectedFiles = ParseFileNames(unstagedNames)
            .Concat(ParseFileNames(stagedNames))
            .Concat(ParseStatusFileNames(status))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var sensitiveFile = affectedFiles.FirstOrDefault(SensitiveFilePolicy.IsBlocked);
        if (sensitiveFile is not null)
        {
            return new GitChangeContextResult(
                true,
                false,
                string.Empty,
                $"Git-Kontext blockiert: '{sensitiveFile}' ist als sensible Datei eingestuft.");
        }

        var markdown = GitChangeContextFormatter.Format(
            branch == "Keine Änderungen." ? "(detached HEAD)" : branch,
            commit,
            status,
            diffStat,
            diff,
            stagedDiff,
            affectedFiles);

        return new GitChangeContextResult(true, true, markdown, "Git-Änderungen sind für den Chat aufbereitet.");
    }

    private static IEnumerable<string> ParseFileNames(string output)
    {
        if (string.IsNullOrWhiteSpace(output) || output == "Keine Änderungen.")
        {
            return Array.Empty<string>();
        }

        return output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    private static IEnumerable<string> ParseStatusFileNames(string status)
    {
        return status
            .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
            .Where(line => !line.StartsWith("##", StringComparison.Ordinal) && line.Length > 3)
            .Select(line => line[3..].Trim())
            .Select(path =>
            {
                var renameSeparator = path.LastIndexOf(" -> ", StringComparison.Ordinal);
                return renameSeparator >= 0 ? path[(renameSeparator + 4)..] : path;
            });
    }

    private static async Task<string> RunReadOnlyAsync(
        string arguments,
        string workingDirectory,
        CancellationToken cancellationToken)
    {
        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(CommandTimeout);

        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = "git",
                Arguments = arguments,
                WorkingDirectory = workingDirectory,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8,
                UseShellExecute = false,
                CreateNoWindow = true
            }
        };

        try
        {
            process.Start();
            var outputTask = process.StandardOutput.ReadToEndAsync(timeoutSource.Token);
            var errorTask = process.StandardError.ReadToEndAsync(timeoutSource.Token);
            await process.WaitForExitAsync(timeoutSource.Token);
            var output = await outputTask;
            var error = await errorTask;

            if (process.ExitCode == 0) return string.IsNullOrWhiteSpace(output) ? "Keine Änderungen." : output.Trim();
            return string.IsNullOrWhiteSpace(error) ? $"Git endete mit Code {process.ExitCode}." : error.Trim();
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            TryKill(process);
            return "Git-Abfrage nach 5 Sekunden abgebrochen.";
        }
        catch (Exception exception)
        {
            return $"Git-Abfrage fehlgeschlagen: {exception.Message}";
        }
    }

    private static void TryKill(Process process)
    {
        try { if (!process.HasExited) process.Kill(entireProcessTree: true); }
        catch { }
    }
}
