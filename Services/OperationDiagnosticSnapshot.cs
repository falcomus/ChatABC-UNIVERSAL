using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using ChatABC.Models;

namespace ChatABC.Services;

// In-memory evidence owned by one existing Apply invocation, never a second
// pipeline. All capture/formatting is best-effort and cannot fail the operation.
internal sealed class OperationDiagnosticSnapshot
{
    internal const int ListLimit = 12;
    private const string Unavailable = "NOT AVAILABLE";
    private readonly string _workspaceId;
    private readonly string _root;
    private readonly string _operation;
    private readonly string? _requestedPackage;
    private string? _packageSource;
    private string? _packageSha256;
    private readonly List<string> _targets = new();
    private readonly List<string> _sources = new();
    private readonly List<string> _warnings = new();
    private int _targetsTotal, _sourcesTotal, _warningsTotal;
    private bool _targetsComplete, _captureFailed, _truncated, _filtered;
    private string? _currentStage, _lastSuccessful, _failedStage, _errorCode, _errorMessage, _emptyReason;

    internal string CorrelationId { get; } = Guid.NewGuid().ToString("N");

    internal OperationDiagnosticSnapshot(WorkspaceProfile workspace, string operation, string? requestedPackage)
    {
        _workspaceId = workspace.WorkspaceId;
        _root = workspace.RootPath;
        _operation = operation;
        _requestedPackage = requestedPackage;
    }

    private void Capture(Action action)
    {
        try { action(); } catch { _captureFailed = true; }
    }

    internal void Begin(string stage) => Capture(() => _currentStage = stage);
    internal void Succeed() => Capture(() =>
    {
        if (_currentStage != _failedStage) _lastSuccessful = _currentStage;
    });
    internal void StageWarning(string controlledMessage) => Capture(() =>
    {
        _failedStage ??= _currentStage;
        Warning(controlledMessage);
    });
    internal void Fail(string code, string controlledMessage) => Capture(() =>
    {
        // Preserve the original failed stage when rollback subsequently succeeds.
        _failedStage ??= _currentStage;
        _errorCode ??= code;
        _errorMessage ??= controlledMessage;
    });
    internal void Empty(string reason) => Capture(() => _emptyReason = reason);
    internal void TargetsComplete() => Capture(() => _targetsComplete = true);
    internal void PackageSource(string path, string? observedHash = null) => Capture(() =>
    {
        if (path.Any(char.IsControl) || path.Contains('=') || path.Contains('?') || SensitiveFilePolicy.IsBlocked(path))
        { _filtered = true; return; }
        _packageSource = Text(path);
        _packageSha256 = Hash(observedHash);
    });
    internal void Warning(string controlledMessage) => Capture(() => Add(_warnings, ref _warningsTotal, controlledMessage));
    internal void RollbackFailed() => Capture(() =>
    {
        _failedStage = _currentStage;
        _errorCode = "ROLLBACK_FAILED";
        _errorMessage = "The existing rollback could not fully restore the targets.";
    });

    internal void Target(string relativePath) => Capture(() =>
    {
        if (!IsWorkspacePath(relativePath)) { _filtered = true; return; }
        Add(_targets, ref _targetsTotal, relativePath);
    });

    internal void Source(string type, string path, string? observedHash = null) => Capture(() =>
    {
        if (!IsWorkspacePath(path)) { _filtered = true; return; }
        Add(_sources, ref _sourcesTotal, $"TYPE: {type}; PATH: {path}; SHA256: {Hash(observedHash)}; STAGE: {Text(_currentStage)}");
    });

    internal void SourceBytes(string type, string path, byte[] bytes) => Capture(() =>
        Source(type, path, Convert.ToHexString(SHA256.HashData(bytes))));

