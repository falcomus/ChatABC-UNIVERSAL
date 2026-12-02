using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ChatABC.Models;
using Microsoft.Win32;

namespace ChatABC.Services;

public sealed class ContextExportService : IContextExportService
{
    private static readonly JsonSerializerOptions ManifestJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    internal const int DirectoryExportMaxFiles = 500;
    internal const long DirectoryExportMaxBytes = 20L * 1024 * 1024;

    private static readonly HashSet<string> DirectoryExportSkippedDirectoryNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ".git", ".vs", "bin", "obj", "node_modules", "TestResults"
    };

    private readonly ContextDocumentBuilder _documentBuilder;
    private readonly WorkspaceGuard _workspaceGuard;
    private readonly IGitStatusService _gitStatusService;

    public ContextExportService(
        ContextDocumentBuilder documentBuilder,
        WorkspaceGuard? workspaceGuard = null,
        IGitStatusService? gitStatusService = null)
    {
        _documentBuilder = documentBuilder;
        _workspaceGuard = workspaceGuard ?? new WorkspaceGuard();
        _gitStatusService = gitStatusService ?? new GitStatusService();
    }

    public Task<string> BuildAsync(
        WorkspaceProfile workspace,
        string originalRequest,
        IReadOnlyList<WorkspaceFile> files,
        CancellationToken cancellationToken = default)
    {
        EnsureExportable(workspace, files);

        return _documentBuilder.BuildAsync(
            workspace,
            originalRequest,
            files,
            cancellationToken);
    }

    public async Task<string> CreateMarkdownPackageAsync(
        WorkspaceProfile workspace,
        string originalRequest,
        IReadOnlyList<WorkspaceFile> files,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(files);

        if (files.Count == 0)
        {
            throw new InvalidOperationException(
                "Ein Markdown-Kontextpaket benötigt mindestens eine Datei.");
        }

        EnsureExportable(workspace, files);

        var directory = Path.Combine(
            Path.GetTempPath(),
            "ChatABC",
            "ContextPackages");
        Directory.CreateDirectory(directory);

        var workspaceName = SanitizeFileName(workspace.DisplayName);
        var filePath = Path.Combine(
            directory,
            $"{workspaceName}.{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.chatabc.context.md");

        var document = await BuildAsync(
            workspace,
            originalRequest,
            files,
            cancellationToken);

        await WriteDocumentToFileAsync(
            filePath,
            document,
            cancellationToken);

        return filePath;
    }

    public Task<string> CreateZipPackageAsync(
        WorkspaceProfile workspace,
        string originalRequest,
        IReadOnlyList<WorkspaceFile> files,
        string decisionReason,
        CancellationToken cancellationToken = default) =>
        CreateZipPackageCoreAsync(
            workspace,
            originalRequest,
            files,
            decisionReason,
            directoryMetadata: null,
            cancellationToken);

    public Task<string> CreateZipPackageAsync(
        WorkspaceProfile workspace,
        string originalRequest,
        IReadOnlyList<WorkspaceFile> files,
        string decisionReason,
        ContextDirectoryExportMetadata directoryMetadata,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(directoryMetadata);
        return CreateZipPackageCoreAsync(
            workspace,
            originalRequest,
            files,
            decisionReason,
            directoryMetadata,
            cancellationToken);
    }

    private async Task<string> CreateZipPackageCoreAsync(
        WorkspaceProfile workspace,
        string originalRequest,
        IReadOnlyList<WorkspaceFile> files,
        string decisionReason,
        ContextDirectoryExportMetadata? directoryMetadata,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(files);
        ArgumentException.ThrowIfNullOrWhiteSpace(decisionReason);

        EnsureExportable(workspace, files);

        var directory = Path.Combine(Path.GetTempPath(), "ChatABC", "ContextPackages");
        Directory.CreateDirectory(directory);

        var workspaceName = SanitizeFileName(workspace.DisplayName);
        var filePath = Path.Combine(
            directory,
            $"{workspaceName}.{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.chatabc.context.zip");

        await WriteContextPackageZipAsync(
            filePath,
            workspace,
            originalRequest,
            files,
            decisionReason,
            directoryMetadata,
            cancellationToken);

        return filePath;
    }

    public async Task<string?> ExportFullSolutionSnapshotAsync(
        WorkspaceProfile workspace,
        WorkspaceIndex index,
        GitContextSummary? git,
        AssistantGuidance? guidance,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(index);

        if (index.Files.Count == 0)
        {
            throw new InvalidOperationException(
                "Ein vollständiger Solution Snapshot benötigt mindestens eine indexierte Datei.");
        }

        EnsureExportable(workspace, index.Files);

        var workspaceName = SanitizeFileName(workspace.DisplayName);
        var suggestedName =
            $"{workspaceName}.{DateTime.Now:yyyyMMdd-HHmmss}.chatabc.solution-snapshot.zip";

        var dialog = new SaveFileDialog
        {
            Title = "Vollständigen Solution Snapshot speichern",
            Filter = "Chat ABC Solution Snapshot (*.chatabc.solution-snapshot.zip)|*.chatabc.solution-snapshot.zip|ZIP (*.zip)|*.zip",
            FileName = suggestedName,
            InitialDirectory = workspace.RootPath,
            AddExtension = true,
            DefaultExt = ".zip",
            OverwritePrompt = true
        };

        if (dialog.ShowDialog() != true)
        {
            return null;
        }

        if (!IsZipFileName(dialog.FileName))
        {
            throw new InvalidOperationException(
                "Ein vollständiger Solution Snapshot muss als ZIP gespeichert werden.");
        }

        using var operationProgress = OperationProgressScope.Start(workspace.DisplayName);
        await WriteFullSolutionSnapshotZipAsync(
            dialog.FileName,
            workspace,
            index,
            git,
            guidance,
            cancellationToken);

        Process.Start(new ProcessStartInfo
        {
            FileName = "explorer.exe",
            Arguments = $"/select,\"{dialog.FileName}\"",
            UseShellExecute = true
        });

        return dialog.FileName;
    }

    public async Task<string?> ExportAsync(
        WorkspaceProfile workspace,
        string originalRequest,
        IReadOnlyList<WorkspaceFile> files,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(files);

        if (files.Count == 0)
        {
            return null;
        }

        EnsureExportable(workspace, files);

        var workspaceName = SanitizeFileName(workspace.DisplayName);
        var suggestedName = $"{workspaceName}.{DateTime.Now:yyyyMMdd-HHmmss}.chatabc.context.zip";

        var dialog = new SaveFileDialog
        {
            Title = "Chat-ABC-Kontextpaket speichern",
            Filter = "Chat-schonendes ZIP (*.chatabc.context.zip)|*.chatabc.context.zip|Chat ABC Markdown (*.chatabc.context.md)|*.chatabc.context.md|Markdown (*.md)|*.md",
            FileName = suggestedName,
            InitialDirectory = workspace.RootPath,
            AddExtension = true,
            DefaultExt = ".zip",
            OverwritePrompt = true
        };

        if (dialog.ShowDialog() != true)
        {
            return null;
        }

        if (IsZipFileName(dialog.FileName))
        {
            await WriteContextPackageZipAsync(
                dialog.FileName,
                workspace,
                originalRequest,
                files,
                "ZIP wurde im Speicherdialog gewählt.",
                cancellationToken);
        }
        else
        {
            var document = await BuildAsync(
                workspace,
                originalRequest,
                files,
                cancellationToken);

            await WriteDocumentToFileAsync(
                dialog.FileName,
                document,
                cancellationToken);
        }

        Process.Start(new ProcessStartInfo
        {
            FileName = "explorer.exe",
            Arguments = $"/select,\"{dialog.FileName}\"",
            UseShellExecute = true
        });

        return dialog.FileName;
    }

    internal Task WriteContextPackageZipAsync(
        string fileName,
        WorkspaceProfile workspace,
        string originalRequest,
        IReadOnlyList<WorkspaceFile> files,
        string decisionReason,
        CancellationToken cancellationToken = default) =>
        WriteContextPackageZipAsync(
            fileName,
            workspace,
            originalRequest,
            files,
            decisionReason,
            directoryMetadata: null,
            cancellationToken);

    internal async Task WriteContextPackageZipAsync(
        string fileName,
        WorkspaceProfile workspace,
        string originalRequest,
        IReadOnlyList<WorkspaceFile> files,
        string decisionReason,
        ContextDirectoryExportMetadata? directoryMetadata,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(originalRequest);
        ArgumentNullException.ThrowIfNull(files);
        ArgumentException.ThrowIfNullOrWhiteSpace(decisionReason);

        EnsureExportable(workspace, files);

        var git = await _gitStatusService.GetContextSummaryAsync(workspace.RootPath, cancellationToken);

        await WriteContextPackageZipCoreAsync(
            fileName,
            workspace,
            originalRequest,
            files,
            decisionReason,
            git,
            projectMap: null,
            fileIndex: null,
            cancellationToken,
            directoryMetadata);
    }

    internal Task WriteFullSolutionSnapshotZipAsync(
        string fileName,
        WorkspaceProfile workspace,
        WorkspaceIndex index,
        GitContextSummary? git,
        AssistantGuidance? guidance,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(index);

        if (!IsZipFileName(fileName))
        {
            throw new InvalidOperationException(
                "Ein vollständiger Solution Snapshot muss als ZIP geschrieben werden.");
        }

        if (index.Files.Count == 0)
        {
            throw new InvalidOperationException(
                "Ein vollständiger Solution Snapshot benötigt mindestens eine indexierte Datei.");
        }

        EnsureExportable(workspace, index.Files);

        var projectMap = SolutionOverviewFormatter.FormatProjectMap(
            workspace,
            index,
            git,
            guidance);
        var fileIndex = SolutionOverviewFormatter.FormatFileIndex(
            workspace,
            index,
            git);

        return WriteContextPackageZipCoreAsync(
            fileName,
            workspace,
            "Vollständiger Solution Snapshot",
            index.Files,
            "Vollständige Solution Snapshots werden immer als ZIP ausgegeben.",
            git,
            projectMap,
            fileIndex,
            cancellationToken);
    }

    private async Task WriteContextPackageZipCoreAsync(
        string fileName,
        WorkspaceProfile workspace,
        string originalRequest,
        IReadOnlyList<WorkspaceFile> files,
        string decisionReason,
        GitContextSummary? git,
        string? projectMap,
        string? fileIndex,
        CancellationToken cancellationToken,
        ContextDirectoryExportMetadata? directoryMetadata = null)
    {
        var targetPath = Path.GetFullPath(fileName);
        var targetDirectory = Path.GetDirectoryName(targetPath);
        if (string.IsNullOrWhiteSpace(targetDirectory))
        {
            throw new InvalidOperationException(
                $"Das Zielverzeichnis für '{fileName}' konnte nicht bestimmt werden.");
        }

        Directory.CreateDirectory(targetDirectory);

        var temporaryPath = Path.Combine(
            targetDirectory,
            "." + Path.GetFileName(targetPath) + "." + Guid.NewGuid().ToString("N") + ".tmp");

        try
        {
            var createdAt = DateTimeOffset.Now;
            var manifestFiles = new List<ContextZipManifestFile>(files.Count);
            var usedEntryNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            await using (var fileStream = new FileStream(
                temporaryPath,
                FileMode.CreateNew,
                FileAccess.ReadWrite,
                FileShare.None,
                bufferSize: 81920,
                useAsync: true))
            using (var archive = new ZipArchive(
                fileStream,
                ZipArchiveMode.Create,
                leaveOpen: false,
                entryNameEncoding: new UTF8Encoding(false)))
            {
                foreach (var file in files.OrderBy(
                    file => file.RelativePath,
                    StringComparer.OrdinalIgnoreCase))
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    var entryName = CreateSourceEntryName(file.RelativePath);
                    if (!usedEntryNames.Add(entryName))
                    {
                        throw new InvalidOperationException(
                            $"Der ZIP-Pfad '{entryName}' ist mehrfach vorhanden.");
                    }

                    byte[] bytes;
                    try
                    {
                        bytes = await File.ReadAllBytesAsync(
                            file.AbsolutePath,
                            cancellationToken);
                    }
                    catch (Exception exception) when (
                        exception is IOException or UnauthorizedAccessException)
                    {
                        throw new InvalidOperationException(
                            $"Die Datei '{file.RelativePath}' konnte nicht vollständig gelesen werden: {exception.Message}",
                            exception);
                    }

                    var entry = archive.CreateEntry(
                        entryName,
                        CompressionLevel.Optimal);
                    await using (var entryStream = entry.Open())
                    {
                        await entryStream.WriteAsync(bytes, cancellationToken);
                    }

                    var analysis = AnalyzeFile(bytes);
                    manifestFiles.Add(new ContextZipManifestFile(
                        file.RelativePath.Replace('\\', '/'),
                        Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant(),
                        bytes.LongLength,
                        analysis.Encoding,
                        analysis.LineEnding));
                }

                if (projectMap is not null)
                {
                    await WriteTextEntryAsync(
                        archive,
                        "project-map.md",
                        projectMap,
                        cancellationToken);
                }

                if (fileIndex is not null)
                {
                    await WriteTextEntryAsync(
                        archive,
                        "file-index.md",
                        fileIndex,
                        cancellationToken);
                }

                var manifest = new ContextZipManifest(
                    "ChatABC.Context/1.0",
                    workspace.WorkspaceId,
                    workspace.DisplayName,
                    workspace.RootPath,
                    string.IsNullOrWhiteSpace(workspace.PreferredSolutionPath)
                        ? null
                        : Path.GetFileName(workspace.PreferredSolutionPath),
                    git?.Branch ?? "(kein Git-Repository)",
                    git?.Commit ?? "(nicht verfügbar)",
                    git?.IsWorkingTreeClean,
                    originalRequest,
                    "ZIP",
                    decisionReason,
                    createdAt,
                    manifestFiles,
                    directoryMetadata);

                var manifestJson = JsonSerializer.Serialize(
                    manifest,
                    ManifestJsonOptions);
                var manifestMarkdown = BuildZipManifestMarkdown(manifest);

                await WriteTextEntryAsync(
                    archive,
                    "manifest.json",
                    manifestJson,
                    cancellationToken);
                await WriteTextEntryAsync(
                    archive,
                    "manifest.md",
                    manifestMarkdown,
                    cancellationToken);
            }

            File.Move(temporaryPath, targetPath, overwrite: true);
        }
        catch
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }

            throw;
        }
    }

    internal static async Task WriteDocumentToFileAsync(
        string fileName,
        string document,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        ArgumentNullException.ThrowIfNull(document);

        if (IsZipFileName(fileName))
        {
            await WriteZipAsync(fileName, document, cancellationToken);
            return;
        }

        await File.WriteAllTextAsync(
            fileName,
            document,
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            cancellationToken);
    }

    internal static string CreateZipEntryName(string fileName)
    {
        var withoutZipExtension = Path.GetFileNameWithoutExtension(fileName);
        if (string.IsNullOrWhiteSpace(withoutZipExtension))
        {
            return "chatabc.context.md";
        }

        return withoutZipExtension.EndsWith(".md", StringComparison.OrdinalIgnoreCase)
            ? withoutZipExtension
            : withoutZipExtension + ".md";
    }

    internal static bool IsZipFileName(string fileName) =>
        string.Equals(Path.GetExtension(fileName), ".zip", StringComparison.OrdinalIgnoreCase);

    internal static DirectoryContextResolution ResolveDirectories(
        WorkspaceProfile workspace,
        IReadOnlyList<string> requestedDirectories,
        Func<string, FileAttributes>? attributesProvider = null)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(requestedDirectories);

        attributesProvider ??= File.GetAttributes;
        var root = Path.GetFullPath(workspace.RootPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var files = new List<WorkspaceFile>();
        var requested = new List<string>();
        var skipped = new List<ContextDirectorySkippedEntry>();
        var seenFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        long totalBytes = 0;

        foreach (var rawDirectory in requestedDirectories)
        {
            var cleaned = CleanDirectoryRequest(rawDirectory);
            if (string.IsNullOrWhiteSpace(cleaned))
            {
                throw new InvalidOperationException("DIRECTORIES: enthält einen leeren Verzeichnispfad.");
            }
            if (Path.IsPathFullyQualified(cleaned))
            {
                throw new InvalidOperationException($"DIRECTORIES: '{rawDirectory}' muss relativ zum Workspace-Root angegeben werden.");
            }

            string fullDirectory;
            try
            {
                fullDirectory = Path.GetFullPath(Path.Combine(root, cleaned.Replace('/', Path.DirectorySeparatorChar)));
            }
            catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
            {
                throw new InvalidOperationException($"DIRECTORIES: ungültiger Pfad '{rawDirectory}'.", exception);
            }

            if (!IsPathInsideRoot(root, fullDirectory))
            {
                throw new InvalidOperationException($"DIRECTORIES: '{rawDirectory}' liegt außerhalb des Workspace-Roots.");
            }
            if (!Directory.Exists(fullDirectory))
            {
                throw new InvalidOperationException($"DIRECTORIES: Verzeichnis '{rawDirectory}' wurde nicht gefunden.");
            }
            EnsureNoReparsePointInRequestedPath(root, fullDirectory, attributesProvider, rawDirectory);

            var relativeDirectory = NormalizeRelativePath(Path.GetRelativePath(root, fullDirectory));
            if (!requested.Contains(relativeDirectory, StringComparer.OrdinalIgnoreCase))
            {
                requested.Add(relativeDirectory);
            }

            var pending = new Stack<string>();
            pending.Push(fullDirectory);
            while (pending.Count > 0)
            {
                var current = pending.Pop();
                IEnumerable<string> childDirectories;
                IEnumerable<string> childFiles;
                try
                {
                    childDirectories = Directory.EnumerateDirectories(current).OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToArray();
                    childFiles = Directory.EnumerateFiles(current).OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToArray();
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                {
                    skipped.Add(new ContextDirectorySkippedEntry(
                        NormalizeRelativePath(Path.GetRelativePath(root, current)),
                        $"Verzeichnis nicht lesbar: {exception.Message}"));
                    continue;
                }

                foreach (var childDirectory in childDirectories)
                {
                    var relative = NormalizeRelativePath(Path.GetRelativePath(root, childDirectory));
                    var name = Path.GetFileName(childDirectory);
                    if (DirectoryExportSkippedDirectoryNames.Contains(name))
                    {
                        skipped.Add(new ContextDirectorySkippedEntry(relative, "Standardmäßig ausgeschlossenes Build-/Tool-/VCS-Verzeichnis."));
                        continue;
                    }
                    if ((attributesProvider(childDirectory) & FileAttributes.ReparsePoint) != 0)
                    {
                        skipped.Add(new ContextDirectorySkippedEntry(relative, "Reparse-/Symlink-Verzeichnis wird nicht verfolgt."));
                        continue;
                    }
                    pending.Push(childDirectory);
                }

                foreach (var childFile in childFiles)
                {
                    var relative = NormalizeRelativePath(Path.GetRelativePath(root, childFile));
                    if ((attributesProvider(childFile) & FileAttributes.ReparsePoint) != 0)
                    {
                        skipped.Add(new ContextDirectorySkippedEntry(relative, "Reparse-/Symlink-Datei wird nicht verfolgt."));
                        continue;
                    }
                    if (SensitiveFilePolicy.IsBlocked(relative))
                    {
                        skipped.Add(new ContextDirectorySkippedEntry(relative, "Sensible Datei ist für Kontext-Exporte gesperrt."));
                        continue;
                    }
                    if (!FileTypeCatalog.IsSupportedTextFile(relative))
                    {
                        skipped.Add(new ContextDirectorySkippedEntry(relative, "Kein unterstützter Quell-/Textkontext."));
                        continue;
                    }

                    var canonicalFile = Path.GetFullPath(childFile);
                    if (!seenFiles.Add(canonicalFile))
                    {
                        skipped.Add(new ContextDirectorySkippedEntry(relative, "Duplikat; Datei wurde bereits über FILES/DIRECTORIES aufgelöst."));
                        continue;
                    }

                    var info = new FileInfo(canonicalFile);
                    files.Add(new WorkspaceFile(canonicalFile, relative, info.Name, info.Length));
                    totalBytes += info.Length;
                    if (files.Count > DirectoryExportMaxFiles || totalBytes > DirectoryExportMaxBytes)
                    {
                        throw new InvalidOperationException(
                            $"DIRECTORIES: Exportlimit überschritten. Maximum: {DirectoryExportMaxFiles} Dateien bzw. {DirectoryExportMaxBytes} Bytes. " +
                            $"Aktuell aufgelöst: {files.Count} Dateien, {totalBytes} Bytes. Es wurde keine Teilmenge erzeugt.");
                    }
                }
            }
        }

        var metadata = new ContextDirectoryExportMetadata(
            requested,
            files.Select(file => file.RelativePath).OrderBy(path => path, StringComparer.OrdinalIgnoreCase).ToArray(),
            skipped.OrderBy(item => item.Path, StringComparer.OrdinalIgnoreCase).ToArray(),
            files.Count,
            totalBytes);
        return new DirectoryContextResolution(files, metadata);
    }

    private static void EnsureNoReparsePointInRequestedPath(
        string root,
        string fullDirectory,
        Func<string, FileAttributes> attributesProvider,
        string requestedDirectory)
    {
        var current = fullDirectory;
        while (!string.Equals(current, root, StringComparison.OrdinalIgnoreCase))
        {
            if ((attributesProvider(current) & FileAttributes.ReparsePoint) != 0)
            {
                throw new InvalidOperationException(
                    $"DIRECTORIES: '{requestedDirectory}' enthält einen Reparse-/Symlink-Pfad und wird nicht aufgelöst.");
            }
            var parent = Directory.GetParent(current)?.FullName;
            if (string.IsNullOrWhiteSpace(parent) || !IsPathInsideRoot(root, parent))
            {
                break;
            }
            current = parent;
        }
    }

    private static bool IsPathInsideRoot(string root, string path)
    {
        var relative = Path.GetRelativePath(root, path);
        return relative != ".." &&
               !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal) &&
               !relative.StartsWith(".." + Path.AltDirectorySeparatorChar, StringComparison.Ordinal) &&
               !Path.IsPathFullyQualified(relative);
    }

    private static string CleanDirectoryRequest(string value)
    {
        var cleaned = value.Trim().Trim('`', '"', '\'', ' ', '\t').Replace('\\', '/');
        while (cleaned.StartsWith("./", StringComparison.Ordinal)) cleaned = cleaned[2..];
        return cleaned.Trim('/');
    }

    private static string NormalizeRelativePath(string value) =>
        value.Replace('\\', '/').TrimStart('/');

    private void EnsureExportable(
        WorkspaceProfile workspace,
        IReadOnlyList<WorkspaceFile> files)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(files);

        _workspaceGuard.EnsureFilesBelongToWorkspace(workspace, files);

        var blockedFile = files.FirstOrDefault(file =>
            SensitiveFilePolicy.IsBlocked(file.RelativePath));
        if (blockedFile is not null)
        {
            throw new InvalidOperationException(
                $"Die sensible Datei '{blockedFile.RelativePath}' ist für Kontext-Exporte gesperrt.");
        }
    }

    private static string CreateSourceEntryName(string relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath) ||
            Path.IsPathRooted(relativePath))
        {
            throw new InvalidOperationException(
                $"Unsicherer relativer ZIP-Pfad: '{relativePath}'.");
        }

        var normalized = relativePath.Replace('\\', '/');
        var segments = normalized.Split(
            '/',
            StringSplitOptions.RemoveEmptyEntries);

        if (segments.Length == 0 ||
            segments.Any(segment =>
                segment is "." or ".." ||
                segment.Contains(':', StringComparison.Ordinal)))
        {
            throw new InvalidOperationException(
                $"Unsicherer relativer ZIP-Pfad: '{relativePath}'.");
        }

        return "files/" + string.Join('/', segments);
    }

    private static async Task WriteTextEntryAsync(
        ZipArchive archive,
        string entryName,
        string content,
        CancellationToken cancellationToken)
    {
        var entry = archive.CreateEntry(
            entryName,
            CompressionLevel.Optimal);
        await using var stream = entry.Open();
        await using var writer = new StreamWriter(
            stream,
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

        await writer.WriteAsync(content.AsMemory(), cancellationToken);
        await writer.FlushAsync(cancellationToken);
    }

    private static string BuildZipManifestMarkdown(
        ContextZipManifest manifest)
    {
        var builder = new StringBuilder();
        builder.AppendLine("# Chat ABC Context Package");
        builder.AppendLine();
        builder.AppendLine($"- Ausgabe: `{manifest.Output}`");
        builder.AppendLine($"- Grund: {manifest.DecisionReason}");
        builder.AppendLine($"- Erstellt: {manifest.CreatedAt:yyyy-MM-dd HH:mm:ss zzz}");
        builder.AppendLine($"- Dateien: {manifest.Files.Count}");
        builder.AppendLine($"- Gesamtgröße: {manifest.Files.Sum(file => file.Size)} Bytes");
        builder.AppendLine();
        builder.AppendLine("## Verbindliches Änderungsziel");
        builder.AppendLine();
        builder.AppendLine($"- Workspace-ID: `{manifest.WorkspaceId}`");
        builder.AppendLine($"- Workspace: `{manifest.WorkspaceName}`");
        builder.AppendLine($"- Repository-Root: `{manifest.RepositoryRoot}`");
        builder.AppendLine($"- Solution/Projekt: `{manifest.Solution ?? "(keine bevorzugte Solution)"}`");
        builder.AppendLine($"- Branch: `{manifest.Branch}`");
        builder.AppendLine($"- Commit: `{manifest.Commit}`");
        builder.AppendLine(
            $"- Working Tree: {(manifest.WorkingTreeClean is null ? "(nicht verfügbar)" : manifest.WorkingTreeClean.Value ? "sauber" : "unrein")}");
        builder.AppendLine();
        builder.AppendLine("## Ursprüngliche Chat-Anforderung");
        builder.AppendLine();
        AppendFencedBlock(builder, "text", manifest.OriginalRequest.Trim());
        builder.AppendLine();
        builder.AppendLine("## Dateimanifest");
        builder.AppendLine();
        builder.AppendLine("| Pfad | Bytes | SHA-256 | Encoding | Zeilenenden |");
        builder.AppendLine("|---|---:|---|---|---|");

        foreach (var file in manifest.Files)
        {
            builder.AppendLine(
                $"| `{EscapeTableCell(file.Path)}` | {file.Size} | `{file.Sha256}` | " +
                $"`{file.Encoding}` | `{file.LineEnding}` |");
        }

        if (manifest.DirectorySelection is not null)
        {
            builder.AppendLine();
            builder.AppendLine("## DIRECTORIES-Auflösung");
            builder.AppendLine();
            builder.AppendLine($"- Angeforderte Verzeichnisse: {manifest.DirectorySelection.RequestedDirectories.Count}");
            builder.AppendLine($"- Aufgelöste Dateien: {manifest.DirectorySelection.FileCount}");
            builder.AppendLine($"- Gesamtgröße der Verzeichnisdateien: {manifest.DirectorySelection.TotalBytes} Bytes");
            builder.AppendLine();
            builder.AppendLine("### Angeforderte Verzeichnisse");
            foreach (var directory in manifest.DirectorySelection.RequestedDirectories)
            {
                builder.AppendLine($"- `{EscapeTableCell(directory)}`");
            }
            builder.AppendLine();
            builder.AppendLine("### Daraus aufgelöste Dateien");
            foreach (var file in manifest.DirectorySelection.ResolvedFiles)
            {
                builder.AppendLine($"- `{EscapeTableCell(file)}`");
            }
            builder.AppendLine();
            builder.AppendLine("### Übersprungen");
            if (manifest.DirectorySelection.SkippedEntries.Count == 0)
            {
                builder.AppendLine("- Keine.");
            }
            else
            {
                foreach (var skipped in manifest.DirectorySelection.SkippedEntries)
                {
                    builder.AppendLine($"- `{EscapeTableCell(skipped.Path)}` — {skipped.Reason}");
                }
            }
        }

        builder.AppendLine();
        builder.AppendLine(
            manifest.Files.Count == 0
                ? "Dieses Kontextpaket enthält keine Originaldateien."
                : "Die Originaldateien liegen bytegenau unter `files/` mit ihren relativen Pfaden.");
        return builder.ToString();
    }

    private static ContextFileAnalysis AnalyzeFile(byte[] bytes)
    {
        Encoding encoding;
        var preambleLength = 0;
        string encodingName;

        if (bytes.AsSpan().StartsWith(new byte[] { 0x00, 0x00, 0xFE, 0xFF }))
        {
            encoding = new UTF32Encoding(
                bigEndian: true,
                byteOrderMark: true,
                throwOnInvalidCharacters: true);
            preambleLength = 4;
            encodingName = "utf-32-be-bom";
        }
        else if (bytes.AsSpan().StartsWith(new byte[] { 0xFF, 0xFE, 0x00, 0x00 }))
        {
            encoding = new UTF32Encoding(
                bigEndian: false,
                byteOrderMark: true,
                throwOnInvalidCharacters: true);
            preambleLength = 4;
            encodingName = "utf-32-le-bom";
        }
        else if (bytes.AsSpan().StartsWith(new byte[] { 0xEF, 0xBB, 0xBF }))
        {
            encoding = new UTF8Encoding(
                encoderShouldEmitUTF8Identifier: true,
                throwOnInvalidBytes: true);
            preambleLength = 3;
            encodingName = "utf-8-bom";
        }
        else if (bytes.AsSpan().StartsWith(new byte[] { 0xFE, 0xFF }))
        {
            encoding = new UnicodeEncoding(
                bigEndian: true,
                byteOrderMark: true,
                throwOnInvalidBytes: true);
            preambleLength = 2;
            encodingName = "utf-16-be-bom";
        }
        else if (bytes.AsSpan().StartsWith(new byte[] { 0xFF, 0xFE }))
        {
            encoding = new UnicodeEncoding(
                bigEndian: false,
                byteOrderMark: true,
                throwOnInvalidBytes: true);
            preambleLength = 2;
            encodingName = "utf-16-le-bom";
        }
        else
        {
            encoding = new UTF8Encoding(
                encoderShouldEmitUTF8Identifier: false,
                throwOnInvalidBytes: true);
            encodingName = "utf-8";
        }

        try
        {
            var text = encoding.GetString(
                bytes,
                preambleLength,
                bytes.Length - preambleLength);
            return new ContextFileAnalysis(
                encodingName,
                DetectLineEnding(text));
        }
        catch (DecoderFallbackException)
        {
            return new ContextFileAnalysis(
                "binary-or-unknown",
                "binary-or-unknown");
        }
    }

    private static string DetectLineEnding(string text)
    {
        var hasCrLf = false;
        var hasLf = false;
        var hasCr = false;

        for (var index = 0; index < text.Length; index++)
        {
            if (text[index] == '\r')
            {
                if (index + 1 < text.Length && text[index + 1] == '\n')
                {
                    hasCrLf = true;
                    index++;
                }
                else
                {
                    hasCr = true;
                }
            }
            else if (text[index] == '\n')
            {
                hasLf = true;
            }
        }

        var kinds = (hasCrLf ? 1 : 0) + (hasLf ? 1 : 0) + (hasCr ? 1 : 0);
        if (kinds > 1) return "Mixed";
        if (hasCrLf) return "CRLF";
        if (hasLf) return "LF";
        if (hasCr) return "CR";
        return "None";
    }

    private static void AppendFencedBlock(
        StringBuilder builder,
        string language,
        string content)
    {
        var longestRun = GetLongestBacktickRun(content);
        var fence = new string('`', Math.Max(3, longestRun + 1));

        builder.Append(fence);
        builder.AppendLine(language);
        builder.AppendLine(content);
        builder.AppendLine(fence);
    }

    private static int GetLongestBacktickRun(string content)
    {
        var longest = 0;
        var current = 0;

        foreach (var character in content)
        {
            if (character == '`')
            {
                current++;
                longest = Math.Max(longest, current);
            }
            else
            {
                current = 0;
            }
        }

        return longest;
    }

    private static string EscapeTableCell(string value) =>
        value.Replace("|", "\\|", StringComparison.Ordinal);

    private static async Task WriteZipAsync(
        string fileName,
        string document,
        CancellationToken cancellationToken)
    {
        await using var fileStream = new FileStream(
            fileName,
            FileMode.Create,
            FileAccess.ReadWrite,
            FileShare.None);

        using var archive = new ZipArchive(
            fileStream,
            ZipArchiveMode.Create,
            leaveOpen: false);

        var entry = archive.CreateEntry(
            CreateZipEntryName(fileName),
            CompressionLevel.Optimal);

        await using var entryStream = entry.Open();
        await using var writer = new StreamWriter(
            entryStream,
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));

        await writer.WriteAsync(document);
        await writer.FlushAsync(cancellationToken);
    }

    private static string SanitizeFileName(string value)
    {
        var invalidCharacters = Path.GetInvalidFileNameChars();
        return string.Concat(
            value.Select(character =>
                invalidCharacters.Contains(character) ? '_' : character));
    }

    private sealed record ContextZipManifest(
        string Protocol,
        string WorkspaceId,
        string WorkspaceName,
        string RepositoryRoot,
        string? Solution,
        string Branch,
        string Commit,
        bool? WorkingTreeClean,
        string OriginalRequest,
        string Output,
        string DecisionReason,
        DateTimeOffset CreatedAt,
        IReadOnlyList<ContextZipManifestFile> Files,
        ContextDirectoryExportMetadata? DirectorySelection);

    private sealed record ContextZipManifestFile(
        string Path,
        string Sha256,
        long Size,
        string Encoding,
        string LineEnding);

    private sealed record ContextFileAnalysis(
        string Encoding,
        string LineEnding);

    internal sealed record DirectoryContextResolution(
        IReadOnlyList<WorkspaceFile> Files,
        ContextDirectoryExportMetadata Metadata);
}
