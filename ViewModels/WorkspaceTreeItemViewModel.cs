using System.Collections.ObjectModel;

namespace ChatABC.ViewModels;

public sealed class WorkspaceTreeItemViewModel
{
    public WorkspaceTreeItemViewModel(string name, string? detail = null)
    {
        Name = name;
        Detail = detail;
    }

    public string Name { get; }
    public string? Detail { get; }
    public bool IsExpanded { get; set; }
    public ObservableCollection<WorkspaceTreeItemViewModel> Children { get; } = new();
}
