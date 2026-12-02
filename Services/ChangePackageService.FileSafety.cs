using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;

namespace ChatABC.Services;

// Filesystem and byte-integrity responsibilities of the existing apply pipeline.
internal sealed partial class ChangePackageService
{
    private static string HashBytes(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();

    private static async Task<byte[]?> ReadExpectedSourceAsync(ManifestFileChange file, string path, CancellationToken cancellationToken)
    {
        if (file.Operation == FileChangeOperation.Create)
        {
            if (File.Exists(path) || Directory.Exists(path))
                throw new InvalidDataException($"Create-Ziel '{file.Path}' ist inzwischen vorhanden.");
            return null;
        }
        var original = await File.ReadAllBytesAsync(path, cancellationToken);
        if (!HashEquals(HashBytes(original), file.OldSha256!))
            throw new InvalidDataException($"Ausgangszustand von '{file.Path}' wurde zwischenzeitlich verändert.");
        return original;
    }

    private static void EnsureTargetDirectories(string workspaceRoot, string relativePath, List<string> createdDirectories)
    {
        var segments = relativePath.Split('/');
        var parent = string.Empty;
        for (var index = 0; index < segments.Length - 1; index++)
        {
            parent = index == 0 ? segments[index] : parent + "/" + segments[index];
            var path = ResolveWorkspacePath(workspaceRoot, parent);
            if (Directory.Exists(path)) continue;
            Directory.CreateDirectory(path);
            createdDirectories.Add(parent);
        }
    }

    private static async Task<string> StageFileAsync(string targetPath, byte[] bytes, CancellationToken cancellationToken, List<string> stagingFiles)
    {
        var path = Path.Combine(Path.GetDirectoryName(targetPath)!, $".chatabc-{Guid.NewGuid():N}.tmp");
        await using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, FileOptions.Asynchronous);
        stagingFiles.Add(path);
        await stream.WriteAsync(bytes, cancellationToken);
        await stream.FlushAsync(cancellationToken);
        return path;
    }

    private static void DeleteStagedFile(string workspaceRoot, string path)
    {
        var relative = Path.GetRelativePath(workspaceRoot, path).Replace('\\', '/');
        File.Delete(ResolveWorkspacePath(workspaceRoot, relative));
    }

