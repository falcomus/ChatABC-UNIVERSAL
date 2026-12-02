using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using ChatABC.Services;
using ChatABC.Testing;
using ChatABC.ViewModels;
using ChatABC.Views;

namespace ChatABC;

public partial class App : Application
{
    private AudioService? _audioService;
    private IClipboardMonitorService? _clipboardMonitorService;
    private IExecScriptPromptService? _execScriptPromptService;
    private TrayIconService? _trayIconService;
    private MainViewModel? _mainViewModel;
    private MainWindow? _mainWindow;
    private bool _isExiting;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        if (e.Args.Any(argument => string.Equals(argument, "--self-test", StringComparison.OrdinalIgnoreCase)))
        {
            var exitCode = await Phase1SelfTest.RunAsync();
            Shutdown(exitCode);
            return;
        }

        var fileRequestParser = new FileRequestParser();
        var fileIndexService = new FileIndexService();
        var fileRequestResolver = new FileRequestResolver();
        var clipboardService = new ClipboardService();
        _clipboardMonitorService = new ClipboardMonitorService(clipboardService);
        _execScriptPromptService = new ExecScriptPromptService();
        var workspaceDialogService = new WorkspaceDialogService();
        var workspaceStore = new JsonWorkspaceStore();
        var workspaceGuard = new WorkspaceGuard();
        var gitStatusService = new GitStatusService();
        var assistantGuidanceService = new AssistantGuidanceService();
        var chatTrainingService = new ChatTrainingService(gitStatusService, assistantGuidanceService);
        var contextDocumentBuilder = new ContextDocumentBuilder(gitStatusService, assistantGuidanceService);
        var appDialogService = new AppDialogService();
        _audioService = new AudioService();
        var debugExecutableLocator = new DebugExecutableLocator();
        var execScriptExecutionService = new ExecScriptExecutionService(
            new ExecScriptLauncher(),
            debugExecutableLocator);