    private bool IsWorkspacePath(string relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath) || relativePath.Any(char.IsControl) ||
            Path.IsPathRooted(relativePath) || relativePath.Contains(':') ||
            relativePath.Replace('\\', '/').Split('/').Any(segment => segment is ".." or "." or "") ||
            SensitiveFilePolicy.IsBlocked(relativePath)) return false;
        var root = Path.GetFullPath(_root).TrimEnd('\\', '/') + Path.DirectorySeparatorChar;
        return Path.GetFullPath(Path.Combine(_root, relativePath)).StartsWith(root, StringComparison.OrdinalIgnoreCase);
    }

    private void Add(List<string> items, ref int total, string value)
    {
        total++;
        if (items.Count < ListLimit) items.Add(Text(value));
        else _truncated = true;
    }

    private string Text(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return Unavailable;
        var text = value.Replace('\r', ' ').Replace('\n', ' ').Replace('\t', ' ');
        if (text.Length <= 512) return text;
        _truncated = true;
        return text[..512];
    }

    private static string Hash(string? value) => value is { Length: 64 } && value.All(Uri.IsHexDigit)
        ? value.ToUpperInvariant() : Unavailable;

    private string PackageScope()
    {
        var path = _requestedPackage?.Trim().Trim('"');
        // Only the package operand, never the raw clipboard or manifest metadata.
        if (string.IsNullOrWhiteSpace(path)) return Unavailable;
        if (path.Any(char.IsControl) || path.Contains('=') || path.Contains('?') ||
            !(path.EndsWith(".chatabc-change.zip", StringComparison.OrdinalIgnoreCase) ||
              path.EndsWith(".chatabc-update.zip", StringComparison.OrdinalIgnoreCase)))
        { _filtered = true; return Unavailable; }
        return Text(path);
    }

    internal string AppendTo(string markdown, string operationStatus, string semanticStatus)
    {
        try
        {
            var requested = PackageScope();
            if (semanticStatus == "OK") { Begin("RESULT"); Succeed(); }
            else if (semanticStatus == "FAILED" && _errorCode is null)
                Fail(operationStatus, "The existing apply operation failed; see its result details.");
            else if (semanticStatus == "INVALID" && _errorCode is null)
                Fail(operationStatus, "The existing preflight rejected the package or file state; see its result details.");
            var builder = new StringBuilder();
            builder.AppendLine("DIAGNOSTIC-SNAPSHOT:");
            builder.AppendLine($"CORRELATION-ID: {CorrelationId}");
            builder.AppendLine($"CAPTURED-AT: {DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", CultureInfo.InvariantCulture)}");
            builder.AppendLine($"WORKSPACE-ID: {Text(_workspaceId)}");
            builder.AppendLine($"OPERATION: {_operation}");
            builder.AppendLine($"STATUS: {semanticStatus}");
            builder.AppendLine($"OPERATION-STATUS: {operationStatus}");
            builder.AppendLine($"LAST-SUCCESSFUL-STAGE: {Text(_lastSuccessful)}");
            builder.AppendLine($"FAILED-STAGE: {Text(_failedStage)}");
            builder.AppendLine($"EMPTY-REASON: {Text(_emptyReason)}");
            builder.AppendLine($"COMPLETE: {(_targetsComplete && !_captureFailed && !_truncated && !_filtered ? "YES" : "NO")}");
            builder.AppendLine($"TRUNCATED: {(_truncated ? "YES" : "NO")}");
            builder.AppendLine("REQUESTED-SCOPE:");
            builder.AppendLine($"PACKAGE: {requested}");
            builder.AppendLine("RESOLVED-TARGETS:");
            builder.AppendLine($"ITEMS-TOTAL: {(_targetsComplete ? _targetsTotal.ToString(CultureInfo.InvariantCulture) : Unavailable)}");
            builder.AppendLine($"ITEMS-INCLUDED: {_targets.Count}");
            builder.AppendLine(_targets.Count == 0 ? Unavailable : string.Join(Environment.NewLine, _targets.Select(path => "- " + path)));
            builder.AppendLine("SOURCES:");
            builder.AppendLine($"TYPE: WORKSPACE; ID: {Text(_workspaceId)}");
            builder.AppendLine(_packageSource is null ? "PACKAGE-SOURCE: NOT AVAILABLE" : $"TYPE: PACKAGE; PATH: {_packageSource}; SHA256: {Hash(_packageSha256)}");
            builder.AppendLine($"ITEMS-TOTAL: {_sourcesTotal}; ITEMS-INCLUDED: {_sources.Count}");
            builder.AppendLine(_sources.Count == 0 ? Unavailable : string.Join(Environment.NewLine, _sources));
            builder.AppendLine($"SOURCES-STATUS: {(_filtered ? "FILTERED" : _sources.Count == 0 ? Unavailable : "OK")}");
            builder.AppendLine("WARNINGS:");
            builder.AppendLine($"ITEMS-TOTAL: {_warningsTotal}; ITEMS-INCLUDED: {_warnings.Count}");
            builder.AppendLine(_warnings.Count == 0 ? Unavailable : string.Join(Environment.NewLine, _warnings.Select(w => "- " + w)));
            if (_captureFailed) builder.AppendLine("- DIAGNOSTIC_CAPTURE_INCOMPLETE: Some diagnostic data could not be captured.");
            builder.AppendLine("ERROR:");
            if (_errorCode is null) builder.AppendLine(Unavailable);
            else
            {
                builder.AppendLine($"CODE: {Text(_errorCode)}");
                builder.AppendLine($"MESSAGE: {Text(_errorMessage)}");
            }
            builder.AppendLine("DIRECT-DEPENDENCIES: NOT AVAILABLE");
            var content = builder.ToString().TrimEnd();
            var fence = "```";
            while (content.Contains(fence, StringComparison.Ordinal)) fence += "`";
            return markdown + Environment.NewLine + Environment.NewLine + "## Operation-Diagnose" + Environment.NewLine +
                fence + "text" + Environment.NewLine + content + Environment.NewLine + fence;
        }
        catch
        {
            return markdown + Environment.NewLine + Environment.NewLine +
                $"DIAGNOSTIC-SNAPSHOT:\nCORRELATION-ID: {CorrelationId}\n" +
                $"CAPTURED-AT: {DateTime.UtcNow:O}\nWORKSPACE-ID: {_workspaceId}\nOPERATION: {_operation}\n" +
                "STATUS: NOT AVAILABLE\nLAST-SUCCESSFUL-STAGE: NOT AVAILABLE\nFAILED-STAGE: NOT AVAILABLE\n" +
                "COMPLETE: NO\nTRUNCATED: NO\nREQUESTED-SCOPE: NOT AVAILABLE\nRESOLVED-TARGETS: NOT AVAILABLE\n" +
                "SOURCES: NOT AVAILABLE\nEMPTY-REASON: NOT AVAILABLE\nDIRECT-DEPENDENCIES: NOT AVAILABLE\n" +
                "WARNINGS: DIAGNOSTIC_FORMAT_UNAVAILABLE\nERROR: NOT AVAILABLE";
        }
    }
}
