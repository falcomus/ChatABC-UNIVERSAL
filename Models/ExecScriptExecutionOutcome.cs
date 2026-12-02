namespace ChatABC.Models;

public sealed record ExecScriptExecutionOutcome(
    bool IsSuccess,
    int? ExitCode,
    string Message,
    string? DebugExecutablePath,
    ExecScriptFailureReport? FailureReport)
{
    public ExecScriptProcessResult? ProcessResult { get; init; }
}
