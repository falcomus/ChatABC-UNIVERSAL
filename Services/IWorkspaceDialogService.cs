namespace ChatABC.Services;

public interface IWorkspaceDialogService
{
    string? SelectWorkspace(string? initialDirectory);
}
