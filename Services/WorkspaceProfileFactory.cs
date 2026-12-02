using ChatABC.Models;

namespace ChatABC.Services;

public static class WorkspaceProfileFactory
{
    public static WorkspaceProfile Create(string rootPath, DateTimeOffset lastUsedAt)
    {
        var canonicalRoot = Path.GetFullPath(rootPath)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var displayName = new DirectoryInfo(canonicalRoot).Name;

        return new WorkspaceProfile(
            $"ABC-{Guid.NewGuid():N}"[..12].ToUpperInvariant(),
            displayName,
            canonicalRoot,
            FindPreferredSolution(canonicalRoot),
            CreateWorkspaceKey(displayName),
            lastUsedAt);
    }

    private static string CreateWorkspaceKey(string displayName)
    {
        var builder = new System.Text.StringBuilder();
        var previousWasSeparator = false;
        foreach (var character in displayName.Trim().ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(character))
            {
                builder.Append(character);
                previousWasSeparator = false;
            }
            else if (!previousWasSeparator && builder.Length > 0)
            {
                builder.Append('-');
                previousWasSeparator = true;
            }
        }

        return builder.ToString().Trim('-') is { Length: > 0 } key ? key : "workspace";
    }

    private static string? FindPreferredSolution(string rootPath)
    {
        try
        {
            return Directory.EnumerateFiles(rootPath, "*.slnx", SearchOption.TopDirectoryOnly)
                .Concat(Directory.EnumerateFiles(rootPath, "*.sln", SearchOption.TopDirectoryOnly))
                .Order(StringComparer.OrdinalIgnoreCase)
                .FirstOrDefault();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
