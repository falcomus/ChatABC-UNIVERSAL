using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ChatABC.ViewModels;

public sealed class BananaViewModel : ObservableObject
{
    private readonly MainViewModel _mainViewModel;

    public BananaViewModel(MainViewModel mainViewModel)
    {
        _mainViewModel = mainViewModel;
        _mainViewModel.PropertyChanged += OnMainViewModelPropertyChanged;
    }

    public ObservableCollection<RequestedFileItemViewModel> RequestedFiles =>
        _mainViewModel.RequestedFiles;

    public string RequestPreview => _mainViewModel.RequestPreview;

    public string DetectionSummary => _mainViewModel.DetectionSummary;

    public string ContextHeadline => _mainViewModel.ContextHeadline;

    public string ContextSummary => _mainViewModel.ContextSummary;

    public int FoundCount => _mainViewModel.FoundCount;

    public int MissingCount => _mainViewModel.MissingCount;

    public int AmbiguousCount => _mainViewModel.AmbiguousCount;

    public bool HasResults => _mainViewModel.HasResults;

    public IAsyncRelayCommand PasteFromClipboardCommand =>
        _mainViewModel.PasteFromClipboardCommand;

    public IRelayCommand ClearRequestCommand =>
        _mainViewModel.ClearRequestCommand;

    public IAsyncRelayCommand CopyContextCommand =>
        _mainViewModel.CopyContextCommand;

    public IAsyncRelayCommand ExportContextCommand =>
        _mainViewModel.ExportContextCommand;

    private void OnMainViewModelPropertyChanged(
        object? sender,
        System.ComponentModel.PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(MainViewModel.RequestPreview):
                OnPropertyChanged(nameof(RequestPreview));
                break;

            case nameof(MainViewModel.DetectionSummary):
                OnPropertyChanged(nameof(DetectionSummary));
                break;

            case nameof(MainViewModel.ContextHeadline):
                OnPropertyChanged(nameof(ContextHeadline));
                break;

            case nameof(MainViewModel.ContextSummary):
                OnPropertyChanged(nameof(ContextSummary));
                break;

            case nameof(MainViewModel.FoundCount):
                OnPropertyChanged(nameof(FoundCount));
                break;

            case nameof(MainViewModel.MissingCount):
                OnPropertyChanged(nameof(MissingCount));
                break;

            case nameof(MainViewModel.AmbiguousCount):
                OnPropertyChanged(nameof(AmbiguousCount));
                break;

            case nameof(MainViewModel.HasResults):
                OnPropertyChanged(nameof(HasResults));
                break;
        }
    }
}
