using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using ChatABC.Models;

namespace ChatABC.Services;

public static class ExecScriptFailureReportFormatter
{
    public static string FormatSuccess(string scriptName, string scriptPath, ExecScriptProcessResult result)
    {
        var builder = new StringBuilder();
        builder.AppendLine("CHAT-ABC-RESULT: EXEC-SCRIPT");
        builder.AppendLine("STATUS: OK");
        builder.AppendLine($"SCRIPT: {scriptName}");
        builder.AppendLine($"PATH: {scriptPath}");
        builder.AppendLine($"COMMAND: powershell.exe -NoProfile -ExecutionPolicy Bypass -File \"{scriptPath}\"");
        builder.AppendLine($"EXITCODE: {result.ExitCode?.ToString() ?? "NOT AVAILABLE"}");
        builder.AppendLine($"START: {result.StartedAt:O}");
        builder.AppendLine($"END: {result.EndedAt:O}");
        builder.AppendLine("DEBUG-EXE: NOT APPLICABLE – kein nachgewiesenes Startziel eines generischen Skripts.");
        builder.AppendLine(result.VerificationDetails ?? "SCRIPT-DETAILS: NOT AVAILABLE");
        return builder.ToString();
    }

    public static string Format(ExecScriptFailureReport report)
    {
        var rollbackText = report.ReportedRollbackSucceeded switch
        {
            true => "erfolgreich",
            false => "fehlgeschlagen",
            null => "vom Skript nicht gemeldet"
        };

        var resultText = report.ExitCode is not null
            ? $"Exitcode {report.ExitCode}"
            : "Startfehler (Details lokal; keine rohe Fehlerausgabe im Chat).";

        var builder = new StringBuilder();
        builder.AppendLine("# Chat ABC · Exec-Script-Fehlerbericht");
        builder.AppendLine();
        builder.AppendLine($"- Skriptdatei: `{report.ScriptName}`");
        builder.AppendLine($"- Vollständiger Skriptpfad: `{report.ScriptPath}`");
        builder.AppendLine($"- Befehl: powershell.exe -NoProfile -ExecutionPolicy Bypass -File \"{report.ScriptPath}\"");
        builder.AppendLine($"- Startzeit: {report.StartedAt:yyyy-MM-dd HH:mm:ss.fff zzz}");
        builder.AppendLine($"- Endzeit: {report.EndedAt:yyyy-MM-dd HH:mm:ss.fff zzz}");
        builder.AppendLine($"- Ergebnis: {resultText}");
        builder.AppendLine($"- Vom Skript gemeldete Rücknahme: {rollbackText}");
        builder.AppendLine();
        builder.AppendLine("## Bekannte Fehlerausgabe");
        builder.AppendLine();
        builder.AppendLine("Rohe Konsolen-/Fehlerausgaben bleiben lokal (mögliche Secrets).");
        builder.AppendLine(report.VerificationDetails ?? "SCRIPT-DETAILS: NOT AVAILABLE");
        builder.AppendLine();
        builder.AppendLine("## Wichtige Hinweise");
        builder.AppendLine();
        builder.AppendLine("- Das Skript könnte vor dem Fehler bereits Änderungen vorgenommen haben.");
        builder.AppendLine("- Chat ABC hat das Skript nach dem Fehler nicht erneut ausgeführt.");
        builder.AppendLine("- Ein korrigiertes Skript muss erneut heruntergeladen, erkannt und ausdrücklich bestätigt werden.");
        return builder.ToString();
    }
}

internal static class ExecScriptReport
{
    private const int MaxBytes = 32768;
    private const int MaxSteps = 32;
    private static readonly HashSet<string> Commands = new(StringComparer.Ordinal)
    {
        "dotnet restore", "dotnet build -c Debug", "dotnet build -c Release", "dotnet test",
        "npm run typecheck", "npm run lint", "npm test", "npm run build", "npm run check",
        "npm run validate", "npm run check:openapi", "npm run openapi:check", "git diff --check", "selftest"
    };

