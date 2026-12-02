using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace ChatABC.Services;

internal enum BlockPatchKind { ReplaceBlock, InsertBefore, InsertAfter, DeleteBlock }

internal sealed record BlockPatchOperation(BlockPatchKind Kind, string OldText, string? NewText = null);

internal sealed record BlockPatchRange(int OperationIndex, int OriginalByteOffset, int OriginalByteLength, int ReplacementByteLength);

internal sealed record BlockPatchResult(byte[] TargetBytes, IReadOnlyList<BlockPatchRange> Ranges);

/// <summary>
/// Resolves exact, unique anchors in the original text. Only replacement text is
/// encoded; all other bytes (including the original preamble) are copied verbatim.
/// No file access, newline normalization or fuzzy matching takes place here.
/// </summary>
internal static class BlockPatchEngine
{
    internal static BlockPatchResult Apply(
        ReadOnlySpan<byte> original,
        string expectedOriginalSha256,
        string expectedTargetSha256,
        IReadOnlyList<BlockPatchOperation> operations)
    {
        ArgumentNullException.ThrowIfNull(operations);
        VerifyHash(original, expectedOriginalSha256, "Original");
        if (operations.Count == 0) throw new InvalidDataException("At least one block operation is required.");
        if (!IsSha256(expectedTargetSha256)) throw new InvalidDataException("Invalid target SHA-256.");

        try
        {
            var (encoding, preambleLength) = DetectEncoding(original);
            var text = encoding.GetString(original[preambleLength..]);
            if (text.Contains('\0')) throw new InvalidDataException("NUL characters are not supported in text patches.");

            var edits = new List<Edit>(operations.Count);
            for (var index = 0; index < operations.Count; index++)
            {
                var operation = operations[index];
                if (operation is null || string.IsNullOrEmpty(operation.OldText))
                    throw new InvalidDataException($"Operation {index + 1}: a non-empty anchor is required.");
                // Reject invalid surrogate sequences even when the anchor would not match.
                _ = encoding.GetByteCount(operation.OldText);
                var start = text.IndexOf(operation.OldText, StringComparison.Ordinal);
                if (start < 0 || text.IndexOf(operation.OldText, start + 1, StringComparison.Ordinal) >= 0)
                    throw new InvalidDataException($"Operation {index + 1}: anchor must occur exactly once.");
                var end = start + operation.OldText.Length;
                if (SplitsCrLf(text, start) || SplitsCrLf(text, end))
                    throw new InvalidDataException($"Operation {index + 1}: anchor splits a CRLF sequence.");

                string replacement;
                switch (operation.Kind)
                {
                    case BlockPatchKind.ReplaceBlock:
                        if (string.IsNullOrEmpty(operation.NewText) || string.Equals(operation.NewText, operation.OldText, StringComparison.Ordinal))
                            throw new InvalidDataException($"Operation {index + 1}: replacement must be non-empty and different from the anchor.");
                        replacement = operation.NewText;
                        break;
                    case BlockPatchKind.InsertBefore:
                    case BlockPatchKind.InsertAfter:
                        if (string.IsNullOrEmpty(operation.NewText))
                            throw new InvalidDataException($"Operation {index + 1}: insertion must be non-empty.");
                        replacement = operation.NewText;
                        if (operation.Kind == BlockPatchKind.InsertBefore) end = start;
                        else start = end;
                        break;
                    case BlockPatchKind.DeleteBlock:
                        if (!string.IsNullOrEmpty(operation.NewText))
                            throw new InvalidDataException($"Operation {index + 1}: deletion must not include replacement text.");
                        replacement = string.Empty;
                        break;
                    default:
                        throw new InvalidDataException($"Operation {index + 1}: unknown operation kind.");
                }
                if (replacement.Contains('\0')) throw new InvalidDataException($"Operation {index + 1}: replacement contains NUL.");
                edits.Add(new Edit(index, start, end, encoding.GetBytes(replacement)));
            }

            // All offsets refer to the unchanged source. Conservatively reject an
            // insertion on either boundary of another mutation, as well as duplicate
            // insertion points. Adjacent non-empty replacements are unambiguous.
            edits.Sort((left, right) => left.Start.CompareTo(right.Start));
            for (var i = 1; i < edits.Count; i++)
            {
                var previous = edits[i - 1];
                var current = edits[i];
                if (current.Start < previous.End ||
                    (current.Start == previous.End && (previous.Start == previous.End || current.Start == current.End)))
                    throw new InvalidDataException("Block mutation ranges overlap or share an ambiguous insertion boundary.");
            }

            using var output = new MemoryStream();
            var ranges = new List<BlockPatchRange>(edits.Count);
            var charCursor = 0;
            var byteCursor = preambleLength;
            output.Write(original[..preambleLength]);
            foreach (var edit in edits)
            {
                var unchangedLength = encoding.GetByteCount(text.AsSpan(charCursor, edit.Start - charCursor));
                output.Write(original.Slice(byteCursor, unchangedLength));
                var byteStart = byteCursor + unchangedLength;
                var removedLength = encoding.GetByteCount(text.AsSpan(edit.Start, edit.End - edit.Start));
                output.Write(edit.Replacement);
                ranges.Add(new BlockPatchRange(edit.Index, byteStart, removedLength, edit.Replacement.Length));
                charCursor = edit.End;
                byteCursor = byteStart + removedLength;
            }
            output.Write(original[byteCursor..]);
            var target = output.ToArray();
            var (_, targetPreambleLength) = DetectEncoding(target);
            if (targetPreambleLength != preambleLength)
                throw new InvalidDataException("Block operations must not change the original BOM.");
            if (target.AsSpan().SequenceEqual(original))
                throw new InvalidDataException("Block operations must change the original bytes.");
            VerifyHash(target, expectedTargetSha256, "Target");
            return new BlockPatchResult(target, ranges.AsReadOnly());
        }
        catch (Exception exception) when (exception is DecoderFallbackException or EncoderFallbackException)
        {
            throw new InvalidDataException("Invalid or unsupported text encoding in block patch.", exception);
        }
    }

