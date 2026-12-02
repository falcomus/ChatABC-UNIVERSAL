using System.ComponentModel;
using System.Windows;
using ChatABC.Services;

namespace ChatABC.Views;

public partial class ExecScriptSuccessWindow : Window
{
    private readonly ExecScriptSuccessSession _session;

    public ExecScriptSuccessWindow(string? debugExecutablePath, Action<string> startApplication)
    {
        InitializeComponent();
        _session = new ExecScriptSuccessSession(debugExecutablePath, startApplication);
        DataContext = _session;
        Closing += OnClosing;
    }

    private void OnOkClick(object sender, RoutedEventArgs e)
    {
        _session.Close();
        Close();
    }

    private void OnStartApplicationClick(object sender, RoutedEventArgs e)
    {
        if (_session.TryStartApplication())
        {
            Close();
        }
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        _session.Close();
        Closing -= OnClosing;
    }
}
