using System.Text.RegularExpressions;
using ChatABC.Models;

namespace ChatABC.Services;

public sealed partial class ExecScriptParser
{
    public const string AddressMarker = "CHAT-ABC-EXEC-SCRIPT:";
    private readonly string _downloadsPath;
    private readonly string _homePath;

    public ExecScriptParser(string downloadsPath)
    {
        _downloadsPath = Path.GetFullPath(downloadsPath)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        _homePath = Directory.GetParent(_downloadsPath)?.FullName ?? _downloadsPath;
    }

    public static bool LooksLikeScriptLaunch(string text) =>
        text.Contains(AddressMarker, StringComparison.OrdinalIgnoreCase);

    public bool TryParse(string text, out ScriptLaunchRequest? request, out string reason)
    {
        request = null;
        reason = string.Empty;

        if (string.IsNullOrWhiteSpace(text))
        {
            reason = "Der Startblock ist leer.";
            return false;
        }

        var addressedText = ExtractAddressedStartBlock(text, out reason);
        if (addressedText is null)
        {
            return false;
        }

        if (ContainsForbiddenContent(addressedText, out reason))
        {
            return false;
        }

        var unblockMatch = UnblockAndRunPattern().Match(addressedText);
        if (unblockMatch.Success)
        {
            var firstPath = unblockMatch.Groups["path"].Value;
            var secondPath = unblockMatch.Groups["runPath"].Value;
            if (!string.Equals(firstPath, secondPath, StringComparison.OrdinalIgnoreCase))
            {
                reason = "Unblock-File und Startbefehl müssen dieselbe Datei verwenden.";
                return false;
            }

            return TryCreateRequest(firstPath, "Unblock-File + direkter Start", out request, out reason);
        }

        var powershellMatch = PowerShellFilePattern().Match(addressedText);
        if (powershellMatch.Success)
        {
            return TryCreateRequest(
                powershellMatch.Groups["path"].Value,
                "powershell.exe -File",
                out request,
                out reason);
        }

        reason = "Der Startblock entspricht keinem freigegebenen Muster.";
        return false;
    }


    private static string? ExtractAddressedStartBlock(string text, out string reason)
    {
        var normalized = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
        var lines = normalized.Split('\n');
        var markerIndexes = lines
            .Select((line, index) => (Line: line.Trim(), Index: index))
            .Where(item => item.Line.Equals(AddressMarker, StringComparison.OrdinalIgnoreCase))
            .Select(item => item.Index)
            .ToArray();

        if (markerIndexes.Length != 1)
        {
            reason = markerIndexes.Length == 0
                ? $"Exec Script wird nur mit dem expliziten Marker '{AddressMarker}' verarbeitet."
                : $"Der Marker '{AddressMarker}' darf genau einmal vorkommen.";
            return null;
        }

        if (lines.Take(markerIndexes[0]).Any(line => !string.IsNullOrWhiteSpace(line)))
        {
            reason = "Vor dem Exec-Script-Marker sind keine weiteren Inhalte erlaubt.";
            return null;
        }

        var startBlock = string.Join("\n", lines.Skip(markerIndexes[0] + 1)).Trim();
        if (string.IsNullOrWhiteSpace(startBlock))
        {
            reason = "Hinter dem Exec-Script-Marker fehlt der Startblock.";
            return null;
        }

        reason = string.Empty;
        return startBlock;
    }
    private bool TryCreateRequest(
        string suppliedPath,
        string sourcePattern,
        out ScriptLaunchRequest? request,
        out string reason)
    {
        request = null;
        reason = string.Empty;

        try
        {
            var expandedPath = HomePrefixPattern().Replace(suppliedPath, _homePath.Replace("\\", "\\\\"), 1);
            if (expandedPath.Contains('$', StringComparison.Ordinal))
            {
                reason = "Nur $HOME als Pfadvariable ist erlaubt.";
                return false;
            }

            var canonicalPath = Path.GetFullPath(expandedPath);
            var relativePath = Path.GetRelativePath(_downloadsPath, canonicalPath);
            if (relativePath.StartsWith("..", StringComparison.Ordinal) || Path.IsPathFullyQualified(relativePath))
            {
                reason = "Das Skript liegt außerhalb des Downloads-Ordners.";
                return false;
            }

            if (!Path.GetExtension(canonicalPath).Equals(".ps1", StringComparison.OrdinalIgnoreCase))
            {
                reason = "Nur PowerShell-Dateien mit der Endung .ps1 sind erlaubt.";
                return false;
            }

            if (!File.Exists(canonicalPath))
            {
                reason = "Die angegebene Skriptdatei existiert nicht.";
                return false;
            }

            var target = ReadWorkspaceTarget(canonicalPath);
            request = new ScriptLaunchRequest(
                canonicalPath,
                Path.GetFileName(canonicalPath),
                sourcePattern,
                target.WorkspaceId,
                target.WorkspaceRoot,
                target.Branch);
            return true;
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException or PathTooLongException)
        {
            reason = $"Der Skriptpfad ist ungültig: {exception.Message}";
            return false;
        }
    }

