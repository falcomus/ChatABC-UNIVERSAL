namespace ChatABC.Services;

public interface IClipboardMonitorService : IDisposable
{
    event EventHandler<ClipboardTextChangedEventArgs>? TextChanged;

    bool IsRunning { get; }

    void Start();

    void Stop();
}
