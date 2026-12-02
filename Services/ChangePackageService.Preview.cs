using System.Text;
using System.Text.Json;

namespace ChatABC.Services;

internal sealed partial class ChangePackageService
{
    private sealed record PackageFilePreview(string Summary, string Detail);

    private static PackageFilePreview BuildBlockPreview(ManifestFileChange file, byte[] original, BlockPatchResult patch)
    {
        var (encoding, bom) = BlockPatchEngine.DetectEncoding(original);
        var text = encoding.GetString(original.AsSpan(bom));
        var ranges = new List<string>();
        var blocks = new StringBuilder();
        var removed = 0;
        var added = 0;
        foreach (var range in patch.Ranges)
        {
            var operation = file.Blocks![range.OperationIndex];
            var start = encoding.GetCharCount(original.AsSpan(bom, range.OriginalByteOffset - bom));
            var old = encoding.GetString(original.AsSpan(range.OriginalByteOffset, range.OriginalByteLength));
            var replacement = operation.NewText ?? string.Empty;
            var first = LineAt(text, start);
            var last = LineAt(text, start + Math.Max(0, old.Length - 1));
            var location = old.Length == 0 ? $"Einfügeposition Zeile {first}" :
                first == last ? $"Zeile {first}" : $"Zeilen {first}–{last}";
            ranges.Add(location);
            var oldLines = FragmentLines(old);
            var newLines = FragmentLines(replacement);
            removed += oldLines;
            added += newLines;
            blocks.AppendLine($"  #{range.OperationIndex + 1} {operation.Kind}: {location}, Byteoffset {range.OriginalByteOffset}, -{oldLines} / +{newLines} Blockzeilen");
            if (old.Length > 0) blocks.AppendLine("  - " + JsonSerializer.Serialize(old));
            if (replacement.Length > 0) blocks.AppendLine("  + " + JsonSerializer.Serialize(replacement));
            if (old.Length == 0) blocks.AppendLine("  Anker: " + JsonSerializer.Serialize(operation.OldText));
        }
        var summary = $"{file.Path} · PATCH: {patch.Ranges.Count} · {string.Join("; ", ranges)} · -{removed} / +{added} Blockzeilen" +
            Environment.NewLine + HashSummary(file);
        return new(summary, summary + Environment.NewLine + blocks.ToString().TrimEnd());
    }

    private static PackageFilePreview BuildFilePreview(ManifestFileChange file, byte[]? original, byte[]? target)
    {
        var oldLines = TryCountTextLines(original);
        var newLines = TryCountTextLines(target);
        var summary = $"{file.Path} · {file.Operation.ToString().ToUpperInvariant()} · vollständige Datei · PATCH: 0" +
            $" · -{oldLines?.ToString() ?? "n/a"} / +{newLines?.ToString() ?? "n/a"} Dateizeilen" +
            Environment.NewLine + HashSummary(file);
        return new(summary, summary);
    }

    private static string HashSummary(ManifestFileChange file) =>
        $"  oldSha256: {file.OldSha256 ?? "(nicht vorhanden)"}" + Environment.NewLine +
        $"  newSha256: {file.NewSha256 ?? "(nicht vorhanden)"}";

    private static int? TryCountTextLines(byte[]? bytes)
    {
        if (bytes is null) return 0;
        try
        {
            var (encoding, bom) = BlockPatchEngine.DetectEncoding(bytes);
            var text = encoding.GetString(bytes.AsSpan(bom));
            return text.Contains('\0') ? null : FragmentLines(text);
        }
        catch (DecoderFallbackException) { return null; }
    }

    // CRLF is one separator, as are standalone CR and LF. A final separator
    // terminates a line but does not add another non-existent line.
    private static int LineAt(string text, int offset)
    {
        var line = 1;
        for (var index = 0; index < offset; index++)
        {
            if (text[index] == '\n' || (text[index] == '\r' &&
                (index + 1 == text.Length || text[index + 1] != '\n'))) line++;
        }
        return line;
    }

    private static int FragmentLines(string text) => text.Length == 0 ? 0 :
        LineAt(text, text.Length) - (text[^1] is '\r' or '\n' ? 1 : 0);
}
