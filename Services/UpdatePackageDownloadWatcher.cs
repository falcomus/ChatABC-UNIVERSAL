using System.Security.Cryptography;

namespace ChatABC.Services;

public sealed record UpdatePackageDownloadReady(string PackagePath, string Sha256);

public sealed record ChangePackageDownloadReady(string PackagePath, string Sha256);

internal sealed record ScriptDownloadReady(string ScriptPath, string Sha256);

/// <summary>
/// Observes Downloads for completed package and script downloads.
/// The watcher only emits stable candidates; ownership, validation and
/// confirmation remain in the view model.
/// </summary>
public sealed class UpdatePackageDownloadWatcher : IDisposable
{
    // FileSystemWatcher may coalesce, duplicate, or lose events.  Keep only a
    // short-lived in-flight marker here and one offered-content marker. The
    // consumer releases the latter only after an actual completed attempt, so
    // duplicate events do not create duplicate dialogs while a declined package
    // can be deliberately offered again.
    private readonly HashSet<string> _pendingPaths = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _offeredPackages = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _gate = new();
    private FileSystemWatcher? _watcher;
    private CancellationTokenSource? _lifetime;
    private readonly Dictionary<string, FileStamp> _observedPaths = new(StringComparer.OrdinalIgnoreCase);

    private readonly record struct FileStamp(long Length, DateTime LastWriteUtc, DateTime CreationUtc);

    private static FileStamp? ReadStamp(string path)
    {
        var info = new FileInfo(path);
        return info.Exists && (info.Attributes & FileAttributes.ReparsePoint) == 0
            ? new FileStamp(info.Length, info.LastWriteTimeUtc, info.CreationTimeUtc) : null;
    }

    public event EventHandler<UpdatePackageDownloadReady>? PackageReady;

    public event EventHandler<ChangePackageDownloadReady>? ChangePackageReady;

    internal event EventHandler<ScriptDownloadReady>? ScriptReady;

    public void Start(string? downloadsPath = null)
    {
        Stop();
        var path = downloadsPath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "Downloads");
        if (!Directory.Exists(path)) return;

        var lifetime = new CancellationTokenSource();
        _lifetime = lifetime;
        // Existing scripts are not new execution requests. A changed or newly
        // downloaded script is eligible; older scripts use the manual fallback.
        try
        {
            foreach (var script in Directory.EnumerateFiles(path, "*.ps1", SearchOption.TopDirectoryOnly))
                if (ReadStamp(script) is { } stamp) _observedPaths[script] = stamp;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Reconciliation will retry enumeration after startup.
        }

        _watcher = new FileSystemWatcher(path, "*")
        {
            IncludeSubdirectories = false,
            NotifyFilter = NotifyFilters.FileName | NotifyFilters.Size | NotifyFilters.LastWrite
        };
        _watcher.Created += OnCandidateChanged;
        _watcher.Changed += OnCandidateChanged;
        _watcher.Renamed += OnCandidateRenamed;
        _watcher.Error += OnWatcherError;
        _watcher.EnableRaisingEvents = true;

