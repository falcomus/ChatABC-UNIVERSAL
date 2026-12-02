using ChatABC.Models;
using CommunityToolkit.Mvvm.Input;

namespace ChatABC.ViewModels;

public sealed class RequestedFileCandidateViewModel
{
    public RequestedFileCandidateViewModel(WorkspaceFile file, Action<WorkspaceFile> select)
    {
        File = file;
        SelectCommand = new RelayCommand(() => select(File));
    }

    public WorkspaceFile File { get; }

    public string RelativePath => File.RelativePath;

    public IRelayCommand SelectCommand { get; }
}