    private static async Task<RollbackResult> RestoreAsync(
        string workspaceRoot,
        IReadOnlyList<FileBackup> backups,
        IReadOnlyList<string> createdDirectories,
        List<string> stagingFiles,
        CancellationToken cancellationToken)
    {
        if (backups.Count == 0 && createdDirectories.Count == 0 && stagingFiles.Count == 0)
            return new(true, "Keine Datei wurde verändert; Rollback nicht erforderlich.");
        var failures = new List<string>();
        foreach (var backup in backups.Reverse())
        {
            try
            {
                var path = ResolveWorkspacePath(workspaceRoot, backup.File.Path);
                if (backup.Existed)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                    var staged = await StageFileAsync(path, backup.Bytes!, cancellationToken, stagingFiles);
                    try
                    {
                        path = ResolveWorkspacePath(workspaceRoot, backup.File.Path);
                        if (File.Exists(path)) File.Replace(staged, path, null);
                        else File.Move(staged, path, overwrite: false);
                    }
                    finally
                    {
                        DeleteStagedFile(workspaceRoot, staged);
                        stagingFiles.Remove(staged);
                    }
                }
                else if (File.Exists(path)) File.Delete(path);
            }
            catch (Exception exception) { failures.Add($"{backup.File.Path}: {exception.Message}"); }
        }
        foreach (var backup in backups)
        {
            try
            {
                var path = ResolveWorkspacePath(workspaceRoot, backup.File.Path);
                if (!backup.Existed)
                {
                    if (File.Exists(path) || Directory.Exists(path)) failures.Add($"{backup.File.Path}: existiert noch.");
                    continue;
                }
                if (!File.Exists(path) || !HashEquals(await HashFileAsync(path, cancellationToken), HashBytes(backup.Bytes!)))
                    failures.Add($"{backup.File.Path}: Ausgangszustand nicht wiederhergestellt.");
            }
            catch (Exception exception) { failures.Add($"{backup.File.Path}: {exception.Message}"); }
        }
        foreach (var staged in stagingFiles.ToArray())
        {
            try
            {
                DeleteStagedFile(workspaceRoot, staged);
                stagingFiles.Remove(staged);
            }
            catch (Exception exception) { failures.Add($"Staging-Datei '{Path.GetFileName(staged)}': {exception.Message}"); }
        }
        // Remove only directories created by this apply, and never recurse into
        // unexpected foreign files or directories.
        foreach (var directory in createdDirectories.Reverse())
        {
            try
            {
                var path = ResolveWorkspacePath(workspaceRoot, directory);
                if (Directory.Exists(path)) Directory.Delete(path, recursive: false);
                else if (File.Exists(path)) failures.Add($"{directory}: wurde inzwischen zu einer Datei.");
            }
            catch (Exception exception) { failures.Add($"{directory}: {exception.Message}"); }
        }
        return failures.Count == 0
            ? new(true, $"Rollback erfolgreich; {backups.Count} Zielpfad(e) wiederhergestellt.")
            : new(false, "Rollback unvollständig: " + string.Join(" | ", failures));
    }

    private static string NormalizeRelativePath(string value)
    {
        var normalized = value.Replace('\\', '/');
        if (string.IsNullOrWhiteSpace(normalized) || Path.IsPathRooted(value) ||
            normalized.Split('/').Any(IsUnsafePathSegment))
            throw new InvalidDataException($"Unsicherer relativer Pfad: '{value}'.");
        return normalized;
    }

    private static bool IsUnsafePathSegment(string part)
    {
        if (part is "" or "." or ".." || part.EndsWith(' ') || part.EndsWith('.') ||
            part.Any(c => char.IsControl(c) || "<>:\"|?*".Contains(c))) return true;
        if (part.Equals(".git", StringComparison.OrdinalIgnoreCase)) return true;
        var device = part.Split('.')[0].TrimEnd(' ').ToUpperInvariant();
        return device is "CON" or "PRN" or "AUX" or "NUL" or "CONIN$" or "CONOUT$" ||
            (device.Length == 4 && (device.StartsWith("COM", StringComparison.Ordinal) || device.StartsWith("LPT", StringComparison.Ordinal)) &&
             "0123456789¹²³".Contains(device[3]));
    }

    private static string ResolveWorkspacePath(string workspaceRoot, string relativePath)
    {
        var root = Path.GetFullPath(workspaceRoot).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var path = Path.GetFullPath(Path.Combine(root, NormalizeRelativePath(relativePath).Replace('/', Path.DirectorySeparatorChar)));
        if (!path.StartsWith(root, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException($"Pfad liegt außerhalb des Workspace: '{relativePath}'.");
        // Reject symlink/junction traversal and Windows short-name aliases for
        // existing path components. The configured workspace root must not be a reparse point.
        var current = root;
        if ((File.GetAttributes(root) & FileAttributes.ReparsePoint) != 0)
            throw new InvalidDataException("Der Workspace-Root ist ein Reparse-Point.");
        foreach (var segment in relativePath.Split('/'))
        {
            var next = Path.Combine(current, segment);
            FileAttributes attributes;
            try { attributes = File.GetAttributes(next); }
            catch (FileNotFoundException) { break; }
            catch (DirectoryNotFoundException) { break; }
            if ((attributes & FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException($"Reparse-Point im Zielpfad: '{relativePath}'.");
            if (!Directory.Exists(current) || !Directory.EnumerateFileSystemEntries(current)
                .Any(entry => string.Equals(Path.GetFileName(entry), segment, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidDataException($"Nicht kanonischer Zielpfad: '{relativePath}'.");
            current = next;
            if (!string.Equals(current, path, StringComparison.OrdinalIgnoreCase) && (attributes & FileAttributes.Directory) == 0)
                throw new InvalidDataException($"Datei im übergeordneten Zielpfad: '{relativePath}'.");
        }
        return path;
    }

    private static string ResolvePayloadPath(string extractionRoot, string relativePath)
    {
        var payloadRoot = Path.GetFullPath(Path.Combine(extractionRoot, "files")).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var path = Path.GetFullPath(Path.Combine(payloadRoot, relativePath.Replace('/', Path.DirectorySeparatorChar)));
        if (!path.StartsWith(payloadRoot, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException($"Payload-Pfad liegt außerhalb von files/: '{relativePath}'.");
        return path;
    }

    private static bool HashEquals(string actual, string expected) =>
        string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase);

    private static async Task<string> HashFileAsync(string path, CancellationToken cancellationToken)
    {
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, FileOptions.Asynchronous | FileOptions.SequentialScan);
        var hash = await SHA256.HashDataAsync(stream, cancellationToken);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static void ExtractSafe(ZipArchive archive, string targetRoot)
    {
        var normalizedRoot = Path.GetFullPath(targetRoot).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in archive.Entries)
        {
            if (((entry.ExternalAttributes >> 16) & 0xF000) == 0xA000)
                throw new InvalidDataException($"ZIP enthält einen Symlink: '{entry.FullName}'.");
            var isDirectory = entry.FullName.EndsWith('/') || entry.FullName.EndsWith('\\');
            var name = NormalizeRelativePath(isDirectory ? entry.FullName[..^1] : entry.FullName);
            if (!seen.Add(name)) throw new InvalidDataException($"Mehrdeutiger ZIP-Pfad: '{name}'.");
            var targetPath = Path.GetFullPath(Path.Combine(targetRoot, name.Replace('/', Path.DirectorySeparatorChar)));
            if (!targetPath.StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException($"Unsicherer ZIP-Pfad: {entry.FullName}");
            if (isDirectory)
            {
                Directory.CreateDirectory(targetPath);
                continue;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(targetPath)!);
            entry.ExtractToFile(targetPath, overwrite: false);
        }
    }
}
