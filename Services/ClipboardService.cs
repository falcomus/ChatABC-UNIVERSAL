using System.Collections.Specialized;
using System.Runtime.InteropServices;
using System.Windows;
using DataFormats = System.Windows.DataFormats;
using DataObject = System.Windows.DataObject;

namespace ChatABC.Services;

public sealed class ClipboardService : IClipboardService
{
    private const int MaximumAttempts = 5;

    public string? GetText()
    {
        return Clipboard.ContainsText() ? Clipboard.GetText() : null;
    }

    public async Task SetTextAsync(string text, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);

        await SetClipboardDataAsync(
            () => Clipboard.SetDataObject(text, copy: true),
            cancellationToken);
    }

    public async Task SetFileAsync(string filePath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        var fullPath = Path.GetFullPath(filePath);
        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException("Die Clipboard-Datei wurde nicht gefunden.", fullPath);
        }

        var files = new StringCollection
        {
            fullPath
        };

        await SetClipboardDataAsync(
            () => Clipboard.SetFileDropList(files),
            cancellationToken);
    }

    public async Task SetFileWithTextAsync(
        string filePath,
        string text,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        ArgumentException.ThrowIfNullOrWhiteSpace(text);

        var fullPath = Path.GetFullPath(filePath);
        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException(
                "Die Clipboard-Datei wurde nicht gefunden.",
                fullPath);
        }

        var companionPath = Path.Combine(
            Path.GetDirectoryName(fullPath)
                ?? throw new InvalidOperationException(
                    "Das Verzeichnis der Clipboard-Datei konnte nicht bestimmt werden."),
            Path.GetFileNameWithoutExtension(fullPath) + ".Begleittext.md");

        await File.WriteAllTextAsync(
            companionPath,
            text,
            new System.Text.UTF8Encoding(
                encoderShouldEmitUTF8Identifier: false),
            cancellationToken);

        var files = new StringCollection
        {
            fullPath,
            companionPath
        };

        await SetClipboardDataAsync(
            () => Clipboard.SetFileDropList(files),
            cancellationToken);
    }

    private static async Task SetClipboardDataAsync(
        Action setData,
        CancellationToken cancellationToken)
    {
        for (var attempt = 1; attempt <= MaximumAttempts; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                setData();
                return;
            }
            catch (COMException) when (attempt < MaximumAttempts)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(70 * attempt), cancellationToken);
            }
        }
    }
}
