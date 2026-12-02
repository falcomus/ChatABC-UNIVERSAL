using ChatABC.Models;

namespace ChatABC.Services;

public interface IExecScriptPromptService : IDisposable
{
    void Show(ScriptLaunchRequest request, Action<ScriptLaunchRequest> launch);

    void Dismiss();
}
