using System.Windows;
using ChatABC.Models;
using ChatABC.Views;

namespace ChatABC.Services;

public sealed class ExecScriptPromptService : IExecScriptPromptService
{
    private ExecScriptPopupWindow? _popup;
    private readonly ExecScriptPromptState _state = new();

    internal int PopupCreationCount { get; private set; }

    internal bool HasOpenPopup => _popup is not null;

    internal bool IsPopupVisible => _popup?.IsVisible == true;

    internal Window? PopupOwner => _popup?.Owner;

    internal WindowStartupLocation? PopupStartupLocation => _popup?.WindowStartupLocation;

    internal bool? PopupShowInTaskbar => _popup?.ShowInTaskbar;

    public void Show(ScriptLaunchRequest request, Action<ScriptLaunchRequest> launch)
    {
        if (_popup is not null && _state.IsCurrent(request))
        {
            _popup.ActivateAndBringToFront();
            return;
        }

        if (DialogOwnerPolicy.TryActivatePendingConfirmation()) return;

        var popup = new ExecScriptPopupWindow(request, launch);
        try
        {
            if (!DialogOwnerPolicy.TryRegisterConfirmation(popup)) return;
            _state.Open(request);
            _popup = popup;
            PopupCreationCount++;
            popup.Closed += OnPopupClosed;
            popup.Show();
            popup.ActivateAndBringToFront();
        }
        catch
        {
            try { Dismiss(); }
            finally { DialogOwnerPolicy.ReleaseConfirmation(popup); }
            throw;
        }
    }

    public void Dismiss()
    {
        if (_popup is null)
        {
            return;
        }

        var popup = _popup;
        _popup = null;
        _state.Close();
        popup.Closed -= OnPopupClosed;
        popup.TryClose();
    }

    public void Dispose() => Dismiss();

    private void OnPopupClosed(object? sender, EventArgs e)
    {
        if (_popup is not null)
        {
            _popup.Closed -= OnPopupClosed;
            _popup = null;
            _state.Close();
        }
    }

}
