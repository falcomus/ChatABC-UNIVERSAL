namespace ChatABC.Models;

public sealed record ExecScriptProcessResult(
    bool Started,
    int? ExitCode,
    string? ErrorMessage,
    DateTimeOffset StartedAt,
    DateTimeOffset EndedAt,
    string? KnownErrorOutput = null,
    bool? ReportedRollbackSucceeded = null)
{
    public string? VerificationDetails { get; init; }
}
