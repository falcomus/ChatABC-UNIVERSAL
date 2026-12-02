using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using ChatABC.Models;

namespace ChatABC.Services;

/// <summary>
/// Deliberately narrow Git writer. It accepts no commands, only a reviewed file list,
/// and revalidates the complete preview immediately before each mutation.
/// </summary>
public sealed class GitPublishService
{
    private static readonly TimeSpan CommandTimeout = TimeSpan.FromSeconds(20);
    private const long LargeFileBytes = 10 * 1024 * 1024;

    public async Task<GitPublishPreview> CreatePreviewAsync(
        WorkspaceProfile workspace,
        GitPublishRequest request,
        CancellationToken cancellationToken = default)
    {
        var failures = new List<string>();
        if (!string.Equals(workspace.WorkspaceId, request.WorkspaceId, StringComparison.OrdinalIgnoreCase))
            failures.Add("Die Workspace-ID stimmt nicht mit dem aktiven Workspace überein.");
        if (string.IsNullOrWhiteSpace(request.CommitMessage)) failures.Add("Die Commit-Nachricht darf nicht leer sein.");
        if (string.IsNullOrWhiteSpace(request.RemoteName) || string.IsNullOrWhiteSpace(request.TargetBranch))
            failures.Add("REMOTE und TARGET-BRANCH sind verpflichtend.");

        var root = Path.GetFullPath(workspace.RootPath);
        if (!Directory.Exists(root)) failures.Add("Der Workspace-Root ist nicht verfügbar.");
        var repoRootResult = await RunGitAsync(root, new[] { "rev-parse", "--show-toplevel" }, cancellationToken);
        var repoRoot = repoRootResult.Success ? Path.GetFullPath(repoRootResult.Output) : string.Empty;
        if (!repoRootResult.Success || !WorkspaceGuard.PathsEqual(root, repoRoot))
            failures.Add("Git-Top-Level stimmt nicht exakt mit dem Workspace-Root überein.");

        var branchResult = await RunGitAsync(root, new[] { "branch", "--show-current" }, cancellationToken);
        var branch = branchResult.Success ? branchResult.Output : string.Empty;
        if (string.IsNullOrWhiteSpace(branch)) failures.Add("Detached HEAD ist für GIT_PUBLISH nicht zulässig.");
        var headResult = await RunGitAsync(root, new[] { "rev-parse", "HEAD" }, cancellationToken);
        var head = headResult.Success ? headResult.Output : string.Empty;
        if (!headResult.Success) failures.Add("HEAD konnte nicht bestimmt werden.");

        var indexResult = await RunGitAsync(root, new[] { "diff", "--cached", "--quiet" }, cancellationToken);
        if (indexResult.ExitCode != 0)
            failures.Add("Der Git-Index enthält bereits gestagte Änderungen; der Publish wird nicht verändert.");

        var remoteUrlResult = await RunGitAsync(root, new[] { "remote", "get-url", request.RemoteName }, cancellationToken);
        var remoteUrl = remoteUrlResult.Success ? remoteUrlResult.Output : "NOT AVAILABLE";
        if (!remoteUrlResult.Success) failures.Add("Das angeforderte Remote existiert nicht oder ist nicht auflösbar.");
        if (remoteUrl.Contains('@', StringComparison.Ordinal))
            failures.Add("Die Remote-URL enthält eingebettete Zugangsdaten und wird nicht veröffentlicht.");

        var requested = NormalizeRequestedPaths(request.Files, root, failures);
        var candidates = await GetPublishableChangesAsync(root, cancellationToken);
        foreach (var file in requested.Where(file => !candidates.Contains(file, StringComparer.OrdinalIgnoreCase)))
            failures.Add($"'{file}' ist keine aktuelle veröffentlichbare Working-Tree-Änderung.");
        if (requested.Count == 0) failures.Add("FILES muss mindestens eine aktuelle Datei enthalten.");

        var warnings = new List<string>();
        foreach (var file in requested)
        {
            if (SensitiveFilePolicy.IsBlocked(file) || IsLocalOrBuildArtifact(file))
                failures.Add($"'{file}' ist als sensible oder lokale Datei gesperrt.");
            var fullPath = Path.Combine(root, file.Replace('/', Path.DirectorySeparatorChar));
            if (File.Exists(fullPath))
            {
                var info = new FileInfo(fullPath);
                if (info.Length > LargeFileBytes) warnings.Add($"Große Datei: {file} ({info.Length:N0} Bytes).");
                if (LooksBinary(fullPath)) warnings.Add($"Binäre Datei: {file}.");
            }
        }
        if (branch.Equals("main", StringComparison.OrdinalIgnoreCase) || branch.Equals("master", StringComparison.OrdinalIgnoreCase))
            warnings.Add("Hauptbranch: Veröffentlichung benötigt besondere Aufmerksamkeit.");

        var fingerprint = CreateFingerprint(repoRoot, branch, head, remoteUrl, request.TargetBranch, requested, root);
        var allowed = failures.Count == 0;
        return new GitPublishPreview(allowed, workspace.WorkspaceId, repoRoot, branch, head, request.RemoteName,
            remoteUrl, request.TargetBranch, requested, warnings, fingerprint,
            allowed ? "Vorschau ist gültig; noch keine Git-Mutation ausgeführt." : string.Join(" ", failures));
    }