        // A browser can finish a download before Chat ABC starts and Windows is
        // not obliged to replay the corresponding filesystem event.
        _ = ReconcileAsync(path, lifetime.Token);
    }

    public void Stop()
    {
        var lifetime = _lifetime;
        _lifetime = null;
        lifetime?.Cancel();
        if (_watcher is null)
        {
            lifetime?.Dispose();
            return;
        }
        _watcher.EnableRaisingEvents = false;
        _watcher.Created -= OnCandidateChanged;
        _watcher.Changed -= OnCandidateChanged;
        _watcher.Renamed -= OnCandidateRenamed;
        _watcher.Error -= OnWatcherError;
        _watcher.Dispose();
        _watcher = null;
        lock (_gate)
        {
            _pendingPaths.Clear();
            _observedPaths.Clear();
            _offeredPackages.Clear();
        }
        lifetime?.Dispose();
    }

    internal void Release(UpdatePackageDownloadReady package) =>
        ReleaseUpdate(package.Sha256);

    internal void Release(ChangePackageDownloadReady package) =>
        ReleaseChange(package.Sha256);

    internal void ReleaseUpdate(string sha256) =>
        Release(DownloadPackageKind.UpdatePackage, sha256);

    internal void ReleaseChange(string sha256) =>
        Release(DownloadPackageKind.ChangePackage, sha256);

    internal void ReleaseScript(string sha256) =>
        Release(DownloadPackageKind.Script, sha256);

    private void Release(DownloadPackageKind kind, string hash)
    {
        if (string.IsNullOrWhiteSpace(hash)) return;
        lock (_gate) _offeredPackages.Remove($"{kind}:{hash}");
    }

    private void OnCandidateChanged(object sender, FileSystemEventArgs args) =>
        ScheduleFromWatcher(sender, args.FullPath);

    private void OnCandidateRenamed(object sender, RenamedEventArgs args) =>
        ScheduleFromWatcher(sender, args.FullPath);

    private void ScheduleFromWatcher(object sender, string path)
    {
        if (ReferenceEquals(sender, _watcher) && _lifetime is { } lifetime)
        {
            try { ScheduleCandidate(path, lifetime.Token); }
            catch (ObjectDisposedException) { }
        }
    }

    private void OnWatcherError(object sender, ErrorEventArgs args)
    {
        // The independent periodic reconciliation remains active even when
        // FileSystemWatcher loses events or its internal buffer overflows.
    }

    private void ScheduleCandidate(string path, CancellationToken token)
    {
        if (token.IsCancellationRequested || GetPackageKind(path) == DownloadPackageKind.None) return;
        var fullPath = Path.GetFullPath(path);
        try
        {
            var stamp = ReadStamp(fullPath);
            if (stamp is null) return;
            lock (_gate)
            {
                if (token.IsCancellationRequested ||
                    (_observedPaths.TryGetValue(fullPath, out var observed) && observed == stamp.Value) ||
                    !_pendingPaths.Add(fullPath)) return;
            }
            _ = RaiseWhenStableAsync(fullPath, token);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) { }
    }

    private async Task ReconcileAsync(string path, CancellationToken token)
    {
        try
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    foreach (var candidate in Directory.EnumerateFiles(path, "*", SearchOption.TopDirectoryOnly))
                    {
                        if (GetPackageKind(candidate) == DownloadPackageKind.None) continue;
                        existing.Add(candidate);
                        ScheduleCandidate(candidate, token);
                    }
                    lock (_gate)
                        if (!token.IsCancellationRequested)
                            foreach (var oldPath in _observedPaths.Keys.Where(p => !existing.Contains(p)).ToArray())
                                _observedPaths.Remove(oldPath);
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) { }
                await Task.Delay(TimeSpan.FromSeconds(5), token).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
    }

    private async Task RaiseWhenStableAsync(string path, CancellationToken token)
    {
        var kind = GetPackageKind(path);
        if (kind == DownloadPackageKind.None) return;

        string? hash = null;
        FileStamp? completedStamp = null;
        try
        {
            for (var attempt = 0; attempt < 12; attempt++)
            {
                try
                {
                    token.ThrowIfCancellationRequested();
                    var before = ReadStamp(path);
                    if (before is null || before.Value.Length == 0)
                    {
                        await Task.Delay(500, token).ConfigureAwait(false);
                        continue;
                    }

                    await Task.Delay(600, token).ConfigureAwait(false);
                    var after = ReadStamp(path);
                    if (before != after) continue;

                    await using var stream = File.Open(
                        path,
                        FileMode.Open,
                        FileAccess.Read,
                        FileShare.Read);
                    var candidateHash = Convert.ToHexString(await SHA256.HashDataAsync(stream, token).ConfigureAwait(false));
                    if (ReadStamp(path) != after) continue;
                    completedStamp = after;
                    hash = candidateHash;
                    break;
                }
                catch (IOException)
                {
                    await Task.Delay(500, token).ConfigureAwait(false);
                }
                catch (UnauthorizedAccessException)
                {
                    await Task.Delay(500, token).ConfigureAwait(false);
                }
            }

            if (hash is null || completedStamp is null) return;

            lock (_gate)
            {
                if (token.IsCancellationRequested) return;
                _observedPaths[path] = completedStamp.Value;
                if (!_offeredPackages.Add($"{kind}:{hash}")) return;
            }

            if (token.IsCancellationRequested) return;
            if (kind == DownloadPackageKind.Script)
            {
                ScriptReady?.Invoke(this, new ScriptDownloadReady(path, hash));
                return;
            }

            if (kind == DownloadPackageKind.ChangePackage)
            {
                ChangePackageReady?.Invoke(
                    this,
                    new ChangePackageDownloadReady(path, hash));
                return;
            }

            PackageReady?.Invoke(
                this,
                new UpdatePackageDownloadReady(path, hash));
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        finally
        {
            lock (_gate)
                if (!token.IsCancellationRequested) _pendingPaths.Remove(path);
        }
    }

    internal static bool IsChangePackagePath(string path) =>
        GetPackageKind(path) == DownloadPackageKind.ChangePackage;

    private static DownloadPackageKind GetPackageKind(string path)
    {
        var fileName = Path.GetFileName(path);
        if (fileName.EndsWith(".ps1", StringComparison.OrdinalIgnoreCase))
            return DownloadPackageKind.Script;
        if (fileName.StartsWith("CHAT_PATCH_", StringComparison.OrdinalIgnoreCase) &&
            fileName.EndsWith(".chatabc-update.zip", StringComparison.OrdinalIgnoreCase))
        {
            return DownloadPackageKind.UpdatePackage;
        }

        return IsChangePackageFileName(fileName)
            ? DownloadPackageKind.ChangePackage
            : DownloadPackageKind.None;
    }

    private static bool IsChangePackageFileName(string fileName)
    {
        const string marker = ".chatabc-change";
        const string zipExtension = ".zip";
        if (!fileName.EndsWith(zipExtension, StringComparison.OrdinalIgnoreCase)) return false;

        var stem = fileName[..^zipExtension.Length];
        if (stem.EndsWith(marker, StringComparison.OrdinalIgnoreCase)) return true;

        var markerIndex = stem.LastIndexOf(marker, StringComparison.OrdinalIgnoreCase);
        if (markerIndex < 0) return false;

        var duplicateSuffix = stem[(markerIndex + marker.Length)..].Trim();
        if (duplicateSuffix.Length < 3 ||
            duplicateSuffix[0] != '(' ||
            duplicateSuffix[^1] != ')')
        {
            return false;
        }

        return int.TryParse(duplicateSuffix[1..^1], out var duplicateNumber) &&
               duplicateNumber > 0;
    }

    public void Dispose() => Stop();

    private enum DownloadPackageKind
    {
        None,
        UpdatePackage,
        ChangePackage,
        Script
    }
}