        var downloadWatcher = new UpdatePackageDownloadWatcher();
        var viewModel = new MainViewModel(
            fileRequestParser,
            fileIndexService,
            fileRequestResolver,
            clipboardService,
            workspaceDialogService,
            workspaceStore,
            workspaceGuard,
            new ContextExportService(contextDocumentBuilder, workspaceGuard),
            appDialogService,
            _audioService,
            gitStatusService,
            _clipboardMonitorService,
            new ClipboardRequestDetector(fileRequestParser),
            new ExecScriptParser(Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                "Downloads")),
            _execScriptPromptService,
            execScriptExecutionService,
            new ExecScriptResultDialogService(),
            new ApplicationLauncher(),
            developmentSessionStore: new JsonDevelopmentSessionStore(),
            assistantGuidanceService: assistantGuidanceService,
            chatTrainingService: chatTrainingService,
            updatePackageDownloadWatcher: downloadWatcher,
            updatePackageDebugExecutableLocator: debugExecutableLocator);

        var mainWindow = new MainWindow(viewModel);
        _mainViewModel = viewModel;
        _mainWindow = mainWindow;
        MainWindow = mainWindow;

        await viewModel.InitializeAsync();

        var workPackagePath = TryGetWorkPackagePath(e.Args);
        if (workPackagePath is not null)
        {
            await viewModel.ImportWorkPackageAsync(workPackagePath);
        }

        _trayIconService = new TrayIconService(
            viewModel.IsClipboardBongoEnabled,
            () => Dispatcher.BeginInvoke(ShowMainWindow),
            () => Dispatcher.BeginInvoke(ToggleClipboardBongo),
            () => Dispatcher.BeginInvoke(ExitFromTray),
            () => Dispatcher.BeginInvoke(ChooseWorkspaceFromTray),
            workspace => Dispatcher.BeginInvoke(() => ActivateWorkspaceFromTray(workspace)),
            () => Dispatcher.BeginInvoke(OpenWorkspaceFolder),
            () => Dispatcher.BeginInvoke(OpenDownloadsFolder),
            () => Dispatcher.BeginInvoke(CopyTrainingFromTray));
        _trayIconService.UpdateWorkspaces(viewModel.Workspaces, viewModel.ActiveWorkspace);
        viewModel.PropertyChanged += OnMainViewModelPropertyChanged;
        viewModel.Workspaces.CollectionChanged += OnWorkspacesCollectionChanged;
        viewModel.ToastRequested += OnToastRequested;
        DialogOwnerPolicy.ConfirmationChanged += OnConfirmationChanged;
        downloadWatcher.Start();
        _audioService.StartBackgroundAudio();
    }

    private void ShowMainWindow()
    {
        if (DialogOwnerPolicy.TryActivatePendingConfirmation()) return;
        new AppDialogService().ShowInfo(
            "Chat ABC", "Chat ABC läuft im Hintergrund. Workspace, Clipboard und Training sind über das Tray-Menü erreichbar.");
    }

    private void OnConfirmationChanged(object? sender, EventArgs e)
    {
        if (DialogOwnerPolicy.HasPendingConfirmation || _isExiting) return;
        // Resume after the closing handler and the current apply continuation have unwound.
        Dispatcher.BeginInvoke(new Action(() =>
        {
            if (!_isExiting) _mainViewModel?.ResumeWatchedPackages();
        }));
    }

    private void CopyTrainingFromTray()
    {
        if (DialogOwnerPolicy.TryActivatePendingConfirmation()) return;
        if (_mainViewModel?.TrainChatCommand.CanExecute(null) == true)
        {
            _mainViewModel.TrainChatCommand.Execute(null);
        }
    }

    private void ChooseWorkspaceFromTray()
    {
        if (DialogOwnerPolicy.TryActivatePendingConfirmation()) return;
        if (_mainViewModel?.ChooseWorkspaceCommand.CanExecute(null) == true)
        {
            _mainViewModel.ChooseWorkspaceCommand.Execute(null);
        }
    }

    private void ActivateWorkspaceFromTray(Models.WorkspaceProfile workspace)
    {
        if (DialogOwnerPolicy.TryActivatePendingConfirmation()) return;
        if (_mainViewModel?.ActivateWorkspaceCommand.CanExecute(workspace) == true)
        {
            _mainViewModel.ActivateWorkspaceCommand.Execute(workspace);
        }
    }

    private void OpenWorkspaceFolder()
    {
        var path = _mainViewModel?.ActiveWorkspace?.RootPath;
        if (!string.IsNullOrWhiteSpace(path) && Directory.Exists(path))
        {
            OpenFolder(path);
        }
    }

    private static void OpenDownloadsFolder()
    {
        var path = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "Downloads");
        if (Directory.Exists(path))
        {
            OpenFolder(path);
        }
    }

    private static void OpenFolder(string path)
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = path,
            UseShellExecute = true
        });
    }

    private static string? TryGetWorkPackagePath(IReadOnlyList<string> arguments)
    {
        for (var index = 0; index < arguments.Count - 1; index++)
        {
            if (string.Equals(arguments[index], "--work-package", StringComparison.OrdinalIgnoreCase))
            {
                return arguments[index + 1];
            }
        }

        return null;
    }

    private void ToggleClipboardBongo()
    {
        if (DialogOwnerPolicy.TryActivatePendingConfirmation()) return;
        if (_mainViewModel?.ToggleClipboardBongoCommand.CanExecute(null) == true)
        {
            _mainViewModel.ToggleClipboardBongoCommand.Execute(null);
            _trayIconService?.SetClipboardBongoEnabled(_mainViewModel.IsClipboardBongoEnabled);
        }
    }

    private void OnMainViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_mainViewModel is null)
        {
            return;
        }

        if (e.PropertyName == nameof(MainViewModel.IsClipboardBongoEnabled))
        {
            _trayIconService?.SetClipboardBongoEnabled(_mainViewModel.IsClipboardBongoEnabled);
        }
        else if (e.PropertyName == nameof(MainViewModel.ActiveWorkspace))
        {
            _trayIconService?.UpdateWorkspaces(_mainViewModel.Workspaces, _mainViewModel.ActiveWorkspace);
        }
    }

    private void OnWorkspacesCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (_mainViewModel is not null)
        {
            _trayIconService?.UpdateWorkspaces(_mainViewModel.Workspaces, _mainViewModel.ActiveWorkspace);
        }
    }

    private void OnToastRequested(object? sender, Models.AppToast toast)
    {
        if (toast.ClickAction is { } clickAction)
        {
            toast.ClickAction = () => Dispatcher.BeginInvoke(clickAction);
        }

        _trayIconService?.ShowToast(toast);
    }

    private void ExitFromTray()
    {
        if (_isExiting)
        {
            return;
        }

        _isExiting = true;
        DialogOwnerPolicy.ConfirmationChanged -= OnConfirmationChanged;
        _clipboardMonitorService?.Stop();
        _trayIconService?.Dispose();
        _trayIconService = null;
        _mainWindow?.AllowClose();
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _isExiting = true;
        DialogOwnerPolicy.ConfirmationChanged -= OnConfirmationChanged;
        try
        {
            _clipboardMonitorService?.Stop();
            _trayIconService?.Dispose();
            _trayIconService = null;
            _audioService?.StopBackgroundAudio();
        }
        finally
        {
            if (_mainViewModel is not null)
            {
                _mainViewModel.PropertyChanged -= OnMainViewModelPropertyChanged;
                _mainViewModel.Workspaces.CollectionChanged -= OnWorkspacesCollectionChanged;
                _mainViewModel.ToastRequested -= OnToastRequested;
                _mainViewModel.Dispose();
            }

            _clipboardMonitorService?.Dispose();
            _execScriptPromptService?.Dispose();
            _audioService?.Dispose();
        }
        base.OnExit(e);
    }
}