    public async Task<GitPublishResult> CommitAsync(
        WorkspaceProfile workspace,
        GitPublishRequest request,
        GitPublishPreview preview,
        CancellationToken cancellationToken = default)
    {
        var fresh = await CreatePreviewAsync(workspace, request, cancellationToken);
        if (!fresh.IsAllowed || !string.Equals(fresh.Fingerprint, preview.Fingerprint, StringComparison.Ordinal))
            return new GitPublishResult(GitPublishStatus.Blocked, "Vorschau ist nicht mehr aktuell; neue Vorschau erforderlich.", null, fresh, Array.Empty<string>());

        var outputs = new List<string>();
        var add = await RunGitAsync(fresh.RepositoryRoot, new[] { "add", "-A", "--" }.Concat(fresh.Files), cancellationToken);
        outputs.Add(add.Display);
        if (!add.Success)
        {
            await RestoreOwnStageAsync(fresh, cancellationToken);
            return new GitPublishResult(GitPublishStatus.Failed, "Staging fehlgeschlagen; eigene Staging-Einträge wurden zurückgenommen.", null, fresh, outputs);
        }
        var staged = await RunGitAsync(fresh.RepositoryRoot, new[] { "diff", "--cached", "--no-renames", "--name-only" }, cancellationToken);
        outputs.Add(staged.Display);
        var stagedFiles = SplitLines(staged.Output);
        if (!staged.Success || !SameSet(stagedFiles, fresh.Files))
        {
            await RestoreOwnStageAsync(fresh, cancellationToken);
            return new GitPublishResult(GitPublishStatus.Failed, "Der Index entspricht nicht exakt der bestätigten Dateiauswahl.", null, fresh, outputs);
        }
        var commit = await RunGitAsync(fresh.RepositoryRoot, new[] { "commit", "-m", request.CommitMessage }, cancellationToken);
        outputs.Add(commit.Display);
        if (!commit.Success)
        {
            await RestoreOwnStageAsync(fresh, cancellationToken);
            return new GitPublishResult(GitPublishStatus.Failed, "Commit fehlgeschlagen; die eigenen Staging-Einträge wurden zurückgenommen.", null, fresh, outputs);
        }
        var commitId = await RunGitAsync(fresh.RepositoryRoot, new[] { "rev-parse", "HEAD" }, cancellationToken);
        outputs.Add(commitId.Display);
        return new GitPublishResult(GitPublishStatus.Committed, "Commit wurde erstellt; für den Push ist eine getrennte Bestätigung nötig.", commitId.Output, fresh, outputs);
    }

