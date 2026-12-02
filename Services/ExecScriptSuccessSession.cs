namespace ChatABC.Services;

public sealed class ExecScriptSuccessSession
{
    private readonly string? _debugExecutablePath;
    private readonly Action<string> _startApplication;
    private bool _completed;

    public ExecScriptSuccessSession(string? debugExecutablePath, Action<string> startApplication)
    {
        _debugExecutablePath = debugExecutablePath;
        _startApplication = startApplication;
    }

    public bool CanStartApplication => !string.IsNullOrWhiteSpace(_debugExecutablePath);

    public void Close()
    {
        _completed = true;
    }

    public bool TryStartApplication()
    {
        if (_completed || !CanStartApplication)
        {
            return false;
        }

        _completed = true;
        _startApplication(_debugExecutablePath!);
        return true;
    }
}
