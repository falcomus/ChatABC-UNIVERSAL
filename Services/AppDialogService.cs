using System.Windows;
using System.Windows.Controls;
using ChatABC.Views;

namespace ChatABC.Services;

public sealed class AppDialogService : IAppDialogService
{
    public void ShowAbout()
    {
        var window = new AboutWindow();
        DialogOwnerPolicy.AttachToVisibleMainWindow(window);
        if (window.Owner is null) window.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        window.ShowDialog();
    }

    public void ShowError(string title, string message)
    {
        MessageBox.Show(
            message,
            title,
            MessageBoxButton.OK,
            MessageBoxImage.Error);
    }

    public void ShowInfo(string title, string message)
    {
        MessageBox.Show(
            message,
            title,
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }

    public bool ConfirmChangePackage(string title, string message) =>
        ConfirmCore(title, message, isChangePackage: true);

    public bool ConfirmApply(string title, string message) =>
        ConfirmCore(title, message, isChangePackage: false);

    private static bool ConfirmCore(string title, string message, bool isChangePackage)
    {
        if (DialogOwnerPolicy.TryActivatePendingConfirmation()) return false;
        var window = new Window
        {
            Title = title,
            Width = Math.Min(isChangePackage ? 920 : 680, SystemParameters.WorkArea.Width),
            Height = Math.Min(isChangePackage ? 650 : 420, SystemParameters.WorkArea.Height),
            MinWidth = 320, MinHeight = 220
        };
        var panel = new DockPanel { Margin = new Thickness(12) };
        var buttons = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, HorizontalAlignment = System.Windows.HorizontalAlignment.Right, Margin = new Thickness(0, 10, 0, 0) };
        var cancel = new System.Windows.Controls.Button { Content = isChangePackage ? "Abbrechen" : "Nein", IsCancel = true, MinWidth = 100, Padding = new Thickness(8, 4, 8, 4), Margin = new Thickness(0, 0, 8, 0) };
        var apply = new System.Windows.Controls.Button { Content = isChangePackage ? "Anwenden" : "Ja", MinWidth = 100, Padding = new Thickness(8, 4, 8, 4) };
        apply.Click += (_, _) => window.DialogResult = true;
        buttons.Children.Add(cancel);
        buttons.Children.Add(apply);
        DockPanel.SetDock(buttons, Dock.Bottom);
        panel.Children.Add(buttons);
        panel.Children.Add(new System.Windows.Controls.TextBox
        {
            Text = message, IsReadOnly = true, TextWrapping = TextWrapping.Wrap,
            FontFamily = new System.Windows.Media.FontFamily("Consolas"),
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            AcceptsReturn = true
        });
        window.Content = panel;
        window.Loaded += (_, _) => { window.Activate(); cancel.Focus(); };
        try
        {
            if (!DialogOwnerPolicy.TryRegisterConfirmation(window)) return false;
            return window.ShowDialog() == true;
        }
        finally
        {
            DialogOwnerPolicy.ReleaseConfirmation(window);
        }
    }
}
