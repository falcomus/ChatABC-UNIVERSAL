namespace ChatABC.Models;

public sealed record BuildTestRunResult(
    bool Started,
    int? ExitCode,
    string Output,
    TimeSpan Duration,
    int PassedCount = 0,
    int FailedCount = 0)
{
    public string Status => !Started ? "Failed" : ExitCode == 0 ? "Succeeded" : "Failed";
}
