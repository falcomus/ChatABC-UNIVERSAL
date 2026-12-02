using System.Collections.ObjectModel;
using System.Diagnostics;
using ChatABC.Models;
using ChatABC.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Win32;
using System.Windows;

namespace ChatABC.ViewModels;

public enum MainSection
{
    Ape,
    Banana,
    Coconut
}

public partial class MainViewModel : ObservableObject, IDisposable
{
    private readonly IFileRequestParser _fileRequestParser;
    private readonly IFileIndexService _fileIndexService;
    private readonly IFileRequestResolver _fileRequestResolver;
    private readonly IClipboardService _clipboardService;
    private readonly IWorkspaceDialogService _workspaceDialogService;
    private readonly IWorkspaceStore _workspaceStore;
    private readonly WorkspaceGuard _workspaceGuard;
    private readonly IContextExportService _contextExportService;
    private readonly IAppDialogService _appDialogService;
    private readonly IAudioService _audioService;
    private readonly IGitStatusService _gitStatusService;
    private readonly IClipboardMonitorService _clipboardMonitorService;
    private readonly ClipboardRequestDetector _clipboardRequestDetector;
    private readonly ExecScriptParser _execScriptParser;
    private readonly IExecScriptPromptService _execScriptPromptService;
    private readonly ExecScriptExecutionService _execScriptExecutionService;
    private readonly IExecScriptResultDialogService _execScriptResultDialogService;
    private readonly IApplicationLauncher _applicationLauncher;
    private readonly SolutionSyncService _solutionSyncService;
    private readonly WorkspaceCommandRunner _workspaceCommandRunner = new();
    private readonly IDevelopmentSessionStore _developmentSessionStore;
    private readonly AssistantGuidanceService _assistantGuidanceService;
    private readonly ChatTrainingService _chatTrainingService;
    private readonly ContextOutputDecisionService _contextOutputDecisionService;
    private readonly ClipboardOwnOutputGuard _clipboardOwnOutputGuard = new();
    private readonly ChatProtocolRequestParser _chatProtocolRequestParser = new();
    private readonly ChangePackageService _changePackageService;
    private readonly UpdatePackageService _updatePackageService;
    private readonly GitPublishService _gitPublishService = new();
    private readonly UpdatePackageDownloadWatcher _updatePackageDownloadWatcher;
    private readonly Queue<ChangePackageDownloadReady> _pendingChangePackageDownloads = new();
    private readonly Queue<UpdatePackageDownloadReady> _pendingUpdatePackageDownloads = new();
    private readonly Queue<ScriptDownloadReady> _pendingScriptDownloads = new();
    private readonly HashSet<string> _pendingDownloadPackageKeys = new(StringComparer.OrdinalIgnoreCase);
    private bool _isProcessingWatchedPackage;

    private WorkspaceIndex? _workspaceIndex;
    private string _originalRequest = string.Empty;
    private string _requestPathText = string.Empty;
    private string? _pendingClipboardRequest;
    private string? _pendingOriginalRequest;
    private ChatProtocolOutputMode _pendingOutputMode = ChatProtocolOutputMode.Auto;
    private ChatProtocolOutputMode _requestedOutputMode = ChatProtocolOutputMode.Auto;
    private long _pendingClipboardRequestVersion;
    private int _acceptedClipboardRequestInFlight;
    internal bool IsClipboardRequestInFlight => Volatile.Read(ref _acceptedClipboardRequestInFlight) != 0;
    internal Func<string, OperationProgressScope> OperationProgressFactory { get; set; } = OperationProgressScope.Start;
    private string? _activeSessionWorkspaceId;
    private string? _activeSessionWorkspaceKey;
    private WorkspaceInstanceLease? _workspaceLease;
    private WorkspaceDiscoveryRegistry? _discoveryRegistry;
    internal string? DiscoveryDirectory { get; init; }
    internal WorkspaceDiscoveryRegistry DiscoveryRegistry => _discoveryRegistry ??= new(DiscoveryDirectory);

    public event EventHandler<AppToast>? ToastRequested;

    public MainViewModel(
        IFileRequestParser fileRequestParser,
        IFileIndexService fileIndexService,
        IFileRequestResolver fileRequestResolver,
        IClipboardService clipboardService,
        IWorkspaceDialogService workspaceDialogService,
        IWorkspaceStore workspaceStore,
        WorkspaceGuard workspaceGuard,
        IContextExportService contextExportService,
        IAppDialogService appDialogService,
        IAudioService audioService,
        IGitStatusService gitStatusService,
        IClipboardMonitorService clipboardMonitorService,
        ClipboardRequestDetector clipboardRequestDetector,
        ExecScriptParser execScriptParser,
        IExecScriptPromptService execScriptPromptService,
        ExecScriptExecutionService execScriptExecutionService,
        IExecScriptResultDialogService execScriptResultDialogService,
        IApplicationLauncher applicationLauncher,
        SolutionSyncService? solutionSyncService = null,
        IDevelopmentSessionStore? developmentSessionStore = null,
        AssistantGuidanceService? assistantGuidanceService = null,
        ChatTrainingService? chatTrainingService = null,
        ContextOutputDecisionService? contextOutputDecisionService = null,
        UpdatePackageDownloadWatcher? updatePackageDownloadWatcher = null,
        IDebugExecutableLocator? updatePackageDebugExecutableLocator = null)
    {
        _fileRequestParser = fileRequestParser;
        _fileIndexService = fileIndexService;
        _fileRequestResolver = fileRequestResolver;
        _clipboardService = clipboardService;
        _workspaceDialogService = workspaceDialogService;
        _workspaceStore = workspaceStore;
        _workspaceGuard = workspaceGuard;
        _contextExportService = contextExportService;
        _appDialogService = appDialogService;
        _audioService = audioService;
        _gitStatusService = gitStatusService;
        _clipboardMonitorService = clipboardMonitorService;
        _clipboardRequestDetector = clipboardRequestDetector;
        _execScriptParser = execScriptParser;
        _execScriptPromptService = execScriptPromptService;
        _execScriptExecutionService = execScriptExecutionService;
        _execScriptResultDialogService = execScriptResultDialogService;
        _applicationLauncher = applicationLauncher;
        _solutionSyncService = solutionSyncService ?? new SolutionSyncService(new JsonSolutionSyncStore());
        _developmentSessionStore = developmentSessionStore ?? new NoOpDevelopmentSessionStore();
        _assistantGuidanceService = assistantGuidanceService ?? new AssistantGuidanceService();
        _chatTrainingService =
            chatTrainingService ?? new ChatTrainingService(_gitStatusService, _assistantGuidanceService);
        _changePackageService = new ChangePackageService(_gitStatusService);
        _updatePackageService = new UpdatePackageService(
            _gitStatusService,
            debugExecutableLocator: updatePackageDebugExecutableLocator,
            applicationLauncher: _applicationLauncher);
        _contextOutputDecisionService =
            contextOutputDecisionService ?? new ContextOutputDecisionService();
        _updatePackageDownloadWatcher = updatePackageDownloadWatcher ?? new UpdatePackageDownloadWatcher();
        _clipboardMonitorService.TextChanged += OnClipboardMonitorTextChanged;
        _clipboardMonitorService.Start();
        _updatePackageDownloadWatcher.PackageReady += OnUpdatePackageDownloadReady;
        _updatePackageDownloadWatcher.ChangePackageReady += OnChangePackageDownloadReady;
        _updatePackageDownloadWatcher.ScriptReady += OnScriptDownloadReady;
        if (updatePackageDownloadWatcher is null)
        {
            _updatePackageDownloadWatcher.Start();
        }
        IsClipboardBongoEnabled = true;
        ClipboardBongoStatus = "An · wartet auf eine Dateianforderung";

        Ape = new ApeViewModel(this);
        Banana = new BananaViewModel(this);
        Coconut = new CoconutViewModel(this);
    }

    public ObservableCollection<RequestedFileItemViewModel> RequestedFiles { get; } = new();

    public ObservableCollection<WorkspaceProfile> Workspaces { get; } = new();

    public ObservableCollection<WorkspaceListItemViewModel> WorkspaceItems { get; } = new();

    public ApeViewModel Ape { get; }

    public BananaViewModel Banana { get; }

    public CoconutViewModel Coconut { get; }

    public WorkPackageV1? ActiveWorkPackage { get; private set; }

    public string? ActiveDevelopmentSessionId { get; private set; }

    public string LastBuildResult { get; private set; } = "NotRun";

    public string LastTestResult { get; private set; } = "NotRun";

    public int LastTestsPassed { get; private set; }

    public int LastTestsFailed { get; private set; }

    [ObservableProperty]
    private MainSection selectedSection = MainSection.Ape;

    public bool IsApeSelected => SelectedSection == MainSection.Ape;

    public bool IsBananaSelected => SelectedSection == MainSection.Banana;

    public bool IsCoconutSelected => SelectedSection == MainSection.Coconut;

    public ObservableObject CurrentSectionViewModel => SelectedSection switch
    {
        MainSection.Ape => Ape,
        MainSection.Banana => Banana,
        MainSection.Coconut => Coconut,
        _ => Ape
    };

    [ObservableProperty]
    private string workspaceName = "Kein Workspace";

    [ObservableProperty]
    private string workspacePath = "Bitte einen Workspace öffnen.";

    [ObservableProperty]
    private string workspaceStatus = "Noch nicht verbunden";

    [ObservableProperty]
    private WorkspaceProfile? activeWorkspace;

    public string WorkspaceId => ActiveWorkspace?.WorkspaceId ?? "Keine Workspace-ID";
    public string BootstrapId => ActiveWorkspace is null ? "Workspace auswählen" : WorkspaceRequestRouting.GetBootstrapId(ActiveWorkspace.WorkspaceId);

    public string ActiveWorkspaceBadgeText => ActiveWorkspace is null
        ? "Aktueller Workspace: keiner ▾"
        : $"Aktueller Workspace: {ActiveWorkspace.DisplayName} ▾";

    public string ActiveWorkspaceToolTip => ActiveWorkspace is null
        ? "Workspace auswählen"
        : $"{ActiveWorkspace.RootPath}\nWorkspace-ID: {ActiveWorkspace.WorkspaceId}";

    [ObservableProperty]
    private string requestPreview = "Kopiere eine Dateianforderung aus dem Chat.";

    [ObservableProperty]
    private string detectionHeadline = "Ich warte auf Deine Anforderung";

    [ObservableProperty]
    private string detectionSummary = "Dateipfade, Markdown-Listen und einzelne Dateinamen werden automatisch erkannt.";

    [ObservableProperty]
    private string contextHeadline = "Noch keine Kokosnuss zu knacken";

    [ObservableProperty]
    private string contextSummary = "Sobald Dateien erkannt wurden, entsteht hier mit einem Klick Dein Kontextpaket.";

    [ObservableProperty]
    private string activityText = "Bereit. Strg+V funktioniert im gesamten Hauptfenster.";

    [ObservableProperty]
    private bool isBusy;

    [ObservableProperty]
    private bool isFeatureJungleOpen;

    [ObservableProperty]
    private bool isAnnoyingMusicMuted = true;

    public string AnnoyingMusicButtonText => "Audio deaktiviert";

    public string AnnoyingMusicGlyph => IsAnnoyingMusicMuted ? "♫" : "♪";

    [ObservableProperty]
    private string busyText = string.Empty;

    public int FoundCount => RequestedFiles.Count(item => item.Status == FileMatchStatus.Found);

    public int MissingCount => RequestedFiles.Count(item => item.Status == FileMatchStatus.Missing);

    public int AmbiguousCount => RequestedFiles.Count(item => item.Status == FileMatchStatus.Ambiguous);

    public int SelectedCount => RequestedFiles.Count(item => item.IsSelected && item.File is not null);

    public bool HasResults => RequestedFiles.Count > 0;

    [ObservableProperty]
    private bool isClipboardBongoEnabled;

    [ObservableProperty]
    private string clipboardBongoStatus = "Aus · Zwischenablage wird nicht beobachtet";

    [ObservableProperty]
    private bool hasPendingClipboardRequest;

    [ObservableProperty]
    private bool isAutomaticContextCopyEnabled = true;

    public string ClipboardBongoButtonText => IsClipboardBongoEnabled
        ? "Clipboard Bongo ausschalten"
        : "Clipboard Bongo einschalten";

    public async Task InitializeAsync()
    {
        WorkspaceCatalog catalog;
        try
        {
            _ = DiscoveryRegistry;
            DiscoveryRegistry.SetListening(IsClipboardBongoEnabled);
            catalog = await _workspaceStore.LoadAsync();
            ReplaceWorkspaces(catalog.Workspaces);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            WorkspaceStatus = "Workspace-Liste konnte nicht geladen werden";
            ActivityText = $"Workspace-Persistenz prüfen: {exception.Message}";
            return;
        }

        if (!string.IsNullOrWhiteSpace(catalog.ActiveWorkspaceId))
        {
            var persistedWorkspace = Workspaces.FirstOrDefault(workspace => string.Equals(
                workspace.WorkspaceId,
                catalog.ActiveWorkspaceId,
                StringComparison.OrdinalIgnoreCase));
            if (persistedWorkspace is not null)
            {
                if (!persistedWorkspace.IsAvailable)
                {
                    WorkspaceName = persistedWorkspace.DisplayName;
                    WorkspacePath = persistedWorkspace.RootPath;
                    WorkspaceStatus = $"Nicht erreichbar · {persistedWorkspace.WorkspaceId}";
                    SelectedSection = MainSection.Ape;
                    ActivityText = $"Der zuletzt aktive Workspace '{persistedWorkspace.DisplayName}' ist nicht erreichbar.";
                    return;
                }

                if (await LoadWorkspaceAsync(persistedWorkspace.RootPath, showErrors: false, persistedWorkspace))
                {
                    SelectedSection = MainSection.Banana;
                }

                return;
            }
        }

        var detectedRoot = _fileIndexService.TryFindWorkspaceRoot(AppContext.BaseDirectory);
        if (detectedRoot is not null)
        {
            if (await LoadWorkspaceAsync(detectedRoot, showErrors: false, profile: null))
            {
                SelectedSection = MainSection.Banana;
            }
        }
    }

    [RelayCommand]
    private async Task ChooseWorkspaceAsync()
    {
        if (IsBusy || Volatile.Read(ref _acceptedClipboardRequestInFlight) != 0) return;
        var selectedPath = _workspaceDialogService.SelectWorkspace(_workspaceIndex?.RootPath);
        if (selectedPath is null)
        {
            if (HasPendingClipboardRequest)
            {
                DetectionHeadline = "Workspace-Auswahl abgebrochen";
                DetectionSummary = "Die erkannte Dateianforderung bleibt erhalten. Wähle einen Workspace, um sie zu verarbeiten.";
                ContextHeadline = "Anforderung wartet";
                ContextSummary = "Nach erfolgreicher Workspace-Auswahl verarbeitet Banane sie automatisch.";
                ClipboardBongoStatus = "Dateianforderung wartet · Workspace-Auswahl abgebrochen";
                ActivityText = "Workspace-Auswahl abgebrochen · Dateianforderung bleibt erhalten.";
            }

            return;
        }

        _audioService.PlayMonkeyClick();
        if (await LoadWorkspaceAsync(selectedPath, showErrors: true, profile: null) && HasPendingClipboardRequest)
        {
            await ProcessPendingClipboardRequestAsync();
        }
    }

