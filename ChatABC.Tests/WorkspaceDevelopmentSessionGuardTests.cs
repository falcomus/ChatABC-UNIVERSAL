using ChatABC.Models;
using ChatABC.Services;
using ChatABC.ViewModels;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ChatABC.Tests;

[TestClass]
public sealed class WorkspaceDevelopmentSessionGuardTests
{
    [TestMethod]
    public async Task SwitchingWorkspace_InvalidatesSession_AndRejectsResultOperationsWithoutChangingSessionA()
    {
        await using var fixture = await WorkspaceFixture.CreateAsync();
        var dialog = new ScriptedWorkspaceDialogService();
        var clipboard = new StubClipboardService();
        var sessions = new MemoryDevelopmentSessionStore();
        var viewModel = await fixture.CreateViewModelAsync(dialog, clipboard, sessions);

        await fixture.ActivateWorkspaceAsync(viewModel, dialog, fixture.WorkspaceARoot);
        var activeWorkspaceAId = viewModel.ActiveWorkspace!.WorkspaceId;
        Assert.IsFalse(string.IsNullOrWhiteSpace(activeWorkspaceAId));
        Assert.AreEqual(fixture.WorkspaceA.WorkspaceId, activeWorkspaceAId);
        await fixture.ImportWorkPackageAsync(viewModel, fixture.WorkspaceA);
        await viewModel.CopyResultPackageAsync();
        var savedSessionA = sessions.Sessions.Single();
        var saveCountBeforeSwitch = sessions.SaveCount;
        var clipboardTextBeforeSwitch = clipboard.Text;
        var clipboardFileBeforeSwitch = clipboard.FilePath;

        await fixture.ActivateWorkspaceAsync(viewModel, dialog, fixture.WorkspaceBRoot);
        var activeWorkspaceBId = viewModel.ActiveWorkspace!.WorkspaceId;
        Assert.IsFalse(string.IsNullOrWhiteSpace(activeWorkspaceBId));
        Assert.AreEqual(fixture.WorkspaceB.WorkspaceId, activeWorkspaceBId);
        Assert.AreNotEqual(activeWorkspaceAId, activeWorkspaceBId);
        await viewModel.CopyResultPackageAsync();
        await viewModel.ExportResultPackageAsync();

        Assert.IsNull(viewModel.ActiveWorkPackage);
        Assert.IsNull(viewModel.ActiveDevelopmentSessionId);
        Assert.AreEqual(clipboardTextBeforeSwitch, clipboard.Text, "ResultPackage-Kopieren darf nach Workspace-Wechsel keinen Text ausgeben.");
        Assert.AreEqual(clipboardFileBeforeSwitch, clipboard.FilePath, "ResultPackage-Kopieren darf nach Workspace-Wechsel keine Datei ausgeben.");
        Assert.AreEqual(saveCountBeforeSwitch, sessions.SaveCount, "ResultPackage-Export und Session-Persistenz dürfen Session A nicht überschreiben.");
        Assert.AreEqual(savedSessionA, sessions.Sessions.Single(), "Die gespeicherte Session A bleibt unverändert.");
        Assert.AreEqual(activeWorkspaceAId, savedSessionA.WorkspaceId, "Session A bleibt an die tatsächlich aktivierte Workspace-ID gebunden.");
    }

    [TestMethod]
    public async Task MatchingWorkspaceA_AllowsImportResultCopyAndSessionPersistence()
    {
        await using var fixture = await WorkspaceFixture.CreateAsync();
        var dialog = new ScriptedWorkspaceDialogService();
        var clipboard = new StubClipboardService();
        var sessions = new MemoryDevelopmentSessionStore();
        var viewModel = await fixture.CreateViewModelAsync(dialog, clipboard, sessions);

        await fixture.ActivateWorkspaceAsync(viewModel, dialog, fixture.WorkspaceARoot);
        await fixture.ImportWorkPackageAsync(viewModel, fixture.WorkspaceA);
        await viewModel.CopyResultPackageAsync();

        Assert.IsNotNull(viewModel.ActiveWorkPackage);
        Assert.IsNotNull(viewModel.ActiveDevelopmentSessionId);
        Assert.AreEqual(WorkspaceTargetFormatter.FormatOrigin(fixture.WorkspaceA), clipboard.Text,
            "Result Package bleibt eine unveränderte JSON-Datei; begleitender Text enthält ausschließlich die eindeutige Workspace-Herkunft.");
        Assert.IsNotNull(clipboard.FilePath);
        Assert.AreEqual("ChatABC-Result-Package.json", Path.GetFileName(clipboard.FilePath));
        Assert.IsTrue(File.Exists(clipboard.FilePath));
        var resultJson = await File.ReadAllTextAsync(clipboard.FilePath);
        Assert.IsTrue(resultJson.Contains(ResultPackageV1.SchemaName, StringComparison.Ordinal));
        Assert.AreEqual(1, sessions.Sessions.Count);
        Assert.IsTrue(sessions.SaveCount >= 2, "Import und ResultPackage-Kopieren persistieren die passende Session A.");
        Assert.IsFalse(string.IsNullOrWhiteSpace(viewModel.ActiveWorkspace!.WorkspaceId));
        Assert.AreEqual(viewModel.ActiveWorkspace.WorkspaceId, sessions.Sessions.Single().WorkspaceId);
        Assert.AreEqual(viewModel.ActiveWorkspace.WorkspaceKey, sessions.Sessions.Single().WorkspaceKey);
    }

