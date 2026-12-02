using System.ComponentModel;
using System.Windows;
using ChatABC.ViewModels;

namespace ChatABC;

public partial class MainWindow : Window
{
    private bool _canClose;

    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        StateChanged += OnStateChanged;
        Closing += OnClosing;
    }

    internal void ShowFromTray()
    {
        // The main window is retained for bindings and lifetime only.
    }

    internal void AllowClose() => _canClose = true;

    private void OnStateChanged(object? sender, EventArgs e)
    {
        if (WindowState == WindowState.Minimized)
        {
            Hide();
        }
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        if (_canClose)
        {
            StateChanged -= OnStateChanged;
            Closing -= OnClosing;
            return;
        }

        e.Cancel = true;
        Hide();
    }

}
