namespace ChatABC.Services;

public sealed class ClipboardRequestDetector
{
    public const int MaximumRequestedPaths = 64;
    public const int MaximumClipboardCharacters = 24_000;
    private readonly IFileRequestParser _parser;

    public ClipboardRequestDetector(IFileRequestParser parser)
    {
        _parser = parser;
    }

    public bool TryDetect(string text, out IReadOnlyList<string> requestedPaths)
        => TryDetect(text, out requestedPaths, out _);

    public bool TryDetect(
        string text,
        out IReadOnlyList<string> requestedPaths,
        out string? rejectionReason)
    {
        requestedPaths = Array.Empty<string>();
        rejectionReason = null;

        if (!IsExplicitChatAbcRequest(text))
        {
            return false;
        }

        if (text.Length > MaximumClipboardCharacters)
        {
            rejectionReason =
                $"Chat-ABC-Request ist größer als {MaximumClipboardCharacters:N0} Zeichen.";
            return false;
        }

        if (LooksLikeContextPackage(text))
        {
            rejectionReason =
                "Clipboard-Inhalt ist bereits ein Chat-ABC-Kontextpaket.";
            return false;
        }

        var protocolParser = new ChatProtocolRequestParser();
        if (!protocolParser.TryParse(text, out var protocolRequest) ||
            protocolRequest?.Kind != ChatABC.Models.ChatProtocolRequestKind.CurrentFiles)
        {
            return false;
        }

        var explicitPaths = _parser.Parse(protocolRequest.Query ?? string.Empty);
        if (explicitPaths.Count == 0)
        {
            return false;
        }

        if (explicitPaths.Count > MaximumRequestedPaths)
        {
            rejectionReason =
                $"Dateianforderung enthält mehr als {MaximumRequestedPaths} Verweise.";
            return false;
        }

        requestedPaths = explicitPaths;
        return true;
    }

    public static bool IsExplicitlyAddressed(string text) =>
        IsExplicitChatAbcRequest(text) ||
        IsExplicitExecScriptRequest(text);

    public static bool IsExplicitChatAbcRequest(string text)
    {
        var firstContentLine = GetFirstContentLine(text);
        return firstContentLine?.StartsWith(
            "CHAT-ABC-REQUEST:",
            StringComparison.OrdinalIgnoreCase) == true;
    }

    public static bool IsExplicitExecScriptRequest(string text)
    {
        var firstContentLine = GetFirstContentLine(text);
        return firstContentLine?.Equals(
            "CHAT-ABC-EXEC-SCRIPT:",
            StringComparison.OrdinalIgnoreCase) == true;
    }

    private static string? GetFirstContentLine(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        using var reader = new System.IO.StringReader(text);
        while (reader.ReadLine() is { } line)
        {
            var trimmed = line.Trim();
            if (trimmed.Length > 0)
            {
                return trimmed;
            }
        }

        return null;
    }

    private static bool LooksLikeContextPackage(string text) =>
        text.Contains(
            "# Chat ABC Context Package",
            StringComparison.OrdinalIgnoreCase) ||
        (text.Contains(
             "## Dateimanifest",
             StringComparison.OrdinalIgnoreCase) &&
         text.Contains(
             "SHA-256",
             StringComparison.OrdinalIgnoreCase) &&
         text.Contains(
             "## Dateien",
             StringComparison.OrdinalIgnoreCase));
}
