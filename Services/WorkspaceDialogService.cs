using Microsoft.Win32;

namespace ChatABC.Services;

public sealed class WorkspaceDialogService : IWorkspaceDialogService
{
    public string? SelectWorkspace(string? initialDirectory)
    {
        var dialog = new OpenFolderDialog
        {
            Title = "Workspace oder Repository auswählen",
            Multiselect = false
        };

        if (!string.IsNullOrWhiteSpace(initialDirectory) && Directory.Exists(initialDirectory))
        {
            dialog.InitialDirectory = initialDirectory;
        }

        return dialog.ShowDialog() == true ? dialog.FolderName : null;
    }
}
