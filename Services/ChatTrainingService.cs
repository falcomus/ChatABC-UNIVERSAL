using ChatABC.Models;

namespace ChatABC.Services;

public sealed class ChatTrainingService
{
    private readonly IGitStatusService _gitStatusService;
    private readonly AssistantGuidanceService _assistantGuidanceService;

    public ChatTrainingService(
        IGitStatusService gitStatusService,
        AssistantGuidanceService assistantGuidanceService)
    {
        _gitStatusService = gitStatusService;
        _assistantGuidanceService = assistantGuidanceService;
    }

    public Task<string> CreateTrainingFileAsync(
        WorkspaceProfile? workspace,
        CancellationToken cancellationToken = default) =>
        CreateCapabilityFileAsync(
            workspace,
            ChatCapabilityLevel.Expert,
            cancellationToken);

    internal async Task<string> CreateCapabilityFileAsync(
        WorkspaceProfile? workspace,
        ChatCapabilityLevel level,
        CancellationToken cancellationToken = default)
    {
        var content = await CreateCapabilityTextAsync(
            workspace,
            level,
            cancellationToken);

        var directory = Path.Combine(Path.GetTempPath(), "ChatABC", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);

        var filePath = Path.Combine(directory, "ChatABC-Training.md");
        await File.WriteAllTextAsync(
            filePath,
            content,
            cancellationToken);

        return filePath;
    }

    internal async Task<string> CreateOperationContractFileAsync(
        WorkspaceProfile? workspace,
        string operation,
        CancellationToken cancellationToken = default)
    {
        var content = await CreateOperationContractTextAsync(workspace, operation, cancellationToken);
        var directory = Path.Combine(Path.GetTempPath(), "ChatABC", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var safeOperation = operation.Trim().Replace('-', '_').ToUpperInvariant();
        var filePath = Path.Combine(directory, $"ChatABC-Operation-{safeOperation}.md");
        await File.WriteAllTextAsync(filePath, content, cancellationToken);
        return filePath;
    }

    internal async Task<string> CreateOperationContractTextAsync(
        WorkspaceProfile? workspace,
        string operation,
        CancellationToken cancellationToken = default)
    {
        var git = workspace is null
            ? null
            : await _gitStatusService.GetContextSummaryAsync(workspace.RootPath, cancellationToken);
        var guidance = await _assistantGuidanceService.LoadAsync(workspace?.RootPath);
        return ChatCapabilityManifestFormatter.FormatOperationContract(workspace, git, guidance, operation);
    }

    internal async Task<string> CreateCapabilityTextAsync(
        WorkspaceProfile? workspace,
        ChatCapabilityLevel level,
        CancellationToken cancellationToken = default)
    {
        var git = workspace is null
            ? null
            : await _gitStatusService.GetContextSummaryAsync(
                workspace.RootPath,
                cancellationToken);

        var guidance = await _assistantGuidanceService.LoadAsync(workspace?.RootPath);
        return ChatCapabilityManifestFormatter.Format(workspace, git, guidance, level);
    }
}
