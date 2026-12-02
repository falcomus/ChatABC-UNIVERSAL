using ChatABC.Models;

namespace ChatABC.ViewModels;

public sealed class WorkspaceListItemViewModel
{
    public WorkspaceListItemViewModel(WorkspaceProfile profile, bool isActive)
    {
        Profile = profile;
        IsActive = isActive;
    }

    public WorkspaceProfile Profile { get; }

    public string WorkspaceId => Profile.WorkspaceId;

    public string DisplayName => Profile.DisplayName;

    public string RootPath => Profile.RootPath;

    public string SolutionDisplayName => Profile.SolutionDisplayName;

    public bool IsAvailable => Profile.IsAvailable;

    public bool IsActive { get; }

    public bool CanRemove => !IsActive;

    public string RemoveToolTip => IsActive
        ? "Aktiven Workspace zuerst wechseln"
        : "Workspace nur aus Chat ABC entfernen – keine Dateien löschen";

    public string StatusText => IsActive
        ? "AKTIV"
        : IsAvailable ? "WECHSELN" : "NICHT ERREICHBAR";
}