    public async Task<GitPublishResult> PushAsync(
        WorkspaceProfile workspace,
        GitPublishRequest request,
        GitPublishResult commitResult,
        CancellationToken cancellationToken = default)
    {
        if (commitResult.Status != GitPublishStatus.Committed || string.IsNullOrWhiteSpace(commitResult.CommitId) || commitResult.Preview is null)
            return new GitPublishResult(GitPublishStatus.Blocked, "Push ohne erfolgreichen, aktuellen GIT_PUBLISH-Commit ist nicht zulässig.", null, commitResult.Preview, Array.Empty<string>());

        var root = commitResult.Preview.RepositoryRoot;
        var outputs = new List<string>();
        var branch = await RunGitAsync(root, new[] { "branch", "--show-current" }, cancellationToken);
        var head = await RunGitAsync(root, new[] { "rev-parse", "HEAD" }, cancellationToken);
        var remote = await RunGitAsync(root, new[] { "remote", "get-url", request.RemoteName }, cancellationToken);
        outputs.AddRange(new[] { branch.Display, head.Display, remote.Display });
        if (!branch.Success || !head.Success || !remote.Success || branch.Output != commitResult.Preview.Branch ||
            head.Output != commitResult.CommitId || remote.Output != commitResult.Preview.RemoteUrl ||
            !WorkspaceGuard.PathsEqual(workspace.RootPath, root))
            return new GitPublishResult(GitPublishStatus.Blocked, "Push-Preflight ist nicht mehr aktuell; es wurde nichts übertragen.", commitResult.CommitId, commitResult.Preview, outputs);

        var reachable = await RunGitAsync(root, new[] { "ls-remote", "--heads", request.RemoteName, "refs/heads/" + request.TargetBranch }, cancellationToken);
        outputs.Add(reachable.Display);
        if (!reachable.Success)
            return new GitPublishResult(GitPublishStatus.CommittedNotPushed, "Commit bleibt lokal: Remote ist nicht erreichbar oder nicht autorisiert.", commitResult.CommitId, commitResult.Preview, outputs);
        var remoteHead = reachable.Output.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(remoteHead))
        {
            var ancestor = await RunGitAsync(root, new[] { "merge-base", "--is-ancestor", remoteHead, commitResult.CommitId }, cancellationToken);
            outputs.Add(ancestor.Display);
            if (!ancestor.Success)
                return new GitPublishResult(GitPublishStatus.CommittedNotPushed, "Commit bleibt lokal: Der bestehende Remote-Branch ist nicht als Vorfahr verifiziert; kein Non-fast-forward-Push.", commitResult.CommitId, commitResult.Preview, outputs);
        }