    internal static string Read(string path, string? workspaceRoot)
    {
        if (!File.Exists(path)) return "SCRIPT-DETAILS: NOT AVAILABLE – keine strukturierten Skriptangaben.";
        try
        {
            if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0 ||
                (File.GetAttributes(Path.GetDirectoryName(path)!) & FileAttributes.ReparsePoint) != 0)
                return "SCRIPT-DETAILS: INVALID";
            using var stream = File.OpenRead(path);
            if (stream.Length > MaxBytes) return "SCRIPT-DETAILS: TRUNCATED – Größenlimit überschritten.";
            var bytes = new byte[MaxBytes + 1];
            var count = stream.ReadAtLeast(bytes, bytes.Length, throwOnEndOfStream: false);
            if (count > MaxBytes) return "SCRIPT-DETAILS: TRUNCATED – Größenlimit überschritten.";
            var offset = count >= 3 && bytes[0] == 0xef && bytes[1] == 0xbb && bytes[2] == 0xbf ? 3 : 0;
            using var doc = JsonDocument.Parse(bytes.AsMemory(offset, count - offset));
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("steps", out var steps) || steps.ValueKind != JsonValueKind.Array)
                return "SCRIPT-DETAILS: INVALID";
            var result = new StringBuilder("SCRIPT-DETAILS: REPORTED BY SCRIPT – Befehlsarten und Exitcodes; zusätzliche Argumente nicht erfasst.");
            int accepted = 0, rejected = 0;
            foreach (var step in steps.EnumerateArray().Take(MaxSteps))
            {
                if (step.ValueKind != JsonValueKind.Object || !step.TryGetProperty("command", out var command) ||
                    command.ValueKind != JsonValueKind.String || !Commands.Contains(command.GetString()!) ||
                    !step.TryGetProperty("exitCode", out var exitCode) || exitCode.ValueKind != JsonValueKind.Number || !exitCode.TryGetInt32(out var code))
                { rejected++; continue; }
                accepted++;
                result.AppendLine().Append($"- {command.GetString()}: EXITCODE {code}; {(code == 0 ? "PASS" : "FAIL")}");
                if (step.TryGetProperty("tests", out var tests) && tests.ValueKind == JsonValueKind.Object &&
                    TryCount(tests, "passed", out var passed) && TryCount(tests, "failed", out var failed) && TryCount(tests, "skipped", out var skipped))
                    result.Append($"; TESTS: {passed} passed, {failed} failed, {skipped} skipped");
                if (step.TryGetProperty("log", out var log) && log.ValueKind == JsonValueKind.String &&
                    TryGetLogReference(workspaceRoot, log.GetString()!, out var reference))
                    result.Append($"; LOG: {reference}");
            }
            result.AppendLine().Append($"SCRIPT-STEPS: {accepted}; OMITTED: {rejected + Math.Max(0, steps.GetArrayLength() - MaxSteps)}");
            if (root.TryGetProperty("rollbackSucceeded", out var rollback) && rollback.ValueKind is JsonValueKind.True or JsonValueKind.False)
                result.AppendLine().Append($"ROLLBACK (SCRIPT-REPORTED): {(rollback.GetBoolean() ? "OK" : "FAILED")}");
            else result.AppendLine().Append("ROLLBACK: NOT AVAILABLE");
            return result.ToString();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        { return "SCRIPT-DETAILS: INVALID – Ergebnisdatei konnte nicht sicher gelesen werden."; }
    }

    private static bool TryCount(JsonElement element, string name, out int count)
    {
        count = 0;
        return element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number &&
            value.TryGetInt32(out count) && count >= 0;
    }

    private static bool TryGetLogReference(string? root, string value, out string reference)
    {
        reference = string.Empty;
        // Only existing relative test-result paths, never file contents, URLs or arbitrary command strings.
        if (string.IsNullOrWhiteSpace(root) || value.Length > 240 || !Regex.IsMatch(value, @"\A(?:test-results|TestResults)/[A-Za-z0-9_./-]+\.(?:trx|xml|log|txt)\z", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)) return false;
        var parts = value.Split('/');
        if (parts.Any(p => p is "" or "." or ".." || SensitiveFilePolicy.IsBlocked(p) ||
            Regex.IsMatch(p, "secret|cookie|token|password|credential|session", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))) return false;
        var current = Path.GetFullPath(root);
        foreach (var part in parts)
        {
            current = Path.Combine(current, part);
            if (!Path.Exists(current) || (File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0) return false;
        }
        if (!File.Exists(current)) return false;
        reference = value;
        return true;
    }
}
