using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using ChatABC.Models;
using ChatABC.Services;

namespace ChatABC.Views;

public partial class ExecScriptPopupWindow : Window
{
    private readonly ExecScriptConfirmationSession _session;
    private bool _isClosing;

    public ExecScriptPopupWindow(ScriptLaunchRequest request, Action<ScriptLaunchRequest> launch)
    {
        InitializeComponent();
        _session = new ExecScriptConfirmationSession(request, launch);
        DataContext = request;

        Loaded += OnLoaded;
        PreviewKeyDown += OnPreviewKeyDown;
        Closing += OnClosing;
        Closed += OnClosed;
    }

    internal void ActivateAndBringToFront()
    {
        if (WindowState == WindowState.Minimized)
        {
            WindowState = WindowState.Normal;
        }

        Activate();
        Topmost = true;
        Focus();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        PositionNearOwner();
        ActivateAndBringToFront();
    }

    private void PositionNearOwner()
    {
        if (Owner is null)
        {
            return;
        }

        Left = Math.Max(Owner.Left + 12, Owner.Left + Owner.ActualWidth - Width - 24);
        Top = Math.Max(Owner.Top + 12, Owner.Top + Owner.ActualHeight - Height - 54);
    }

    private void OnLaunchClick(object sender, RoutedEventArgs e)
    {
        if (_session.TryExecute())
        {
            TryClose(cancelExecution: false);
        }
    }

    private void OnDismissClick(object sender, RoutedEventArgs e) => TryClose(cancelExecution: true);

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            e.Handled = true;
            TryClose(cancelExecution: true);
        }
    }

    internal void TryClose() => TryClose(cancelExecution: true);

    private void TryClose(bool cancelExecution)
    {
        if (_isClosing)
        {
            return;
        }

        _isClosing = true;
        if (cancelExecution)
        {
            _session.Cancel();
        }

        Close();
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        if (!_isClosing)
        {
            _isClosing = true;
            _session.Cancel();
        }
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        Loaded -= OnLoaded;
        PreviewKeyDown -= OnPreviewKeyDown;
        Closing -= OnClosing;
        Closed -= OnClosed;
    }
}
