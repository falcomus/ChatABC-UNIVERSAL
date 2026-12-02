using ChatABC.Models;

namespace ChatABC.Services;

public interface IExecScriptLauncher
{
    Task<ExecScriptProcessResult> LaunchAsync(
        ScriptLaunchRequest request,
        CancellationToken cancellationToken = default);
}
