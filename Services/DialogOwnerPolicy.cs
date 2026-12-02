using System.Windows;

namespace ChatABC.Services;

internal static class DialogOwnerPolicy
{
    // UI-thread only, one confirmation per process (and therefore per active workspace).
    internal static Window? PendingConfirmation { get; private set; }

    internal static bool HasPendingConfirmation => PendingConfirmation is not null;
    internal static event EventHandler? ConfirmationChanged;

    internal static bool TryRegisterConfirmation(Window dialog)
    {
        if (TryActivatePendingConfirmation()) return false;

        // A confirmation must not disappear when its background main window is hidden.
        dialog.Owner = null;
        dialog.ShowInTaskbar = true;
        dialog.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        dialog.Topmost = true;
        PrepareForegroundActivation(dialog);
        PendingConfirmation = dialog;
        dialog.Closed += OnConfirmationClosed;
        ConfirmationChanged?.Invoke(null, EventArgs.Empty);
        return true;
    }

    internal static bool TryActivatePendingConfirmation()
    {
        var dialog = PendingConfirmation;
        if (dialog is null) return false;
        if (dialog.WindowState == WindowState.Minimized)
            dialog.WindowState = WindowState.Normal;
        if (dialog.IsVisible)
        {
            dialog.Topmost = true;
            dialog.Activate();
            dialog.Focus();
        }
        return true;
    }

    internal static void ReleaseConfirmation(Window dialog)
    {
        if (!ReferenceEquals(PendingConfirmation, dialog)) return;
        dialog.Closed -= OnConfirmationClosed;
        PendingConfirmation = null;
        ConfirmationChanged?.Invoke(null, EventArgs.Empty);
    }

    private static void OnConfirmationClosed(object? sender, EventArgs e)
    {
        if (sender is Window dialog) ReleaseConfirmation(dialog);
    }

    internal static bool AttachToVisibleMainWindow(Window dialog)
    {
        PrepareForegroundActivation(dialog);
        var mainWindow = Application.Current.MainWindow;
        if (mainWindow?.IsVisible == true && mainWindow.WindowState != WindowState.Minimized)
        {
            dialog.Owner = mainWindow;
            dialog.ShowInTaskbar = false;
            return true;
        }

        dialog.Owner = null;
        dialog.ShowInTaskbar = true;
        return false;
    }

    private static void PrepareForegroundActivation(Window dialog)
    {
        dialog.ShowActivated = true;
        EventHandler? contentRenderedHandler = null;
        contentRenderedHandler = (_, _) =>
        {
            dialog.ContentRendered -= contentRenderedHandler;
            if (!dialog.IsVisible)
            {
                return;
            }

            dialog.Activate();
            dialog.Topmost = true;
            dialog.Focus();
        };
        dialog.ContentRendered += contentRenderedHandler;
    }
}
