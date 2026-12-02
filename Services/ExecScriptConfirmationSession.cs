using ChatABC.Models;

namespace ChatABC.Services;

public sealed class ExecScriptConfirmationSession
{
    private readonly ScriptLaunchRequest _request;
    private readonly Action<ScriptLaunchRequest> _execute;
    private bool _completed;

    public ExecScriptConfirmationSession(ScriptLaunchRequest request, Action<ScriptLaunchRequest> execute)
    {
        _request = request;
        _execute = execute;
    }

    public bool TryExecute()
    {
        if (_completed)
        {
            return false;
        }

        _completed = true;
        _execute(_request);
        return true;
    }

    public void Cancel()
    {
        _completed = true;
    }
}