    [TestMethod]
    public async Task Import_RejectsStoredSessionWithDifferentWorkspaceId()
    {
        await using var fixture = await WorkspaceFixture.CreateAsync();
        var dialog = new ScriptedWorkspaceDialogService();
        var sessions = new MemoryDevelopmentSessionStore
        {
            LoadedSession = fixture.CreateSession("other-workspace-id", fixture.WorkspaceA.WorkspaceKey!)
        };
        var viewModel = await fixture.CreateViewModelAsync(dialog, new StubClipboardService(), sessions);

        await fixture.ActivateWorkspaceAsync(viewModel, dialog, fixture.WorkspaceARoot);
        await fixture.ImportWorkPackageAsync(viewModel, fixture.WorkspaceA);

        Assert.IsNull(viewModel.ActiveWorkPackage);
        Assert.IsNull(viewModel.ActiveDevelopmentSessionId);
        Assert.AreEqual(0, sessions.SaveCount);
        Assert.IsTrue(viewModel.ActivityText.Contains("konnte nicht importiert", StringComparison.OrdinalIgnoreCase));
    }

    [TestMethod]
    public async Task Import_RejectsStoredSessionWithDifferentWorkspaceKey()
    {
        await using var fixture = await WorkspaceFixture.CreateAsync();
        var dialog = new ScriptedWorkspaceDialogService();
        var sessions = new MemoryDevelopmentSessionStore
        {
            LoadedSession = fixture.CreateSession(fixture.WorkspaceA.WorkspaceId, "other-workspace-key")
        };
        var viewModel = await fixture.CreateViewModelAsync(dialog, new StubClipboardService(), sessions);

        await fixture.ActivateWorkspaceAsync(viewModel, dialog, fixture.WorkspaceARoot);
        await fixture.ImportWorkPackageAsync(viewModel, fixture.WorkspaceA);

        Assert.IsNull(viewModel.ActiveWorkPackage);
        Assert.IsNull(viewModel.ActiveDevelopmentSessionId);
        Assert.AreEqual(0, sessions.SaveCount);
        Assert.IsTrue(viewModel.ActivityText.Contains("konnte nicht importiert", StringComparison.OrdinalIgnoreCase));
    }

    [TestMethod]
    public async Task KnownWorkspaceProfiles_RetainFixedIdsAcrossRepeatedLoads()
    {
        await using var fixture = await WorkspaceFixture.CreateAsync();
        var dialog = new ScriptedWorkspaceDialogService();
        var viewModel = await fixture.CreateViewModelAsync(dialog, new StubClipboardService(), new MemoryDevelopmentSessionStore());

        Assert.AreEqual(fixture.WorkspaceA.WorkspaceId, viewModel.ActiveWorkspace!.WorkspaceId, "Persistiertes Profil A wird mit seiner festen ID geladen.");
        await fixture.ActivateWorkspaceAsync(viewModel, dialog, fixture.WorkspaceBRoot);
        Assert.AreEqual(fixture.WorkspaceB.WorkspaceId, viewModel.ActiveWorkspace!.WorkspaceId, "Persistiertes Profil B behält seine feste ID.");
        await fixture.ActivateWorkspaceAsync(viewModel, dialog, fixture.WorkspaceARoot);
        Assert.AreEqual(fixture.WorkspaceA.WorkspaceId, viewModel.ActiveWorkspace!.WorkspaceId, "Erneutes Laden von A erzeugt keine neue ID.");
    }

    private sealed class WorkspaceFixture : IAsyncDisposable
    {
        private WorkspaceFixture(string root, string workspaceARoot, string workspaceBRoot, WorkspaceProfile workspaceA, WorkspaceProfile workspaceB)
        {
            Root = root;
            WorkspaceARoot = workspaceARoot;
            WorkspaceBRoot = workspaceBRoot;
            WorkspaceA = workspaceA;
            WorkspaceB = workspaceB;
        }

        public string Root { get; }
        private readonly List<MainViewModel> _viewModels = new();
        public string WorkspaceARoot { get; }
        public string WorkspaceBRoot { get; }
        public WorkspaceProfile WorkspaceA { get; }
        public WorkspaceProfile WorkspaceB { get; }

