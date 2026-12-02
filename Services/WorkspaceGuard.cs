using ChatABC.Models;

namespace ChatABC.Services;

public sealed class WorkspaceGuard
{
    public bool TryValidateScriptTarget(
        ScriptLaunchRequest request,
        WorkspaceProfile workspace,
        GitContextSummary? git,
        out string message)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(workspace);

        if (string.IsNullOrWhiteSpace(request.ExpectedWorkspaceId) ||
            string.IsNullOrWhiteSpace(request.ExpectedWorkspaceRoot) ||
            string.IsNullOrWhiteSpace(request.ExpectedBranch))
        {
            message = "Workspace Guard: Das Skript enthält keinen vollständigen Zielvertrag " +
                      "(ChatABC-WorkspaceId, ChatABC-WorkspaceRoot und ChatABC-Branch).";
            return false;
        }

        if (!string.Equals(request.ExpectedWorkspaceId, workspace.WorkspaceId, StringComparison.OrdinalIgnoreCase))
        {
            message = $"Workspace Guard: Skript erwartet Workspace-ID '{request.ExpectedWorkspaceId}', " +
                      $"aktiv ist '{workspace.WorkspaceId}'.";
            return false;
        }

        if (!PathsEqual(request.ExpectedWorkspaceRoot, workspace.RootPath))
        {
            message = "Workspace Guard: Skript-Root stimmt nicht mit dem aktiven Workspace überein.";
            return false;
        }

        if (git is null)
        {
            if (!string.Equals(request.ExpectedBranch, "(kein Git-Repository)", StringComparison.Ordinal))
            {
                message = "Workspace Guard: Der Workspace ist kein Git-Repository; " +
                          "ChatABC-Branch muss '(kein Git-Repository)' sein.";
                return false;
            }

            message = string.Empty;
            return true;
        }

        if (string.IsNullOrWhiteSpace(git.Branch) || git.Branch == "(detached HEAD)")
        {
            message = "Workspace Guard: Der aktuelle Git-Branch konnte nicht sicher bestimmt werden.";
            return false;
        }

        if (!string.Equals(request.ExpectedBranch, git.Branch, StringComparison.Ordinal))
        {
            message = $"Workspace Guard: Skript erwartet Branch '{request.ExpectedBranch}', aktiv ist '{git.Branch}'.";
            return false;
        }

        if (git.Branch.Equals("main", StringComparison.OrdinalIgnoreCase) ||
            git.Branch.Equals("master", StringComparison.OrdinalIgnoreCase))
        {
            message = "Workspace Guard: Scharfe Skriptstarts auf main/master sind gesperrt.";
            return false;
        }

        message = string.Empty;
        return true;
    }

    public void EnsureActiveWorkspace(WorkspaceProfile workspace, WorkspaceIndex index)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(index);

        if (!workspace.IsAvailable)
        {
            throw new InvalidOperationException(
                $"Workspace '{workspace.DisplayName}' ({workspace.WorkspaceId}) ist nicht erreichbar.");
        }

        if (!PathsEqual(workspace.RootPath, index.RootPath))
        {
            throw new InvalidOperationException(
                $"Workspace Guard: Der aktive Index gehört nicht zu Workspace '{workspace.WorkspaceId}'.");
        }
    }

    public void EnsureFilesBelongToWorkspace(
        WorkspaceProfile workspace,
        IReadOnlyCollection<WorkspaceFile> files)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(files);

        foreach (var file in files)
        {
            var canonicalPath = Path.GetFullPath(file.AbsolutePath);
            var relativePath = Path.GetRelativePath(workspace.RootPath, canonicalPath);
            if (relativePath.Equals("..", StringComparison.Ordinal) ||
                relativePath.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal) ||
                Path.IsPathFullyQualified(relativePath))
            {
                throw new InvalidOperationException(
                    $"Workspace Guard: Datei '{file.AbsolutePath}' liegt außerhalb von Workspace '{workspace.WorkspaceId}'.");
            }
        }
    }

    public static bool PathsEqual(string left, string right) => string.Equals(
        NormalizePath(left),
        NormalizePath(right),
        StringComparison.OrdinalIgnoreCase);

    private static string NormalizePath(string path) =>
        Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
}
