using System.Windows;
using ChatABC.Models;
using ChatABC.Views;

namespace ChatABC.Services;

public sealed class ExecScriptResultDialogService : IExecScriptResultDialogService
{
    public void ShowSuccess(string? debugExecutablePath, Action<string> startApplication)
    {
        var window = new ExecScriptSuccessWindow(debugExecutablePath, startApplication);
        window.WindowStartupLocation = DialogOwnerPolicy.AttachToVisibleMainWindow(window)
            ? WindowStartupLocation.CenterOwner
            : WindowStartupLocation.CenterScreen;
        window.ShowDialog();
    }

    public void ShowFailure(ExecScriptFailureReport report, Func<string, Task> copyToClipboard)
    {
        var window = new ExecScriptFailureWindow(report, copyToClipboard);
        window.WindowStartupLocation = DialogOwnerPolicy.AttachToVisibleMainWindow(window)
            ? WindowStartupLocation.CenterOwner
            : WindowStartupLocation.CenterScreen;
        window.ShowDialog();
    }
}
