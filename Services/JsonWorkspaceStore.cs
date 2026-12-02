using System.Text;
using System.Text.Json;
using ChatABC.Models;

namespace ChatABC.Services;

public sealed class JsonWorkspaceStore : IWorkspaceStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    private readonly string _storagePath;
    private WorkspaceCatalog _baseline = WorkspaceCatalog.Empty;

    public JsonWorkspaceStore(string? storagePath = null)
    {
        _storagePath = Path.GetFullPath(storagePath ?? GetDefaultStoragePath());
    }

    public string StoragePath => _storagePath;

    public Task<WorkspaceCatalog> LoadAsync(CancellationToken cancellationToken = default) =>
        Task.Run(() => WithCatalogLock(() => _baseline = ReadCatalog(), cancellationToken), cancellationToken);

    private WorkspaceCatalog ReadCatalog()
    {
        if (!File.Exists(_storagePath))
        {
            return WorkspaceCatalog.Empty;
        }

        try
        {
            using var stream = new FileStream(
                _storagePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                bufferSize: 4096,
                useAsync: true);
            var catalog = JsonSerializer.Deserialize<WorkspaceCatalog>(
                stream,
                SerializerOptions);

            return ValidateAndNormalize(catalog ?? throw new InvalidDataException("Die Workspace-Datei ist leer."));
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException(
                $"Die Workspace-Datei '{_storagePath}' enthält kein gültiges JSON.",
                exception);
        }
    }

    public Task SaveAsync(WorkspaceCatalog catalog, CancellationToken cancellationToken = default) =>
        Task.Run(() => WithCatalogLock(() =>
        {
            SaveCatalog(catalog, cancellationToken);
            return true;
        }, cancellationToken), cancellationToken);

    private T WithCatalogLock<T>(Func<T> action, CancellationToken cancellationToken)
    {
        // Acquisition, synchronous IO and release stay on the same worker thread.
        using var mutex = new Mutex(false, WorkspaceInstanceLease.GetName("Catalog", _storagePath));
        var acquired = false;
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            try { acquired = mutex.WaitOne(TimeSpan.FromSeconds(10)); }
            catch (AbandonedMutexException) { acquired = true; }
            if (!acquired) throw new IOException("Die Workspace-Liste wird gerade von einer anderen Instanz gespeichert. Bitte erneut versuchen.");
            cancellationToken.ThrowIfCancellationRequested();
            return action();
        }
        finally { if (acquired) mutex.ReleaseMutex(); }
    }

    private void SaveCatalog(WorkspaceCatalog catalog, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        var requested = ValidateAndNormalize(catalog);
        var current = ReadCatalog();
        var merged = current.Workspaces.ToDictionary(profile => profile.WorkspaceId, StringComparer.OrdinalIgnoreCase);
        var previous = _baseline.Workspaces.ToDictionary(profile => profile.WorkspaceId, StringComparer.OrdinalIgnoreCase);
        var desired = requested.Workspaces.ToDictionary(profile => profile.WorkspaceId, StringComparer.OrdinalIgnoreCase);
        foreach (var id in previous.Keys.Union(desired.Keys, StringComparer.OrdinalIgnoreCase))
        {
            previous.TryGetValue(id, out var before);
            desired.TryGetValue(id, out var after);
            if (before == after) continue;
            merged.TryGetValue(id, out var latest);
            if (latest != before && latest != after)
                throw new IOException($"Workspace '{id}' wurde zwischenzeitlich von einer anderen Instanz geändert. Liste neu laden und erneut versuchen.");
            if (after is null) merged.Remove(id);
            else merged[id] = after;
        }
        // This is a last-used startup hint, never the live state of other processes.
        var lastUsedId = requested.ActiveWorkspaceId;
        if (lastUsedId is null && _baseline.ActiveWorkspaceId == requested.ActiveWorkspaceId)
            lastUsedId = current.ActiveWorkspaceId;
        if (lastUsedId is not null && !merged.ContainsKey(lastUsedId)) lastUsedId = null;
        var normalized = ValidateAndNormalize(new WorkspaceCatalog(WorkspaceCatalog.CurrentSchemaVersion, lastUsedId, merged.Values.ToList()));
        if (normalized.Workspaces.GroupBy(profile => profile.RootPath, StringComparer.OrdinalIgnoreCase).Any(group => group.Count() > 1))
            throw new IOException("Dieser Workspace-Root wurde bereits mit einer anderen Workspace-ID gespeichert. Liste neu laden und erneut auswählen.");
        var directory = Path.GetDirectoryName(_storagePath)
            ?? throw new InvalidOperationException("Der Workspace-Speicherpfad hat kein Verzeichnis.");
        Directory.CreateDirectory(directory);

        var temporaryPath = Path.Combine(
            directory,
            $".{Path.GetFileName(_storagePath)}.{Guid.NewGuid():N}.tmp");

        try
        {
            var json = JsonSerializer.Serialize(normalized, SerializerOptions);
            cancellationToken.ThrowIfCancellationRequested();
            File.WriteAllText(
                temporaryPath,
                json,
                new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            File.Move(temporaryPath, _storagePath, overwrite: true);
            _baseline = normalized;
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }

    private static WorkspaceCatalog ValidateAndNormalize(WorkspaceCatalog catalog)
    {
        if (catalog.SchemaVersion != WorkspaceCatalog.CurrentSchemaVersion)
        {
            throw new InvalidDataException(
                $"Workspace-Schema {catalog.SchemaVersion} wird nicht unterstützt; erwartet wird {WorkspaceCatalog.CurrentSchemaVersion}.");
        }

        var normalizedProfiles = catalog.Workspaces
            .Select(NormalizeProfile)
            .OrderByDescending(profile => profile.LastUsedAt)
            .ToList();

        var duplicateId = normalizedProfiles
            .GroupBy(profile => profile.WorkspaceId, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault(group => group.Count() > 1)?.Key;
        if (duplicateId is not null)
        {
            throw new InvalidDataException($"Workspace-ID '{duplicateId}' ist mehrfach vorhanden.");
        }

        if (!string.IsNullOrWhiteSpace(catalog.ActiveWorkspaceId) &&
            normalizedProfiles.All(profile => !string.Equals(
                profile.WorkspaceId,
                catalog.ActiveWorkspaceId,
                StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidDataException(
                $"Der aktive Workspace '{catalog.ActiveWorkspaceId}' ist nicht in der Workspace-Liste enthalten.");
        }

        return new WorkspaceCatalog(
            WorkspaceCatalog.CurrentSchemaVersion,
            string.IsNullOrWhiteSpace(catalog.ActiveWorkspaceId) ? null : catalog.ActiveWorkspaceId.Trim(),
            normalizedProfiles);
    }

    private static WorkspaceProfile NormalizeProfile(WorkspaceProfile profile)
    {
        if (string.IsNullOrWhiteSpace(profile.WorkspaceId))
        {
            throw new InvalidDataException("Ein Workspace besitzt keine Workspace-ID.");
        }

        if (string.IsNullOrWhiteSpace(profile.DisplayName))
        {
            throw new InvalidDataException($"Workspace '{profile.WorkspaceId}' besitzt keinen Anzeigenamen.");
        }

        if (string.IsNullOrWhiteSpace(profile.RootPath))
        {
            throw new InvalidDataException($"Workspace '{profile.WorkspaceId}' besitzt keinen Root-Pfad.");
        }

        var rootPath = NormalizePath(profile.RootPath);
        string? solutionPath = null;
        if (!string.IsNullOrWhiteSpace(profile.PreferredSolutionPath))
        {
            solutionPath = NormalizePath(profile.PreferredSolutionPath);
            if (!IsWithinRoot(rootPath, solutionPath))
            {
                throw new InvalidDataException(
                    $"Die bevorzugte Solution von Workspace '{profile.WorkspaceId}' liegt außerhalb des Workspace-Roots.");
            }
        }

        return profile with
        {
            WorkspaceId = profile.WorkspaceId.Trim(),
            DisplayName = profile.DisplayName.Trim(),
            RootPath = rootPath,
            PreferredSolutionPath = solutionPath,
            WorkspaceKey = string.IsNullOrWhiteSpace(profile.WorkspaceKey) ? null : profile.WorkspaceKey.Trim()
        };
    }

    private static string NormalizePath(string path) =>
        Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

    private static bool IsWithinRoot(string rootPath, string candidatePath)
    {
        var relativePath = Path.GetRelativePath(rootPath, candidatePath);
        return !relativePath.Equals("..", StringComparison.Ordinal) &&
               !relativePath.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal) &&
               !Path.IsPathFullyQualified(relativePath);
    }

    private static string GetDefaultStoragePath() => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "ChatABC",
        "workspaces.v1.json");
}