    [RelayCommand]
    private async Task ActivateWorkspaceAsync(WorkspaceProfile? workspace)
    {
        if (workspace is null || IsBusy || Volatile.Read(ref _acceptedClipboardRequestInFlight) != 0 ||
            string.Equals(workspace.WorkspaceId, ActiveWorkspace?.WorkspaceId, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (!workspace.IsAvailable)
        {
            _appDialogService.ShowError(
                "Workspace nicht erreichbar",
                $"Der Workspace '{workspace.DisplayName}' ist unter folgendem Pfad nicht erreichbar:\n\n{workspace.RootPath}");
            ActivityText = $"Workspace nicht erreichbar: {workspace.DisplayName}";
            return;
        }

        _audioService.PlayMonkeyClick();
        if (await LoadWorkspaceAsync(workspace.RootPath, showErrors: true, workspace))
        {
            SelectedSection = MainSection.Banana;
            if (HasPendingClipboardRequest)
            {
                await ProcessPendingClipboardRequestAsync();
            }
        }
    }

    [RelayCommand]
    private async Task RemoveWorkspaceAsync(WorkspaceListItemViewModel? workspaceItem)
    {
        if (workspaceItem is null || IsBusy)
        {
            return;
        }

        if (workspaceItem.IsActive)
        {
            _appDialogService.ShowInfo(
                "Workspace entfernen",
                "Der aktive Workspace kann nicht entfernt werden. Wechsle zuerst zu einem anderen Workspace.");
            return;
        }

        var confirmation = MessageBox.Show(
            $"Workspace „{workspaceItem.DisplayName}“ nur aus Chat ABC entfernen?\n\n" +
            "Dateien und Ordner auf der Festplatte werden nicht gelöscht.",
            "Workspace entfernen",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning,
            MessageBoxResult.No);

        if (confirmation != MessageBoxResult.Yes)
        {
            return;
        }

        IsBusy = true;
        BusyText = "Workspace wird aus Chat ABC entfernt …";

        try
        {
            var nextWorkspaces = Workspaces
                .Where(workspace => !string.Equals(
                    workspace.WorkspaceId,
                    workspaceItem.WorkspaceId,
                    StringComparison.OrdinalIgnoreCase))
                .ToList();

            await _workspaceStore.SaveAsync(new WorkspaceCatalog(
                WorkspaceCatalog.CurrentSchemaVersion,
                ActiveWorkspace?.WorkspaceId,
                nextWorkspaces));

            ReplaceWorkspaces((await _workspaceStore.LoadAsync()).Workspaces);
            ActivityText = $"Workspace „{workspaceItem.DisplayName}“ aus Chat ABC entfernt. Dateien wurden nicht gelöscht.";
        }
        catch (Exception exception)
        {
            _appDialogService.ShowError(
                "Workspace entfernen",
                $"Der Workspace konnte nicht aus Chat ABC entfernt werden.\n\n{exception.Message}");
            ActivityText = "Workspace konnte nicht entfernt werden.";
        }
        finally
        {
            IsBusy = false;
            BusyText = string.Empty;
            NotifyCommandStates();
        }
    }

    [RelayCommand(CanExecute = nameof(CanTrainChat))]
    private async Task TrainChatAsync()
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        _audioService.PlayMonkeyClick();
        BusyText = "Der Affe bereitet Deinen Chat vor …";

        try
        {
            var filePath = await _chatTrainingService.CreateTrainingFileAsync(ActiveWorkspace);
            await _clipboardService.SetFileAsync(filePath);

            RequestPreview = "ChatABC-Training.md liegt als Datei in der Zwischenablage.";
            DetectionHeadline = "Chat-Training bereit";
            DetectionSummary = "Der nächste Chat erhält Workspace-Ziel, aktuelle Arbeitsregeln und genau einen Change-Package-Workflow.";
            ContextHeadline = "Training bereit";
            ContextSummary = "ChatABC-Training.md liegt in der Zwischenablage. Im Chat einmal Strg+V drücken.";
            ActivityText = "Chat-Training als Markdown-Datei in die Zwischenablage kopiert.";
        }
        catch (Exception exception)
        {
            _appDialogService.ShowError(
                "Chat-Training",
                $"Die Markdown-Datei konnte nicht in die Zwischenablage kopiert werden.\n\n{exception.Message}");

            ActivityText = "Chat-Training konnte nicht als Markdown-Datei kopiert werden.";
        }
        finally
        {
            IsBusy = false;
            BusyText = string.Empty;
            NotifyCommandStates();
        }
    }

    private bool CanTrainChat()
    {
        return !IsBusy;
    }

    [RelayCommand]
    private async Task CopyConnectionAsync()
    {
        if (ActiveWorkspace is null || IsBusy || Volatile.Read(ref _acceptedClipboardRequestInFlight) != 0) return;
        await SetOwnClipboardTextAsync(WorkspaceRequestRouting.CreateBootstrapRequest(ActiveWorkspace.WorkspaceId));
        ActivityText = $"PROJECT-OVERVIEW-Verbindung kopiert: {BootstrapId}. Den Block an den Chat übergeben und dessen Request erneut kopieren.";
    }

    [RelayCommand(CanExecute = nameof(CanCreateProjectRules))]
    private async Task CreateProjectRulesAsync()
    {
        if (IsBusy)
        {
            return;
        }

        var workspace = ActiveWorkspace;
        if (workspace is null)
        {
            ActivityText = "Projektregeln benötigen zuerst einen aktiven Workspace.";
            return;
        }

        IsBusy = true;
        BusyText = "Projektregeln werden vorbereitet …";

        try
        {
            var git = await _gitStatusService.GetContextSummaryAsync(workspace.RootPath);
            var markdown = WorkspaceTargetFormatter.FormatMarkdown(workspace, git) +
                           Environment.NewLine +
                           Environment.NewLine +
                           AssistantGuidanceFormatter.FormatProjectRules();

            await SetOwnClipboardMarkdownFileAsync(
                "ChatABC-Projektregeln.md",
                markdown);

            ActivityText = "Verbindliche Projektregeln als Markdown-Datei bereit.";
        }
        catch (Exception exception)
        {
            _appDialogService.ShowError(
                "Projektregeln",
                $"Die Projektregeln konnten nicht erzeugt werden.\n\n{exception.Message}");
            ActivityText = "Projektregeln konnten nicht erzeugt werden.";
        }
        finally
        {
            IsBusy = false;
            BusyText = string.Empty;
            NotifyCommandStates();
        }
    }

    private bool CanCreateProjectRules()
    {
        return !IsBusy && ActiveWorkspace is not null;
    }

    [RelayCommand]
    private async Task PasteFromClipboardAsync()
    {
        if (IsBusy)
        {
            return;
        }

        string? clipboardText;
        try
        {
            clipboardText = _clipboardService.GetText();
        }
        catch (Exception exception)
        {
            _appDialogService.ShowError("Zwischenablage", $"Die Zwischenablage konnte nicht gelesen werden.\n\n{exception.Message}");
            return;
        }

        if (string.IsNullOrWhiteSpace(clipboardText))
        {
            _appDialogService.ShowInfo("Zwischenablage", "In der Zwischenablage befindet sich kein Text.");
            return;
        }

        if (ClipboardRequestDetector.IsExplicitlyAddressed(clipboardText))
        {
            OnClipboardMonitorTextChanged(this, new ClipboardTextChangedEventArgs(0, clipboardText));
            return;
        }

        SelectedSection = MainSection.Banana;
        SetPendingClipboardRequest(clipboardText);

        if (_workspaceIndex is null || ActiveWorkspace is null)
        {
            ClipboardBongoStatus = "Dateianforderung erkannt · Workspace auswählen";
            await ChooseWorkspaceAsync();
            return;
        }

        await ProcessPendingClipboardRequestAsync();
    }

    private async Task ProcessPendingClipboardRequestAsync()
    {
        var requestText = _pendingClipboardRequest;
        var requestVersion = _pendingClipboardRequestVersion;
        var workspaceIndex = _workspaceIndex;
        var workspace = ActiveWorkspace;
        if (workspaceIndex is null || workspace is null || string.IsNullOrWhiteSpace(requestText) || IsBusy)
        {
            return;
        }

        IsBusy = true;
        _audioService.PlayMonkeyClick();
        BusyText = "Die Banane sortiert Deine Dateianforderung …";
        ClipboardBongoStatus = "An · Dateianforderung wird verarbeitet";

        try
        {
            _requestPathText = requestText.Trim();
            _originalRequest = (_pendingOriginalRequest ?? requestText).Trim();
            _requestedOutputMode = _pendingOutputMode;

            var requestedPaths = await Task.Run(() => _fileRequestParser.Parse(_requestPathText));
            RequestPreview = CreateRequestSummary(requestedPaths.Count, _originalRequest);
            ReplaceResults(requestedPaths.Select(path => _fileRequestResolver.Resolve(path, workspaceIndex)));

            if (RequestedFiles.Count == 0)
            {
                DetectionHeadline = "Keine Dateianforderung erkannt";
                DetectionSummary = "Ich habe Text gefunden, aber noch keine Dateipfade oder Dateinamen. Kopiere am besten die vollständige Dateiliste aus dem Chat.";
                ContextHeadline = "Noch kein Kontextpaket möglich";
                ContextSummary = "Ohne erkannte Dateien bleibt die Kokosnuss geschlossen.";
                ActivityText = "Zwischenablage geprüft: keine Dateiverweise erkannt.";
            }
            else
            {
                RefreshResultSummary();
                ActivityText = $"{RequestedFiles.Count} Anforderung(en) aus der Zwischenablage verarbeitet.";

                var hasIncompleteMatches = MissingCount > 0 || AmbiguousCount > 0;
                if ((IsAutomaticContextCopyEnabled || hasIncompleteMatches) &&
                    SelectedCount > 0 &&
                    string.Equals(workspace.WorkspaceId, ActiveWorkspace?.WorkspaceId, StringComparison.OrdinalIgnoreCase))
                {
                    var selectedFiles = GetSelectedFiles();
                    var resultSummary = hasIncompleteMatches
                        ? CreateCurrentFilesResultText()
                        : null;
                    var output = await CopyContextToClipboardAsync(
                        workspace,
                        _originalRequest,
                        selectedFiles,
                        hasIncompleteMatches
                            ? ChatProtocolOutputMode.Zip
                            : _requestedOutputMode,
                        isFullSnapshot: false,
                        resultSummary);

                    if (!string.Equals(workspace.WorkspaceId, ActiveWorkspace?.WorkspaceId, StringComparison.OrdinalIgnoreCase))
                    {
                        throw new InvalidOperationException("Der aktive Workspace wurde während der Kontextaufbereitung gewechselt.");
                    }

                    ContextHeadline = hasIncompleteMatches
                        ? $"Teilkontext für „{workspace.DisplayName}“ ist bereit"
                        : $"Kontext für „{workspace.DisplayName}“ ist bereit";
                    ContextSummary = hasIncompleteMatches
                        ? $"Teiltreffer-ZIP liegt in der Zwischenablage: {Path.GetFileName(output.FilePath)} · Details stehen in result.md."
                        : output.Output == ChatProtocolOutputMode.Zip
                            ? $"ZIP-Datei und Begleitdatei liegen in der Zwischenablage: {Path.GetFileName(output.FilePath)}"
                            : $"Markdown-Datei liegt in der Zwischenablage: {Path.GetFileName(output.FilePath)}";
                    ActivityText = hasIncompleteMatches
                        ? $"Teilkontext bereitgestellt: {selectedFiles.Count} gefunden, {AmbiguousCount} mehrdeutig, {MissingCount} nicht gefunden."
                        : output.Output == ChatProtocolOutputMode.Zip
                            ? $"ZIP-Kontext automatisch bereitgestellt: {selectedFiles.Count} Datei(en)."
                            : $"Markdown-Datei automatisch bereitgestellt: {selectedFiles.Count} Datei(en).";
                    if (hasIncompleteMatches)
                    {
                        RequestToast(
                            "Chat ABC · Teilkontext prüfen",
                            $"{selectedFiles.Count} Datei(en) im ZIP. {AmbiguousCount} mehrdeutig, {MissingCount} nicht gefunden. Details stehen in result.md.",
                            5000);
                    }
                }
                else if (hasIncompleteMatches)
                {
                    var resultText = CreateCurrentFilesResultText();
                    await SetOwnClipboardMarkdownFileAsync(
                        "ChatABC-Current-Files.md",
                        resultText);
                    ActivityText =
                        $"Keine exportierbare Datei: {AmbiguousCount} mehrdeutig, {MissingCount} nicht gefunden. Text-Ergebnis liegt in der Zwischenablage.";
                    RequestReviewToast(workspace);
                }
                else
                {
                    RequestReviewToast(workspace);
                }
            }

            if (_pendingClipboardRequestVersion == requestVersion)
            {
                _pendingClipboardRequest = null;
                _pendingOriginalRequest = null;
                _pendingOutputMode = ChatProtocolOutputMode.Auto;
                HasPendingClipboardRequest = false;
            }
        }
        catch (Exception exception)
        {
            _appDialogService.ShowError("Smart Paste", $"Die Anforderung konnte nicht verarbeitet werden.\n\n{exception.Message}");
            ActivityText = "Smart Paste wurde mit einem Fehler beendet.";
        }
        finally
        {
            IsBusy = false;
            BusyText = string.Empty;
            ClipboardBongoStatus = CreateClipboardStatusAfterProcessing();
            NotifyCommandStates();
        }

        if (_workspaceIndex is not null &&
            HasPendingClipboardRequest &&
            _pendingClipboardRequestVersion != requestVersion)
        {
            await ProcessPendingClipboardRequestAsync();
        }
    }

    [RelayCommand(CanExecute = nameof(CanStartContextAction))]
    private async Task CopyContextAsync()
    {
        var workspace = ActiveWorkspace;
        if (_workspaceIndex is null || workspace is null)
        {
            return;
        }

        var selectedFiles = GetSelectedFiles();
        if (selectedFiles.Count == 0)
        {
            SetNoExportableFilesStatus();
            return;
        }

        IsBusy = true;
        _audioService.PlayMonkeyClick();
        BusyText = "Der Coconut Core packt alles in die Zwischenablage …";

        try
        {
            var output = await CopyContextToClipboardAsync(
                workspace,
                _originalRequest,
                selectedFiles,
                _requestedOutputMode,
                isFullSnapshot: false);

            ContextHeadline = output.Output == ChatProtocolOutputMode.Zip
                ? "ZIP-Kontext bereit"
                : "Markdown-Datei bereit";
            ContextSummary = output.Output == ChatProtocolOutputMode.Zip
                ? $"ZIP-Datei und Begleitdatei liegen in der Zwischenablage: {Path.GetFileName(output.FilePath)}"
                : $"Markdown-Datei liegt in der Zwischenablage: {Path.GetFileName(output.FilePath)}";
            ActivityText = output.Output == ChatProtocolOutputMode.Zip
                ? $"ZIP-Kontext bereitgestellt: {selectedFiles.Count} Datei(en)."
                : $"Markdown-Datei bereitgestellt: {selectedFiles.Count} Datei(en).";
        }
        catch (Exception exception)
        {
            _appDialogService.ShowError(
                "Zwischenablage",
                $"Das Kontextpaket konnte nicht kopiert werden.\n\n{exception.Message}");

            ActivityText = "Kopieren in die Zwischenablage fehlgeschlagen.";
        }
        finally
        {
            IsBusy = false;
            BusyText = string.Empty;
            NotifyCommandStates();
        }
    }

    [RelayCommand(CanExecute = nameof(CanStartContextAction))]
    private async Task ExportContextAsync()
    {
        var workspace = ActiveWorkspace;
        if (_workspaceIndex is null || workspace is null)
        {
            return;
        }

        var selectedFiles = GetSelectedFiles();
        if (selectedFiles.Count == 0)
        {
            SetNoExportableFilesStatus();
            return;
        }

        IsBusy = true;
        _audioService.PlayMonkeyClick();
        BusyText = "Der Coconut Core speichert Dein Kontextpaket …";

        try
        {
            var exportedPath = await _contextExportService.ExportAsync(
                workspace,
                _originalRequest,
                selectedFiles);

            if (exportedPath is not null)
            {
                ContextHeadline = "Kontextdatei gespeichert";
                ContextSummary = Path.GetFileName(exportedPath);
                ActivityText = $"Kontextdatei gespeichert: {Path.GetFileName(exportedPath)}";
            }
            else
            {
                ActivityText = "Speichern abgebrochen.";
            }
        }
        catch (Exception exception)
        {
            _appDialogService.ShowError("Kontext-Export", $"Das Kontextpaket konnte nicht erzeugt werden.\n\n{exception.Message}");
            ActivityText = "Kontext-Export wurde mit einem Fehler beendet.";
        }
        finally
        {
            IsBusy = false;
            BusyText = string.Empty;
            NotifyCommandStates();
        }
    }

    private bool CanStartContextAction()
    {
        return !IsBusy && _workspaceIndex is not null && ActiveWorkspace is not null && SelectedCount > 0;
    }

    [RelayCommand]
    private void ToggleClipboardBongo()
    {
        if (IsClipboardBongoEnabled)
        {
            IsClipboardBongoEnabled = false;
            _clipboardMonitorService.Stop();
            _execScriptPromptService.Dismiss();
            ClipboardBongoStatus = "Aus · Zwischenablage wird nicht beobachtet";
            _pendingClipboardRequest = null;
            HasPendingClipboardRequest = false;
            ActivityText = "Clipboard Bongo ist aus.";
        }
        else
        {
            IsClipboardBongoEnabled = true;
            _clipboardMonitorService.Start();
            ClipboardBongoStatus = "An · wartet auf eine Dateianforderung";
            ActivityText = "Clipboard Bongo ist an.";
        }
    }

    [RelayCommand(CanExecute = nameof(CanAcceptClipboardRequest))]
    private async Task AcceptClipboardRequestAsync()
    {
        if (string.IsNullOrWhiteSpace(_pendingClipboardRequest))
        {
            return;
        }

        SelectedSection = MainSection.Banana;
        await ProcessPendingClipboardRequestAsync();
    }

    private bool CanAcceptClipboardRequest() =>
        IsClipboardBongoEnabled && HasPendingClipboardRequest && !IsBusy;

    private async void OnClipboardMonitorTextChanged(object? sender, ClipboardTextChangedEventArgs e)
    {
        if (!IsClipboardBongoEnabled)
        {
            return;
        }

        var text = e.Text;

        if (_clipboardOwnOutputGuard.ShouldSuppress(text))
        {
            ClipboardBongoStatus = "An · eigene Ausgabe einmalig ignoriert";
            return;
        }

        if (!ClipboardRequestDetector.IsExplicitlyAddressed(text))
        {
            return;
        }

        if (ChatProtocolRequestParser.IsDiscoveryRequest(text))
        {
            IReadOnlyList<WorkspaceInstanceRegistration> discovered;
            try
            {
                if (!DiscoveryRegistry.TryClaimDiscovery(e.SequenceNumber, out discovered)) return;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
            {
                Trace.TraceWarning("Discovery konnte nicht eindeutig übernommen werden: " + exception.Message);
                return;
            }
            await ProcessAcceptedClipboardRequestAsync("LIST-WORKSPACES", async () =>
            {
                await SetOwnClipboardMarkdownFileAsync(
                    "ChatABC-Workspaces.md",
                    WorkspaceDiscoveryRegistry.FormatMarkdown(discovered),
                    includeWorkspaceOrigin: false);
                ClipboardBongoStatus = "An · LIST-WORKSPACES fertig · Markdown-Datei im Clipboard";
                ActivityText = $"{discovered.Count} aktive Workspace-Instanz(en) als Markdown-Datei für den Chat bereit.";
            });
            return;
        }

        // Route even malformed/unknown requests before any state change or output.
        if (ClipboardRequestDetector.IsExplicitChatAbcRequest(text) &&
            (ActiveWorkspace is null || _workspaceLease is null ||
             !_chatProtocolRequestParser.IsAddressedToWorkspace(text, ActiveWorkspace.WorkspaceId))) return;

        if (DialogOwnerPolicy.HasPendingConfirmation &&
            ClipboardRequestDetector.IsExplicitChatAbcRequest(text))
        {
            // Routing was checked above; do not interrupt a different workspace.
            if (TryGetChatAbcRequestName(text, out var waitingRequest))
                await PublishRequestErrorAsync(waitingRequest, "BUSY",
                    "Eine Benutzerbestätigung wartet. Dialog über das Chat-ABC-Tray-Symbol anzeigen, dann Request erneut senden.");
            return;
        }

        if (_chatProtocolRequestParser.TryParseUpdatePackage(
                text,
                out var updatePackageRequest) &&
            updatePackageRequest is not null)
        {
            var requestName = updatePackageRequest.Kind == UpdatePackageProtocolRequestKind.UpdateStatus
                ? "UPDATE-STATUS"
                : "APPLY-UPDATE";
            if (updatePackageRequest.IsValid)
            {
                await ProcessAcceptedClipboardRequestAsync(
                    requestName,
                    () => ProcessUpdatePackageProtocolRequestAsync(updatePackageRequest));
            }
            else
            {
                await ProcessUpdatePackageProtocolRequestAsync(updatePackageRequest);
            }
            return;
        }

        if (_chatProtocolRequestParser.TryParseChangePackage(
                text,
                out var changePackageRequest) &&
            changePackageRequest is not null)
        {
            var requestName = changePackageRequest.Kind == ChangePackageProtocolRequestKind.PatchStatus
                ? "PATCH-STATUS"
                : "APPLY-CHANGE-PACKAGE";
            if (changePackageRequest.IsValid)
            {
                await ProcessAcceptedClipboardRequestAsync(
                    requestName,
                    () => ProcessChangePackageProtocolRequestAsync(changePackageRequest));
            }
            else
            {
                await ProcessChangePackageProtocolRequestAsync(changePackageRequest);
            }
            return;
        }

        if (_chatProtocolRequestParser.TryParseFileTruth(
                text,
                out var fileTruthRequest) &&
            fileTruthRequest is not null)
        {
            if (fileTruthRequest.IsValid)
            {
                await ProcessAcceptedClipboardRequestAsync(
                    GetFileTruthRequestName(fileTruthRequest.Kind),
                    () => ProcessFileTruthProtocolRequestAsync(fileTruthRequest, text));
            }
            else
            {
                await ProcessFileTruthProtocolRequestAsync(
                    fileTruthRequest,
                    text);
            }
            return;
        }

        if (_chatProtocolRequestParser.TryParse(text, out var protocolRequest) && protocolRequest is not null)
        {
            if (protocolRequest.IsValid)
            {
                await ProcessAcceptedClipboardRequestAsync(
                    GetChatProtocolRequestName(protocolRequest.Kind),
                    () => ProcessProtocolRequestAsync(protocolRequest, text));
            }
            else
            {
                await ProcessProtocolRequestAsync(protocolRequest, text);
            }
            return;
        }

        if (TryGetChatAbcRequestName(text, out var unsupportedRequestName))
        {
            await PublishRequestErrorAsync(
                unsupportedRequestName,
                "UNSUPPORTED_REQUEST",
                $"Der CHAT-ABC-REQUEST '{unsupportedRequestName}' ist unbekannt oder wird von dieser Version nicht unterstützt.");
            return;
        }

        if (_execScriptParser.TryParse(text, out var scriptRequest, out var scriptReason))
        {
            if (scriptRequest is not null)
            {
                if (!WorkspaceRequestRouting.OwnsScript(scriptRequest, ActiveWorkspace) || _workspaceLease is null) return;
                if (DialogOwnerPolicy.TryActivatePendingConfirmation()) return;
                var scriptWorkspace = ActiveWorkspace!;
                var scriptGit = await _gitStatusService.GetContextSummaryAsync(scriptWorkspace.RootPath);
                if (!TryRefreshOwnedScript(scriptRequest, out var freshScript)) return;
                scriptRequest = freshScript!;
                if (!_workspaceGuard.TryValidateScriptTarget(scriptRequest, scriptWorkspace, scriptGit, out var targetError))
                {
                    await PublishRequestErrorAsync("EXEC-SCRIPT", "REJECTED", targetError);
                    return;
                }
                RequestToast(
                    "Chat ABC · Exec Script bereit",
                    $"{scriptRequest.ScriptName}: Hier klicken, um den Start zu prüfen.",
                    7000,
                    () => _ = ShowRoutedScriptPromptAsync(scriptRequest));
                ClipboardBongoStatus = "An · Exec Script erkannt · Bestätigung erforderlich";
                ActivityText =
                    $"Exec Script erkannt: {scriptRequest.ScriptName} · Dialog erst nach Toast-Klick.";
            }

            return;
        }

        if (ExecScriptParser.LooksLikeScriptLaunch(text))
        {
            // No safely resolved owner: no process may publish an error.
            return;
        }

        if (!_clipboardRequestDetector.TryDetect(text, out var requestedPaths, out var rejectionReason))
        {
            if (!string.IsNullOrWhiteSpace(rejectionReason))
            {
                ClipboardBongoStatus = "An · großer oder eigener Kontext ignoriert";
                ActivityText = $"Clipboard Bongo ignoriert: {rejectionReason}";
            }
            return;
        }

        SelectedSection = MainSection.Banana;
        SetPendingClipboardRequest(
            string.Join(Environment.NewLine, requestedPaths),
            ChatProtocolOutputMode.Auto,
            text);

        try
        {
            if (_workspaceIndex is null)
            {
                ClipboardBongoStatus = $"Dateianforderung erkannt · {requestedPaths.Count} Verweis(e) · Workspace auswählen";
                await ChooseWorkspaceAsync();
                return;
            }

            await ProcessPendingClipboardRequestAsync();
        }
        catch (Exception exception)
        {
            ClipboardBongoStatus = "An · Dateianforderung konnte nicht verarbeitet werden";
            ActivityText = $"Dateianforderung konnte nicht verarbeitet werden: {exception.Message}";
        }
    }

    private async Task ProcessAcceptedClipboardRequestAsync(
        string requestName,
        Func<Task> processAsync)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(requestName);
        ArgumentNullException.ThrowIfNull(processAsync);

        if (Interlocked.CompareExchange(
                ref _acceptedClipboardRequestInFlight,
                1,
                0) != 0)
        {
            if (requestName == "LIST-WORKSPACES")
            {
                // The globally claimed read-only registry snapshot does not
                // start workspace work or release the existing in-flight guard.
                await processAsync();
                return;
            }
            ClipboardBongoStatus =
                $"An · {requestName} nicht erneut gestartet · anderer Clipboard-Request läuft";
            ActivityText =
                $"{requestName}: Doppelstart während laufender Clipboard-Verarbeitung verhindert.";
            return;
        }

        try
        {
            var processingText =
                "CHAT-ABC-RESULT: PROCESSING" + Environment.NewLine +
                "STATUS: BUSY" + Environment.NewLine +
                $"REQUEST: {requestName}" + Environment.NewLine +
                (requestName != "LIST-WORKSPACES" && ActiveWorkspace is not null ? WorkspaceTargetFormatter.FormatOrigin(ActiveWorkspace) : string.Empty) +
                "MESSAGE: Der angeforderte Vorgang wird noch verarbeitet. Das Ergebnis ist noch nicht verfügbar.";

            try
            {
                await SetOwnClipboardTextAsync(processingText);
            }
            catch (System.Runtime.InteropServices.COMException exception)
            {
                ReportClipboardWriteFailure(
                    requestName,
                    "Der Request wurde nicht gestartet, weil der PROCESSING-Status trotz begrenzter Clipboard-Wiederholungsversuche nicht geschrieben werden konnte.",
                    exception);
                return;
            }

            ClipboardBongoStatus =
                $"An · {requestName} wird verarbeitet · Ergebnis noch nicht verfügbar";
            ActivityText =
                $"{requestName}: Request übernommen, Verarbeitung läuft.";

            try
            {
                await processAsync();
            }
            catch (System.Runtime.InteropServices.COMException exception)
            {
                ReportClipboardWriteFailure(
                    requestName,
                    "Der Vorgang wurde verarbeitet, aber das finale Ergebnis konnte trotz begrenzter Clipboard-Wiederholungsversuche nicht geschrieben werden.",
                    exception);
            }
        }
        finally
        {
            Interlocked.Exchange(
                ref _acceptedClipboardRequestInFlight,
                0);
            ScheduleNextWatchedPackage();
        }
    }

    private void ReportClipboardWriteFailure(
        string requestName,
        string message,
        Exception exception)
    {
        ClipboardBongoStatus =
            $"An · {requestName} · Clipboard-Fehler · Ergebnis nicht bereit";
        ActivityText = $"{requestName}: {message} {exception.Message}";
        _appDialogService.ShowError(
            "Zwischenablage",
            $"{message}{Environment.NewLine}{Environment.NewLine}{exception.Message}");
        RequestToast(
            $"Chat ABC · {requestName} · Clipboard-Fehler",
            "Das Ergebnis ist nicht als bereit markiert. Details stehen im Fehlerdialog.",
            7000);
    }

    private void SetPendingClipboardRequest(
        string text,
        ChatProtocolOutputMode outputMode = ChatProtocolOutputMode.Auto,
        string? originalRequest = null)
    {
        _pendingClipboardRequest = text;
        _pendingOriginalRequest = originalRequest;
        _pendingOutputMode = outputMode;
        _pendingClipboardRequestVersion++;
        HasPendingClipboardRequest = true;
        ActivityText = "Dateianforderung im Clipboard erkannt.";
    }

    private void LaunchExecScript(ScriptLaunchRequest request)
    {
        _ = LaunchExecScriptAsync(request);
    }

    private async Task ShowRoutedScriptPromptAsync(ScriptLaunchRequest request, string? expectedSha256 = null)
    {
        if (DialogOwnerPolicy.HasPendingConfirmation || IsBusy || _isProcessingWatchedPackage || IsClipboardRequestInFlight) return;
        if (!TryRefreshOwnedScript(request, out var refreshed, expectedSha256)) return;
        request = refreshed!;
        var workspace = ActiveWorkspace!;
        var git = await _gitStatusService.GetContextSummaryAsync(workspace.RootPath);
        if (!ReferenceEquals(workspace, ActiveWorkspace) || !TryRefreshOwnedScript(request, out refreshed, expectedSha256)) return;
        if (DialogOwnerPolicy.TryActivatePendingConfirmation() || IsBusy || _isProcessingWatchedPackage || IsClipboardRequestInFlight) return;
        request = refreshed!;
        if (!_workspaceGuard.TryValidateScriptTarget(request, workspace, git, out var error))
        {
            await PublishRequestErrorAsync("EXEC-SCRIPT", "REJECTED", error);
            return;
        }
        if (expectedSha256 is null)
            _execScriptPromptService.Show(request, LaunchExecScript);
        else
            _execScriptPromptService.Show(request, confirmed => _ = LaunchExecScriptAsync(confirmed, expectedSha256));
    }

    private bool TryRefreshOwnedScript(ScriptLaunchRequest request, out ScriptLaunchRequest? refreshed, string? expectedSha256 = null)
    {
        refreshed = null;
        if (expectedSha256 is not null && !IsClipboardBongoEnabled) return false;
        using var verified = expectedSha256 is null ? null : OpenVerifiedScript(request.ScriptPath, expectedSha256);
        if (expectedSha256 is not null && verified is null) return false;
        return _workspaceLease is not null &&
               _execScriptParser.TryParse(ExecScriptParser.AddressMarker + Environment.NewLine +
                   $"powershell.exe -NoProfile -ExecutionPolicy Bypass -File \"{request.ScriptPath}\"", out refreshed, out _) &&
               WorkspaceRequestRouting.OwnsScript(refreshed!, ActiveWorkspace);
    }

    private static FileStream? OpenVerifiedScript(string path, string expectedSha256)
    {
        FileStream? stream = null;
        try
        {
            if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0) return null;
            stream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            if (string.Equals(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(stream)), expectedSha256, StringComparison.OrdinalIgnoreCase))
            {
                var verified = stream;
                stream = null;
                return verified;
            }
            return null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) { return null; }
        finally { stream?.Dispose(); }
    }

    private async Task LaunchExecScriptAsync(ScriptLaunchRequest request, string? expectedSha256 = null)
    {
        if (IsBusy || !TryRefreshOwnedScript(request, out var refreshed, expectedSha256)) return;
        request = refreshed!;
        var workspace = ActiveWorkspace;
        if (_workspaceIndex is null || workspace is null)
        {
            ActivityText = "Exec Script benötigt einen geladenen Workspace.";
            return;
        }

        IsBusy = true;
        try
        {
            var git = await _gitStatusService.GetContextSummaryAsync(workspace.RootPath);
            if (!TryRefreshOwnedScript(request, out refreshed, expectedSha256)) return;
            request = refreshed!;
            if (!_workspaceGuard.TryValidateScriptTarget(request, workspace, git, out var guardMessage))
            {
                await PublishRequestErrorAsync("EXEC-SCRIPT", "REJECTED", guardMessage);
                _appDialogService.ShowError("Workspace Guard", guardMessage);
                return;
            }

            // Keep the automatically offered bytes locked against writes/deletion
            // until the confirmed script has completed.
            using var verified = expectedSha256 is null ? null : OpenVerifiedScript(request.ScriptPath, expectedSha256);
            if (expectedSha256 is not null && verified is null)
            {
                ActivityText = "Exec Script wurde seit dem Angebot geändert. Bitte erneut anbieten lassen.";
                return;
            }
            ActivityText = $"Exec Script läuft sichtbar: {request.ScriptName}";
            var outcome = await _execScriptExecutionService.ExecuteAsync(request, _workspaceIndex.RootPath);
            if (!outcome.IsSuccess)
            {
                ActivityText = outcome.Message;
                if (outcome.FailureReport is not null)
                {
                    var failureMarkdown = ExecScriptFailureReportFormatter.Format(outcome.FailureReport) +
                        $"WORKSPACE-ID: {workspace.WorkspaceId}{Environment.NewLine}";
                    await SetOwnClipboardMarkdownFileAsync(
                        "ChatABC-Exec-Script-Fehlerbericht.md",
                        failureMarkdown);
                    _execScriptResultDialogService.ShowFailure(
                        outcome.FailureReport,
                        report => SetOwnClipboardMarkdownFileAsync(
                            "ChatABC-Exec-Script-Fehlerbericht.md",
                            report + $"WORKSPACE-ID: {workspace.WorkspaceId}{Environment.NewLine}"));
                }
                else
                {
                    _appDialogService.ShowError("Exec Script", outcome.Message);
                }
                return;
            }

            ActivityText = outcome.Message;
            await SetOwnClipboardMarkdownFileAsync(
                "ChatABC-Exec-Script-Ergebnis.md",
                ExecScriptFailureReportFormatter.FormatSuccess(request.ScriptName, request.ScriptPath, outcome.ProcessResult!) +
                $"WORKSPACE-ID: {workspace.WorkspaceId}{Environment.NewLine}");
            ClipboardBongoStatus = "An · Exec Script beendet · Ergebnis im Clipboard";
            _execScriptResultDialogService.ShowSuccess(outcome.DebugExecutablePath, StartDebugApplication);
        }
        finally { IsBusy = false; }
    }

    private void StartDebugApplication(string executablePath)
    {
        try
        {
            _applicationLauncher.Launch(executablePath);
            ActivityText = $"App gestartet: {Path.GetFileName(executablePath)}";
        }
        catch (Exception exception)
        {
            ActivityText = $"App konnte nicht gestartet werden: {exception.Message}";
            _appDialogService.ShowError("App starten", ActivityText);
        }
    }

    private void SetNoExportableFilesStatus()
    {
        ContextHeadline = "Keine Datei ausgewählt";
        ContextSummary = MissingCount > 0 && FoundCount == 0
            ? "Die angeforderten Dateien wurden nicht gefunden. Es wurde nichts ausgeführt."
            : "Wähle mindestens eine gefundene Datei aus.";
        ActivityText = "Kein Kontext erstellt: keine exportierbare Datei ausgewählt.";
    }

    [RelayCommand(CanExecute = nameof(CanClearRequest))]
    private void ClearRequest()
    {
        ReplaceResults(Array.Empty<FileMatchResult>());
        _originalRequest = string.Empty;
        _requestPathText = string.Empty;
        _pendingClipboardRequest = null;
        _pendingOriginalRequest = null;
        _pendingOutputMode = ChatProtocolOutputMode.Auto;
        _requestedOutputMode = ChatProtocolOutputMode.Auto;
        HasPendingClipboardRequest = false;
        RequestPreview = "Kopiere eine Dateianforderung aus dem Chat.";
        DetectionHeadline = "Ich warte auf Deine Anforderung";
        DetectionSummary = "Dateipfade, Markdown-Listen und einzelne Dateinamen werden automatisch erkannt.";
        ContextHeadline = "Noch keine Kokosnuss zu knacken";
        ContextSummary = "Sobald Dateien erkannt wurden, entsteht hier mit einem Klick Dein Kontextpaket.";
        ClipboardBongoStatus = IsClipboardBongoEnabled
            ? "An · wartet auf eine Dateianforderung"
            : "Aus · Zwischenablage wird nicht beobachtet";
        ActivityText = "Anforderung und Ergebnisse vollständig zurückgesetzt.";
        NotifyCommandStates();
    }

    private bool CanClearRequest()
    {
        return !IsBusy &&
               (HasResults ||
                HasPendingClipboardRequest ||
                !string.IsNullOrWhiteSpace(_originalRequest));
    }

    [RelayCommand]
    private void ToggleFeatureJungle()
    {
        IsFeatureJungleOpen = !IsFeatureJungleOpen;
    }

    [RelayCommand]
    private void ToggleAnnoyingMusic()
    {
        IsAnnoyingMusicMuted = true;
        ActivityText = "Audio ist dauerhaft deaktiviert.";
    }

    [RelayCommand]
    private void ShowAbout()
    {
        _appDialogService.ShowAbout();
    }

    [RelayCommand]
    private void ShowApe()
    {
        SelectedSection = MainSection.Ape;
    }

    [RelayCommand]
    private void ShowBanana()
    {
        SelectedSection = MainSection.Banana;
    }

    [RelayCommand]
    private void ShowCoconut()
    {
        SelectedSection = MainSection.Coconut;
    }

    internal void OpenRepositoryExplorer()
    {
        if (_workspaceIndex is null)
        {
            ActivityText = "Repository Explorer benötigt zuerst einen Workspace.";
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = $"\"{_workspaceIndex.RootPath}\"",
                UseShellExecute = true
            });
            ActivityText = "Repository Explorer geöffnet.";
        }
        catch (Exception exception)
        {
            ActivityText = $"Repository Explorer konnte nicht geöffnet werden: {exception.Message}";
        }
    }

    internal async Task CopyGitChangesAsync()
    {
        var workspace = ActiveWorkspace;
        if (_workspaceIndex is null || workspace is null || IsBusy)
        {
            ActivityText = _workspaceIndex is null || workspace is null
                ? "Änderungen kopieren benötigt zuerst einen Workspace."
                : "Bitte warte, bis der aktuelle Vorgang abgeschlossen ist.";
            return;
        }

        IsBusy = true;
        BusyText = "Diff Bongo liest die Git-Änderungen …";
        try
        {
            var git = await GetRequiredGitContextAsync(workspace, "Git-Änderungen");
            if (git is null)
            {
                await PublishRequestErrorAsync(
                    "GIT-CHANGES",
                    "ERROR",
                    "Git-Metadaten konnten für den aktiven Workspace nicht konsistent ermittelt werden.");
                return;
            }

            var result = await _gitStatusService.BuildChangeContextAsync(_workspaceIndex.RootPath);
            if (!result.IsRepository || !result.IsSafe || string.IsNullOrWhiteSpace(result.Markdown))
            {
                await PublishRequestErrorAsync(
                    "GIT-CHANGES",
                    "ERROR",
                    result.Message);
                return;
            }

            var guidance = await _assistantGuidanceService.LoadAsync(workspace.RootPath);
            var markdown = WorkspaceTargetFormatter.FormatMarkdown(workspace, git) +
                           AssistantGuidanceFormatter.FormatCompact(guidance) + "\n\n" +
                           result.Markdown;
            await SetOwnClipboardMarkdownFileAsync(
                "ChatABC-Git-Changes.md",
                markdown);
            ClipboardBongoStatus = "An · GIT-CHANGES fertig · Ergebnis im Clipboard";
            ActivityText = "Git-Änderungen als Textdatei für den Chat bereit.";
        }
        catch (Exception exception)
        {
            await PublishRequestErrorAsync(
                "GIT-CHANGES",
                "ERROR",
                exception.Message);
        }
        finally
        {
            IsBusy = false;
            BusyText = string.Empty;
            NotifyCommandStates();
        }
    }

    private async Task<bool> LoadWorkspaceAsync(
        string path,
        bool showErrors,
        WorkspaceProfile? profile)
    {
        if (IsBusy || Volatile.Read(ref _acceptedClipboardRequestInFlight) != 0) return false;
        IsBusy = true;
        BusyText = "Der Workspace wird indexiert …";
        WorkspaceInstanceLease? nextLease = null;

        try
        {
            var index = await _fileIndexService.BuildAsync(path);
            var freshCatalog = await _workspaceStore.LoadAsync();
            ReplaceWorkspaces(freshCatalog.Workspaces);
            var existingProfile = Workspaces.FirstOrDefault(workspace =>
                WorkspaceGuard.PathsEqual(workspace.RootPath, index.RootPath));
            var activeProfile = existingProfile is null
                ? WorkspaceProfileFactory.Create(index.RootPath, DateTimeOffset.Now)
                : existingProfile with { RootPath = index.RootPath, LastUsedAt = DateTimeOffset.Now };

            _workspaceGuard.EnsureActiveWorkspace(activeProfile, index);
            if (string.Equals(_workspaceLease?.WorkspaceId, activeProfile.WorkspaceId, StringComparison.OrdinalIgnoreCase) &&
                !WorkspaceGuard.PathsEqual(_workspaceLease!.RootPath, activeProfile.RootPath))
                throw new InvalidOperationException("Der Root des aktiven Workspace wurde außerhalb dieser Instanz geändert. Bitte die Instanz beenden und den Workspace erneut auswählen.");
            if (!string.Equals(_workspaceLease?.WorkspaceId, activeProfile.WorkspaceId, StringComparison.OrdinalIgnoreCase))
            {
                nextLease = WorkspaceInstanceLease.TryAcquire(activeProfile.WorkspaceId, activeProfile.RootPath);
                if (nextLease is null)
                {
                    var message = $"Workspace '{activeProfile.DisplayName}' ({activeProfile.WorkspaceId}) ist bereits in einer anderen Chat-ABC-Instanz aktiv. Bitte dort freigeben oder einen anderen Workspace wählen.";
                    ActivityText = message;
                    WorkspaceStatus = "Workspace bereits in anderer Instanz aktiv";
                    if (showErrors) _appDialogService.ShowInfo("Workspace bereits aktiv", message);
                    return false;
                }
            }
            var nextWorkspaces = NormalizeWorkspaces(
                Workspaces
                    .Where(workspace => !string.Equals(
                        workspace.WorkspaceId,
                        activeProfile.WorkspaceId,
                        StringComparison.OrdinalIgnoreCase))
                    .Append(activeProfile));

            await _workspaceStore.SaveAsync(new WorkspaceCatalog(
                WorkspaceCatalog.CurrentSchemaVersion,
                activeProfile.WorkspaceId,
                nextWorkspaces));

            var workspaceChanged = !string.Equals(
                ActiveWorkspace?.WorkspaceId,
                activeProfile.WorkspaceId,
                StringComparison.OrdinalIgnoreCase);
            var publishedCatalog = await _workspaceStore.LoadAsync();
            // Publish only after every asynchronous load/save succeeded. The
            // following UI-thread commit is synchronous; keep the old lease
            // alive until the new registration and active state are committed.
            DiscoveryRegistry.Publish(activeProfile, nextLease ?? _workspaceLease!);
            _workspaceIndex = index;
            var previousLease = _workspaceLease;
            if (nextLease is not null)
            {
                _workspaceLease = nextLease;
                nextLease = null;
            }
            ActiveWorkspace = activeProfile;
            if (!ReferenceEquals(previousLease, _workspaceLease)) previousLease?.Dispose();
            ReplaceWorkspaces(publishedCatalog.Workspaces);
            WorkspacePath = index.RootPath;
            WorkspaceName = activeProfile.DisplayName;
            WorkspaceStatus = $"{index.Files.Count:N0} Textdateien bereit · {activeProfile.WorkspaceId}";
            Coconut.SetWorkspace(index);
            ActivityText = workspaceChanged
                ? $"Workspace gewechselt · Jetzt aktiv: {WorkspaceName}"
                : $"Workspace geladen: {WorkspaceName}";

            if (workspaceChanged)
            {
                _execScriptPromptService.Dismiss();
                InvalidateDevelopmentSession();
            }

            if (!string.IsNullOrWhiteSpace(_requestPathText))
            {
                var requestedPaths = _fileRequestParser.Parse(_requestPathText);
                ReplaceResults(requestedPaths.Select(requestedPath => _fileRequestResolver.Resolve(requestedPath, index)));
                RefreshResultSummary();
            }

            return true;
        }
        catch (Exception exception)
        {
            if (showErrors)
            {
                _appDialogService.ShowError("Workspace", $"Der Workspace konnte nicht geladen werden.\n\n{exception.Message}");
            }

            WorkspaceStatus = "Workspace konnte nicht geladen werden";
            return false;
        }
        finally
        {
            nextLease?.Dispose();
            IsBusy = false;
            BusyText = string.Empty;
            NotifyCommandStates();
        }
    }

    private void AnnounceChatAbcRequest(string requestName)
    {
        ClipboardBongoStatus = $"An · {requestName} erkannt";
        ActivityText = $"{requestName} erkannt · Verarbeitung läuft.";
    }

    private async Task PublishRequestErrorAsync(
        string requestName,
        string status,
        string message)
    {
        await SetOwnClipboardMarkdownFileAsync(
            "ChatABC-Request-Error.md",
            "CHAT-ABC-RESULT: " + requestName + Environment.NewLine +
            "STATUS: " + status + Environment.NewLine +
            "MESSAGE: " + message);

        ClipboardBongoStatus = $"An · {requestName} · {status} · Bericht im Clipboard";
        ActivityText = $"{requestName}: {message}";
        RequestToast(
            $"Chat ABC · {requestName} · {status}",
            "ChatABC-Request-Error.md liegt in der Zwischenablage.",
            5000);
    }

    private static bool TryGetChatAbcRequestName(string text, out string requestName)
    {
        requestName = string.Empty;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var line = text.Split(
                new[] { '\r', '\n' },
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .FirstOrDefault(candidate =>
                candidate.StartsWith("CHAT-ABC-REQUEST:", StringComparison.OrdinalIgnoreCase));

        if (line is null)
        {
            return false;
        }

        requestName = line[(line.IndexOf(':') + 1)..].Trim();
        return !string.IsNullOrWhiteSpace(requestName);
    }

    private static string GetChatProtocolRequestName(ChatProtocolRequestKind kind) => kind switch
    {
        ChatProtocolRequestKind.CurrentFiles => "CURRENT-FILES",
        ChatProtocolRequestKind.ProjectOverview => "PROJECT-OVERVIEW",
        ChatProtocolRequestKind.SearchIndex => "SEARCH-INDEX",
        ChatProtocolRequestKind.SymbolIndex => "SYMBOL-INDEX",
        ChatProtocolRequestKind.FindSymbol => "FIND-SYMBOL",
        ChatProtocolRequestKind.FindReferences => "FIND-REFERENCES",
        ChatProtocolRequestKind.GitChanges => "GIT-CHANGES",
        ChatProtocolRequestKind.ChangesSinceSync => "CHANGES-SINCE-SYNC",
        ChatProtocolRequestKind.Vs2AiContext => "VS2AI-CONTEXT",
        ChatProtocolRequestKind.AdvancedCapabilities => "ADVANCED-CAPABILITIES",
        ChatProtocolRequestKind.ExpertCapabilities => "EXPERT-CAPABILITIES",
        ChatProtocolRequestKind.FullVerification => "FULL",
        ChatProtocolRequestKind.ListWorkspaces => "LIST-WORKSPACES",
        ChatProtocolRequestKind.OperationContract => "OPERATION-CONTRACT",
        ChatProtocolRequestKind.PrepareOperation => "PREPARE-OPERATION",
        ChatProtocolRequestKind.GitPublish => "GIT_PUBLISH",
        _ => kind.ToString().ToUpperInvariant()
    };

    private async Task ProcessProtocolRequestAsync(
        ChatProtocolRequest request,
        string originalRequestText)
    {
        var requestName = GetChatProtocolRequestName(request.Kind);
        AnnounceChatAbcRequest(requestName);

        if (!request.IsValid)
        {
            await PublishRequestErrorAsync(
                requestName,
                "INVALID_REQUEST",
                request.ValidationError ?? "Der Request ist ungültig.");
            return;
        }

        if (IsBusy)
        {
            await PublishRequestErrorAsync(
                requestName,
                "BUSY",
                "Chat ABC verarbeitet bereits einen anderen Vorgang. Request bitte danach erneut senden.");
            return;
        }

        if (request.Kind == ChatProtocolRequestKind.CurrentFiles)
        {
            if (string.IsNullOrWhiteSpace(request.Query))
            {
                await PublishRequestErrorAsync(
                    requestName,
                    "INVALID_REQUEST",
                    "CURRENT-FILES enthält keine Dateiverweise.");
                return;
            }

            SelectedSection = MainSection.Banana;
            SetPendingClipboardRequest(
                request.Query,
                request.Output,
                originalRequestText);

            if (ActiveWorkspace is null || _workspaceIndex is null)
            {
                ClipboardBongoStatus = "Dateianforderung erkannt · Workspace auswählen";
                await ChooseWorkspaceAsync();
                return;
            }

            if (!string.IsNullOrWhiteSpace(request.WorkspaceId) &&
                !string.Equals(request.WorkspaceId, ActiveWorkspace.WorkspaceId, StringComparison.OrdinalIgnoreCase))
            {
                _pendingClipboardRequest = null;
                _pendingOriginalRequest = null;
                _pendingOutputMode = ChatProtocolOutputMode.Auto;
                HasPendingClipboardRequest = false;
                await PublishRequestErrorAsync(
                    requestName,
                    "WRONG_WORKSPACE",
                    $"Workspace-ID '{request.WorkspaceId}' passt nicht zum aktiven Workspace '{ActiveWorkspace.WorkspaceId}'.");
                return;
            }

            await ProcessPendingClipboardRequestAsync();
            return;
        }

        if (ActiveWorkspace is null || _workspaceIndex is null)
        {
            await PublishRequestErrorAsync(
                requestName,
                "NO_WORKSPACE",
                "Der Request benötigt zuerst einen aktiven Workspace.");
            return;
        }

        if (!string.IsNullOrWhiteSpace(request.WorkspaceId) &&
            !string.Equals(request.WorkspaceId, ActiveWorkspace.WorkspaceId, StringComparison.OrdinalIgnoreCase))
        {
            await PublishRequestErrorAsync(
                requestName,
                "WRONG_WORKSPACE",
                $"Workspace-ID '{request.WorkspaceId}' passt nicht zum aktiven Workspace '{ActiveWorkspace.WorkspaceId}'.");
            return;
        }

        SelectedSection = request.Kind is ChatProtocolRequestKind.AdvancedCapabilities or ChatProtocolRequestKind.ExpertCapabilities or ChatProtocolRequestKind.OperationContract or ChatProtocolRequestKind.PrepareOperation or ChatProtocolRequestKind.GitPublish
            ? MainSection.Ape
            : MainSection.Coconut;

        switch (request.Kind)
        {
            case ChatProtocolRequestKind.ProjectOverview or ChatProtocolRequestKind.Vs2AiContext:
                await CopySolutionOverviewAsync(requestName);
                break;
            case ChatProtocolRequestKind.GitChanges:
                await CopyGitChangesAsync();
                break;
            case ChatProtocolRequestKind.ChangesSinceSync:
                await CopyChangesSinceSyncAsync(requestName);
                break;
            case ChatProtocolRequestKind.SearchIndex:
                await CopySearchIndexAsync(request.Query);
                break;
            case ChatProtocolRequestKind.SymbolIndex:
                await CopySymbolIndexAsync(request.Query);
                break;
            case ChatProtocolRequestKind.FindSymbol:
                await CopyFindSymbolAsync(request.Query);
                break;
            case ChatProtocolRequestKind.FindReferences:
                await CopyFindReferencesAsync(request.Query);
                break;
            case ChatProtocolRequestKind.AdvancedCapabilities:
                await CopyChatCapabilitiesAsync(ChatCapabilityLevel.Advanced);
                break;
            case ChatProtocolRequestKind.ExpertCapabilities:
                await CopyChatCapabilitiesAsync(ChatCapabilityLevel.Expert);
                break;
            case ChatProtocolRequestKind.OperationContract:
                await CopyOperationContractAsync(request.Query!);
                break;
            case ChatProtocolRequestKind.PrepareOperation:
                await PrepareOperationAsync(request.Operation!, request.Query, request.Directories, originalRequestText);
                break;
            case ChatProtocolRequestKind.GitPublish:
                await RunGitPublishAsync(request);
                break;
            case ChatProtocolRequestKind.FullVerification:
                await RunFullVerificationAsync(ActiveWorkspace);
                break;
        }
    }

    private async Task RunGitPublishAsync(ChatProtocolRequest request)
    {
        var workspace = ActiveWorkspace;
        if (workspace is null) return;
        var files = request.Query!.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var publishRequest = new GitPublishRequest(
            workspace.WorkspaceId, files, request.CommitMessage!, request.RemoteName!, request.TargetBranch!);
        var preview = await _gitPublishService.CreatePreviewAsync(workspace, publishRequest);
        if (!preview.IsAllowed)
        {
            await SetOwnClipboardMarkdownFileAsync("ChatABC-GitPublish.md", new GitPublishResult(
                GitPublishStatus.Blocked, preview.Message, null, preview, Array.Empty<string>()).ToMarkdown());
            ActivityText = "GIT_PUBLISH wurde in der Vorschau blockiert.";
            return;
        }

        var previewText = string.Join(Environment.NewLine, new[]
        {
            $"Workspace: {preview.WorkspaceId}", $"Repository: {preview.RepositoryRoot}",
            $"Branch / HEAD: {preview.Branch} / {preview.Head}",
            $"Remote / Ziel: {preview.RemoteName} ({preview.RemoteUrl}) → {preview.TargetBranch}",
            "Dateien:", string.Join(Environment.NewLine, preview.Files.Select(file => "- " + file)),
            "Commit: " + request.CommitMessage,
            preview.Warnings.Count == 0 ? "Warnungen: keine" : "Warnungen:\n" + string.Join("\n", preview.Warnings.Select(warning => "- " + warning)),
            "\nCommit mit genau diesen Dateien erstellen?"
        });
        if (!_appDialogService.ConfirmApply("GIT_PUBLISH · Commit bestätigen", previewText))
        {
            await SetOwnClipboardMarkdownFileAsync("ChatABC-GitPublish.md", new GitPublishResult(
                GitPublishStatus.Cancelled, "Commit durch Benutzer abgebrochen.", null, preview, Array.Empty<string>()).ToMarkdown());
            return;
        }

        GitPublishResult commit;
        BusyText = "GIT_PUBLISH · Commit wird erstellt …";
        using (OperationProgressFactory(workspace.DisplayName))
            commit = await _gitPublishService.CommitAsync(workspace, publishRequest, preview);
        if (commit.Status != GitPublishStatus.Committed)
        {
            await SetOwnClipboardMarkdownFileAsync("ChatABC-GitPublish.md", commit.ToMarkdown());
            ActivityText = $"GIT_PUBLISH: {commit.Status}.";
            return;
        }
        if (!_appDialogService.ConfirmApply(
                "GIT_PUBLISH · Push separat bestätigen",
                $"Commit {commit.CommitId} wurde erstellt.\n\nRemote: {preview.RemoteUrl}\nZielbranch: {preview.TargetBranch}\n\nJetzt ohne Force-Push übertragen?"))
        {
            await SetOwnClipboardMarkdownFileAsync("ChatABC-GitPublish.md", new GitPublishResult(
                GitPublishStatus.Committed, "Commit erstellt; Push durch Benutzer abgebrochen.", commit.CommitId, preview, commit.GitOutput).ToMarkdown());
            return;
        }
        BusyText = "GIT_PUBLISH · Push läuft …";
        GitPublishResult result;
        using (OperationProgressFactory(workspace.DisplayName))
            result = await _gitPublishService.PushAsync(workspace, publishRequest, commit);
        await SetOwnClipboardMarkdownFileAsync("ChatABC-GitPublish.md", result.ToMarkdown());
        ActivityText = $"GIT_PUBLISH: {result.Status}.";
    }

    private async Task RunFullVerificationAsync(WorkspaceProfile workspace)
    {
        IsBusy = true;
        BusyText = "FULL-Verifikation läuft …";
        try
        {
            using var operationProgress = OperationProgressFactory(workspace.DisplayName);
            var progress = new Progress<string>(message => BusyText = message);
            var result = await _changePackageService.RunFullVerificationAsync(
                workspace,
                progress);

            await SetOwnClipboardMarkdownFileAsync(
                "ChatABC-FULL.md",
                result.Markdown);

            ClipboardBongoStatus = result.IsSuccess
                ? "An · FULL bestanden · Bericht im Clipboard"
                : "An · FULL fehlgeschlagen · Bericht im Clipboard";
            ActivityText = result.IsSuccess
                ? "FULL-Verifikation erfolgreich abgeschlossen."
                : "FULL-Verifikation abgeschlossen: mindestens ein Prüfschritt ist fehlgeschlagen.";
            RequestToast(
                result.IsSuccess ? "Chat ABC · FULL bestanden" : "Chat ABC · FULL fehlgeschlagen",
                "Strukturierter Verifikationsbericht liegt in der Zwischenablage.",
                6000);
        }
        catch (Exception exception)
        {
            await PublishRequestErrorAsync(
                "FULL",
                "FAILED",
                $"FULL-Verifikation konnte nicht abgeschlossen werden: {exception.Message}");
        }
        finally
        {
            IsBusy = false;
            BusyText = string.Empty;
        }
    }

    private async Task ProcessFileTruthProtocolRequestAsync(
        FileTruthProtocolRequest request,
        string originalRequestText)
    {
        var requestName = GetFileTruthRequestName(request.Kind);
        AnnounceChatAbcRequest(requestName);

        if (!request.IsValid)
        {
            var result =
                $"CHAT-ABC-RESULT: {GetFileTruthRequestName(request.Kind)}" +
                Environment.NewLine +
                "STATUS: INVALID_REQUEST" +
                Environment.NewLine +
                $"MESSAGE: {request.ValidationError}";
            await SetOwnClipboardMarkdownFileAsync(
                $"ChatABC-{GetFileTruthRequestName(request.Kind)}.md",
                result);
            ClipboardBongoStatus = $"An · {requestName} abgelehnt · Bericht im Clipboard";
            ActivityText = request.ValidationError ?? "Chat-ABC-Request ist ungültig.";
            RequestToast($"Chat ABC · {requestName} abgelehnt", "Fehlerbericht liegt in der Zwischenablage.", 5000);
            return;
        }

        if (IsBusy)
        {
            await PublishRequestErrorAsync(
                requestName,
                "BUSY",
                "Chat ABC verarbeitet bereits einen anderen Vorgang. Request bitte danach erneut senden.");
            return;
        }

        var workspace = ActiveWorkspace;
        var workspaceIndex = _workspaceIndex;
        if (workspace is null || workspaceIndex is null)
        {
            await PublishRequestErrorAsync(
                requestName,
                "NO_WORKSPACE",
                "Der Request benötigt zuerst einen aktiven Workspace.");
            return;
        }

        if (!string.IsNullOrWhiteSpace(request.WorkspaceId) &&
            !string.Equals(
                request.WorkspaceId,
                workspace.WorkspaceId,
                StringComparison.OrdinalIgnoreCase))
        {
            var result =
                $"CHAT-ABC-RESULT: {GetFileTruthRequestName(request.Kind)}" +
                Environment.NewLine +
                "STATUS: WRONG_WORKSPACE" +
                Environment.NewLine +
                $"EXPECTED-WORKSPACE-ID: {workspace.WorkspaceId}" +
                Environment.NewLine +
                $"REQUESTED-WORKSPACE-ID: {request.WorkspaceId}";
            await SetOwnClipboardMarkdownFileAsync(
                $"ChatABC-{GetFileTruthRequestName(request.Kind)}.md",
                result);
            ActivityText = "Chat-ABC-Request abgelehnt: falscher Workspace.";
            RequestToast(
                "Chat ABC · Workspace prüfen",
                "Falscher Workspace – Detailantwort liegt im Clipboard.",
                5000);
            return;
        }

        SelectedSection = MainSection.Banana;
        switch (request.Kind)
        {
            case FileTruthProtocolRequestKind.ReadFile:
                await CopyReadFileAsync(
                    workspace,
                    workspaceIndex,
                    request.Path!,
                    originalRequestText);
                break;
            case FileTruthProtocolRequestKind.WorktreeFiles:
                await CopyWorktreeFilesAsync(workspace);
                break;
        }
    }

    private async Task ProcessChangePackageProtocolRequestAsync(
        ChangePackageProtocolRequest request)
    {
        var requestName = request.Kind == ChangePackageProtocolRequestKind.PatchStatus
            ? "PATCH-STATUS"
            : "APPLY-CHANGE-PACKAGE";

        AnnounceChatAbcRequest(requestName);

        if (!request.IsValid)
        {
            await SetOwnClipboardMarkdownFileAsync(
                $"ChatABC-{requestName}.md",
                $"CHAT-ABC-RESULT: {requestName}" + Environment.NewLine +
                "STATUS: CONFLICT" + Environment.NewLine +
                $"MESSAGE: {request.ValidationError}");
            ClipboardBongoStatus = $"An · {requestName} abgelehnt · Bericht im Clipboard";
            ActivityText = request.ValidationError ?? $"{requestName} ist ungültig.";
            RequestToast($"Chat ABC · {requestName} abgelehnt", "Fehlerbericht liegt in der Zwischenablage.", 5000);
            return;
        }

        var workspace = ActiveWorkspace;
        if (workspace is null || _workspaceIndex is null)
        {
            await PublishRequestErrorAsync(
                requestName,
                "NO_WORKSPACE",
                "Der Request benötigt zuerst einen aktiven Workspace.");
            return;
        }

        if (IsBusy)
        {
            await PublishRequestErrorAsync(
                requestName,
                "BUSY",
                "Chat ABC verarbeitet bereits einen anderen Vorgang. Request bitte danach erneut senden.");
            return;
        }

        SelectedSection = MainSection.Coconut;
        IsBusy = true;
        BusyText = request.Kind == ChangePackageProtocolRequestKind.PatchStatus
            ? "Change Package wird anhand der aktuellen Dateien geprüft …"
            : "Change Package wird geprüft, angewendet und verifiziert …";
        try
        {
            var progress = CreateChangePackageProgress();
            ChangePackageExecutionResult result;
            if (request.Kind == ChangePackageProtocolRequestKind.PatchStatus)
                result = await _changePackageService.GetStatusAsync(workspace, request);
            else
            {
                result = await _changePackageService.GetStatusAsync(workspace, request);
                if (result.Status == ChangePackageStatus.Applicable && !ConfirmChangePackage(workspace, result, request.VerifyMode))
                {
                    // No second preflight or mutation on explicit cancellation. Preserve final handoff.
                    var diagnostic = new OperationDiagnosticSnapshot(workspace, "APPLY-CHANGE-PACKAGE", request.PackagePath);
                    diagnostic.Begin("APPROVAL");
                    diagnostic.Fail("APPROVAL_DECLINED", "The verified package was not approved.");
                    var message = $"CHAT-ABC-RESULT: APPLY-CHANGE-PACKAGE\nSTATUS: APPROVAL_REQUIRED\nWORKSPACE-ID: {workspace.WorkspaceId}\nMESSAGE: Keine Freigabe. Keine Datei wurde verändert.";
                    result = new ChangePackageExecutionResult(ChangePackageStatus.ApprovalRequired,
                        diagnostic.AppendTo(message, "APPROVAL_REQUIRED", "INVALID"));
                }
                else
                {
                    // Retain the normal Apply diagnostic even for non-applicable packages.
                    // A package becoming applicable between these checks still needs approval.
                    using var operationProgress = OperationProgressFactory(workspace.DisplayName);
                    result = await _changePackageService.ApplyAsync(workspace, request, progress, approval: result.Approval, requireApproval: true);
                }
            }

            await SetOwnClipboardMarkdownFileAsync(
                $"ChatABC-{requestName}.md",
                result.Markdown);

            ActivityText = $"{requestName}: {result.Status}. Text-Ergebnis liegt in der Zwischenablage.";
            RequestChangePackageResultToast(requestName, result.Status);
            StartAppliedDebugApplication(result);
        }
        catch (Exception exception)
        {
            await PublishRequestErrorAsync(
                requestName,
                "ERROR",
                exception.Message);
        }
        finally
        {
            IsBusy = false;
            BusyText = string.Empty;
            NotifyCommandStates();
        }
    }

    private async Task<UpdatePackageExecutionResult?> ProcessUpdatePackageProtocolRequestAsync(
        UpdatePackageProtocolRequest request)
    {
        var requestName = request.Kind == UpdatePackageProtocolRequestKind.UpdateStatus
            ? "UPDATE-STATUS"
            : "APPLY-UPDATE";

        AnnounceChatAbcRequest(requestName);
        if (!request.IsValid)
        {
            await PublishRequestErrorAsync(
                requestName,
                "INVALID_REQUEST",
                request.ValidationError ?? "Der Safe-ZIP-Request ist ungültig.");
            return null;
        }

        var workspace = ActiveWorkspace;
        if (workspace is null || _workspaceIndex is null)
        {
            await PublishRequestErrorAsync(
                requestName,
                "NO_WORKSPACE",
                "Der Safe-ZIP-Request benötigt zuerst einen aktiven Workspace.");
            return null;
        }

        if (IsBusy)
        {
            await PublishRequestErrorAsync(
                requestName,
                "BUSY",
                "Chat ABC verarbeitet bereits einen anderen Vorgang. Request bitte danach erneut senden.");
            return null;
        }

        SelectedSection = MainSection.Coconut;
        IsBusy = true;
        BusyText = request.Kind == UpdatePackageProtocolRequestKind.UpdateStatus
            ? "Safe-ZIP wird vollständig vorgeprüft …"
            : "Safe-ZIP wird nach ausdrücklichem APPLY-UPDATE geprüft und übertragen …";

        try
        {
            UpdatePackageExecutionResult result;
            if (request.Kind == UpdatePackageProtocolRequestKind.UpdateStatus)
                result = await _updatePackageService.GetStatusAsync(workspace, request);
            else
            {
                using var operationProgress = OperationProgressFactory(workspace.DisplayName);
                result = await _updatePackageService.ApplyAsync(workspace, request);
            }

            // The operation has already completed. A clipboard failure must not
            // turn an applied update into an apparent apply failure.
            var reportText = "Detailergebnis liegt in der Zwischenablage.";
            try
            {
                await SetOwnClipboardMarkdownFileAsync(
                    $"ChatABC-{requestName}.md",
                    result.Markdown);
            }
            catch (Exception exception)
            {
                reportText = $"Ergebnis konnte nicht in die Zwischenablage übertragen werden: {exception.Message}";
            }

            ActivityText = $"{requestName}: {result.Status}. {reportText}";
            ClipboardBongoStatus = $"An · {requestName} · {result.Status}";
            var packageName = Path.GetFileName(request.PackagePath);
            var outcome = result.Status switch
            {
                UpdatePackageStatus.Success => $"Update erfolgreich angewendet (VERIFY {request.VerifyMode.ToString().ToUpperInvariant()})",
                UpdatePackageStatus.SuccessLaunchFailed => "Update angewendet · App-Start fehlgeschlagen",
                UpdatePackageStatus.AlreadyApplied => request.Kind == UpdatePackageProtocolRequestKind.UpdateStatus
                    ? "Update bereits angewendet · Statusprüfung verändert nichts"
                    : "Update bereits angewendet",
                UpdatePackageStatus.Applicable => "Safe-ZIP anwendbar",
                _ => $"{requestName} · {result.Status}"
            };
            RequestToast(
                $"Chat ABC · {outcome}",
                $"{workspace.DisplayName} · {packageName}{Environment.NewLine}{reportText}",
                6000);
            return result;
        }
        catch (Exception exception)
        {
            await PublishRequestErrorAsync(requestName, "ERROR", exception.Message);
            return null;
        }
        finally
        {
            IsBusy = false;
            BusyText = string.Empty;
            NotifyCommandStates();
        }
    }

    private void OnChangePackageDownloadReady(
        object? sender,
        ChangePackageDownloadReady package)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null) return;
        _ = dispatcher.InvokeAsync(() => QueueWatchedChangePackage(package));
    }

    internal void QueueWatchedChangePackage(ChangePackageDownloadReady package)
    {
        ArgumentNullException.ThrowIfNull(package);

        // Do not claim a package addressed to another live workspace.  When no
        // workspace has loaded yet, retain it until the normal routing check can
        // run; this closes the startup/load race without weakening ownership.
        if (ActiveWorkspace is not null && !WorkspaceRequestRouting.OwnsPackage(package.PackagePath, ActiveWorkspace))
        {
            _updatePackageDownloadWatcher.ReleaseChange(package.Sha256);
            return;
        }
        if (!TryReserveWatchedPackage("change", package.Sha256)) return;

        _pendingChangePackageDownloads.Enqueue(package);
        ActivityText = $"Change Package aus Downloads erkannt: {Path.GetFileName(package.PackagePath)}.";
        ScheduleNextWatchedPackage();
    }

    internal void QueueWatchedUpdatePackage(UpdatePackageDownloadReady package)
    {
        ArgumentNullException.ThrowIfNull(package);

        if (ActiveWorkspace is not null && !WorkspaceRequestRouting.OwnsPackage(package.PackagePath, ActiveWorkspace))
        {
            _updatePackageDownloadWatcher.ReleaseUpdate(package.Sha256);
            return;
        }
        if (!TryReserveWatchedPackage("update", package.Sha256)) return;

        _pendingUpdatePackageDownloads.Enqueue(package);
        ActivityText = $"Safe-ZIP-Update aus Downloads erkannt: {Path.GetFileName(package.PackagePath)}.";
        ScheduleNextWatchedPackage();
    }

    private void OnScriptDownloadReady(object? sender, ScriptDownloadReady script)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null) return;
        _ = dispatcher.InvokeAsync(() => QueueWatchedScript(script));
    }

    internal void QueueWatchedScript(ScriptDownloadReady script)
    {
        if (!TryResolveWatchedScript(script, out _))
        {
            _updatePackageDownloadWatcher.ReleaseScript(script.Sha256);
            return;
        }
        if (!TryReserveWatchedPackage("script", script.Sha256)) return;
        _pendingScriptDownloads.Enqueue(script);
        ScheduleNextWatchedPackage();
    }

    private bool TryResolveWatchedScript(ScriptDownloadReady script, out ScriptLaunchRequest? request)
    {
        request = null;
        return _workspaceLease is not null &&
               _execScriptParser.TryParse(ExecScriptParser.AddressMarker + Environment.NewLine +
                   $"powershell.exe -NoProfile -ExecutionPolicy Bypass -File \"{script.ScriptPath}\"", out request, out _) &&
               WorkspaceRequestRouting.OwnsScript(request!, ActiveWorkspace);
    }

    private async Task OfferWatchedScriptAsync(ScriptDownloadReady script)
    {
        var defer = false;
        var offered = false;
        try
        {
            if (!TryResolveWatchedScript(script, out var request)) return;
            var workspace = ActiveWorkspace!;
            var git = await _gitStatusService.GetContextSummaryAsync(workspace.RootPath);
            if (!ReferenceEquals(workspace, ActiveWorkspace) || !TryResolveWatchedScript(script, out request)) return;
            if (IsBusy || !IsClipboardBongoEnabled)
            {
                defer = true;
                _pendingScriptDownloads.Enqueue(script);
                return;
            }
            if (!TryRefreshOwnedScript(request!, out var refreshed, script.Sha256)) return;
            if (!_workspaceGuard.TryValidateScriptTarget(refreshed!, workspace, git, out var error))
            {
                ActivityText = error;
                RequestToast("Chat ABC · Exec Script abgelehnt", error, 5000);
                return;
            }
            var clicked = false;
            RequestToast("Chat ABC · Exec Script bereit",
                $"{refreshed!.ScriptName}: Hier klicken, um den Start zu prüfen.", 7000,
                () =>
                {
                    if (clicked) return;
                    clicked = true;
                    _ = ShowRoutedScriptPromptAsync(refreshed, script.Sha256);
                });
            offered = true;
            ClipboardBongoStatus = "An · Exec Script erkannt · Bestätigung erforderlich";
            ActivityText = $"Exec Script aus Downloads erkannt: {refreshed.ScriptName}.";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            if (TryResolveWatchedScript(script, out _))
                ActivityText = "Exec Script konnte nicht sicher geprüft werden. Manuellen Startblock verwenden.";
        }
        finally
        {
            if (!defer)
            {
                if (!offered) _updatePackageDownloadWatcher.ReleaseScript(script.Sha256);
                CompleteWatchedPackage("script", script.Sha256);
            }
            _isProcessingWatchedPackage = false;
            ScheduleNextWatchedPackage();
        }
    }

    private bool TryReserveWatchedPackage(string kind, string sha256)
    {
        if (string.IsNullOrWhiteSpace(sha256)) return false;
        return _pendingDownloadPackageKeys.Add($"{kind}:{sha256}");
    }

    private void CompleteWatchedPackage(string kind, string sha256)
    {
        if (string.IsNullOrWhiteSpace(sha256)) return;
        _pendingDownloadPackageKeys.Remove($"{kind}:{sha256}");
        if (string.Equals(kind, "change", StringComparison.Ordinal))
        {
            _updatePackageDownloadWatcher.ReleaseChange(sha256);
        }
        else if (string.Equals(kind, "update", StringComparison.Ordinal))
        {
            _updatePackageDownloadWatcher.ReleaseUpdate(sha256);
        }
    }

    internal void ResumeWatchedPackages() => ScheduleNextWatchedPackage();

    private void ScheduleNextWatchedPackage()
    {
        if (IsBusy || _isProcessingWatchedPackage || IsClipboardRequestInFlight || DialogOwnerPolicy.HasPendingConfirmation ||
            ActiveWorkspace is null || _workspaceIndex is null || !IsClipboardBongoEnabled)
        {
            return;
        }

        while (_pendingChangePackageDownloads.Count > 0)
        {
            var changePackage = _pendingChangePackageDownloads.Dequeue();
            if (!WorkspaceRequestRouting.OwnsPackage(changePackage.PackagePath, ActiveWorkspace))
            {
                CompleteWatchedPackage("change", changePackage.Sha256);
                continue;
            }

            _isProcessingWatchedPackage = true;
            _ = ProcessWatchedChangePackageAsync(changePackage);
            return;
        }

        while (_pendingUpdatePackageDownloads.Count > 0)
        {
            var updatePackage = _pendingUpdatePackageDownloads.Dequeue();
            if (!WorkspaceRequestRouting.OwnsPackage(updatePackage.PackagePath, ActiveWorkspace))
            {
                CompleteWatchedPackage("update", updatePackage.Sha256);
                continue;
            }

            _isProcessingWatchedPackage = true;
            _ = ProcessWatchedUpdatePackageAsync(updatePackage);
            return;
        }

        while (_pendingScriptDownloads.Count > 0)
        {
            var script = _pendingScriptDownloads.Dequeue();
            if (!TryResolveWatchedScript(script, out _))
            {
                _updatePackageDownloadWatcher.ReleaseScript(script.Sha256);
                CompleteWatchedPackage("script", script.Sha256);
                continue;
            }
            _isProcessingWatchedPackage = true;
            _ = OfferWatchedScriptAsync(script);
            return;
        }
    }

    internal async Task ProcessWatchedChangePackageAsync(ChangePackageDownloadReady package)
    {
        var workspace = ActiveWorkspace;
        if (workspace is null || !WorkspaceRequestRouting.OwnsPackage(package.PackagePath, workspace))
        {
            CompleteWatchedPackage("change", package.Sha256);
            _isProcessingWatchedPackage = false;
            ScheduleNextWatchedPackage();
            return;
        }
        if (workspace is null || _workspaceIndex is null)
        {
            _pendingChangePackageDownloads.Enqueue(package);
            ActivityText = "Change Package wartet auf einen aktiven Workspace.";
            _isProcessingWatchedPackage = false;
            ScheduleNextWatchedPackage();
            return;
        }

        if (IsBusy)
        {
            _pendingChangePackageDownloads.Enqueue(package);
            ActivityText = "Change Package wartet, bis der aktuelle Vorgang abgeschlossen ist.";
            _isProcessingWatchedPackage = false;
            ScheduleNextWatchedPackage();
            return;
        }

        SelectedSection = MainSection.Coconut;
        IsBusy = true;
        BusyText = "Change Package aus Downloads wird vorgeprüft …";

        try
        {
            var statusRequest = new ChangePackageProtocolRequest(
                ChangePackageProtocolRequestKind.PatchStatus,
                package.PackagePath,
                workspace.WorkspaceId,
                ChangePackageVerifyMode.Full,
                null);
            var result = await _changePackageService.GetStatusAsync(workspace, statusRequest);

            if (result.Status == ChangePackageStatus.Applicable)
            {
                var verifyMode = result.PackageVerifyMode ?? ChangePackageVerifyMode.Fast;
                var approved = ConfirmChangePackage(workspace, result, verifyMode);
                if (!approved)
                {
                    ActivityText = "Change Package wurde nicht angewendet. Paket bleibt unverändert bestehen.";
                    ClipboardBongoStatus = "An · Change Package abgebrochen";
                    return;
                }

                BusyText = $"Change Package wird angewendet und mit VERIFY: {verifyMode.ToString().ToUpperInvariant()} verifiziert …";
                var applyRequest = new ChangePackageProtocolRequest(
                    ChangePackageProtocolRequestKind.ApplyChangePackage,
                    package.PackagePath,
                    workspace.WorkspaceId,
                    verifyMode,
                    null);
                using var operationProgress = OperationProgressFactory(workspace.DisplayName);
                result = await _changePackageService.ApplyAsync(workspace, applyRequest, CreateChangePackageProgress(), approval: result.Approval, requireApproval: true);
            }

            await SetOwnClipboardMarkdownFileAsync(
                "ChatABC-Auto-Change-Package.md",
                result.Markdown);
            ClipboardBongoStatus = $"An · Auto Change Package · {result.Status} · Bericht im Clipboard";
            ActivityText = $"Auto Change Package: {result.Status}. Ergebnis liegt in der Zwischenablage.";
            RequestChangePackageResultToast("AUTO-CHANGE-PACKAGE", result.Status);
            StartAppliedDebugApplication(result);
        }
        catch (Exception exception)
        {
            await PublishRequestErrorAsync(
                "AUTO-CHANGE-PACKAGE",
                "ERROR",
                exception.Message);
        }
        finally
        {
            IsBusy = false;
            BusyText = string.Empty;
            NotifyCommandStates();
            CompleteWatchedPackage("change", package.Sha256);
            _isProcessingWatchedPackage = false;
            ScheduleNextWatchedPackage();
        }
    }

    private bool ConfirmChangePackage(WorkspaceProfile workspace, ChangePackageExecutionResult result, ChangePackageVerifyMode mode)
    {
        if (result.Approval is null || result.Preview is null || !ReferenceEquals(workspace, ActiveWorkspace)) return false;
        var count = result.ChangedFileCount ?? 0;
        return _appDialogService.ConfirmChangePackage("Change Package anwenden",
            $"Dieses Paket ändert {(count == 1 ? "1 Datei" : $"{count} Dateien")} im verifizierten Workspace {workspace.DisplayName}." + Environment.NewLine +
            "Freshness- und Sicherheitsprüfungen waren erfolgreich." + Environment.NewLine +
            $"VERIFY: {mode.ToString().ToUpperInvariant()} · Paket-SHA256: {result.Approval.PackageSha256}" + Environment.NewLine +
            "Blockzeilen zählen auch Teilzeilen; vollständige Dateioperationen zählen alle Dateizeilen. Texte sind JSON-escaped." +
            Environment.NewLine + Environment.NewLine + result.Preview) && ReferenceEquals(workspace, ActiveWorkspace);
    }

    private IProgress<string> CreateChangePackageProgress() =>
        new Progress<string>(message =>
        {
            BusyText = message;
            ActivityText = message;
        });

    private void StartAppliedDebugApplication(ChangePackageExecutionResult result)
    {
        if (result.Status != ChangePackageStatus.Applied || string.IsNullOrWhiteSpace(result.DebugExecutablePath)) return;

        var targetName = Path.GetFileNameWithoutExtension(result.DebugExecutablePath);
        var currentName = Path.GetFileNameWithoutExtension(Environment.ProcessPath);
        if (string.Equals(targetName, currentName, StringComparison.OrdinalIgnoreCase))
        {
            ActivityText += " Debug-App-Start übersprungen: Ziel ist Chat ABC selbst.";
            return;
        }

        try
        {
            _applicationLauncher.Launch(result.DebugExecutablePath);
            ActivityText += $" Debug-App gestartet: {Path.GetFileName(result.DebugExecutablePath)}.";
        }
        catch (Exception exception)
        {
            ActivityText += $" Debug-App konnte nicht gestartet werden: {exception.Message}";
            RequestToast(
                "Chat ABC · App-Start fehlgeschlagen",
                "Change Package ist angewendet; die Debug-App konnte nicht gestartet werden.",
                5000);
        }
    }

    private void RequestChangePackageResultToast(
        string requestName,
        ChangePackageStatus status)
    {
        switch (status)
        {
            case ChangePackageStatus.Applied:
                RequestToast(
                    "Chat ABC · Change Package angewendet",
                    "Angewendet und verifiziert. Detailergebnis liegt in der Zwischenablage.",
                    4000);
                break;
            case ChangePackageStatus.Applicable:
                RequestToast(
                    "Chat ABC · Change Package anwendbar",
                    "Preflight ist erfolgreich. Detailergebnis liegt in der Zwischenablage.",
                    2500);
                break;
            case ChangePackageStatus.AlreadyApplied:
                RequestToast(
                    "Chat ABC · Change Package bereits angewendet",
                    "Alle Zielpfade besitzen bereits den Zielzustand.",
                    2500);
                break;
            default:
                RequestToast(
                    $"Chat ABC · {requestName} · {status}",
                    "Detailergebnis liegt in der Zwischenablage.",
                    5000);
                break;
        }
    }

    private void OnUpdatePackageDownloadReady(
        object? sender,
        UpdatePackageDownloadReady package)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null) return;
        _ = dispatcher.InvokeAsync(
            () => QueueWatchedUpdatePackage(package));
    }

    internal async Task ProcessWatchedUpdatePackageAsync(UpdatePackageDownloadReady package)
    {
        if (ActiveWorkspace is null || !WorkspaceRequestRouting.OwnsPackage(package.PackagePath, ActiveWorkspace))
        {
            CompleteWatchedPackage("update", package.Sha256);
            _isProcessingWatchedPackage = false;
            ScheduleNextWatchedPackage();
            return;
        }
        if (!IsClipboardBongoEnabled || ActiveWorkspace is null || _workspaceIndex is null || IsBusy)
        {
            if (!IsBusy && ActiveWorkspace is null)
            {
                QueueWatchedUpdatePackage(package);
            }
            else if (_isProcessingWatchedPackage)
            {
                _pendingUpdatePackageDownloads.Enqueue(package);
            }
            _isProcessingWatchedPackage = false;
            ScheduleNextWatchedPackage();
            return;
        }

        try
        {
            RequestToast(
                "Chat ABC · Safe-ZIP erkannt",
                $"{ActiveWorkspace.DisplayName} · {Path.GetFileName(package.PackagePath)} · Preflight läuft.",
                4000);
            var status = await ProcessUpdatePackageProtocolRequestAsync(
                new UpdatePackageProtocolRequest(
                    UpdatePackageProtocolRequestKind.UpdateStatus,
                    package.PackagePath,
                    ActiveWorkspace.WorkspaceId,
                    ChangePackageVerifyMode.Fast,
                    null));

            if (status?.Status != UpdatePackageStatus.Applicable)
            {
                return;
            }

            var workspaceId = ActiveWorkspace.WorkspaceId;
            var actionLabel = status.LaunchWorkspaceApp ? "Apply & Start" : "Apply";
            var approved = _appDialogService.ConfirmApply(
                status.LaunchWorkspaceApp ? "Safe ZIP Update bereit · Apply & Start" : "Safe ZIP Update bereit",
                $"{Path.GetFileName(package.PackagePath)}" + Environment.NewLine +
                "Preflight: OK" + Environment.NewLine +
                (status.LaunchWorkspaceApp
                    ? "Die geprüften Ziel-Dateien werden nur nach Apply übertragen. Nach erfolgreichem Apply und Verify startet die bekannte Workspace-App."
                    : "Die geprüften Ziel-Dateien werden nur nach Apply übertragen.") + Environment.NewLine +
                $"Ja = {actionLabel} · Nein = Cancel");
            if (!approved)
            {
                ActivityText = "Safe-ZIP-Apply vom Benutzer abgebrochen. Paket bleibt in Downloads.";
                ClipboardBongoStatus = "An · Safe-ZIP abgebrochen";
                RequestToast("Chat ABC · Safe-ZIP abgebrochen", ActivityText, 5000);
                return;
            }

            await ProcessUpdatePackageProtocolRequestAsync(
                new UpdatePackageProtocolRequest(
                    UpdatePackageProtocolRequestKind.ApplyUpdate,
                    package.PackagePath,
                    workspaceId,
                    ChangePackageVerifyMode.Fast,
                    null));
        }
        finally
        {
            CompleteWatchedPackage("update", package.Sha256);
            _isProcessingWatchedPackage = false;
            ScheduleNextWatchedPackage();
        }
    }

    private async Task CopyReadFileAsync(
        WorkspaceProfile workspace,
        WorkspaceIndex workspaceIndex,
        string requestedPath,
        string originalRequestText)
    {
        var match = _fileRequestResolver.Resolve(requestedPath, workspaceIndex);
        if (match.Status != FileMatchStatus.Found || match.File is null)
        {
            var lines = new List<string>
            {
                "CHAT-ABC-RESULT: READ-FILE",
                $"STATUS: {(match.Status == FileMatchStatus.Ambiguous ? "AMBIGUOUS" : "NOT_FOUND")}",
                $"PATH: {requestedPath}"
            };

            if (match.Status == FileMatchStatus.Ambiguous)
            {
                lines.Add(string.Empty);
                lines.Add("CANDIDATES:");
                lines.AddRange(match.Candidates.Select(candidate => candidate.RelativePath));
            }

            await SetOwnClipboardMarkdownFileAsync(
                "ChatABC-Read-File.md",
                string.Join(Environment.NewLine, lines));
            ActivityText = $"READ-FILE: '{requestedPath}' wurde nicht eindeutig gefunden. Text-Ergebnis liegt in der Zwischenablage.";
            return;
        }

        var git = await _gitStatusService.GetContextSummaryAsync(workspace.RootPath);
        var fileGitStatus = git is null
            ? "(kein Git-Repository)"
            : GetFileGitStatus(git.ShortStatus, match.File.RelativePath);
        var context = await BuildContextForChatAsync(
            workspace,
            originalRequestText,
            new[] { match.File });
        var result =
            "CHAT-ABC-RESULT: READ-FILE" + Environment.NewLine +
            "STATUS: FOUND" + Environment.NewLine +
            $"PATH: {match.File.RelativePath}" + Environment.NewLine +
            $"GIT-STATUS: {fileGitStatus}" + Environment.NewLine +
            Environment.NewLine +
            context;

        await SetOwnClipboardMarkdownFileAsync(
            "ChatABC-Read-File.md",
            result);
        ActivityText = $"READ-FILE bereit: {match.File.RelativePath}.";
    }

    private async Task CopyWorktreeFilesAsync(WorkspaceProfile workspace)
    {
        var git = await _gitStatusService.GetContextSummaryAsync(workspace.RootPath);
        if (git is null)
        {
            await SetOwnClipboardMarkdownFileAsync(
                "ChatABC-Worktree-Files.md",
                "CHAT-ABC-RESULT: WORKTREE-FILES" + Environment.NewLine +
                "STATUS: NOT_GIT");
            ActivityText = "WORKTREE-FILES benötigt ein Git-Repository.";
            return;
        }

        var fileLines = ExtractWorktreeFileLines(git.ShortStatus);
        var lines = new List<string>
        {
            "CHAT-ABC-RESULT: WORKTREE-FILES",
            "STATUS: OK",
            $"BRANCH: {git.Branch}",
            $"COMMIT: {git.Commit}",
            $"FILES: {fileLines.Count}",
            string.Empty,
            "WORKTREE-FILES:"
        };
        lines.AddRange(fileLines.Count == 0
            ? new[] { "(keine Änderungen)" }
            : fileLines);

        await SetOwnClipboardMarkdownFileAsync(
            "ChatABC-Worktree-Files.md",
            string.Join(Environment.NewLine, lines));
        ActivityText = $"WORKTREE-FILES als Markdown-Datei bereit: {fileLines.Count} Datei(en).";
    }

    private static string GetFileTruthRequestName(
        FileTruthProtocolRequestKind kind) => kind switch
        {
            FileTruthProtocolRequestKind.ReadFile => "READ-FILE",
            FileTruthProtocolRequestKind.WorktreeFiles => "WORKTREE-FILES",
            _ => kind.ToString().ToUpperInvariant()
        };

    private static IReadOnlyList<string> ExtractWorktreeFileLines(string shortStatus)
    {
        return shortStatus
            .Split(
                new[] { '\r', '\n' },
                StringSplitOptions.RemoveEmptyEntries)
            .Where(line =>
                !line.StartsWith("##", StringComparison.Ordinal) &&
                line.Length > 3)
            .ToList();
    }

    private static string GetFileGitStatus(
        string shortStatus,
        string relativePath)
    {
        var normalizedTarget = relativePath.Replace('\\', '/');

        foreach (var line in ExtractWorktreeFileLines(shortStatus))
        {
            var path = line[3..].Trim().Trim('"');
            var renameSeparator = path.LastIndexOf(
                " -> ",
                StringComparison.Ordinal);
            if (renameSeparator >= 0)
            {
                path = path[(renameSeparator + 4)..].Trim().Trim('"');
            }

            if (string.Equals(
                path.Replace('\\', '/'),
                normalizedTarget,
                StringComparison.OrdinalIgnoreCase))
            {
                return line[..2];
            }
        }

        return "CLEAN";
    }

    private async Task CopyChatCapabilitiesAsync(ChatCapabilityLevel level)
    {
        if (ActiveWorkspace is null)
        {
            ActivityText = "Chat-Schule benötigt zuerst einen aktiven Workspace.";
            return;
        }

        var filePath = await _chatTrainingService.CreateCapabilityFileAsync(
            ActiveWorkspace,
            level);
        await _clipboardService.SetFileAsync(filePath);

        var levelName = level == ChatCapabilityLevel.Advanced
            ? "ADVANCED · Banana Academy"
            : "EXPERT · Coconut Black Belt";
        ActivityText = $"Chat-Schule als Markdown-Datei bereit: {levelName}.";
    }

    private async Task CopyOperationContractAsync(string operation)
    {
        if (!ChatCapabilityManifestFormatter.TryParseOperation(operation, out _))
        {
            await PublishRequestErrorAsync(
                "OPERATION-CONTRACT",
                "INVALID_REQUEST",
                "Unbekannte Operation. Erlaubt: READ_CODE, CHANGE_PACKAGE, SELF_UPDATE, EXEC_SCRIPT, GIT_DIAGNOSTICS, GIT_PUBLISH.");
            return;
        }

        var filePath = await _chatTrainingService.CreateOperationContractFileAsync(ActiveWorkspace, operation);
        await _clipboardService.SetFileAsync(filePath);
        ActivityText = $"Operation Contract bereit: {operation.Trim().Replace('-', '_').ToUpperInvariant()}.";
    }

    private async Task PrepareOperationAsync(
        string operation,
        string? requestedFileText,
        string? requestedDirectoryText,
        string originalRequestText)
    {
        if (!ChatCapabilityManifestFormatter.TryParseOperation(operation, out _))
        {
            await PublishRequestErrorAsync(
                "PREPARE-OPERATION",
                "INVALID_REQUEST",
                "Unbekannte Operation. Erlaubt: READ_CODE, CHANGE_PACKAGE, SELF_UPDATE, EXEC_SCRIPT, GIT_DIAGNOSTICS, GIT_PUBLISH.");
            return;
        }

        var workspace = ActiveWorkspace;
        var workspaceIndex = _workspaceIndex;
        if (workspace is null || workspaceIndex is null) return;

        var normalizedOperation = operation.Trim().Replace('-', '_').ToUpperInvariant();
        var hasRequestedFiles = !string.IsNullOrWhiteSpace(requestedFileText);
        var hasRequestedDirectories = !string.IsNullOrWhiteSpace(requestedDirectoryText);
        var supportsDirectories = normalizedOperation is "READ_CODE" or "CHANGE_PACKAGE";

        if (hasRequestedDirectories && !supportsDirectories)
        {
            await PublishRequestErrorAsync(
                "PREPARE-OPERATION",
                "INVALID_REQUEST",
                "DIRECTORIES: ist nur für READ_CODE und CHANGE_PACKAGE zulässig.");
            return;
        }

        if (!hasRequestedFiles)
        {
            ReplaceResults(Array.Empty<FileMatchResult>());
            RefreshResultSummary();
        }
        else
        {
            var requestedPaths = await Task.Run(() => _fileRequestParser.Parse(requestedFileText!));
            ReplaceResults(requestedPaths.Select(path => _fileRequestResolver.Resolve(path, workspaceIndex)));
            RefreshResultSummary();

            if (MissingCount > 0 || AmbiguousCount > 0 || SelectedCount == 0)
            {
                await PublishRequestErrorAsync(
                    "PREPARE-OPERATION",
                    "FILES_NOT_EXACT",
                    $"Operation nicht vorbereitet: {SelectedCount} eindeutig, {AmbiguousCount} mehrdeutig, {MissingCount} nicht gefunden. Alle angeforderten FILES müssen eindeutig aktuell gelesen werden.");
                return;
            }
        }

        if (normalizedOperation == "SELF_UPDATE" && !hasRequestedFiles)
        {
            await PublishRequestErrorAsync(
                "PREPARE-OPERATION",
                "INVALID_REQUEST",
                "PREPARE-OPERATION für SELF_UPDATE benötigt unter FILES: mindestens einen Dateipfad.");
            return;
        }
        if (supportsDirectories && !hasRequestedFiles && !hasRequestedDirectories)
        {
            await PublishRequestErrorAsync(
                "PREPARE-OPERATION",
                "INVALID_REQUEST",
                $"PREPARE-OPERATION für {normalizedOperation} benötigt mindestens einen Eintrag unter FILES: oder DIRECTORIES:.");
            return;
        }

        ContextExportService.DirectoryContextResolution? directoryResolution = null;
        if (hasRequestedDirectories)
        {
            var requestedDirectories = requestedDirectoryText!
                .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
            try
            {
                directoryResolution = await Task.Run(() =>
                    ContextExportService.ResolveDirectories(workspace, requestedDirectories));
            }
            catch (InvalidOperationException exception)
            {
                await PublishRequestErrorAsync(
                    "PREPARE-OPERATION",
                    "DIRECTORIES_INVALID",
                    exception.Message);
                return;
            }
        }

        var selectedFiles = GetSelectedFiles()
            .Concat(directoryResolution?.Files ?? Array.Empty<WorkspaceFile>())
            .DistinctBy(file => file.AbsolutePath, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if ((normalizedOperation is "READ_CODE" or "CHANGE_PACKAGE") && selectedFiles.Count == 0)
        {
            await PublishRequestErrorAsync(
                "PREPARE-OPERATION",
                "NO_CONTEXT_FILES",
                "Die Anforderung hat keine exportierbaren Quell-/Textdateien ergeben.");
            return;
        }

        var filePath = directoryResolution is null
            ? await _contextExportService.CreateZipPackageAsync(
                workspace,
                originalRequestText,
                selectedFiles,
                "PREPARE-OPERATION: Operation Contract + aktuelle Originaldateien")
            : await _contextExportService.CreateZipPackageAsync(
                workspace,
                originalRequestText,
                selectedFiles,
                "PREPARE-OPERATION: Operation Contract + aktuelle Originaldateien",
                directoryResolution.Metadata);

        var contract = await _chatTrainingService.CreateOperationContractTextAsync(workspace, operation);
        await AddTextEntryToZipAsync(filePath, "operation-contract.md", contract);

        var companionText =
            $"Chat ABC Prepare Operation: {normalizedOperation}{Environment.NewLine}" +
            (selectedFiles.Count == 0
                ? "ZIP enthält operation-contract.md sowie Workspace-/Manifest-Metadaten; für diese Operation sind keine Originaldateien erforderlich."
                : $"ZIP enthält operation-contract.md und {selectedFiles.Count} aktuelle Originaldatei(en)." );
        await SetOwnClipboardFileWithTextAsync(filePath, companionText);
        ActivityText = $"Operation vorbereitet: {normalizedOperation} · {selectedFiles.Count} Datei(en).";
    }

    private async Task CopySearchIndexAsync(string? query)
    {
        var workspace = ActiveWorkspace;
        var workspaceIndex = _workspaceIndex;
        if (workspaceIndex is null || workspace is null)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(query))
        {
            await PublishRequestErrorAsync(
                "SEARCH-INDEX",
                "INVALID_REQUEST",
                "SEARCH-INDEX benötigt QUERY: <Suchbegriff>.");
            return;
        }

        var git = await _gitStatusService.GetContextSummaryAsync(
            workspace.RootPath);

        var terms = (query ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var files = workspaceIndex.Files
            .Where(file => terms.Length == 0 || terms.All(term => file.RelativePath.Contains(term, StringComparison.OrdinalIgnoreCase)))
            .Take(200)
            .ToList();
        var markdown = CreateSearchIndexMarkdown(workspace, git, files, query);
        await SetOwnClipboardMarkdownFileAsync(
            "ChatABC-Search-Index.md",
            markdown);
        ActivityText = $"Suchindex als Markdown-Datei bereit: {files.Count} Treffer.";
    }

    private async Task CopySymbolIndexAsync(string? query)
    {
        var workspace = ActiveWorkspace;
        var workspaceIndex = _workspaceIndex;
        if (workspace is null || workspaceIndex is null)
        {
            return;
        }

        var git = await _gitStatusService.GetContextSummaryAsync(workspace.RootPath);
        var markdown = CodeNavigationService.FormatSymbolIndex(
            workspace,
            workspaceIndex,
            git,
            query);
        await SetOwnClipboardMarkdownFileAsync(
            "ChatABC-Symbol-Index.md",
            markdown);
        ActivityText = "Symbolindex liegt als Markdown-Datei in der Zwischenablage.";
    }

    private async Task CopyFindSymbolAsync(string? query)
    {
        var workspace = ActiveWorkspace;
        var workspaceIndex = _workspaceIndex;
        if (workspace is null || workspaceIndex is null || string.IsNullOrWhiteSpace(query))
        {
            return;
        }

        var git = await _gitStatusService.GetContextSummaryAsync(workspace.RootPath);
        var markdown = CodeNavigationService.FormatFindSymbol(
            workspace,
            workspaceIndex,
            git,
            query);
        await SetOwnClipboardMarkdownFileAsync(
            "ChatABC-Find-Symbol.md",
            markdown);
        ActivityText = $"Symbolsuche abgeschlossen: {query}.";
    }

    private async Task CopyFindReferencesAsync(string? query)
    {
        var workspace = ActiveWorkspace;
        var workspaceIndex = _workspaceIndex;
        if (workspace is null || workspaceIndex is null || string.IsNullOrWhiteSpace(query))
        {
            return;
        }

        var git = await _gitStatusService.GetContextSummaryAsync(workspace.RootPath);
        var markdown = CodeNavigationService.FormatReferences(
            workspace,
            workspaceIndex,
            git,
            query);
        await SetOwnClipboardMarkdownFileAsync(
            "ChatABC-Find-References.md",
            markdown);
        ActivityText = $"Textuelle Referenzsuche abgeschlossen: {query}.";
    }

    internal static string CreateSearchIndexMarkdown(
        WorkspaceProfile workspace,
        GitContextSummary? git,
        IReadOnlyCollection<WorkspaceFile> files,
        string? query)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(files);

        return "# Chat ABC · Search Index\n\n" +
               WorkspaceTargetFormatter.FormatMarkdown(workspace, git) +
               $"- Working Tree: {(git is null ? "(nicht verfügbar)" : git.IsWorkingTreeClean ? "sauber" : "unrein")}\n\n" +
               $"## Treffer{(string.IsNullOrWhiteSpace(query) ? string.Empty : $" für `{query}`")}\n\n" +
               (files.Count == 0
                   ? "Keine indexierten Dateien gefunden."
                   : string.Join('\n', files.Select(file => $"- `{file.RelativePath}` ({file.Length:N0} B)")));
    }

    private async Task<GitContextSummary?> GetRequiredGitContextAsync(
        WorkspaceProfile workspace,
        string exportName)
    {
        var git = await _gitStatusService.GetContextSummaryAsync(workspace.RootPath);
        if (git is not null)
        {
            return git;
        }

        const string message = "Git-Metadaten konnten für den aktiven Workspace nicht konsistent ermittelt werden. Export wurde abgebrochen.";
        ActivityText = message;
        _appDialogService.ShowError(exportName, message);
        return null;
    }

    internal async Task ImportWorkPackageAsync(string packagePath)
    {
        if (string.IsNullOrWhiteSpace(packagePath))
        {
            return;
        }

        try
        {
            var fullPath = Path.GetFullPath(packagePath);
            var package = HieraxPackageJson.DeserializeWorkPackage(await File.ReadAllTextAsync(fullPath));
            var workspace = Workspaces.SingleOrDefault(item => string.Equals(
                item.WorkspaceKey,
                package.WorkspaceKey,
                StringComparison.OrdinalIgnoreCase));
            if (workspace is null)
            {
                throw new InvalidDataException(
                    $"Für WorkspaceKey '{package.WorkspaceKey}' ist lokal kein Workspace-Profil hinterlegt.");
            }

            var existingSession = await _developmentSessionStore.LoadLatestAsync(workspace.WorkspaceId, package.CorrelationId);
            if (existingSession is not null && !IsDevelopmentSessionBoundToWorkspace(existingSession, workspace, package))
            {
                throw new InvalidDataException(
                    "Die gespeicherte Development Session passt nicht zu Workspace-ID, WorkspaceKey oder Work Package.");
            }
            if (!await LoadWorkspaceAsync(workspace.RootPath, showErrors: true, workspace))
            {
                return;
            }

            ActiveWorkPackage = package;
            ActiveDevelopmentSessionId = existingSession?.DevelopmentSessionId ?? $"ABC-{DateTimeOffset.Now:yyyyMMdd-HHmmss}-{package.CorrelationId[..8]}";
            LastBuildResult = existingSession?.BuildResult ?? "NotRun";
            LastTestResult = existingSession?.TestResult ?? "NotRun";
            LastTestsPassed = existingSession?.TestsPassed ?? 0;
            LastTestsFailed = existingSession?.TestsFailed ?? 0;
            _activeSessionWorkspaceId = workspace.WorkspaceId;
            _activeSessionWorkspaceKey = workspace.WorkspaceKey;

            SelectedSection = MainSection.Banana;
            DetectionHeadline = $"Work Package geladen: {package.Title}";
            DetectionSummary = $"Hierax.Projects · Projekt {package.ProjectId} · Backlog {package.BacklogItemId} · Correlation {package.CorrelationId}";
            ContextHeadline = "Technischer Kontext kann angefordert werden";
            ContextSummary = "Der Chat kann nun gezielte Dateien, Solution Overview oder Git-Änderungen anfordern.";
            ActivityText = existingSession is null
                ? $"Work Package importiert und Workspace „{workspace.DisplayName}“ aktiviert."
                : $"Work Package importiert und Session „{existingSession.DevelopmentSessionId}“ fortgesetzt.";
            await PersistDevelopmentSessionAsync();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException or ArgumentException)
        {
            InvalidateDevelopmentSession();
            _appDialogService.ShowError("Work Package", $"Work Package konnte nicht importiert werden.\n\n{exception.Message}");
            ActivityText = "Work Package konnte nicht importiert werden.";
        }
    }

    internal async Task CopySolutionOverviewAsync(string requestName = "PROJECT-OVERVIEW")
    {
        var workspace = ActiveWorkspace;
        if (_workspaceIndex is null || workspace is null)
        {
            await PublishRequestErrorAsync(
                requestName,
                "NO_WORKSPACE",
                "Solution Overview benötigt zuerst einen aktiven Workspace.");
            return;
        }

        if (IsBusy)
        {
            await PublishRequestErrorAsync(
                requestName,
                "BUSY",
                "Chat ABC verarbeitet bereits einen anderen Vorgang. Request bitte danach erneut senden.");
            return;
        }

        IsBusy = true;
        BusyText = "Solution Bongo erstellt die Projektkarte …";
        try
        {
            using var operationProgress = OperationProgressFactory(workspace.DisplayName);
            var git = await _gitStatusService.GetContextSummaryAsync(workspace.RootPath);
            var guidance = await _assistantGuidanceService.LoadAsync(workspace.RootPath);
            var overview = SolutionOverviewFormatter.Format(workspace, _workspaceIndex, git, guidance);
            await SetOwnClipboardMarkdownFileAsync(
                "ChatABC-Project-Overview.md",
                overview);
            ContextHeadline = $"Solution Overview für „{workspace.DisplayName}“ bereit";
            ContextSummary = "Die Projektkarte liegt als Markdown-Datei in der Zwischenablage. Im Chat Strg+V drücken.";
            ActivityText = $"Solution Overview als Markdown-Datei bereit: {_workspaceIndex.Files.Count} indexierte Datei(en).";
        }
        catch (Exception exception)
        {
            await PublishRequestErrorAsync(
                requestName,
                "ERROR",
                exception.Message);
        }
        finally
        {
            IsBusy = false;
            BusyText = string.Empty;
            NotifyCommandStates();
        }
    }

    internal async Task CopyResultPackageAsync()
    {
        var workspace = ActiveWorkspace;
        var workPackage = ActiveWorkPackage;
        if (_workspaceIndex is null || workspace is null || workPackage is null || string.IsNullOrWhiteSpace(ActiveDevelopmentSessionId) || IsBusy)
        {
            ActivityText = workPackage is null
                ? "Result Package benötigt zuerst ein importiertes Work Package."
                : "Result Package benötigt einen aktiven Workspace.";
            return;
        }
        if (!HasValidDevelopmentSessionBinding(workspace, workPackage))
        {
            ActivityText = "Result Package abgelehnt: Work Package, Session und aktiver Workspace passen nicht zusammen.";
            return;
        }

        IsBusy = true;
        BusyText = "Coconut erstellt das technische Result Package …";
        try
        {
            var (result, git) = await CreateResultPackageAsync(workspace, workPackage, ActiveDevelopmentSessionId);
            await SetOwnClipboardArtifactFileAsync(
                "ChatABC-Result-Package.json",
                HieraxPackageJson.Serialize(result));
            await PersistDevelopmentSessionAsync(git);
            ActivityText = $"Result Package als JSON-Datei bereit: {result.ChangedFileCount} geänderte Datei(en), Build: {LastBuildResult}, Tests: {LastTestResult}.";
        }
        catch (Exception exception)
        {
            ActivityText = $"Result Package konnte nicht erstellt werden: {exception.Message}";
            _appDialogService.ShowError("Result Package", ActivityText);
        }
        finally { IsBusy = false; BusyText = string.Empty; NotifyCommandStates(); }
    }

    internal async Task ExportResultPackageAsync()
    {
        var workspace = ActiveWorkspace;
        var workPackage = ActiveWorkPackage;
        if (_workspaceIndex is null || workspace is null || workPackage is null || string.IsNullOrWhiteSpace(ActiveDevelopmentSessionId) || IsBusy) return;
        if (!HasValidDevelopmentSessionBinding(workspace, workPackage))
        {
            ActivityText = "Result Package abgelehnt: Work Package, Session und aktiver Workspace passen nicht zusammen.";
            return;
        }
        var dialog = new SaveFileDialog
        {
            Title = "Result Package für Hierax.Projects speichern",
            Filter = "Hierax Result Package (*.hierax-result.json)|*.hierax-result.json|JSON (*.json)|*.json",
            FileName = $"{ActiveDevelopmentSessionId}.hierax-result.json",
            InitialDirectory = workspace.RootPath,
            AddExtension = true,
            DefaultExt = ".json",
            OverwritePrompt = true
        };
        if (dialog.ShowDialog() != true) return;
        IsBusy = true;
        try
        {
            var (result, git) = await CreateResultPackageAsync(workspace, workPackage, ActiveDevelopmentSessionId);
            await File.WriteAllTextAsync(dialog.FileName, HieraxPackageJson.Serialize(result));
            await PersistDevelopmentSessionAsync(git);
            ActivityText = $"Result Package gespeichert: {Path.GetFileName(dialog.FileName)}";
        }
        catch (Exception exception)
        {
            ActivityText = $"Result Package konnte nicht gespeichert werden: {exception.Message}";
            _appDialogService.ShowError("Result Package", ActivityText);
        }
        finally { IsBusy = false; NotifyCommandStates(); }
    }

    private async Task<(ResultPackageV1 Result, GitContextSummary? Git)> CreateResultPackageAsync(WorkspaceProfile workspace, WorkPackageV1 workPackage, string developmentSessionId)
    {
        var git = await _gitStatusService.GetContextSummaryAsync(workspace.RootPath);
        var changedFileCount = git?.ShortStatus.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Count(line => !line.StartsWith("##", StringComparison.Ordinal)) ?? 0;
        return (new ResultPackageV1(ResultPackageV1.SchemaName, workPackage.CorrelationId, workPackage.ProjectId, workPackage.BacklogItemId,
            developmentSessionId, workPackage.WorkspaceKey, git?.Branch ?? "(kein Git-Repository)", git?.Commit ?? "(nicht verfügbar)", changedFileCount,
            LastBuildResult, LastTestsPassed, LastTestsFailed, "Testing", $"Technischer Zwischenstand aus Chat ABC. Build: {LastBuildResult}; Tests: {LastTestResult}."), git);
    }

    internal Task RunWorkspaceBuildAsync() => RunWorkspaceCommandAsync(isTest: false);

    internal Task RunWorkspaceTestsAsync() => RunWorkspaceCommandAsync(isTest: true);

    private async Task RunWorkspaceCommandAsync(bool isTest)
    {
        var workspace = ActiveWorkspace;
        if (workspace is null || IsBusy) return;
        IsBusy = true;
        BusyText = isTest ? "Test Bongo führt dotnet test aus …" : "Build Bongo führt dotnet build aus …";
        try
        {
            using var operationProgress = OperationProgressFactory(workspace.DisplayName);
            var target = workspace.PreferredSolutionPath ?? workspace.RootPath;
            var result = isTest
                ? await _workspaceCommandRunner.RunDotNetTestAsync(
                    workspace.RootPath,
                    target)
                : await _workspaceCommandRunner.RunDotNetAsync(
                    workspace.RootPath,
                    "build",
                    target,
                    "-c",
                    "Debug",
                    "--nologo");
            if (isTest)
            {
                LastTestResult = result.Status;
                LastTestsPassed = result.PassedCount;
                LastTestsFailed = result.FailedCount;
            }
            else LastBuildResult = result.Status;
            ActivityText = isTest
                ? $"Tests: {result.Status} · {result.PassedCount} bestanden, {result.FailedCount} fehlgeschlagen · {result.Duration.TotalSeconds:N1}s."
                : $"Build: {result.Status} · Exitcode {result.ExitCode?.ToString() ?? "–"} · {result.Duration.TotalSeconds:N1}s.";
            await PersistDevelopmentSessionAsync();
        }
        finally { IsBusy = false; BusyText = string.Empty; NotifyCommandStates(); }
    }

    internal async Task ExportFullSolutionSnapshotAsync()
    {
        var workspace = ActiveWorkspace;
        var workspaceIndex = _workspaceIndex;
        if (workspaceIndex is null || workspace is null || IsBusy)
        {
            ActivityText = workspaceIndex is null || workspace is null
                ? "Vollständiger Solution Snapshot benötigt zuerst einen Workspace."
                : "Bitte warte, bis der aktuelle Vorgang abgeschlossen ist.";
            return;
        }

        IsBusy = true;
        BusyText = "Solution Bongo erstellt PROJECT MAP, FILE INDEX und FULL FILES …";
        try
        {
            var git = await _gitStatusService.GetContextSummaryAsync(
                workspace.RootPath);

            var guidance = await _assistantGuidanceService.LoadAsync(
                workspace.RootPath);
            var exportPath = await _contextExportService.ExportFullSolutionSnapshotAsync(
                workspace,
                workspaceIndex,
                git,
                guidance);

            if (exportPath is null)
            {
                ActivityText = "Vollständiger Solution Snapshot wurde abgebrochen.";
                return;
            }

            var snapshot = await _solutionSyncService.CreateBaselineAsync(
                workspace,
                workspaceIndex,
                git);
            ContextHeadline = $"Vollständiger Snapshot für „{workspace.DisplayName}“ gespeichert";
            ContextSummary = $"Snapshot-ID: {snapshot.SnapshotId}";
            ActivityText =
                $"Full Snapshot gespeichert: PROJECT MAP + FILE INDEX + {snapshot.Files.Count} FULL FILES. " +
                $"Sync-Baseline: {snapshot.SnapshotId}.";
        }
        catch (Exception exception)
        {
            ActivityText = $"Vollständiger Solution Snapshot konnte nicht erstellt werden: {exception.Message}";
            _appDialogService.ShowError("Solution Snapshot", ActivityText);
        }
        finally
        {
            IsBusy = false;
            BusyText = string.Empty;
            NotifyCommandStates();
        }
    }

    internal async Task SetSolutionSyncBaselineAsync()
    {
        if (_workspaceIndex is null || ActiveWorkspace is null || IsBusy) return;
        IsBusy = true;
        BusyText = "Solution Bongo setzt die Synchronisations-Baseline …";
        try
        {
            var git = await _gitStatusService.GetContextSummaryAsync(ActiveWorkspace.RootPath);
            var snapshot = await _solutionSyncService.CreateBaselineAsync(ActiveWorkspace, _workspaceIndex, git);
            ActivityText = $"Synchronisations-Baseline gesetzt: {snapshot.SnapshotId} ({snapshot.Files.Count} Dateien).";
        }
        catch (Exception exception)
        {
            ActivityText = $"Synchronisations-Baseline konnte nicht gesetzt werden: {exception.Message}";
            _appDialogService.ShowError("Solution Sync", ActivityText);
        }
        finally { IsBusy = false; BusyText = string.Empty; NotifyCommandStates(); }
    }

    internal async Task CopyChangesSinceSyncAsync(string requestName = "CHANGES-SINCE-SYNC")
    {
        if (_workspaceIndex is null || ActiveWorkspace is null)
        {
            await PublishRequestErrorAsync(
                requestName,
                "NO_WORKSPACE",
                "CHANGES-SINCE-SYNC benötigt zuerst einen aktiven Workspace.");
            return;
        }

        if (IsBusy)
        {
            await PublishRequestErrorAsync(
                requestName,
                "BUSY",
                "Chat ABC verarbeitet bereits einen anderen Vorgang. Request bitte danach erneut senden.");
            return;
        }

        IsBusy = true;
        BusyText = "Solution Bongo ermittelt Änderungen seit Sync …";
        try
        {
            var delta = await _solutionSyncService.GetDeltaAsync(ActiveWorkspace, _workspaceIndex);
            if (delta is null)
            {
                await PublishRequestErrorAsync(
                    requestName,
                    "NOT_READY",
                    "Noch keine Synchronisations-Baseline. Erst „Sync-Baseline setzen“ wählen.");
                return;
            }
            var document = await BuildContextForChatAsync(ActiveWorkspace,
                $"Änderungen seit Synchronisations-Baseline {delta.Baseline.SnapshotId}", delta.AddedOrChangedFiles);
            document += $"\n\n## Seit Baseline gelöschte Dateien\n\n" +
                        (delta.DeletedFiles.Count == 0 ? "Keine gelöschten Dateien." : string.Join('\n', delta.DeletedFiles.Select(path => $"- `{path}`")));
            await SetOwnClipboardMarkdownFileAsync(
                "ChatABC-Changes-Since-Sync.md",
                document);
            ActivityText = $"Delta als Markdown-Datei bereit: {delta.AddedOrChangedFiles.Count} neu/geändert, {delta.DeletedFiles.Count} gelöscht.";
        }
        catch (Exception exception)
        {
            await PublishRequestErrorAsync(
                requestName,
                "ERROR",
                exception.Message);
        }
        finally { IsBusy = false; BusyText = string.Empty; NotifyCommandStates(); }
    }

    private async Task SetOwnClipboardMarkdownFileAsync(
        string fileName,
        string markdown,
        CancellationToken cancellationToken = default,
        bool includeWorkspaceOrigin = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        ArgumentNullException.ThrowIfNull(markdown);
        if (includeWorkspaceOrigin && ActiveWorkspace is { } origin && !markdown.StartsWith(WorkspaceTargetFormatter.FormatOrigin(origin), StringComparison.Ordinal))
        {
            var firstLineEnd = markdown.IndexOf('\n');
            markdown = markdown.StartsWith("CHAT-ABC-RESULT:", StringComparison.Ordinal) && firstLineEnd >= 0
                ? markdown.Insert(firstLineEnd + 1, WorkspaceTargetFormatter.FormatOrigin(origin))
                : WorkspaceTargetFormatter.FormatOrigin(origin) + Environment.NewLine + markdown;
        }

        if (!string.Equals(Path.GetFileName(fileName), fileName, StringComparison.Ordinal) ||
            !fileName.EndsWith(".md", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("Markdown-Ergebnis benötigt einen einfachen .md-Dateinamen.", nameof(fileName));
        }

        await SetOwnClipboardArtifactFileAsync(
            fileName,
            markdown,
            cancellationToken);
    }

    private async Task SetOwnClipboardArtifactFileAsync(
        string fileName,
        string content,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        ArgumentNullException.ThrowIfNull(content);

        if (!string.Equals(Path.GetFileName(fileName), fileName, StringComparison.Ordinal))
        {
            throw new ArgumentException("Chat-Artefakt benötigt einen einfachen Dateinamen.", nameof(fileName));
        }

        var directory = Path.Combine(
            Path.GetTempPath(),
            "ChatABC",
            "chat-results", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);

        var filePath = Path.Combine(directory, fileName);
        await File.WriteAllTextAsync(
            filePath,
            content,
            cancellationToken);
        if (fileName.EndsWith(".json", StringComparison.OrdinalIgnoreCase) && ActiveWorkspace is { } origin)
            await SetOwnClipboardFileWithTextAsync(filePath, WorkspaceTargetFormatter.FormatOrigin(origin), cancellationToken);
        else
            await _clipboardService.SetFileAsync(filePath);
    }

    private async Task SetOwnClipboardTextAsync(string text, CancellationToken cancellationToken = default)
    {
        var registration = _clipboardOwnOutputGuard.Register(text);
        try
        {
            await _clipboardService.SetTextAsync(text, cancellationToken);
        }
        catch
        {
            _clipboardOwnOutputGuard.Cancel(registration);
            throw;
        }
    }

    private async Task<ContextClipboardOutput> CopyContextToClipboardAsync(
        WorkspaceProfile workspace,
        string originalRequest,
        IReadOnlyList<WorkspaceFile> files,
        ChatProtocolOutputMode requestedOutput,
        bool isFullSnapshot,
        string? resultSummary = null)
    {
        var decision = _contextOutputDecisionService.Decide(
            requestedOutput,
            files,
            isFullSnapshot);

        if (decision.Output == ChatProtocolOutputMode.Markdown)
        {
            var markdownFilePath = await _contextExportService.CreateMarkdownPackageAsync(
                workspace,
                originalRequest,
                files);
            await _clipboardService.SetFileAsync(
                markdownFilePath);
            return new ContextClipboardOutput(
                decision.Output,
                decision.Reason,
                markdownFilePath);
        }

        var filePath = await _contextExportService.CreateZipPackageAsync(
            workspace,
            originalRequest,
            files,
            decision.Reason);

        if (!string.IsNullOrWhiteSpace(resultSummary))
        {
            await AddResultSummaryToZipAsync(filePath, resultSummary);
        }

        if (!string.IsNullOrWhiteSpace(resultSummary))
        {
            await _clipboardService.SetFileAsync(filePath);
        }
        else
        {
            var companionText =
                $"Chat ABC Context Package als ZIP: {Path.GetFileName(filePath)}{Environment.NewLine}" +
                $"Enthält manifest.md, manifest.json und {files.Count} Originaldatei(en).{Environment.NewLine}" +
                $"Grund: {decision.Reason}";

            await SetOwnClipboardFileWithTextAsync(
                filePath,
                companionText);
        }

        return new ContextClipboardOutput(
            decision.Output,
            decision.Reason,
            filePath);
    }

    private static async Task AddResultSummaryToZipAsync(
        string filePath,
        string resultSummary)
    {
        using var archive = System.IO.Compression.ZipFile.Open(
            filePath,
            System.IO.Compression.ZipArchiveMode.Update);

        archive.GetEntry("result.md")?.Delete();

        var entry = archive.CreateEntry(
            "result.md",
            System.IO.Compression.CompressionLevel.Optimal);

        await using var stream = entry.Open();
        await using var writer = new StreamWriter(
            stream,
            new System.Text.UTF8Encoding(
                encoderShouldEmitUTF8Identifier: false));

        await writer.WriteAsync(resultSummary);
    }

    private static async Task AddTextEntryToZipAsync(
        string filePath,
        string entryName,
        string content)
    {
        using var archive = System.IO.Compression.ZipFile.Open(
            filePath,
            System.IO.Compression.ZipArchiveMode.Update);
        archive.GetEntry(entryName)?.Delete();
        var entry = archive.CreateEntry(entryName, System.IO.Compression.CompressionLevel.Optimal);
        await using var stream = entry.Open();
        await using var writer = new StreamWriter(
            stream,
            new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        await writer.WriteAsync(content);
    }

    private Task SetOwnClipboardFileWithTextAsync(
        string filePath,
        string text,
        CancellationToken cancellationToken = default)
    {
        return _clipboardService.SetFileWithTextAsync(
            filePath,
            text,
            cancellationToken);
    }

    private async Task<string> BuildContextForChatAsync(
        WorkspaceProfile workspace,
        string originalRequest,
        IReadOnlyList<WorkspaceFile> files)
    {
        var technicalContext = await _contextExportService.BuildAsync(workspace, originalRequest, files);
        return ActiveWorkPackage is null
            ? technicalContext
            : WorkPackageContextFormatter.Format(ActiveWorkPackage, ActiveDevelopmentSessionId) + "\n\n---\n\n" + technicalContext;
    }

    private async Task PersistDevelopmentSessionAsync(GitContextSummary? git = null)
    {
        if (ActiveWorkPackage is null || ActiveWorkspace is null || string.IsNullOrWhiteSpace(ActiveDevelopmentSessionId)) return;
        if (!HasValidDevelopmentSessionBinding(ActiveWorkspace, ActiveWorkPackage))
            throw new InvalidOperationException("Development Session passt nicht zum aktiven Workspace.");
        git ??= await _gitStatusService.GetContextSummaryAsync(ActiveWorkspace.RootPath);
        await _developmentSessionStore.SaveAsync(new DevelopmentSession(
            DevelopmentSession.CurrentSchemaVersion, ActiveDevelopmentSessionId, ActiveWorkPackage.CorrelationId,
            ActiveWorkspace.WorkspaceId, ActiveWorkPackage.WorkspaceKey, ActiveWorkPackage.ProjectId, ActiveWorkPackage.BacklogItemId,
            git?.Branch, git?.Commit, LastBuildResult, LastTestResult, LastTestsPassed, LastTestsFailed, DateTimeOffset.UtcNow));
    }

    private bool HasValidDevelopmentSessionBinding(WorkspaceProfile workspace, WorkPackageV1 workPackage) =>
        string.Equals(workspace.WorkspaceKey, workPackage.WorkspaceKey, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(_activeSessionWorkspaceId, workspace.WorkspaceId, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(_activeSessionWorkspaceKey, workspace.WorkspaceKey, StringComparison.OrdinalIgnoreCase);

    private static bool IsDevelopmentSessionBoundToWorkspace(
        DevelopmentSession session,
        WorkspaceProfile workspace,
        WorkPackageV1 workPackage) =>
        string.Equals(session.WorkspaceId, workspace.WorkspaceId, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(session.WorkspaceKey, workspace.WorkspaceKey, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(session.WorkspaceKey, workPackage.WorkspaceKey, StringComparison.OrdinalIgnoreCase);

    private void InvalidateDevelopmentSession()
    {
        ActiveWorkPackage = null;
        ActiveDevelopmentSessionId = null;
        _activeSessionWorkspaceId = null;
        _activeSessionWorkspaceKey = null;
        LastBuildResult = "NotRun";
        LastTestResult = "NotRun";
        LastTestsPassed = 0;
        LastTestsFailed = 0;
    }

    private string CreateCurrentFilesResultText()
    {
        var lines = new List<string>
        {
            "CHAT-ABC-RESULT: CURRENT-FILES",
            "STATUS: REVIEW_REQUIRED",
            $"FOUND: {FoundCount}",
            $"AMBIGUOUS: {AmbiguousCount}",
            $"MISSING: {MissingCount}"
        };

        var missing = RequestedFiles
            .Where(item => item.Status == FileMatchStatus.Missing)
            .Select(item => item.RequestedPath)
            .ToList();
        if (missing.Count > 0)
        {
            lines.Add(string.Empty);
            lines.Add("MISSING-FILES:");
            lines.AddRange(missing);

            if (_workspaceIndex is not null)
            {
                foreach (var missingPath in missing.Where(path =>
                             path.EndsWith(".cs", StringComparison.OrdinalIgnoreCase)))
                {
                    var symbolName = Path.GetFileNameWithoutExtension(missingPath);
                    var symbolMatches = CodeNavigationService.FindSymbols(_workspaceIndex, symbolName)
                        .Where(match => string.Equals(match.Name, symbolName, StringComparison.Ordinal))
                        .Take(5)
                        .ToArray();
                    if (symbolMatches.Length == 0)
                    {
                        continue;
                    }

                    lines.Add(string.Empty);
                    lines.Add($"POSSIBLE-SYMBOL-MATCH: {symbolName}");
                    foreach (var match in symbolMatches)
                    {
                        lines.Add($"  - {match.Kind} {match.Name} -> {match.RelativePath}:{match.Line}");
                    }
                    lines.Add($"  HINT: Datei '{missingPath}' wurde nicht ersetzt. Verwende FIND-SYMBOL mit QUERY: {symbolName} und fordere danach die tatsächliche Datei an.");
                }
            }
        }

        var ambiguous = RequestedFiles
            .Where(item => item.Status == FileMatchStatus.Ambiguous)
            .ToList();
        if (ambiguous.Count > 0)
        {
            lines.Add(string.Empty);
            lines.Add("AMBIGUOUS-FILES:");
            foreach (var item in ambiguous)
            {
                lines.Add(item.RequestedPath);
                lines.AddRange(item.Candidates.Select(candidate =>
                    $"  - {candidate.RelativePath}"));
            }
        }

        return string.Join(Environment.NewLine, lines);
    }

    private void RequestReviewToast(WorkspaceProfile workspace)
    {
        if (MissingCount > 0 && FoundCount == 0)
        {
            RequestToast(
                "Chat ABC · Workspace prüfen",
                $"Für „{workspace.DisplayName}“ wurden keine angeforderten Dateien gefunden. Banana öffnen und Workspace oder Pfade prüfen.",
                5000);
            return;
        }

        if (MissingCount > 0 || AmbiguousCount > 0 || SelectedCount == 0)
        {
            RequestToast(
                "Chat ABC · Prüfung nötig",
                $"{workspace.DisplayName}: {FoundCount} gefunden, {AmbiguousCount} mehrdeutig, {MissingCount} nicht gefunden. Banana prüfen.",
                5000);
        }
    }

    private void RequestToast(
        string title,
        string message,
        int timeoutMilliseconds,
        Action? clickAction = null)
    {
        var toast = new AppToast(
            title,
            message,
            timeoutMilliseconds)
        {
            ClickAction = clickAction
        };

        ToastRequested?.Invoke(this, toast);
    }

    private void ReplaceWorkspaces(IEnumerable<WorkspaceProfile> workspaces)
    {
        Workspaces.Clear();
        foreach (var workspace in NormalizeWorkspaces(workspaces))
        {
            Workspaces.Add(workspace);
        }

        RefreshWorkspaceItems();
    }

    internal static IReadOnlyList<WorkspaceProfile> NormalizeWorkspaces(
        IEnumerable<WorkspaceProfile> workspaces)
    {
        ArgumentNullException.ThrowIfNull(workspaces);

        var result = new List<WorkspaceProfile>();
        foreach (var workspace in workspaces.OrderByDescending(item => item.LastUsedAt))
        {
            if (result.Any(existing =>
                    string.Equals(
                        existing.WorkspaceId,
                        workspace.WorkspaceId,
                        StringComparison.OrdinalIgnoreCase) ||
                    (!string.IsNullOrWhiteSpace(existing.WorkspaceKey) &&
                     !string.IsNullOrWhiteSpace(workspace.WorkspaceKey) &&
                     string.Equals(
                         existing.WorkspaceKey,
                         workspace.WorkspaceKey,
                         StringComparison.OrdinalIgnoreCase)) ||
                    WorkspaceGuard.PathsEqual(existing.RootPath, workspace.RootPath)))
            {
                continue;
            }

            result.Add(workspace);
        }

        return result;
    }

    private void RefreshWorkspaceItems()
    {
        WorkspaceItems.Clear();
        foreach (var workspace in Workspaces)
        {
            WorkspaceItems.Add(new WorkspaceListItemViewModel(
                workspace,
                string.Equals(
                    workspace.WorkspaceId,
                    ActiveWorkspace?.WorkspaceId,
                    StringComparison.OrdinalIgnoreCase)));
        }
    }

    private IReadOnlyList<WorkspaceFile> GetSelectedFiles()
    {
        return RequestedFiles
            .Where(item => item.IsSelected && item.File is not null)
            .Select(item => item.File!)
            .DistinctBy(file => file.AbsolutePath, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private void ReplaceResults(IEnumerable<FileMatchResult> results)
    {
        foreach (var existingItem in RequestedFiles)
        {
            existingItem.SelectionChanged -= OnItemSelectionChanged;
        }

        RequestedFiles.Clear();

        foreach (var result in results)
        {
            var item = new RequestedFileItemViewModel(result);
            item.SelectionChanged += OnItemSelectionChanged;
            RequestedFiles.Add(item);
        }

        NotifyResultProperties();
        NotifyCommandStates();
    }

    private void OnItemSelectionChanged(object? sender, EventArgs e)
    {
        NotifyResultProperties();
        RefreshResultSummary();
        NotifyCommandStates();
    }

    private void RefreshResultSummary()
    {
        DetectionHeadline = FoundCount > 0
            ? $"{FoundCount} Datei(en) gefunden"
            : "Keine eindeutige Datei gefunden";

        DetectionSummary = $"{FoundCount} gefunden · {AmbiguousCount} mehrdeutig · {MissingCount} nicht gefunden";

        ContextHeadline = SelectedCount > 0
            ? $"{SelectedCount} Datei(en) bereit"
            : "Keine Datei ausgewählt";

        ContextSummary = SelectedCount > 0
            ? "Direkt in den Chat kopieren oder optional als Datei speichern."
            : "Wähle mindestens eine eindeutig gefundene Datei aus.";

        NotifyResultProperties();
    }

    private void NotifyResultProperties()
    {
        OnPropertyChanged(nameof(FoundCount));
        OnPropertyChanged(nameof(MissingCount));
        OnPropertyChanged(nameof(AmbiguousCount));
        OnPropertyChanged(nameof(SelectedCount));
        OnPropertyChanged(nameof(HasResults));
    }

    private void NotifyCommandStates()
    {
        TrainChatCommand.NotifyCanExecuteChanged();
        CreateProjectRulesCommand.NotifyCanExecuteChanged();
        CopyContextCommand.NotifyCanExecuteChanged();
        ExportContextCommand.NotifyCanExecuteChanged();
        ClearRequestCommand.NotifyCanExecuteChanged();
        AcceptClipboardRequestCommand.NotifyCanExecuteChanged();
    }

    private string CreateClipboardStatusAfterProcessing()
    {
        if (!IsClipboardBongoEnabled)
        {
            return "Aus · Zwischenablage wird nicht beobachtet";
        }

        return HasResults
            ? $"An · {RequestedFiles.Count} Verweis(e) verarbeitet · wartet auf die nächste Anforderung"
            : "An · wartet auf eine Dateianforderung";
    }

    private static string CreateRequestSummary(int requestedPathCount, string originalRequest)
    {
        return requestedPathCount switch
        {
            0 => CreatePreview(originalRequest),
            1 => "1 Dateiverweis aus der Zwischenablage verarbeitet.",
            _ => $"{requestedPathCount} Dateiverweise aus der Zwischenablage verarbeitet."
        };
    }

    private static string CreatePreview(string text)
    {
        const int maximumLength = 180;
        var compact = string.Join(" ", text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return compact.Length <= maximumLength ? compact : compact[..maximumLength] + " …";
    }

    partial void OnIsBusyChanged(bool value)
    {
        NotifyCommandStates();
        if (!value)
        {
            ScheduleNextWatchedPackage();
        }
    }

    partial void OnSelectedSectionChanged(MainSection value)
    {
        OnPropertyChanged(nameof(IsApeSelected));
        OnPropertyChanged(nameof(IsBananaSelected));
        OnPropertyChanged(nameof(IsCoconutSelected));
        OnPropertyChanged(nameof(CurrentSectionViewModel));
    }

    partial void OnIsAnnoyingMusicMutedChanged(bool value)
    {
        OnPropertyChanged(nameof(AnnoyingMusicButtonText));
        OnPropertyChanged(nameof(AnnoyingMusicGlyph));
    }

    partial void OnIsClipboardBongoEnabledChanging(bool value) => _discoveryRegistry?.SetListening(value);

    partial void OnIsClipboardBongoEnabledChanged(bool value)
    {
        OnPropertyChanged(nameof(ClipboardBongoButtonText));
        AcceptClipboardRequestCommand.NotifyCanExecuteChanged();
        if (value) ScheduleNextWatchedPackage();
    }

    partial void OnHasPendingClipboardRequestChanged(bool value)
    {
        ClearRequestCommand.NotifyCanExecuteChanged();
        AcceptClipboardRequestCommand.NotifyCanExecuteChanged();
    }




    partial void OnActiveWorkspaceChanged(WorkspaceProfile? value)
    {
        OnPropertyChanged(nameof(WorkspaceId));
        OnPropertyChanged(nameof(BootstrapId));
        OnPropertyChanged(nameof(ActiveWorkspaceBadgeText));
        OnPropertyChanged(nameof(ActiveWorkspaceToolTip));
        RefreshWorkspaceItems();
        NotifyCommandStates();
        if (value is not null)
        {
            ScheduleNextWatchedPackage();
        }
    }

    partial void OnActiveWorkspaceChanging(WorkspaceProfile? value)
    {
        if (value is not null && (_workspaceLease is null ||
            !string.Equals(value.WorkspaceId, _workspaceLease.WorkspaceId, StringComparison.OrdinalIgnoreCase) ||
            !WorkspaceGuard.PathsEqual(value.RootPath, _workspaceLease.RootPath)))
            throw new InvalidOperationException("Workspace-Aktivierung benötigt zuerst die exklusive Workspace-Sperre.");
    }

    public void Dispose()
    {
        _clipboardMonitorService.TextChanged -= OnClipboardMonitorTextChanged;
        _updatePackageDownloadWatcher.PackageReady -= OnUpdatePackageDownloadReady;
        _updatePackageDownloadWatcher.ChangePackageReady -= OnChangePackageDownloadReady;
        _updatePackageDownloadWatcher.ScriptReady -= OnScriptDownloadReady;
        _updatePackageDownloadWatcher.Dispose();
        _discoveryRegistry?.Dispose();
        _discoveryRegistry = null;
        _workspaceLease?.Dispose();
        _workspaceLease = null;
    }
    private sealed record ContextClipboardOutput(
        ChatProtocolOutputMode Output,
        string Reason,
        string? FilePath);

}
