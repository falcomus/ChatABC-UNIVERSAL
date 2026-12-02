using ChatABC.Models;

namespace ChatABC.Services;

public sealed class ExecScriptFailureSession
{
    private readonly ExecScriptFailureReport _report;
    private readonly Func<string, Task> _copyToClipboard;

    public ExecScriptFailureSession(
        ExecScriptFailureReport report,
        Func<string, Task> copyToClipboard)
    {
        _report = report;
        _copyToClipboard = copyToClipboard;
    }

    public Task CopyForChatAsync() =>
        _copyToClipboard(ExecScriptFailureReportFormatter.Format(_report));
}
