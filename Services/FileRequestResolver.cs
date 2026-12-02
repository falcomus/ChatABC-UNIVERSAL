using ChatABC.Models;

namespace ChatABC.Services;

public sealed class FileRequestResolver : IFileRequestResolver
{
    public FileMatchResult Resolve(string requestedPath, WorkspaceIndex index)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(requestedPath);
        ArgumentNullException.ThrowIfNull(index);

        var cleanedRequest = Clean(requestedPath);

        if (Path.IsPathFullyQualified(cleanedRequest))
        {
            var absoluteMatch = ResolveAbsolutePath(cleanedRequest, index);
            if (absoluteMatch is not null)
            {
                return Found(requestedPath, absoluteMatch);
            }

            if (FileIndexService.TryCreateWorkspaceFile(
                    index.RootPath,
                    cleanedRequest,
                    out var freshAbsoluteFile))
            {
                return Found(requestedPath, freshAbsoluteFile!);
            }
        }

        var normalizedRequest = NormalizeRelativePath(cleanedRequest);

        if (index.FilesByRelativePath.TryGetValue(normalizedRequest, out var exactMatch))
        {
            return Found(requestedPath, exactMatch);
        }

        var freshCandidatePath = Path.Combine(
            index.RootPath,
            normalizedRequest.Replace('/', Path.DirectorySeparatorChar));
        if (FileIndexService.TryCreateWorkspaceFile(
                index.RootPath,
                freshCandidatePath,
                out var freshRelativeFile))
        {
            return Found(requestedPath, freshRelativeFile!);
        }

        var suffixMatches = index.Files
            .Where(file =>
                file.RelativePath.EndsWith('/' + normalizedRequest, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(file.RelativePath, normalizedRequest, StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (suffixMatches.Count == 1)
        {
            return Found(requestedPath, suffixMatches[0]);
        }

        if (suffixMatches.Count > 1)
        {
            return Ambiguous(requestedPath, suffixMatches);
        }

        var fileName = Path.GetFileName(normalizedRequest);
        if (!string.IsNullOrWhiteSpace(fileName) && index.FilesByName.TryGetValue(fileName, out var nameMatches))
        {
            return nameMatches.Count == 1
                ? Found(requestedPath, nameMatches[0])
                : Ambiguous(requestedPath, nameMatches);
        }

        return new FileMatchResult(requestedPath, FileMatchStatus.Missing, null, Array.Empty<WorkspaceFile>());
    }

    private static WorkspaceFile? ResolveAbsolutePath(string requestedPath, WorkspaceIndex index)
    {
        try
        {
            var canonicalPath = Path.GetFullPath(requestedPath);
            var relativePath = Path.GetRelativePath(index.RootPath, canonicalPath);

            if (relativePath.StartsWith("..", StringComparison.Ordinal) || Path.IsPathFullyQualified(relativePath))
            {
                return null;
            }

            return index.FilesByRelativePath.GetValueOrDefault(NormalizeRelativePath(relativePath));
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }
    }

    private static FileMatchResult Found(string requestedPath, WorkspaceFile file)
    {
        return new FileMatchResult(requestedPath, FileMatchStatus.Found, file, new[] { file });
    }

    private static FileMatchResult Ambiguous(string requestedPath, IReadOnlyList<WorkspaceFile> candidates)
    {
        return new FileMatchResult(requestedPath, FileMatchStatus.Ambiguous, null, candidates);
    }

    private static string Clean(string value)
    {
        return value.Trim().Trim('`', '"', '\'', ' ', '\t');
    }

    private static string NormalizeRelativePath(string value)
    {
        var normalized = value.Replace('\\', '/').TrimStart('/');

        while (normalized.StartsWith("./", StringComparison.Ordinal))
        {
            normalized = normalized[2..];
        }

        return normalized;
    }
}