    private static bool SplitsCrLf(string text, int offset) =>
        offset > 0 && offset < text.Length && text[offset - 1] == '\r' && text[offset] == '\n';

    private static bool IsSha256(string? hash) => hash is { Length: 64 } && hash.All(Uri.IsHexDigit);

    private static void VerifyHash(ReadOnlySpan<byte> bytes, string expected, string subject)
    {
        if (!IsSha256(expected) || !string.Equals(Convert.ToHexString(SHA256.HashData(bytes)), expected, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException($"{subject} SHA-256 does not match the block patch contract.");
    }

    internal static (Encoding Encoding, int PreambleLength) DetectEncoding(ReadOnlySpan<byte> bytes)
    {
        // UTF-32 signatures must be checked before UTF-16 (shared prefix).
        if (bytes.StartsWith(new byte[] { 0xFF, 0xFE, 0x00, 0x00 })) return (new UTF32Encoding(false, true, true), 4);
        if (bytes.StartsWith(new byte[] { 0x00, 0x00, 0xFE, 0xFF })) return (new UTF32Encoding(true, true, true), 4);
        if (bytes.StartsWith(new byte[] { 0xEF, 0xBB, 0xBF })) return (new UTF8Encoding(true, true), 3);
        if (bytes.StartsWith(new byte[] { 0xFF, 0xFE })) return (new UnicodeEncoding(false, true, true), 2);
        if (bytes.StartsWith(new byte[] { 0xFE, 0xFF })) return (new UnicodeEncoding(true, true, true), 2);
        // BOM-less input is interpreted as strict UTF-8. Never guess a legacy code page.
        return (new UTF8Encoding(false, true), 0);
    }

    private sealed record Edit(int Index, int Start, int End, byte[] Replacement);
}
