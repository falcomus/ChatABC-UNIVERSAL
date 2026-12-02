using ChatABC.Models;

namespace ChatABC.Services;

public sealed class FileIndexService : IFileIndexService
{
    private static readonly HashSet<string> ExcludedDirectoryNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ".git", ".vs", ".vs2ai", "bin", "obj", "dist", "TestResults", "node_modules", "packages", "artifacts", ".idea",
        ".chatabc-backup", "test-results", "test_results", "backup", "backups",
        "temp", "tmp", "publish", "coverage", ".cache", ".gitpublish-build"
    };

    private const string ChatAbcBackupDirectoryPrefix = ".chatabc-backup-";

    public Task<WorkspaceIndex> BuildAsync(string rootPath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootPath);

        return Task.Run(() => Build(rootPath, cancellationToken), cancellationToken);
    }

    public string? TryFindWorkspaceRoot(string startPath)
    {
        if (string.IsNullOrWhiteSpace(startPath))
        {
            return null;
        }

        var directory = new DirectoryInfo(startPath);
        if (!directory.Exists)
        {
            directory = directory.Parent;
        }

        for (var level = 0; directory is not null && level < 8; level++, directory = directory.Parent)
        {
            if (directory.EnumerateFiles("*.slnx", SearchOption.TopDirectoryOnly).Any() ||
                directory.EnumerateFiles("*.sln", SearchOption.TopDirectoryOnly).Any())
            {
                return directory.FullName;
            }
        }

        return null;
    }

    private static WorkspaceIndex Build(string rootPath, CancellationToken cancellationToken)
    {
        var canonicalRoot = Path.GetFullPath(rootPath);
        if (!Directory.Exists(canonicalRoot))
        {
            throw new DirectoryNotFoundException($"Workspace nicht gefunden: {canonicalRoot}");
        }

        var files = new List<WorkspaceFile>();
        foreach (var absolutePath in EnumerateSourceFiles(canonicalRoot, cancellationToken))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (TryCreateWorkspaceFile(canonicalRoot, absolutePath, out var file))
            {
                files.Add(file!);
            }
        }

        files.Sort((left, right) => StringComparer.OrdinalIgnoreCase.Compare(left.RelativePath, right.RelativePath));

        var byRelativePath = files.ToDictionary(
            file => file.RelativePath,
            file => file,
            StringComparer.OrdinalIgnoreCase);

        var byName = files
            .GroupBy(file => file.FileName, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyList<WorkspaceFile>)group.ToList(),
                StringComparer.OrdinalIgnoreCase);

        return new WorkspaceIndex(canonicalRoot, files, byRelativePath, byName);
    }

    internal static bool TryCreateWorkspaceFile(
        string rootPath,
        string absolutePath,
        out WorkspaceFile? file)
    {
        file = null;

        try
        {
            var canonicalRoot = Path.GetFullPath(rootPath);
            var canonicalPath = Path.GetFullPath(absolutePath);
            var relativePath = Path.GetRelativePath(canonicalRoot, canonicalPath);

            if (string.Equals(relativePath, "..", StringComparison.Ordinal) ||
                relativePath.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal) ||
                relativePath.StartsWith(".." + Path.AltDirectorySeparatorChar, StringComparison.Ordinal) ||
                Path.IsPathFullyQualified(relativePath) ||
                !File.Exists(canonicalPath) ||
                ContainsExcludedDirectory(relativePath) ||
                SensitiveFilePolicy.IsBlocked(canonicalPath) ||
                !FileTypeCatalog.IsSupportedTextFile(canonicalPath))
            {
                return false;
            }

            var fileInfo = new FileInfo(canonicalPath);
            file = new WorkspaceFile(
                fileInfo.FullName,
                NormalizeRelativePath(relativePath),
                fileInfo.Name,
                fileInfo.Length);
            return true;
        }
        catch (Exception exception) when (exception is
            ArgumentException or
            NotSupportedException or
            PathTooLongException or
            UnauthorizedAccessException or
            IOException)
        {
            return false;
        }
    }

    private static bool ContainsExcludedDirectory(string relativePath)
    {
        var parts = relativePath.Split(
            new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar },
            StringSplitOptions.RemoveEmptyEntries);

        return parts.Length > 1 && parts[..^1].Any(IsExcludedDirectoryName);
    }

    internal static bool IsExcludedDirectoryName(string directoryName)
    {
        return ExcludedDirectoryNames.Contains(directoryName) ||
               directoryName.StartsWith(ChatAbcBackupDirectoryPrefix, StringComparison.OrdinalIgnoreCase) ||
               new[] { "test-results-", "testresults-", "backup-", "artifacts-", "temp-", "tmp-" }
                   .Any(prefix => directoryName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
    }

    // Shared source traversal: excluded directories are never entered, and links are never followed.
    internal static IEnumerable<string> EnumerateSourceFiles(string root, CancellationToken cancellationToken = default,
        bool ignoreInaccessible = true)
    {
        var options = new EnumerationOptions
        {
            IgnoreInaccessible = ignoreInaccessible,
            AttributesToSkip = FileAttributes.ReparsePoint | FileAttributes.System
        };
        var pending = new Stack<string>();
        pending.Push(Path.GetFullPath(root));
        while (pending.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var directory = pending.Pop();
            if ((File.GetAttributes(directory) & FileAttributes.ReparsePoint) != 0) continue;
            foreach (var entry in Directory.EnumerateFileSystemEntries(directory, "*", options))
            {
                cancellationToken.ThrowIfCancellationRequested();
                var attributes = File.GetAttributes(entry);
                if ((attributes & (FileAttributes.ReparsePoint | FileAttributes.System)) != 0) continue;
                if ((attributes & FileAttributes.Directory) == 0) yield return entry;
                else
                {
                    var name = Path.GetFileName(entry);
                    if (!IsExcludedDirectoryName(name))
                        pending.Push(entry);
                }
            }
        }
    }

    private static string NormalizeRelativePath(string relativePath)
    {
        return relativePath.Replace(Path.DirectorySeparatorChar, '/');
    }
}
