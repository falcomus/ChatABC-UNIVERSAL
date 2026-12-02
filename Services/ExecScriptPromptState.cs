using ChatABC.Models;

namespace ChatABC.Services;

public sealed class ExecScriptPromptState
{
    private ScriptLaunchRequest? _currentRequest;

    public bool IsCurrent(ScriptLaunchRequest request) =>
        _currentRequest is not null &&
        string.Equals(_currentRequest.ScriptPath, request.ScriptPath, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(_currentRequest.SourcePattern, request.SourcePattern, StringComparison.Ordinal);

    public void Open(ScriptLaunchRequest request) => _currentRequest = request;

    public void Close() => _currentRequest = null;
}