        public static async Task<WorkspaceFixture> CreateAsync()
        {
            var root = Path.Combine(Path.GetTempPath(), "ChatABC-Tests-" + Guid.NewGuid().ToString("N"));
            var workspaceA = Path.Combine(root, "WorkspaceA");
            var workspaceB = Path.Combine(root, "WorkspaceB");
            Directory.CreateDirectory(workspaceA);
            Directory.CreateDirectory(workspaceB);
            await File.WriteAllTextAsync(Path.Combine(workspaceA, "WorkspaceA.slnx"), "<Solution />");
            await File.WriteAllTextAsync(Path.Combine(workspaceA, "Program.cs"), "// A");
            await File.WriteAllTextAsync(Path.Combine(workspaceB, "Program.cs"), "// B");
            var timestamp = new DateTimeOffset(2026, 8, 3, 12, 0, 0, TimeSpan.Zero);
            return new WorkspaceFixture(
                root,
                workspaceA,
                workspaceB,
                new WorkspaceProfile("ABC-TEST-A", "Workspace A", workspaceA, Path.Combine(workspaceA, "WorkspaceA.slnx"), "workspace-a", timestamp),
                new WorkspaceProfile("ABC-TEST-B", "Workspace B", workspaceB, null, "workspace-b", timestamp));
        }

        public async Task<MainViewModel> CreateViewModelAsync(
            ScriptedWorkspaceDialogService dialog,
            StubClipboardService clipboard,
            MemoryDevelopmentSessionStore sessions)
        {
            var viewModel = new MainViewModel(
                new FileRequestParser(),
                new FileIndexService(),
                new FileRequestResolver(),
                clipboard,
                dialog,
                new MemoryWorkspaceStore(new WorkspaceCatalog(
                    WorkspaceCatalog.CurrentSchemaVersion,
                    WorkspaceA.WorkspaceId,
                    new[] { WorkspaceA, WorkspaceB })),
                new WorkspaceGuard(),
                new ContextExportService(new ContextDocumentBuilder()),
                new StubAppDialogService(),
                new StubAudioService(),
                new StubGitStatusService(),
                new StubClipboardMonitorService(),
                new ClipboardRequestDetector(new FileRequestParser()),
                new ExecScriptParser(Root),
                new StubExecScriptPromptService(),
                new ExecScriptExecutionService(new StubExecScriptLauncher(), new StubDebugExecutableLocator()),
                new StubExecScriptResultDialogService(),
                new StubApplicationLauncher(),
                developmentSessionStore: sessions);
            await viewModel.InitializeAsync();
            _viewModels.Add(viewModel);
            return viewModel;
        }

        public async Task ActivateWorkspaceAsync(MainViewModel viewModel, ScriptedWorkspaceDialogService dialog, string path)
        {
            dialog.Enqueue(path);
            await viewModel.ChooseWorkspaceCommand.ExecuteAsync(null);
        }

        public async Task ImportWorkPackageAsync(MainViewModel viewModel, WorkspaceProfile workspace)
        {
            var packagePath = Path.Combine(Root, "work-package.json");
            await File.WriteAllTextAsync(packagePath, HieraxPackageJson.Serialize(new WorkPackageV1(
                WorkPackageV1.SchemaName,
                "9ce9c643-8119-469f-92c5-bde387cd35a2",
                "42",
                "184",
                workspace.WorkspaceKey!,
                "Guard-Test",
                "Workspace-Bindung prüfen")));
            await viewModel.ImportWorkPackageAsync(packagePath);
        }

        public DevelopmentSession CreateSession(string workspaceId, string workspaceKey) => new(
            DevelopmentSession.CurrentSchemaVersion,
            "ABC-test-session",
            "9ce9c643-8119-469f-92c5-bde387cd35a2",
            workspaceId,
            workspaceKey,
            "42",
            "184",
            "test",
            "abc123",
            "NotRun",
            "NotRun",
            0,
            0,
            DateTimeOffset.UtcNow);

        public ValueTask DisposeAsync()
        {
            foreach (var viewModel in _viewModels) viewModel.Dispose();
            if (Directory.Exists(Root))
            {
                Directory.Delete(Root, recursive: true);
            }

            return ValueTask.CompletedTask;
        }
    }

    private sealed class MemoryDevelopmentSessionStore : IDevelopmentSessionStore
    {
        public DevelopmentSession? LoadedSession { get; init; }
        public List<DevelopmentSession> Sessions { get; } = new();
        public int SaveCount { get; private set; }

        public Task<DevelopmentSession?> LoadLatestAsync(string workspaceId, string correlationId, CancellationToken cancellationToken = default) =>
            Task.FromResult(LoadedSession);

