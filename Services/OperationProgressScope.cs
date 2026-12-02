using System.Diagnostics;
using System.Windows;
using ChatABC.Views;

namespace ChatABC.Services;

// One delayed, modeless window per actual apply call. Dispose before any
// subsequent result dialog or human gate; the operation itself is not cancellable.
internal sealed class OperationProgressScope : IDisposable
{
    internal const int DisplayDelayMilliseconds = 400;
    private readonly object _gate = new();
    private readonly CancellationTokenSource _displayCancellation = new();
    private readonly Action _show;
    private readonly Action _close;
    private readonly Action? _releaseShared;
    private static readonly object SharedGate = new();
    private static OperationProgressScope? _sharedPresentation;
    private static int _sharedUsers;
    private bool _disposed;
    private bool _shown;

    internal Task PendingDisplay { get; }

    internal OperationProgressScope(Action show, Action close,
        Func<CancellationToken, Task>? delay = null)
    {
        _show = show;
        _close = close;
        PendingDisplay = ShowAfterDelayAsync(delay ?? (token => Task.Delay(DisplayDelayMilliseconds, token)),
            _displayCancellation.Token);
    }

    private OperationProgressScope(OperationProgressScope shared)
    {
        _show = () => { };
        _close = () => { };
        PendingDisplay = shared.PendingDisplay;
        _releaseShared = () =>
        {
            lock (SharedGate)
            {
                if (--_sharedUsers != 0) return;
                _sharedPresentation = null;
                shared.Dispose();
            }
        };
    }

    internal static OperationProgressScope Start(string workspaceName)
    {
        lock (SharedGate)
        {
            if (_sharedPresentation is null)
            {
                OperationProgressWindow? window = null;
                _sharedPresentation = new OperationProgressScope(() =>
                {
                    if (Application.Current?.MainWindow is null) return;
                    window = new OperationProgressWindow(workspaceName);
                    window.DataContext = Application.Current.MainWindow.DataContext;
                    window.WindowStartupLocation = WindowStartupLocation.CenterScreen;
                    window.Show();
                }, () => window?.Complete());
            }
            _sharedUsers++;
            return new OperationProgressScope(_sharedPresentation);
        }
    }

    private async Task ShowAfterDelayAsync(Func<CancellationToken, Task> delay, CancellationToken token)
    {
        try
        {
            await delay(token);
            lock (_gate)
            {
                if (_disposed) return;
                _shown = true;
                _show();
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception exception)
        {
            // Presentation must not interrupt or repeat a mutating workflow.
            Debug.WriteLine($"Chat ABC Busy-Popup: {exception}");
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
            if (_releaseShared is not null)
            {
                _displayCancellation.Dispose();
                _releaseShared();
                return;
            }
            _displayCancellation.Cancel();
            if (_shown) _close();
            _displayCancellation.Dispose();
        }
    }
}