        var push = await RunGitAsync(root, new[] { "push", "--porcelain", request.RemoteName, "HEAD:refs/heads/" + request.TargetBranch }, cancellationToken);
        outputs.Add(push.Display);
        if (!push.Success)
            return new GitPublishResult(GitPublishStatus.CommittedNotPushed, "Commit wurde erstellt, aber der Push ist fehlgeschlagen.", commitResult.CommitId, commitResult.Preview, outputs);
        var verify = await RunGitAsync(root, new[] { "ls-remote", "--heads", request.RemoteName, "refs/heads/" + request.TargetBranch }, cancellationToken);
        outputs.Add(verify.Display);
        var verified = verify.Success && verify.Output.StartsWith(commitResult.CommitId, StringComparison.OrdinalIgnoreCase);
        return new GitPublishResult(verified ? GitPublishStatus.Pushed : GitPublishStatus.CommittedNotPushed,
            verified ? "Push wurde erfolgreich am Remote nachgewiesen." : "Push-Ausgabe war erfolgreich, der Remote-Nachweis fehlt.",
            commitResult.CommitId, commitResult.Preview, outputs);
    }

    private static async Task<IReadOnlyList<string>> GetPublishableChangesAsync(string root, CancellationToken token)
    {
        var tracked = await RunGitAsync(root, new[] { "diff", "--no-renames", "--name-only" }, token);
        var untracked = await RunGitAsync(root, new[] { "ls-files", "--others", "--exclude-standard" }, token);
        return SplitLines(tracked.Output).Concat(SplitLines(untracked.Output)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    }

    private static IReadOnlyList<string> NormalizeRequestedPaths(IReadOnlyList<string> files, string root, List<string> failures)
    {
        var result = new List<string>();
        foreach (var raw in files.Where(file => !string.IsNullOrWhiteSpace(file)))
        {
            var path = raw.Trim().Replace('\\', '/');
            if (Path.IsPathFullyQualified(path) || path.Split('/').Any(part => part is ".." or ".") || path.Contains('\0'))
            {
                failures.Add($"Ungültiger Dateipfad '{raw}'.");
                continue;
            }
            var full = Path.GetFullPath(Path.Combine(root, path));
            if (!full.StartsWith(root.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            {
                failures.Add($"Datei '{raw}' liegt außerhalb des Workspace.");
                continue;
            }
            if (!result.Contains(path, StringComparer.OrdinalIgnoreCase)) result.Add(path);
        }
        return result;
    }

    private static string CreateFingerprint(string root, string branch, string head, string remote, string target, IReadOnlyList<string> files, string workspaceRoot)
    {
        var source = string.Join("\n", new[] { root, branch, head, remote, target }.Concat(files.OrderBy(file => file, StringComparer.OrdinalIgnoreCase).Select(file =>
        {
            var path = Path.Combine(workspaceRoot, file.Replace('/', Path.DirectorySeparatorChar));
            return file + ":" + (File.Exists(path) ? Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))) : "DELETED");
        })));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(source)));
    }

    private static bool IsLocalOrBuildArtifact(string file) =>
        file.StartsWith(".vs/", StringComparison.OrdinalIgnoreCase) || file.StartsWith("bin/", StringComparison.OrdinalIgnoreCase) ||
        file.StartsWith("obj/", StringComparison.OrdinalIgnoreCase) || file.StartsWith("TestResults/", StringComparison.OrdinalIgnoreCase) ||
        file.EndsWith(".user", StringComparison.OrdinalIgnoreCase) || file.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase);

    private static bool LooksBinary(string path)
    {
        using var stream = File.OpenRead(path);
        var bytes = new byte[Math.Min(4096, (int)stream.Length)];
        _ = stream.Read(bytes);
        return bytes.Contains((byte)0);
    }

    private static async Task RestoreOwnStageAsync(GitPublishPreview preview, CancellationToken token) =>
        await RunGitAsync(preview.RepositoryRoot, new[] { "restore", "--staged", "--" }.Concat(preview.Files), token);

    private static bool SameSet(IEnumerable<string> left, IEnumerable<string> right) =>
        new HashSet<string>(left, StringComparer.OrdinalIgnoreCase).SetEquals(right);
    private static IReadOnlyList<string> SplitLines(string value) => value.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static async Task<GitCommandResult> RunGitAsync(string directory, IEnumerable<string> arguments, CancellationToken token)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(CommandTimeout);
        using var process = new Process { StartInfo = new ProcessStartInfo { FileName = "git", WorkingDirectory = directory, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true, StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8 } };
        foreach (var argument in arguments) process.StartInfo.ArgumentList.Add(argument);
        try
        {
            process.Start();
            var stdout = process.StandardOutput.ReadToEndAsync(timeout.Token);
            var stderr = process.StandardError.ReadToEndAsync(timeout.Token);
            await process.WaitForExitAsync(timeout.Token);
            var output = (await stdout).Trim();
            var error = (await stderr).Trim();
            return new GitCommandResult(process.ExitCode == 0, process.ExitCode, output, error);
        }
        catch (OperationCanceledException)
        {
            try { if (!process.HasExited) process.Kill(true); } catch { }
            return new GitCommandResult(false, -1, string.Empty, "Git command timed out.");
        }
        catch (Exception exception) { return new GitCommandResult(false, -1, string.Empty, exception.Message); }
    }

    private sealed record GitCommandResult(bool Success, int ExitCode, string Output, string Error)
    {
        public string Display => $"exit {ExitCode}: {(string.IsNullOrWhiteSpace(Error) ? Output : Error)}";
    }
}
