namespace ChatABC.Models;

public sealed record ExecScriptFailureReport(
    string ScriptName,
    string ScriptPath,
    DateTimeOffset StartedAt,
    DateTimeOffset EndedAt,
    int? ExitCode,
    string? StartErrorMessage,
    string? KnownErrorOutput,
    bool? ReportedRollbackSucceeded)
{
    public string? VerificationDetails { get; init; }
}
