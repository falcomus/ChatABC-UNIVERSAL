using ChatABC.Models;

namespace ChatABC.Services;

public interface IExecScriptResultDialogService
{
    void ShowSuccess(string? debugExecutablePath, Action<string> startApplication);

    void ShowFailure(ExecScriptFailureReport report, Func<string, Task> copyToClipboard);
}
