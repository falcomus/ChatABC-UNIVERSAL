using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using ChatABC.Models;

namespace ChatABC.ViewModels;

public sealed class ApeViewModel : ObservableObject
{
    private readonly MainViewModel _mainViewModel;

    public ApeViewModel(MainViewModel mainViewModel)
    {
        _mainViewModel = mainViewModel;
        _mainViewModel.PropertyChanged += OnMainViewModelPropertyChanged;
    }

    public string WorkspaceName => _mainViewModel.WorkspaceName;

    public string WorkspacePath => _mainViewModel.WorkspacePath;

    public string WorkspaceStatus => _mainViewModel.WorkspaceStatus;

    public ObservableCollection<WorkspaceListItemViewModel> Workspaces => _mainViewModel.WorkspaceItems;

    public IAsyncRelayCommand ChooseWorkspaceCommand => _mainViewModel.ChooseWorkspaceCommand;

    public IAsyncRelayCommand<WorkspaceProfile?> ActivateWorkspaceCommand =>
        _mainViewModel.ActivateWorkspaceCommand;

    public IAsyncRelayCommand<WorkspaceListItemViewModel?> RemoveWorkspaceCommand =>
        _mainViewModel.RemoveWorkspaceCommand;

    public IAsyncRelayCommand TrainChatCommand => _mainViewModel.TrainChatCommand;

    private void OnMainViewModelPropertyChanged(
        object? sender,
        System.ComponentModel.PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(MainViewModel.WorkspaceName):
                OnPropertyChanged(nameof(WorkspaceName));
                break;

            case nameof(MainViewModel.WorkspacePath):
                OnPropertyChanged(nameof(WorkspacePath));
                break;

            case nameof(MainViewModel.WorkspaceStatus):
                OnPropertyChanged(nameof(WorkspaceStatus));
                break;
        }
    }
}