    private static (string? WorkspaceId, string? WorkspaceRoot, string? Branch) ReadWorkspaceTarget(string scriptPath)
    {
        try
        {
            string? workspaceId = null;
            string? workspaceRoot = null;
            string? branch = null;
            var idCount = 0;
            var rootCount = 0;
            var branchCount = 0;

            foreach (var line in File.ReadLines(scriptPath).Take(80))
            {
                var trimmed = line.Trim();
                if (!trimmed.StartsWith('#'))
                {
                    continue;
                }

                if (TryReadContractValue(trimmed, "# ChatABC-WorkspaceId:", out var value)) { workspaceId = value; idCount++; }
                if (TryReadContractValue(trimmed, "# ChatABC-WorkspaceRoot:", out value)) { workspaceRoot = value; rootCount++; }
                if (TryReadContractValue(trimmed, "# ChatABC-Branch:", out value)) { branch = value; branchCount++; }
            }

            if (idCount != 1 || rootCount != 1 || branchCount != 1) return (null, null, null);
            return (workspaceId, workspaceRoot, branch);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return (null, null, null);
        }
    }

    private static bool TryReadContractValue(string line, string prefix, out string? value)
    {
        value = null;
        if (!line.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var candidate = line[prefix.Length..].Trim();
        value = string.IsNullOrWhiteSpace(candidate) ? null : candidate;
        return true;
    }

    private static bool ContainsForbiddenContent(string text, out string reason)
    {
        if (text.Contains("://", StringComparison.OrdinalIgnoreCase))
        {
            reason = "URLs sind in Exec Script nicht erlaubt.";
            return true;
        }

        if (ForbiddenTokenPattern().IsMatch(text))
        {
            reason = "Der Startblock enthält einen gesperrten PowerShell-Schalter oder Befehl.";
            return true;
        }

        if (text.Contains('|') || text.Contains('>') || text.Contains('<') ||
            text.Contains("&&", StringComparison.Ordinal) || text.Contains("||", StringComparison.Ordinal) ||
            text.Contains(';'))
        {
            reason = "Pipes, Umleitungen und zusätzliche Befehlsketten sind nicht erlaubt.";
            return true;
        }

        reason = string.Empty;
        return false;
    }

    [GeneratedRegex(
        "^\\s*Unblock-File\\s+(?<quote>[\\\"'])(?<path>[^\\\"'\\r\\n]+)\\k<quote>\\s*\\r?\\n\\s*&\\s+(?<runQuote>[\\\"'])(?<runPath>[^\\\"'\\r\\n]+)\\k<runQuote>\\s*$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex UnblockAndRunPattern();

    [GeneratedRegex(
        "^\\s*powershell\\.exe\\s+-NoProfile\\s+-ExecutionPolicy\\s+Bypass\\s+-File\\s+(?<quote>[\\\"'])(?<path>[^\\\"'\\r\\n]+)\\k<quote>\\s*$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PowerShellFilePattern();

    [GeneratedRegex(
        "\\b(?:Invoke-Expression|iex|EncodedCommand|FromBase64String|RunAs|Hidden|WindowStyle)\\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ForbiddenTokenPattern();

    [GeneratedRegex("^\\$HOME(?=[\\\\/])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex HomePrefixPattern();
}
