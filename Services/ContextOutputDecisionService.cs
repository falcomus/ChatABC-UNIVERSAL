using ChatABC.Models;

namespace ChatABC.Services;

public sealed record ContextOutputDecision(
    ChatProtocolOutputMode Output,
    string Reason);

public sealed class ContextOutputDecisionService
{
    public const int MaximumMarkdownFileCount = 10;
    public const long MaximumMarkdownTotalBytes = 250 * 1024;
    public const long MaximumMarkdownSingleFileBytes = 100 * 1024;

    public ContextOutputDecision Decide(
        ChatProtocolOutputMode requestedOutput,
        IReadOnlyCollection<WorkspaceFile> files,
        bool isFullSnapshot)
    {
        ArgumentNullException.ThrowIfNull(files);

        if (requestedOutput == ChatProtocolOutputMode.Markdown)
        {
            return new ContextOutputDecision(
                ChatProtocolOutputMode.Markdown,
                "OUTPUT: MARKDOWN wurde ausdrücklich angefordert.");
        }

        if (requestedOutput == ChatProtocolOutputMode.Zip)
        {
            return new ContextOutputDecision(
                ChatProtocolOutputMode.Zip,
                "OUTPUT: ZIP wurde ausdrücklich angefordert.");
        }

        if (requestedOutput != ChatProtocolOutputMode.Auto)
        {
            throw new ArgumentOutOfRangeException(
                nameof(requestedOutput),
                requestedOutput,
                "Unbekannter Ausgabemodus.");
        }

        if (isFullSnapshot)
        {
            return new ContextOutputDecision(
                ChatProtocolOutputMode.Zip,
                "AUTO verwendet ZIP für einen vollständigen Snapshot.");
        }

        if (files.Count > MaximumMarkdownFileCount)
        {
            return new ContextOutputDecision(
                ChatProtocolOutputMode.Zip,
                $"AUTO verwendet ZIP bei mehr als {MaximumMarkdownFileCount} Dateien.");
        }

        var binaryFile = files.FirstOrDefault(file =>
            !FileTypeCatalog.IsSupportedTextFile(file.RelativePath));
        if (binaryFile is not null)
        {
            return new ContextOutputDecision(
                ChatProtocolOutputMode.Zip,
                $"AUTO verwendet ZIP wegen der Nicht-Textdatei '{binaryFile.RelativePath}'.");
        }

        var oversizedFile = files.FirstOrDefault(file =>
            file.Length > MaximumMarkdownSingleFileBytes);
        if (oversizedFile is not null)
        {
            return new ContextOutputDecision(
                ChatProtocolOutputMode.Zip,
                $"AUTO verwendet ZIP, weil '{oversizedFile.RelativePath}' größer als " +
                $"{MaximumMarkdownSingleFileBytes} Byte ist.");
        }

        long totalBytes = 0;
        foreach (var file in files)
        {
            if (file.Length < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(files),
                    $"Die Dateigröße von '{file.RelativePath}' ist negativ.");
            }

            if (file.Length > MaximumMarkdownTotalBytes - totalBytes)
            {
                return new ContextOutputDecision(
                    ChatProtocolOutputMode.Zip,
                    $"AUTO verwendet ZIP bei mehr als {MaximumMarkdownTotalBytes} Byte Gesamtgröße.");
            }

            totalBytes += file.Length;
        }

        return new ContextOutputDecision(
            ChatProtocolOutputMode.Markdown,
            $"AUTO verwendet Markdown für {files.Count} Textdatei(en) mit {totalBytes} Byte.");
    }
}
