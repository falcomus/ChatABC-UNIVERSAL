using System.Windows;
using ChatABC.Models;
using ChatABC.Services;

namespace ChatABC.Views;

public partial class ExecScriptFailureWindow : Window
{
    private readonly ExecScriptFailureSession _session;
    private readonly ExecScriptFailureReport _report;

    public ExecScriptFailureWindow(
        ExecScriptFailureReport report,
        Func<string, Task> copyToClipboard)
    {
        InitializeComponent();
        _report = report;
        _session = new ExecScriptFailureSession(report, copyToClipboard);
        DataContext = this;
    }

    public string ScriptName => _report.ScriptName;

    public string ScriptPath => _report.ScriptPath;

    public string StartTimeText => _report.StartedAt.ToString("yyyy-MM-dd HH:mm:ss.fff zzz");

    public string EndTimeText => _report.EndedAt.ToString("yyyy-MM-dd HH:mm:ss.fff zzz");

    public string ResultText => _report.ExitCode is not null
        ? $"Exitcode {_report.ExitCode}"
        : $"Startfehler: {_report.StartErrorMessage ?? "unbekannter Startfehler"}";

    public string ErrorOutputText => string.IsNullOrWhiteSpace(_report.KnownErrorOutput)
        ? "Nicht verfügbar. PowerShell wurde sichtbar und ohne Ausgabeumleitung gestartet."
        : _report.KnownErrorOutput;

    public string RollbackText => _report.ReportedRollbackSucceeded switch
    {
        true => "Vom Skript als erfolgreich gemeldet.",
        false => "Vom Skript als fehlgeschlagen gemeldet.",
        null => "Vom Skript nicht gemeldet."
    };

    private async void OnCopyForChatClick(object sender, RoutedEventArgs e)
    {
        try
        {
            CopyForChatButton.IsEnabled = false;
            await _session.CopyForChatAsync();
            CopyForChatButton.Content = "Für Chat kopiert";
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                this,
                $"Der Fehlerbericht konnte nicht kopiert werden.\n\n{exception.Message}",
                "Exec Script",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        finally
        {
            CopyForChatButton.IsEnabled = true;
        }
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();
}