        public Task SaveAsync(DevelopmentSession session, CancellationToken cancellationToken = default)
        {
            SaveCount++;
            var index = Sessions.FindIndex(existing => existing.DevelopmentSessionId == session.DevelopmentSessionId);
            if (index >= 0) Sessions[index] = session;
            else Sessions.Add(session);
            return Task.CompletedTask;
        }
    }

    private sealed class ScriptedWorkspaceDialogService : IWorkspaceDialogService
    {
        private readonly Queue<string?> paths = new();
        public void Enqueue(string? path) => paths.Enqueue(path);
        public string? SelectWorkspace(string? initialDirectory) => paths.Count == 0 ? null : paths.Dequeue();
    }

    private sealed class MemoryWorkspaceStore(WorkspaceCatalog catalog) : IWorkspaceStore
    {
        public string StoragePath => "memory://workspaces.v1.json";
        public Task<WorkspaceCatalog> LoadAsync(CancellationToken cancellationToken = default) => Task.FromResult(catalog);
        public Task SaveAsync(WorkspaceCatalog value, CancellationToken cancellationToken = default)
        {
            catalog = value;
            return Task.CompletedTask;
        }
    }

    private sealed class StubClipboardService : IClipboardService
    {
        public string? Text { get; private set; }

        public string? FilePath { get; private set; }

        public string? GetText() => Text;

        public Task SetTextAsync(string text, CancellationToken cancellationToken = default)
        {
            Text = text;
            FilePath = null;
            return Task.CompletedTask;
        }

        public Task SetFileAsync(string filePath, CancellationToken cancellationToken = default)
        {
            Text = null;
            FilePath = filePath;
            return Task.CompletedTask;
        }

        public Task SetFileWithTextAsync(
            string filePath,
            string text,
            CancellationToken cancellationToken = default)
        {
            Text = text;
            FilePath = filePath;
            return Task.CompletedTask;
        }
    }

    private sealed class StubClipboardMonitorService : IClipboardMonitorService
    {
        public event EventHandler<ClipboardTextChangedEventArgs>? TextChanged
        {
            add { }
            remove { }
        }
        public bool IsRunning { get; private set; }
        public void Start() => IsRunning = true;
        public void Stop() => IsRunning = false;
        public void Dispose() => Stop();
    }

    private sealed class StubGitStatusService : IGitStatusService
    {
        public Task<string> GetStatusAsync(string workingDirectory, CancellationToken cancellationToken = default) => Task.FromResult(string.Empty);
        public Task<GitContextSummary?> GetContextSummaryAsync(string workingDirectory, CancellationToken cancellationToken = default) =>
            Task.FromResult<GitContextSummary?>(new GitContextSummary("test", "abc123", false, string.Empty));
        public Task<GitChangeContextResult> BuildChangeContextAsync(string workingDirectory, CancellationToken cancellationToken = default) =>
            Task.FromResult(new GitChangeContextResult(false, true, string.Empty, string.Empty));
    }

    private sealed class StubAppDialogService : IAppDialogService
    {
        public void ShowAbout() { }
        public void ShowError(string title, string message) { }
        public void ShowInfo(string title, string message) { }
        public bool ConfirmApply(string title, string message) => false;
    }

    private sealed class StubAudioService : IAudioService
    {
        public bool IsBackgroundAudioMuted => false;
        public bool HasBackgroundAudio => false;
        public bool HasClickAudio => false;
        public IReadOnlyList<string> AvailableAudioFiles => Array.Empty<string>();
        public IReadOnlyList<string> GetDiagnostics() => Array.Empty<string>();
        public void StartBackgroundAudio() { }
        public void StopBackgroundAudio() { }
        public void ToggleBackgroundAudio() { }
        public void PlayMonkeyClick() { }
        public void Dispose() { }
    }

    private sealed class StubExecScriptPromptService : IExecScriptPromptService
    {
        public void Show(ScriptLaunchRequest request, Action<ScriptLaunchRequest> launch) { }
        public void Dismiss() { }
        public void Dispose() { }
    }

    private sealed class StubExecScriptLauncher : IExecScriptLauncher
    {
        public Task<ExecScriptProcessResult> LaunchAsync(ScriptLaunchRequest request, CancellationToken cancellationToken = default) =>
            Task.FromResult(new ExecScriptProcessResult(true, 0, null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow));
    }

    private sealed class StubDebugExecutableLocator : IDebugExecutableLocator
    {
        public string? FindUnique(string workspacePath) => null;
    }

    private sealed class StubExecScriptResultDialogService : IExecScriptResultDialogService
    {
        public void ShowSuccess(string? debugExecutablePath, Action<string> startApplication) { }
        public void ShowFailure(ExecScriptFailureReport report, Func<string, Task> copyToClipboard) { }
    }

    private sealed class StubApplicationLauncher : IApplicationLauncher
    {
        public void Launch(string executablePath) { }
    }
}
