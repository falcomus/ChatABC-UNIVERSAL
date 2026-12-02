using ChatABC.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ChatABC.ViewModels;

public partial class RequestedFileItemViewModel : ObservableObject
{
    public RequestedFileItemViewModel(FileMatchResult result)
    {
        RequestedPath = result.RequestedPath;
        Status = result.Status;
        File = result.File;
        Candidates = result.Candidates
            .Select(candidate => new RequestedFileCandidateViewModel(candidate, SelectCandidate))
            .ToList();
        isSelected = result.Status == FileMatchStatus.Found;
    }

    public event EventHandler? SelectionChanged;

    public string RequestedPath { get; }

    public FileMatchStatus Status { get; private set; }

    public WorkspaceFile? File { get; private set; }

    public IReadOnlyList<RequestedFileCandidateViewModel> Candidates { get; }

    public bool IsSelectable => Status == FileMatchStatus.Found;

    public bool IsAmbiguous => Status == FileMatchStatus.Ambiguous;

    public string CandidateCountText => IsAmbiguous
        ? $"{Candidates.Count} mögliche Treffer"
        : string.Empty;

    public string CandidatePreview => IsAmbiguous
        ? string.Join(" · ", Candidates.Take(3).Select(candidate => candidate.RelativePath))
        : string.Empty;

    public string DisplayPath => Status switch
    {
        FileMatchStatus.Found => File?.RelativePath ?? RequestedPath,
        FileMatchStatus.Ambiguous => $"{RequestedPath} · {Candidates.Count} mögliche Treffer",
        _ => RequestedPath
    };

    public string DetailText => Status switch
    {
        FileMatchStatus.Found => "Gefunden und für den Export ausgewählt",
        FileMatchStatus.Ambiguous => "Mehrdeutiger Dateiname – bitte Kandidaten prüfen",
        _ => "Im aktuellen Workspace nicht gefunden"
    };

    public string StatusGlyph => Status switch
    {
        FileMatchStatus.Found => "✓",
        FileMatchStatus.Ambiguous => "?",
        _ => "×"
    };

    [ObservableProperty]
    private bool isSelected;

    partial void OnIsSelectedChanged(bool value)
    {
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    private void SelectCandidate(WorkspaceFile candidate)
    {
        if (!IsAmbiguous || !Candidates.Any(item =>
                string.Equals(item.File.AbsolutePath, candidate.AbsolutePath, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        File = candidate;
        Status = FileMatchStatus.Found;

        OnPropertyChanged(nameof(Status));
        OnPropertyChanged(nameof(File));
        OnPropertyChanged(nameof(IsSelectable));
        OnPropertyChanged(nameof(IsAmbiguous));
        OnPropertyChanged(nameof(CandidateCountText));
        OnPropertyChanged(nameof(CandidatePreview));
        OnPropertyChanged(nameof(DisplayPath));
        OnPropertyChanged(nameof(DetailText));
        OnPropertyChanged(nameof(StatusGlyph));

        IsSelected = true;
    }
}
