using System.Security.Cryptography;
using System.Text;
using ChatABC.Models;

namespace ChatABC.Services;

public sealed class ContextDocumentBuilder
{
    private readonly IGitStatusService? _gitStatusService;
    private readonly AssistantGuidanceService _assistantGuidanceService;

    public ContextDocumentBuilder(
        IGitStatusService? gitStatusService = null,
        AssistantGuidanceService? assistantGuidanceService = null)
    {
        _gitStatusService = gitStatusService;
        _assistantGuidanceService = assistantGuidanceService ?? new AssistantGuidanceService();
    }

    public async Task<string> BuildAsync(
        WorkspaceProfile workspace,
        string originalRequest,
        IReadOnlyList<WorkspaceFile> files,
        CancellationToken cancellationToken = default)
    {
        var builder = new StringBuilder();
        builder.AppendLine("# Chat ABC Context Package");
        builder.AppendLine();
        builder.AppendLine($"- Erstellt: {DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss zzz}");
        builder.AppendLine($"- Workspace: `{workspace.DisplayName}`");
        builder.AppendLine($"- Dateien: {files.Count}");
        builder.AppendLine();

        GitContextSummary? git = null;
        if (_gitStatusService is not null)
        {
            git = await _gitStatusService.GetContextSummaryAsync(workspace.RootPath, cancellationToken);
        }

        WorkspaceTargetFormatter.AppendMarkdown(builder, workspace, git);

        var guidance = await _assistantGuidanceService.LoadAsync(workspace.RootPath, cancellationToken);
        builder.AppendLine(AssistantGuidanceFormatter.FormatCompact(guidance));
        builder.AppendLine();

        if (git is not null)
        {
            builder.AppendLine("## Git-Basis");
            builder.AppendLine();
            builder.AppendLine($"- Branch: `{git.Branch}`");
            builder.AppendLine($"- Working Tree: {(git.IsWorkingTreeClean ? "sauber" : "unrein")}");
            builder.AppendLine();
            AppendFencedBlock(builder, "text", git.ShortStatus);
            builder.AppendLine();
        }

        builder.AppendLine("> Chat ABC nutzte Chat ABC, um Chat ABC zu entwickeln. Andere Tools liefern Demos. Dieses lieferte sich selbst. 🥥🚀");
        builder.AppendLine();
        builder.AppendLine("## Ursprüngliche Chat-Anforderung");
        builder.AppendLine();
        AppendFencedBlock(builder, "text", originalRequest.Trim());
        builder.AppendLine();
        builder.AppendLine("## Dateimanifest");
        builder.AppendLine();
        builder.AppendLine("| Pfad | Bytes | SHA-256 |");
        builder.AppendLine("|---|---:|---|");

        var fileContents = new List<(WorkspaceFile File, string Content, string Hash)>();

        foreach (var file in files.OrderBy(file => file.RelativePath, StringComparer.OrdinalIgnoreCase))
        {
            cancellationToken.ThrowIfCancellationRequested();

            string content;
            string hash;
            try
            {
                content = await ReadTextAsync(file.AbsolutePath, cancellationToken);
                hash = await ComputeSha256Async(file.AbsolutePath, cancellationToken);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or DecoderFallbackException or CryptographicException)
            {
                throw new InvalidOperationException(
                    $"Die Datei '{file.RelativePath}' konnte nicht vollständig gelesen oder geprüft werden: {exception.Message}",
                    exception);
            }
            fileContents.Add((file, content, hash));

            builder.AppendLine($"| `{EscapeTableCell(file.RelativePath)}` | {file.Length} | `{hash}` |");
        }

        builder.AppendLine();
        builder.AppendLine("## Dateien");

        foreach (var item in fileContents)
        {
            builder.AppendLine();
            builder.AppendLine($"### `{item.File.RelativePath}`");
            builder.AppendLine();
            builder.AppendLine($"SHA-256: `{item.Hash}`");
            builder.AppendLine();
            AppendFencedBlock(builder, FileTypeCatalog.GetMarkdownLanguage(item.File.RelativePath), item.Content);
        }

        return builder.ToString();
    }

    private static async Task<string> ComputeSha256Async(string path, CancellationToken cancellationToken)
    {
        await using var stream = File.OpenRead(path);
        var hash = await SHA256.HashDataAsync(stream, cancellationToken);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static async Task<string> ReadTextAsync(string path, CancellationToken cancellationToken)
    {
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var reader = new StreamReader(
            stream,
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true),
            detectEncodingFromByteOrderMarks: true);
        return await reader.ReadToEndAsync(cancellationToken);
    }

    private static void AppendFencedBlock(StringBuilder builder, string language, string content)
    {
        var longestRun = GetLongestBacktickRun(content);
        var fence = new string('`', Math.Max(3, longestRun + 1));

        builder.Append(fence);
        builder.AppendLine(language);
        builder.AppendLine(content);
        builder.AppendLine(fence);
    }

    private static int GetLongestBacktickRun(string content)
    {
        var longest = 0;
        var current = 0;

        foreach (var character in content)
        {
            if (character == '`')
            {
                current++;
                longest = Math.Max(longest, current);
            }
            else
            {
                current = 0;
            }
        }

        return longest;
    }

    private static string EscapeTableCell(string value)
    {
        return value.Replace("|", "\\|", StringComparison.Ordinal);
    }
}
