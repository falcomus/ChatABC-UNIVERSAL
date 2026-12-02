using ChatABC.Models;

namespace ChatABC.Services;

public sealed class ExecScriptExecutionService
{
    private readonly IExecScriptLauncher _launcher;

    public ExecScriptExecutionService(
        IExecScriptLauncher launcher,
        IDebugExecutableLocator debugExecutableLocator)
    {
        _launcher = launcher;
        ArgumentNullException.ThrowIfNull(debugExecutableLocator);
    }

    public async Task<ExecScriptExecutionOutcome> ExecuteAsync(
        ScriptLaunchRequest request,
        string workspacePath,
        CancellationToken cancellationToken = default)
    {
        var processResult = await _launcher.LaunchAsync(request, cancellationToken);
        if (!processResult.Started)
        {
            return new ExecScriptExecutionOutcome(
                false,
                null,
                $"PowerShell konnte nicht gestartet werden: {processResult.ErrorMessage}",
                null,
                CreateFailureReport(request, processResult)) { ProcessResult = processResult };
        }

        if (processResult.ExitCode != 0)
        {
            return new ExecScriptExecutionOutcome(
                false,
                processResult.ExitCode,
                $"Das Skript wurde mit Exitcode {processResult.ExitCode} beendet.",
                null,
                CreateFailureReport(request, processResult)) { ProcessResult = processResult };
        }

        return new ExecScriptExecutionOutcome(
            true,
            0,
            "Skript wurde erfolgreich ausgeführt.",
            null, // Generic scripts do not prove which application was built.
            null) { ProcessResult = processResult };
    }

    private static ExecScriptFailureReport CreateFailureReport(
        ScriptLaunchRequest request,
        ExecScriptProcessResult processResult) =>
        new(
            request.ScriptName,
            request.ScriptPath,
            processResult.StartedAt,
            processResult.EndedAt,
            processResult.ExitCode,
            processResult.ErrorMessage,
            processResult.KnownErrorOutput,
            processResult.ReportedRollbackSucceeded) { VerificationDetails = processResult.VerificationDetails };
}
