using System.ComponentModel;
using System.Windows;

namespace ChatABC.Views;

public partial class OperationProgressWindow : Window
{
    private bool _completed;

    public OperationProgressWindow(string workspaceName)
    {
        InitializeComponent();
        WorkspaceText.Text = "Workspace: " + workspaceName;
    }

    internal void Complete()
    {
        _completed = true;
        Close();
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        // Closing this window is not an operation cancellation mechanism.
        e.Cancel = !_completed;
    }
}
