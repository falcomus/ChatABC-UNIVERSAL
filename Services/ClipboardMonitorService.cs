using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Threading;

namespace ChatABC.Services;

public sealed class ClipboardMonitorService : IClipboardMonitorService
{
    private const int DefaultMaximumReadAttempts = 3;
    private readonly IClipboardService _clipboardService;
    private readonly DispatcherTimer _timer;
    private readonly ClipboardSequenceTracker _sequenceTracker = new();
    private readonly Func<uint> _getClipboardSequenceNumber;
    private readonly Action<string> _diagnose;
    private readonly int _maximumReadAttempts;
    private uint _pendingSequenceNumber;
    private int _pendingReadAttempts;
    private bool _disposed;

    public ClipboardMonitorService(IClipboardService clipboardService)
        : this(
            clipboardService,
            GetClipboardSequenceNumber,
            message => Trace.TraceWarning(message),
            DefaultMaximumReadAttempts)
    {
    }

    internal ClipboardMonitorService(
        IClipboardService clipboardService,
        Func<uint> getClipboardSequenceNumber,
        Action<string> diagnose,
        int maximumReadAttempts)
    {
        _clipboardService = clipboardService;
        _getClipboardSequenceNumber = getClipboardSequenceNumber;
        _diagnose = diagnose;
        _maximumReadAttempts = Math.Max(1, maximumReadAttempts);
        _timer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromMilliseconds(250)
        };
        _timer.Tick += OnTimerTick;
    }

    public event EventHandler<ClipboardTextChangedEventArgs>? TextChanged;

    public bool IsRunning => _timer.IsEnabled;

    public void Start()
    {
        if (!_disposed && !_timer.IsEnabled)
        {
            ResetPendingRead();
            _sequenceTracker.MarkProcessed(_getClipboardSequenceNumber());
            _timer.Start();
        }
    }

    public void Stop()
    {
        _timer.Stop();
        ResetPendingRead();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _timer.Stop();
        ResetPendingRead();
        _timer.Tick -= OnTimerTick;
    }

    private void OnTimerTick(object? sender, EventArgs e) => ProcessClipboardChange();

    internal void ProcessClipboardChange()
    {
        if (!_timer.IsEnabled || _disposed)
        {
            return;
        }

        var sequenceNumber = _getClipboardSequenceNumber();
        if (!_sequenceTracker.IsNew(sequenceNumber))
        {
            if (_pendingSequenceNumber == sequenceNumber)
            {
                ResetPendingRead();
            }

            return;
        }

        if (_pendingSequenceNumber != sequenceNumber)
        {
            _pendingSequenceNumber = sequenceNumber;
            _pendingReadAttempts = 0;
        }

        _pendingReadAttempts++;
        string? text;
        try
        {
            text = _clipboardService.GetText();
        }
        catch (ExternalException exception)
        {
            ReportDiagnostic(
                $"Clipboard konnte für Sequenz {sequenceNumber} beim Versuch " +
                $"{_pendingReadAttempts}/{_maximumReadAttempts} nicht gelesen werden: {exception.Message}");
            CompleteEmptyAttemptIfNecessary(sequenceNumber);
            return;
        }
        catch (Exception exception)
        {
            ReportDiagnostic(
                $"Unerwarteter Fehler beim Lesen der Clipboard-Sequenz {sequenceNumber}; " +
                $"kein vorübergehender Clipboard-Retry: {exception}");
            _sequenceTracker.MarkProcessed(sequenceNumber);
            ResetPendingRead();
            return;
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            CompleteEmptyAttemptIfNecessary(sequenceNumber);
            return;
        }

        var currentSequenceNumber = _getClipboardSequenceNumber();
        if (currentSequenceNumber != sequenceNumber)
        {
            _pendingSequenceNumber = currentSequenceNumber;
            _pendingReadAttempts = 0;
            return;
        }

        var eventArgs = new ClipboardTextChangedEventArgs(sequenceNumber, text);
        if (TextChanged is { } handlers)
        {
            foreach (EventHandler<ClipboardTextChangedEventArgs> handler in handlers.GetInvocationList())
            {
                try
                {
                    handler(this, eventArgs);
                }
                catch (Exception exception)
                {
                    ReportDiagnostic(
                        $"Clipboard TextChanged-Empfänger für Sequenz {sequenceNumber} " +
                        $"hat einen Fehler ausgelöst: {exception}");
                }
            }
        }

        _sequenceTracker.MarkProcessed(sequenceNumber);
        ResetPendingRead();
    }

    private void CompleteEmptyAttemptIfNecessary(uint sequenceNumber)
    {
        if (_pendingReadAttempts < _maximumReadAttempts)
        {
            return;
        }

        ReportDiagnostic(
            $"Clipboard-Sequenz {sequenceNumber} enthielt nach {_maximumReadAttempts} " +
            "Leseversuchen keinen Text und wird übersprungen.");
        _sequenceTracker.MarkProcessed(sequenceNumber);
        ResetPendingRead();
    }

    private void ResetPendingRead()
    {
        _pendingSequenceNumber = 0;
        _pendingReadAttempts = 0;
    }

    private void ReportDiagnostic(string message)
    {
        try
        {
            _diagnose(message);
        }
        catch
        {
            // Eine fehlerhafte Diagnoseausgabe darf den Clipboard-Monitor nicht beenden.
        }
    }

    [DllImport("user32.dll")]
    private static extern uint GetClipboardSequenceNumber();
}
