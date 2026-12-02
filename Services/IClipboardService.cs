namespace ChatABC.Services;

public interface IClipboardService
{
    string? GetText();

    Task SetTextAsync(string text, CancellationToken cancellationToken = default);

    Task SetFileAsync(string filePath, CancellationToken cancellationToken = default);

    Task SetFileWithTextAsync(
        string filePath,
        string text,
        CancellationToken cancellationToken = default);
}
