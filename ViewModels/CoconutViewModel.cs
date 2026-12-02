using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.ObjectModel;
using ChatABC.Models;
using CommunityToolkit.Mvvm.Input;

namespace ChatABC.ViewModels;

public sealed partial class CoconutViewModel : ObservableObject
{
    private readonly MainViewModel _mainViewModel;
    private readonly WorkspaceTreeBuilder _treeBuilder = new();

    public CoconutViewModel(MainViewModel mainViewModel)
    {
        _mainViewModel = mainViewModel;
        _mainViewModel.PropertyChanged += OnMainViewModelPropertyChanged;
    }

    public string WorkspaceName => _mainViewModel.WorkspaceName;

    public string WorkspaceStatus => _mainViewModel.WorkspaceStatus;

    public bool IsClipboardBongoEnabled => _mainViewModel.IsClipboardBongoEnabled;

    public string ClipboardBongoButtonText => _mainViewModel.ClipboardBongoButtonText;

    public string ClipboardBongoStatus => _mainViewModel.ClipboardBongoStatus;

    public bool HasPendingClipboardRequest => _mainViewModel.HasPendingClipboardRequest;

    public ObservableCollection<WorkspaceTreeItemViewModel> WorkspaceTree { get; } = new();

    public void SetWorkspace(WorkspaceIndex index)
    {
        WorkspaceTree.Clear();
        WorkspaceTree.Add(_treeBuilder.Build(index));
    }

    [RelayCommand]
    private void OpenRepositoryExplorer() => _mainViewModel.OpenRepositoryExplorer();

    [RelayCommand]
    private Task CopyGitChangesAsync() => _mainViewModel.CopyGitChangesAsync();

    [RelayCommand]
    private Task CopySolutionOverviewAsync() => _mainViewModel.CopySolutionOverviewAsync();

    [RelayCommand]
    private Task ExportFullSolutionSnapshotAsync() => _mainViewModel.ExportFullSolutionSnapshotAsync();

    [RelayCommand]
    private Task SetSolutionSyncBaselineAsync() => _mainViewModel.SetSolutionSyncBaselineAsync();

    [RelayCommand]
    private Task CopyChangesSinceSyncAsync() => _mainViewModel.CopyChangesSinceSyncAsync();

    [RelayCommand]
    private Task CopyResultPackageAsync() => _mainViewModel.CopyResultPackageAsync();

    [RelayCommand]
    private Task ExportResultPackageAsync() => _mainViewModel.ExportResultPackageAsync();

    [RelayCommand]
    private Task RunWorkspaceBuildAsync() => _mainViewModel.RunWorkspaceBuildAsync();

    [RelayCommand]
    private Task RunWorkspaceTestsAsync() => _mainViewModel.RunWorkspaceTestsAsync();

    public IAsyncRelayCommand CreateProjectRulesCommand => _mainViewModel.CreateProjectRulesCommand;

    public IRelayCommand ToggleClipboardBongoCommand => _mainViewModel.ToggleClipboardBongoCommand;

    public IAsyncRelayCommand AcceptClipboardRequestCommand => _mainViewModel.AcceptClipboardRequestCommand;

    private void OnMainViewModelPropertyChanged(
        object? sender,
        System.ComponentModel.PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(MainViewModel.WorkspaceName):
                OnPropertyChanged(nameof(WorkspaceName));
                break;

            case nameof(MainViewModel.WorkspaceStatus):
                OnPropertyChanged(nameof(WorkspaceStatus));
                break;

            case nameof(MainViewModel.IsClipboardBongoEnabled):
                OnPropertyChanged(nameof(IsClipboardBongoEnabled));
                break;

            case nameof(MainViewModel.ClipboardBongoButtonText):
                OnPropertyChanged(nameof(ClipboardBongoButtonText));
                break;

            case nameof(MainViewModel.ClipboardBongoStatus):
                OnPropertyChanged(nameof(ClipboardBongoStatus));
                break;

            case nameof(MainViewModel.HasPendingClipboardRequest):
                OnPropertyChanged(nameof(HasPendingClipboardRequest));
                break;

        }
    }
}