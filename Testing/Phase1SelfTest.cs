using System.Runtime.InteropServices;
using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;
using ChatABC.Models;
using ChatABC.Services;
using ChatABC.ViewModels;
using ChatABC.Views;

namespace ChatABC.Testing;

public static class Phase1SelfTest
{
    public static async Task<int> RunAsync()
    {
        var logPath = Path.Combine(AppContext.BaseDirectory, "ChatABC.SelfTest.log");
        var messages = new List<string>();
        var temporaryRoot = Path.Combine(Path.GetTempPath(), "ChatABC-SelfTest-" + Guid.NewGuid().ToString("N"));

        try
        {
            await CreateFixtureAsync(temporaryRoot);
            await TestApeViewBindingsOnStaAsync(temporaryRoot, messages);
            await TestWorkspacePersistenceAndGuardAsync(temporaryRoot, messages);
            await TestSolutionSyncBaselineAsync(temporaryRoot, messages);
            await TestAssistantGuidanceAsync(temporaryRoot, messages);
            TestCapabilityManifest(messages);
            TestWorkspaceInstanceGuard(messages);
            await TestChatTrainingFileAsync(temporaryRoot, messages);
            TestChatProtocolParser(messages);
            await TestSafeUpdatePackageAsync(temporaryRoot, messages);
            await TestSafeUpdatePackageWithoutGitAsync(temporaryRoot, messages);
            await TestSafeUpdatePackagePostApplyWorkspaceLaunchAsync(temporaryRoot, messages);
            await TestUpdatePackageDownloadWatcherAsync(temporaryRoot, messages);
            await TestAutomaticChangePackageDownloadAsync(temporaryRoot, messages);
            await TestOneClickSafeUpdateAsync(temporaryRoot, messages);
            await TestCppNoGitWorkspaceAsync(temporaryRoot, messages);
            TestContextOutputDecision(messages);
            TestTestResultParsing(messages);
            TestHieraxPackageContracts(messages);
            await TestDevelopmentSessionStoreAsync(temporaryRoot, messages);
            TestWorkPackageContextFormatter(messages);
            TestParser(messages);
            TestClipboardRequestDetector(messages);
            TestClipboardOwnOutputGuard(messages);
            TestClipboardMonitorRetries(messages);
            TestClipboardBongoStartup(temporaryRoot, messages);
            await TestUnifiedBananaWorkflowAsync(temporaryRoot, messages);
            await TestProtocolOutputClipboardAsync(temporaryRoot, messages);
            await TestMultiInstanceRoutingAsync(temporaryRoot, messages);
            await TestClipboardProcessingRaceAsync(temporaryRoot, messages);
            await TestWorkPackageImportAsync(temporaryRoot, messages);
            await TestExecScriptParserAsync(temporaryRoot, messages);
            TestExecScriptConfirmation(messages);
            await TestExecScriptPopupLifetimeAsync(messages);
            TestOperationProgressWindow(messages);
            await TestNestedOperationProgressAsync(messages);
            TestExecScriptResultDialogOwnerPolicy(messages);
            await TestExecScriptExecutionAsync(temporaryRoot, messages);
            await TestExecScriptFailureReportAsync(messages);
            await TestDebugExecutableLocatorAsync(temporaryRoot, messages);
            await TestVerificationProcessTimeoutAsync(messages);
            await TestChangePackageVerificationSemanticsAsync(temporaryRoot, messages);
            TestExecScriptSuccessSession(messages);
            TestTrayIconLifecycle(messages);

            var index = await new FileIndexService().BuildAsync(temporaryRoot);
            TestCodeNavigation(index, messages);
            TestIndex(index, messages);
            await TestSensitiveContextExportAsync(temporaryRoot, messages);
            TestResolver(temporaryRoot, index, messages);
            TestAmbiguousCandidateSelection(index, messages);
            TestWorkspaceTree(index, messages);
            await TestContextDocumentAsync(temporaryRoot, index, messages);
            await TestContextZipPackageAsync(temporaryRoot, messages);
            await TestFullSolutionSnapshotZipAsync(temporaryRoot, messages);
            TestSolutionOverview(temporaryRoot, index, messages);
            await TestUnreadableContextFileAsync(temporaryRoot, index, messages);
            await TestGitStatusServiceAsync(temporaryRoot, messages);
            TestGitChangeContextFormatter(messages);
            await TestGitChangesWorkspaceTargetConsistencyAsync(temporaryRoot, messages);

            messages.Add("ERGEBNIS: Phase-1-Selbsttest erfolgreich.");
            await File.WriteAllLinesAsync(logPath, messages);
            return 0;
        }
        catch (Exception exception)
        {
            var failure = "FAIL: " + exception;
            messages.Add(failure);
            await File.WriteAllLinesAsync(logPath, messages);

            // FULL-Verify startet den Selftest als separaten Prozess und wertet dessen
            // stdout/stderr aus. Den konkreten Fehler deshalb zusätzlich dort ausgeben,
            // damit ein fehlgeschlagener Selftest nicht nur als "Exitcode 1" erscheint.
            Console.Error.WriteLine($"Chat ABC Selftest fehlgeschlagen. Log: {logPath}");
            Console.Error.WriteLine(exception.ToString());
            return 1;
        }
        finally
        {
            try { if (Directory.Exists(temporaryRoot)) Directory.Delete(temporaryRoot, recursive: true); }
            catch { }
        }
    }

    private static async Task CreateFixtureAsync(string root)
    {
        var directories = new[]
        {
            "src/Controls", "My Folder", "Feature #1", "Server", "Client", "Views", "ViewModels",
            "Services", "Models", "Themes", "Extensions", "Testing", "docs", "bin", "obj", ".git", ".vs",
            ".vs2ai/exports", ".chatabc-backup", ".chatabc-backup-guidance-20260805-090355"
        };
        foreach (var directory in directories) Directory.CreateDirectory(Path.Combine(root, directory));

        await WriteAsync(root, "ChatABC.slnx", "<Solution />");
        await WriteAsync(root, "ChatABC.csproj", "<Project />");
        await WriteAsync(root, "App.xaml", "<Application />");
        await WriteAsync(root, "README.md", "# Demo");
        await WriteAsync(root, "src/Controls/XDataGrid.cs", "namespace Demo; ``` public sealed class XDataGrid { }");
        await WriteAsync(root, "My Folder/Feature File.cs", "// spaces");
        await WriteAsync(root, "Feature #1/HashFile.cs", "// hash");
        await WriteAsync(root, "Server/Program.cs", "// server");
        await WriteAsync(root, "Client/Program.cs", "// client");
        await WriteAsync(root, "Views/MainView.xaml", "<Grid />");
        await WriteAsync(root, "ViewModels/MainViewModel.cs", "// vm");
        await WriteAsync(
            root,
            "Models/Demo.cs",
            "namespace Demo;\npublic sealed class DemoType\n{\n    public void RunDemo() { }\n}");
        await WriteAsync(root, "Themes/Colors.xaml", "<ResourceDictionary />");
        await WriteAsync(root, "Extensions/GridEx.cs", "// extension");
        await WriteAsync(root, "Testing/DemoTest.cs", "// test");
        await WriteAsync(root, "docs/Guide.md", "# Guide");
        await WriteAsync(root, ".env", "SECRET=test");
        await WriteAsync(root, "Services/signing.snk", "private key");
        await WriteAsync(root, "id_rsa", "private key");
        await WriteAsync(root, "bin/Hidden.cs", "// excluded");
        await WriteAsync(root, "obj/Hidden.cs", "// excluded");
        await WriteAsync(root, ".git/Hidden.cs", "// excluded");
        await WriteAsync(root, ".vs/Hidden.cs", "// excluded");
        await WriteAsync(root, ".vs2ai/exports/OldExport.md", "# excluded export");
        await WriteAsync(root, ".chatabc-backup/CoconutView.xaml", "<Grid />");
        await WriteAsync(root, ".chatabc-backup-guidance-20260805-090355/App.xaml.cs", "// excluded backup");
        await File.WriteAllBytesAsync(Path.Combine(root, "image.png"), new byte[] { 0, 1, 2, 3 });

        for (var index = 0; index < WorkspaceTreeBuilder.MaximumFilesPerGroup + 5; index++)
        {
            await WriteAsync(root, $"Services/Service{index:000}.cs", $"// service {index}");
        }
    }

    private static async Task TestApeViewBindingsOnStaAsync(string root, ICollection<string> messages)
    {
        Assert(Thread.CurrentThread.GetApartmentState() == ApartmentState.STA,
            "ApeView-XAML-Regressionstest läuft auf einem STA-Thread.");

        var workspaceDialog = new ScriptedWorkspaceDialogService();
        using var viewModel = CreateWorkflowViewModel(
            root,
            Path.Combine(root, "ApeViewDownloads"),
            workspaceDialog,
            new StubClipboardService(),
            new StubClipboardMonitorService(),
            new CountingFileRequestResolver(),
            new StubExecScriptPromptService(),
            new ImmediateExecScriptLauncher(new ExecScriptProcessResult(true, 0, null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow)));

        workspaceDialog.Enqueue(root);
        await viewModel.ChooseWorkspaceCommand.ExecuteAsync(null);

        var bindingErrors = new BindingErrorTraceListener();
        var bindingSource = PresentationTraceSources.DataBindingSource;
        var previousTraceLevel = bindingSource.Switch.Level;
        bindingSource.Switch.Level = SourceLevels.Error;
        bindingSource.Listeners.Add(bindingErrors);

        var window = new Window
        {
            Width = 1000,
            Height = 700,
            Left = -30000,
            Top = -30000,
            ShowInTaskbar = false,
            WindowStartupLocation = WindowStartupLocation.Manual
        };
        Exception? dispatcherException = null;
        DispatcherUnhandledExceptionEventHandler dispatcherExceptionHandler = (_, eventArgs) =>
        {
            dispatcherException = eventArgs.Exception;
            eventArgs.Handled = true;
        };
        Dispatcher.CurrentDispatcher.UnhandledException += dispatcherExceptionHandler;

        try
        {
            window.Content = new ApeView { DataContext = viewModel.Ape };
            window.Show();
            window.UpdateLayout();
            Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ContextIdle);

            var renderedTexts = FindVisualChildren<TextBlock>(window)
                .Select(textBlock => new TextRange(textBlock.ContentStart, textBlock.ContentEnd).Text)
                .ToArray();
            Assert(
                renderedTexts.Any(text => text.Contains(viewModel.WorkspaceName, StringComparison.Ordinal)) &&
                renderedTexts.Any(text => text.Contains(viewModel.WorkspacePath, StringComparison.Ordinal)) &&
                renderedTexts.Any(text => text.Contains(viewModel.WorkspaceStatus, StringComparison.Ordinal)),
                "ApeView zeigt Workspace-Name, Pfad und Status aus den aktuellen Bindungen an.");

            var buttons = FindVisualChildren<System.Windows.Controls.Button>(window).ToArray();
            Assert(
                buttons.Any(button => ReferenceEquals(button.Command, viewModel.ChooseWorkspaceCommand)) &&
                buttons.Any(button => ReferenceEquals(button.Command, viewModel.TrainChatCommand)),
                "ApeView bindet Workspace-Auswahl und Chat-Training an die vorgesehenen Commands.");

            if (dispatcherException is not null)
            {
                throw new InvalidOperationException("ApeView löste eine Dispatcher-Ausnahme aus.", dispatcherException);
            }

            var relevantBindingErrors = bindingErrors.Messages.Where(message =>
                message.Contains(nameof(ApeViewModel.WorkspaceName), StringComparison.Ordinal) ||
                message.Contains(nameof(ApeViewModel.WorkspacePath), StringComparison.Ordinal) ||
                message.Contains(nameof(ApeViewModel.WorkspaceStatus), StringComparison.Ordinal) ||
                message.Contains(nameof(ApeViewModel.ChooseWorkspaceCommand), StringComparison.Ordinal) ||
                message.Contains(nameof(ApeViewModel.TrainChatCommand), StringComparison.Ordinal)).ToArray();
            Assert(relevantBindingErrors.Length == 0,
                "ApeView erzeugt für Workspace-Zusammenfassung und Aktionscommands keine Laufzeit-Bindungsfehler.");

            messages.Add("PASS: ApeView auf STA materialisiert / Workspace-Bindungen / Aktionscommands ohne XAML-/Bindungsfehler");
        }
        finally
        {
            Dispatcher.CurrentDispatcher.UnhandledException -= dispatcherExceptionHandler;
            bindingSource.Listeners.Remove(bindingErrors);
            bindingSource.Switch.Level = previousTraceLevel;
            window.Close();
        }
    }
    private static T? FindVisualChild<T>(DependencyObject root)
        where T : DependencyObject
    {
        return FindVisualChildren<T>(root).FirstOrDefault();
    }

    private static IEnumerable<T> FindVisualChildren<T>(DependencyObject root)
        where T : DependencyObject
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(root); index++)
        {
            var child = VisualTreeHelper.GetChild(root, index);
            if (child is T match)
            {
                yield return match;
            }

            foreach (var descendant in FindVisualChildren<T>(child))
            {
                yield return descendant;
            }
        }
    }

    private sealed class BindingErrorTraceListener : TraceListener
    {
        public List<string> Messages { get; } = new();

        public override void Write(string? message)
        {
            if (!string.IsNullOrWhiteSpace(message))
            {
                Messages.Add(message);
            }
        }

        public override void WriteLine(string? message) => Write(message);
    }

    private static void TestWorkspaceInstanceGuard(ICollection<string> messages)
    {
        var id = "SELFTEST-" + Guid.NewGuid().ToString("N");
        var root = Path.Combine(Path.GetTempPath(), id);
        using var first = WorkspaceInstanceLease.TryAcquire(id, root);
        Assert(first is not null, "Erste Workspace-Sperre erfolgreich.");
        using var second = WorkspaceInstanceLease.TryAcquire(id.ToLowerInvariant(), root);
        Assert(second is null, "Derselbe Workspace ist nicht doppelt aktivierbar.");
        using var other = WorkspaceInstanceLease.TryAcquire(id + "B", root + "B");
        Assert(other is not null, "Ein anderer Workspace kann parallel aktiv sein.");
        first!.Dispose();
        using var successor = WorkspaceInstanceLease.TryAcquire(id, root);
        Assert(successor is not null, "Nach Freigabe kann eine andere Instanz übernehmen.");
        messages.Add("PASS: Multi-Instance Workspace-Lock / Parallelität / Freigabe");
    }

    private static void TestCapabilityManifest(ICollection<string> messages)
    {
        var workspace = new WorkspaceProfile(
            "ABC-DEMO",
            "Demo",
            @"C:\Demo",
            @"C:\Demo\Demo.slnx",
            "demo",
            DateTimeOffset.UtcNow);
        var guidance = new AssistantGuidance(
            AssistantGuidanceService.ProfileId,
            AssistantGuidanceService.ProfileVersion,
            new string('a', 64),
            "# Allgemein",
            "# Projekt",
            "# Allgemein\n\n--- CHAT-ABC-PROJECT-RULES ---\n\n# Projekt",
            @".chatabc\assistant-rules.md");
        var git = new GitContextSummary("feature/demo", "abc123", true, "## feature/demo");

        var basic = ChatCapabilityManifestFormatter.Format(workspace, git, guidance);
        var expert = ChatCapabilityManifestFormatter.Format(workspace, git, guidance, ChatCapabilityLevel.Expert);
        var changePackage = ChatCapabilityManifestFormatter.FormatOperationContract(workspace, git, guidance, "CHANGE_PACKAGE");
        var readCode = ChatCapabilityManifestFormatter.FormatOperationContract(workspace, git, guidance, "READ_CODE");
        var selfUpdateContract = ChatCapabilityManifestFormatter.FormatOperationContract(workspace, git, guidance, "SELF_UPDATE");
        var execScriptContract = ChatCapabilityManifestFormatter.FormatOperationContract(workspace, git, guidance, "EXEC_SCRIPT");
        var gitDiagnosticsContract = ChatCapabilityManifestFormatter.FormatOperationContract(workspace, git, guidance, "GIT_DIAGNOSTICS");
        var gitPublishContract = ChatCapabilityManifestFormatter.FormatOperationContract(workspace, git, guidance, "GIT_PUBLISH");

        var normalizedChangePackage = changePackage.Replace("\r\n", "\n", StringComparison.Ordinal);
        var normalizedReadCode = readCode.Replace("\r\n", "\n", StringComparison.Ordinal);
        var normalizedSelfUpdate = selfUpdateContract.Replace("\r\n", "\n", StringComparison.Ordinal);
        var normalizedExecScript = execScriptContract.Replace("\r\n", "\n", StringComparison.Ordinal);
        var normalizedGitDiagnostics = gitDiagnosticsContract.Replace("\r\n", "\n", StringComparison.Ordinal);
        var normalizedGitPublish = gitPublishContract.Replace("\r\n", "\n", StringComparison.Ordinal);

        Assert(
            basic.Contains("CHAT-ABC-CAPABILITIES: 16", StringComparison.Ordinal) &&
            basic.Contains("DIAGNOSTIC-SNAPSHOT", StringComparison.Ordinal) &&
            changePackage.Contains("ITEMS-TOTAL/ITEMS-INCLUDED", StringComparison.Ordinal) &&
            selfUpdateContract.Contains("CORRELATION-ID", StringComparison.Ordinal) &&
            basic.Contains("## CORE", StringComparison.Ordinal) &&
            basic.Contains("OPERATION-CONTRACT", StringComparison.Ordinal) &&
            basic.Contains("PREPARE-OPERATION", StringComparison.Ordinal) &&
            basic.Contains("CHAT-ABC-REQUEST: FULL", StringComparison.Ordinal) &&
            basic.Contains("CHAT-ABC-RESULT: PROCESSING", StringComparison.Ordinal) &&
            basic.Contains("STATUS: BUSY", StringComparison.Ordinal) &&
            basic.Contains("Debug Build → vollständiger Solution-Testlauf → deklarierter Selftest falls vorhanden → Release Build `NOT APPLICABLE`", StringComparison.Ordinal) &&
            basic.Contains("`PASS`, `FAIL` oder begründetem `NOT APPLICABLE`", StringComparison.Ordinal) &&
            basic.Contains("CHANGE_PACKAGE", StringComparison.Ordinal) &&
            basic.Contains("aktuelle vollständige Dateien", StringComparison.OrdinalIgnoreCase) &&
            basic.Contains("eigenständige Windows-EXE", StringComparison.Ordinal) &&
            basic.Contains("kein ChatGPT-Plugin", StringComparison.Ordinal) &&
            basic.Contains("kein MCP-Tool", StringComparison.Ordinal) &&
            basic.Contains("über Zwischenablage, Downloads und den Benutzer", StringComparison.Ordinal) &&
            basic.Contains("Keinen zusätzlichen Startblock verlangen", StringComparison.Ordinal) &&
            basic.Contains("Nicht nach Plugins, Extensions", StringComparison.Ordinal) &&
            basic.Contains("erste relevante Clipboard-Inhalt", StringComparison.Ordinal) &&
            basic.Contains("PROJECT-OVERVIEW` ist ein vertragsfreier Initialschritt", StringComparison.Ordinal) &&
            basic.Contains("muss `PROJECT-OVERVIEW` der erste Chat-ABC-Request für diesen Workspace sein", StringComparison.Ordinal) &&
            basic.Contains("OPERATION-CONTRACT` und `PREPARE-OPERATION` ersetzen den initialen `PROJECT-OVERVIEW`-Schritt nicht", StringComparison.Ordinal) &&
            basic.Contains("CHAT-ABC-REQUEST: PROJECT-OVERVIEW", StringComparison.Ordinal) &&
            basic.Contains("`READ_CODE` und `CHANGE_PACKAGE` benötigen mindestens `FILES:` oder `DIRECTORIES:`", StringComparison.Ordinal) &&
            basic.Contains("Verbesserungsvorschläge", StringComparison.Ordinal) &&
            basic.Contains("OPERATION: <EXEC_SCRIPT|GIT_DIAGNOSTICS>", StringComparison.Ordinal) &&
            basic.Contains("### Request-Disziplin", StringComparison.Ordinal) &&
            basic.Contains("`GOAL` beschreibt ausschließlich das fachlich gewünschte Ergebnis in einem kurzen Satz", StringComparison.Ordinal) &&
            basic.Contains("Keine detaillierten Implementierungsanweisungen, Architekturvorgaben, internen Zustandsmodelle, Ablaufsequenzen, Testpläne oder Codex-artigen Arbeitsaufträge", StringComparison.Ordinal) &&
            basic.Contains("Sondern: `GOAL: K05 Phase 2 – letzten gültigen Workspace beim Start wiederherstellen.`", StringComparison.Ordinal) &&
            basic.Contains("Training-Headern, Übergaben, älteren Chats, Erinnerungen oder früheren Exporten", StringComparison.Ordinal) &&
            !basic.Contains("schemaVersion: 2", StringComparison.Ordinal) &&
            !basic.Contains("## Verbindliche Entwicklungs-Guidance", StringComparison.Ordinal),
            "Capability-Manifest v15 liefert einen kompakten CORE mit eindeutigem Standalone-EXE-/Clipboard-Kommunikationsvertrag, vorgelagertem PROJECT-OVERVIEW-Bootstrap und nachgelagerten Operation Contracts.");

        Assert(
            expert.Contains("Training-Level: EXPERT", StringComparison.Ordinal) &&
            expert.Contains("SELF_UPDATE", StringComparison.Ordinal) &&
            expert.Contains("EXEC_SCRIPT", StringComparison.Ordinal) &&
            !expert.Contains("# Projekt", StringComparison.Ordinal),
            "EXPERT-Core bleibt kompakt und lädt Projekt-Guidance nicht vorsorglich.");

        Assert(
            normalizedChangePackage.Contains("Operation: CHANGE_PACKAGE", StringComparison.Ordinal) &&
            normalizedChangePackage.Contains("schemaVersion: 2", StringComparison.Ordinal) &&
            normalizedChangePackage.Contains("schemaVersion: 3", StringComparison.Ordinal) &&
            normalizedChangePackage.Contains("ReplaceBlock", StringComparison.Ordinal) &&
            normalizedChangePackage.Contains("oldSha256", StringComparison.Ordinal) &&
            normalizedChangePackage.Contains("BASELINE_WARNING", StringComparison.Ordinal) &&
            normalizedChangePackage.Contains("--no-build --no-restore", StringComparison.Ordinal) &&
            normalizedChangePackage.Contains("POST_CHANGE_RESTORE", StringComparison.Ordinal) &&
            normalizedChangePackage.Contains("TEST_BUILD", StringComparison.Ordinal) &&
            normalizedChangePackage.Contains("BASELINE_CACHE", StringComparison.Ordinal) &&
            normalizedChangePackage.Contains("LF will be replaced by CRLF", StringComparison.Ordinal) &&
            normalizedChangePackage.Contains("Encoding/BOM", StringComparison.Ordinal) &&
            normalizedChangePackage.Contains("temporären LF-normalisierten Vergleichskopien", StringComparison.Ordinal) &&
            normalizedChangePackage.Contains(
                "CHAT-ABC-REQUEST: PATCH-STATUS\nWORKSPACE-ID: ABC-DEMO\nPACKAGE: $HOME\\Downloads\\example.chatabc-change.zip",
                StringComparison.Ordinal) &&
            normalizedChangePackage.Contains(
                "CHAT-ABC-REQUEST: APPLY-CHANGE-PACKAGE\nWORKSPACE-ID: ABC-DEMO\nPACKAGE: $HOME\\Downloads\\example.chatabc-change.zip\nVERIFY: FAST",
                StringComparison.Ordinal) &&
            normalizedChangePackage.Contains("## Verbindliche Entwicklungs-Guidance", StringComparison.Ordinal) &&
            normalizedChangePackage.Contains("# Projekt", StringComparison.Ordinal),
            "CHANGE_PACKAGE lädt Package-, Verification-, EOL-/Encoding-, exakte Fallback-Request-Syntax und Projektregeln vollständig nach.");

        Assert(
            normalizedReadCode.Contains("Operation: READ_CODE", StringComparison.Ordinal) &&
            normalizedReadCode.Contains(
                "Bei neuem, unklarem oder im aktuellen Chat noch nicht frisch verifiziertem Workspace ist `PROJECT-OVERVIEW` zwingend der erste Chat-ABC-Request.",
                StringComparison.Ordinal) &&
            normalizedReadCode.Contains(
                "Dieser Bootstrap-Schritt erfolgt vor `OPERATION-CONTRACT`, `PREPARE-OPERATION`, `SEARCH-INDEX`, `CURRENT-FILES` oder `READ-FILE`.",
                StringComparison.Ordinal) &&
            normalizedReadCode.Contains(
                "CHAT-ABC-REQUEST: PROJECT-OVERVIEW",
                StringComparison.Ordinal) &&
            normalizedReadCode.Contains(
                "CHAT-ABC-REQUEST: SEARCH-INDEX\nWORKSPACE-ID: ABC-DEMO\nQUERY: <Suchbegriff>",
                StringComparison.Ordinal) &&
            normalizedReadCode.Contains(
                "CHAT-ABC-REQUEST: FIND-SYMBOL\nWORKSPACE-ID: ABC-DEMO\nQUERY: <Symbolname>",
                StringComparison.Ordinal) &&
            normalizedReadCode.Contains(
                "CHAT-ABC-REQUEST: FIND-REFERENCES\nWORKSPACE-ID: ABC-DEMO\nQUERY: <Symbolname>",
                StringComparison.Ordinal) &&
            normalizedReadCode.Contains(
                "CHAT-ABC-REQUEST: CURRENT-FILES\nWORKSPACE-ID: ABC-DEMO\n<relativer-pfad-1>\n<relativer-pfad-2>\nOUTPUT: AUTO",
                StringComparison.Ordinal) &&
            normalizedReadCode.Contains(
                "CHAT-ABC-REQUEST: READ-FILE\nWORKSPACE-ID: ABC-DEMO\nPATH: <relativer-pfad>",
                StringComparison.Ordinal) &&
            normalizedReadCode.Contains("# Projekt", StringComparison.Ordinal) &&
            !normalizedReadCode.Contains("QUERY: Architecture", StringComparison.Ordinal) &&
            !normalizedReadCode.Contains("QUERY: RunDemo", StringComparison.Ordinal) &&
            !normalizedReadCode.Contains("Services/ChangePackageService.cs", StringComparison.Ordinal) &&
            !normalizedReadCode.Contains("ViewModels/MainViewModel.cs", StringComparison.Ordinal),
            "READ_CODE dokumentiert die eindeutige PROJECT-OVERVIEW-Bootstrap-Priorität sowie die minimale Parser-Syntax aller empfohlenen Lese-/Suchkommandos mit neutralen Platzhaltern plus Projekt-Guidance.");

        Assert(
            normalizedSelfUpdate.Contains(
                "CHAT-ABC-REQUEST: PREPARE-OPERATION\nWORKSPACE-ID: ABC-DEMO\nOPERATION: SELF_UPDATE\nFILES:\nServices/Example.cs\nOUTPUT: ZIP",
                StringComparison.Ordinal) &&
            normalizedSelfUpdate.Contains(
                "Regulärer Rollout-Weg: Ein fertig heruntergeladenes `CHAT_PATCH_*.chatabc-update.zip` im Downloads-Ordner wird vom laufenden Chat ABC automatisch erkannt",
                StringComparison.Ordinal) &&
            normalizedSelfUpdate.Contains(
                "Dafür keinen zusätzlichen `UPDATE-STATUS`-/`APPLY-UPDATE`-Zwischenschritt verlangen",
                StringComparison.Ordinal) &&
            normalizedSelfUpdate.Contains(
                "### Manueller Diagnose-/Fallback-Weg",
                StringComparison.Ordinal) &&
            normalizedSelfUpdate.Contains(
                "CHAT-ABC-REQUEST: UPDATE-STATUS\nWORKSPACE-ID: ABC-DEMO\nPACKAGE: $HOME\\Downloads\\CHAT_PATCH_Example.chatabc-update.zip",
                StringComparison.Ordinal) &&
            normalizedSelfUpdate.Contains(
                "CHAT-ABC-REQUEST: APPLY-UPDATE\nWORKSPACE-ID: ABC-DEMO\nPACKAGE: $HOME\\Downloads\\CHAT_PATCH_Example.chatabc-update.zip\nVERIFY: FAST",
                StringComparison.Ordinal),
            "SELF_UPDATE dokumentiert automatischen Download-Rollout als Normalfall und Status/Apply nur als manuellen Diagnose-/Fallback-Weg.");

        Assert(
            normalizedExecScript.Contains("# ChatABC-WorkspaceId: ABC-DEMO", StringComparison.Ordinal) &&
            normalizedExecScript.Contains("# ChatABC-WorkspaceRoot: C:\\Demo", StringComparison.Ordinal) &&
            normalizedExecScript.Contains("# ChatABC-Branch: feature/demo", StringComparison.Ordinal) &&
            normalizedExecScript.Contains("CHATABC_RESULT_PATH", StringComparison.Ordinal) &&
            normalizedExecScript.Contains("Manueller Fallback", StringComparison.Ordinal) &&
            normalizedExecScript.Contains(
                "CHAT-ABC-EXEC-SCRIPT:\npowershell.exe -NoProfile -ExecutionPolicy Bypass -File \"$HOME\\Downloads\\CHAT_PATCH_Example.ps1\"",
                StringComparison.Ordinal) &&
            normalizedExecScript.Contains(
                "CHAT-ABC-EXEC-SCRIPT:\nUnblock-File \"$HOME\\Downloads\\CHAT_PATCH_Example.ps1\"\n& \"$HOME\\Downloads\\CHAT_PATCH_Example.ps1\"",
                StringComparison.Ordinal),
            "EXEC_SCRIPT dokumentiert den vollständigen Workspace-Zielvertrag und beide unterstützten Startblock-Muster exakt.");

        Assert(
            normalizedGitDiagnostics.Contains(
                "CHAT-ABC-REQUEST: PREPARE-OPERATION\nWORKSPACE-ID: ABC-DEMO\nOPERATION: GIT_DIAGNOSTICS\nOUTPUT: ZIP",
                StringComparison.Ordinal) &&
            normalizedGitDiagnostics.Contains(
                "keine `FILES:` erforderlich",
                StringComparison.Ordinal) &&
            normalizedGitDiagnostics.Contains(
                "CHAT-ABC-REQUEST: GIT-CHANGES",
                StringComparison.Ordinal),
            "GIT_DIAGNOSTICS dokumentiert PREPARE-OPERATION ohne FILES sowie die exakte GIT-CHANGES-Syntax.");

        Assert(
            normalizedGitPublish.Contains("Operation: GIT_PUBLISH", StringComparison.Ordinal) &&
            normalizedGitPublish.Contains("CHAT-ABC-REQUEST: GIT_PUBLISH", StringComparison.Ordinal) &&
            normalizedGitPublish.Contains("COMMIT-MESSAGE:", StringComparison.Ordinal) &&
            normalizedGitPublish.Contains("REMOTE:", StringComparison.Ordinal) &&
            normalizedGitPublish.Contains("TARGET-BRANCH:", StringComparison.Ordinal) &&
            normalizedGitPublish.Contains("OUTPUT: AUTO", StringComparison.Ordinal) &&
            normalizedGitPublish.Contains("zwei getrennten Dialogbestätigungen", StringComparison.Ordinal) &&
            normalizedGitPublish.Contains("COMMITTED_NOT_PUSHED", StringComparison.Ordinal),
            "GIT_PUBLISH dokumentiert die einzige mutierende Git-Syntax, Vorschau und die getrennten Commit-/Push-Gates.");

        Assert(
            expert.Contains("Vollständiges GIT_PUBLISH-Beispiel", StringComparison.Ordinal) &&
            expert.Contains("CHAT-ABC-REQUEST: GIT_PUBLISH", StringComparison.Ordinal) &&
            expert.Contains("FILES:" + Environment.NewLine + "src/Example.cs", StringComparison.Ordinal) &&
            expert.Contains("COMMIT-MESSAGE:", StringComparison.Ordinal) &&
            expert.Contains("REMOTE: origin", StringComparison.Ordinal) &&
            expert.Contains("TARGET-BRANCH: feature/example", StringComparison.Ordinal) &&
            expert.Contains("OUTPUT: AUTO", StringComparison.Ordinal),
            "Das Expert-Training enthält einen vollständigen kopierbaren GIT_PUBLISH-Request.");

        Assert(
            ChatCapabilityManifestFormatter.PrepareOperationRequiresFiles("READ_CODE") &&
            ChatCapabilityManifestFormatter.PrepareOperationRequiresFiles("CHANGE_PACKAGE") &&
            ChatCapabilityManifestFormatter.PrepareOperationRequiresFiles("SELF_UPDATE") &&
            !ChatCapabilityManifestFormatter.PrepareOperationRequiresFiles("EXEC_SCRIPT") &&
            !ChatCapabilityManifestFormatter.PrepareOperationRequiresFiles("GIT_DIAGNOSTICS"),
            "PREPARE-OPERATION leitet die FILES-Pflicht aus dem tatsächlichen Operation Contract ab.");

        Assert(
            !ChatCapabilityManifestFormatter.TryParseOperation("UNKNOWN", out _) &&
            ChatCapabilityManifestFormatter.TryParseOperation("self-update", out var selfUpdate) &&
            selfUpdate == ChatOperationContract.SelfUpdate &&
            ChatCapabilityManifestFormatter.TryParseOperation("git_publish", out var gitPublish) &&
            gitPublish == ChatOperationContract.GitPublish,
            "Operation Contracts akzeptieren nur bekannte Operationen und normalisieren Bindestrich/Unterstrich.");

        messages.Add("PASS: Capability-Manifest v15 CORE + feste Operation Contracts");
    }

    private static async Task TestChatTrainingFileAsync(string root, ICollection<string> messages)
    {
        var downloads = Path.Combine(root, "Downloads");
        Directory.CreateDirectory(downloads);
        var workspaceDialog = new ScriptedWorkspaceDialogService();
        var clipboard = new StubClipboardService();
        using var viewModel = CreateWorkflowViewModel(
            root, downloads, workspaceDialog, clipboard, new StubClipboardMonitorService(),
            new FileRequestResolver(), new StubExecScriptPromptService(),
            new ImmediateExecScriptLauncher(new ExecScriptProcessResult(true, 0, null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow)));

        workspaceDialog.Enqueue(root);
        await viewModel.ChooseWorkspaceCommand.ExecuteAsync(null);
        await viewModel.TrainChatCommand.ExecuteAsync(null);

        var filePath = clipboard.FilePath;
        Assert(!string.IsNullOrWhiteSpace(filePath) && File.Exists(filePath) &&
               string.Equals(Path.GetExtension(filePath), ".md", StringComparison.OrdinalIgnoreCase) &&
               clipboard.Text is null && viewModel.ActivityText.Contains("Markdown-Datei", StringComparison.Ordinal),
               "Chat-Training legt eine echte Markdown-Datei in die Zwischenablage.");

        var content = await File.ReadAllTextAsync(filePath!);
        Assert(
            content.Contains("CHAT-ABC-CAPABILITIES: 16", StringComparison.Ordinal) &&
            content.Contains("Training-Level: EXPERT", StringComparison.Ordinal) &&
            content.Contains("## CORE", StringComparison.Ordinal) &&
            content.Contains("OPERATION-CONTRACT", StringComparison.Ordinal) &&
            content.Contains("READ_CODE", StringComparison.Ordinal) &&
            content.Contains("CHANGE_PACKAGE", StringComparison.Ordinal) &&
            content.Contains("SELF_UPDATE", StringComparison.Ordinal) &&
            !content.Contains("schemaVersion: 2", StringComparison.Ordinal) &&
            !content.Contains("## Verbindliche Entwicklungs-Guidance", StringComparison.Ordinal),
            "Initiales Chat-Training v15 bleibt kompakt und verweist auf bedarfsgeladene Operation Contracts.");

        messages.Add("PASS: Chat-Training v15 als kompakter EXPERT-Core");
    }

    private static async Task TestAssistantGuidanceAsync(string root, ICollection<string> messages)
    {
        var projectRulesDirectory = Path.Combine(root, ".chatabc");
        var projectRulesPath = Path.Combine(projectRulesDirectory, "assistant-rules.md");
        Directory.CreateDirectory(projectRulesDirectory);
        await File.WriteAllTextAsync(
            projectRulesPath,
            "# Projektregeln\r\n\r\n- Bestehende Lianen verwenden.\r\n",
            new System.Text.UTF8Encoding(false));

        var service = new AssistantGuidanceService();
        var first = await service.LoadAsync(root);

        await File.WriteAllTextAsync(
            projectRulesPath,
            "# Projektregeln\n\n- Bestehende Lianen verwenden.\n",
            new System.Text.UTF8Encoding(false));
        var second = await service.LoadAsync(root);

        Assert(
            first.ProfileId == AssistantGuidanceService.ProfileId &&
            first.ProfileVersion == AssistantGuidanceService.ProfileVersion &&
            first.ProfileHash == second.ProfileHash &&
            first.HasProjectRules &&
            first.CombinedMarkdown.Contains("Kleinste vollständige Lösung", StringComparison.Ordinal) &&
            first.CombinedMarkdown.Contains("State-Freshness", StringComparison.Ordinal) &&
            first.CombinedMarkdown.Contains("Response Discipline", StringComparison.Ordinal) &&
            first.CombinedMarkdown.Contains("Bestehende Lianen verwenden", StringComparison.Ordinal) &&
            !first.CombinedMarkdown.Contains('\r'),
            "Guidance Core kombiniert eingebautes Profil, State-Freshness, Response Discipline und Projektregeln mit normalisiertem deterministischem Hash.");

        File.Delete(projectRulesPath);
        messages.Add("PASS: Guidance Core eingebautes Profil / Projektregeln / LF-CRLF-Hash");
    }
    private static async Task TestSolutionSyncBaselineAsync(string root, ICollection<string> messages)
    {
        var workspace = WorkspaceProfileFactory.Create(root, DateTimeOffset.UtcNow);
        var index = await new FileIndexService().BuildAsync(root);
        var store = new JsonSolutionSyncStore(Path.Combine(root, "sync-store"));
        var service = new SolutionSyncService(store);
        var baseline = await service.CreateBaselineAsync(workspace, index, new GitContextSummary("feature/sync", "abc123", true, string.Empty));
        await File.AppendAllTextAsync(Path.Combine(root, "docs", "Guide.md"), "\nchanged");
        await File.WriteAllTextAsync(Path.Combine(root, "Services", "NewService.cs"), "// new");
        File.Delete(Path.Combine(root, "Extensions", "GridEx.cs"));
        var delta = await service.GetDeltaAsync(workspace, await new FileIndexService().BuildAsync(root));
        Assert(delta is not null && delta.Baseline.SnapshotId == baseline.SnapshotId &&
               delta.AddedOrChangedFiles.Any(file => file.RelativePath == "Services/NewService.cs") &&
               delta.AddedOrChangedFiles.Any(file => file.RelativePath == "docs/Guide.md") &&
               delta.DeletedFiles.Single() == "Extensions/GridEx.cs",
               "Synchronisations-Baseline erkennt neue, geänderte und gelöschte sichere Dateien.");
        await WriteAsync(root, "Extensions/GridEx.cs", "// extension");
        File.Delete(Path.Combine(root, "Services", "NewService.cs"));
        await WriteAsync(root, "docs/Guide.md", "# Guide");
        messages.Add("PASS: Synchronisations-Baseline / Delta neue-geänderte-gelöschte Dateien");
    }
    private static void TestHieraxPackageContracts(ICollection<string> messages)
    {
        const string correlationId = "9ce9c643-8119-469f-92c5-bde387cd35a2";
        var workPackage = new WorkPackageV1(
            WorkPackageV1.SchemaName, correlationId, "42", "184", "chat-abc", "Test", "Umsetzen");
        var resultPackage = new ResultPackageV1(
            ResultPackageV1.SchemaName, correlationId, "42", "184", "ABC-001", "chat-abc", "feature/test", "abc123", 2, "Succeeded", 3, 0, "Testing", "Erledigt");

        var workJson = HieraxPackageJson.Serialize(workPackage);
        var resultJson = HieraxPackageJson.Serialize(resultPackage);
        Assert(
            HieraxPackageJson.DeserializeWorkPackage(workJson) == workPackage &&
            HieraxPackageJson.DeserializeResultPackage(resultJson) == resultPackage &&
            workJson.Contains("hierax.Projects.WorkPackage/v1", StringComparison.OrdinalIgnoreCase) &&
            resultJson.Contains("hierax.Projects.ResultPackage/v1", StringComparison.OrdinalIgnoreCase),
            "Hierax.Projects WorkPackage-v1 und ResultPackage-v1 sind versioniert und rundlaufstabil.");

        try
        {
            HieraxPackageJson.DeserializeWorkPackage(workJson.Replace("WorkPackage/v1", "WorkPackage/v2", StringComparison.Ordinal));
            throw new InvalidOperationException("Selbsttest fehlgeschlagen: unbekanntes Schema wurde akzeptiert.");
        }
        catch (InvalidDataException)
        {
        }

        messages.Add("PASS: Hierax.Projects WorkPackage-v1 / ResultPackage-v1 Schema- und Pflichtfeldprüfung");
    }
    private static void TestTestResultParsing(ICollection<string> messages)
    {
        var counts = WorkspaceCommandRunner.ParseTestCounts("Passed!  - Failed:     2, Passed:     17, Skipped: 1, Total: 20");
        Assert(counts == (17, 2), "Testausgabe liefert echte bestandene und fehlgeschlagene Zähler.");
        messages.Add("PASS: dotnet-test-Auswertung bestandene/fehlgeschlagene Tests");
    }
    private static void TestWorkPackageContextFormatter(ICollection<string> messages)
    {
        var context = WorkPackageContextFormatter.Format(new WorkPackageV1(
            WorkPackageV1.SchemaName, "9ce9c643-8119-469f-92c5-bde387cd35a2", "42", "184", "chat-abc", "Auftrag", "Fachliche Anforderung", new[] { "Keine Live-API." }, "Build grün."), "ABC-001");
        Assert(context.Contains("Development Work Package", StringComparison.Ordinal) && context.Contains("Fachliche Anforderung", StringComparison.Ordinal) &&
               context.Contains("Dieser fachliche Auftrag stammt unverändert", StringComparison.Ordinal),
               "Work Package bleibt sichtbar getrennt vor dem technischen Kontext.");
        messages.Add("PASS: Work-Package-Kontext fachlich/technisch getrennt");
    }
    private static async Task TestDevelopmentSessionStoreAsync(string root, ICollection<string> messages)
    {
        var storePath = Path.Combine(root, "session-store");
        var store = new JsonDevelopmentSessionStore(storePath);
        await store.SaveAsync(new DevelopmentSession(
            DevelopmentSession.CurrentSchemaVersion, "ABC-001", "9ce9c643-8119-469f-92c5-bde387cd35a2", "ABC-Workspace", "chat-abc", "42", "184", "feature/test", "abc123", "Succeeded", "Succeeded", 3, 0, DateTimeOffset.UtcNow));
        var loaded = await store.LoadLatestAsync("ABC-Workspace", "9ce9c643-8119-469f-92c5-bde387cd35a2");
        Assert(File.Exists(Path.Combine(storePath, "ABC001.json")) && loaded?.DevelopmentSessionId == "ABC-001" && loaded.TestsPassed == 3,
            "Development Session wird als kleine versionierte lokale JSON-Datei gespeichert und wiedergefunden.");
        messages.Add("PASS: Development Session lokale JSON-Persistenz und Wiederaufnahme");
    }

    private static void TestChatProtocolParser(ICollection<string> messages)
    {
        var parser = new ChatProtocolRequestParser();
        Assert(parser.TryParse("CHAT-ABC-REQUEST: SEARCH-INDEX\nQUERY: ViewModel\nWORKSPACE-ID: ABC-1", out var request) &&
               request?.Kind == ChatProtocolRequestKind.SearchIndex && request.Query == "ViewModel" && request.WorkspaceId == "ABC-1",
               "Chat-ABC-Protokoll erkennt Typ, Suchbegriff und Workspace-ID.");
        Assert(parser.TryParse(
                   "CHAT-ABC-REQUEST: SEARCH-INDEX\nSuche nach:\n- CoconutView",
                   out var naturalSearchRequest) &&
               naturalSearchRequest?.Kind == ChatProtocolRequestKind.SearchIndex &&
               naturalSearchRequest.Query == "CoconutView",
               "SEARCH-INDEX erkennt zusätzlich die vom Chat verwendete Form 'Suche nach:' mit Listenpunkt.");
        Assert(parser.TryParseFileTruth(
                   "CHAT-ABC-REQUEST: READ-FILE\nPATH: Models/Demo.cs\nOUTPUT: MARKDOWN\nWORKSPACE-ID: ABC-1",
                   out var readFileRequest) &&
               readFileRequest?.Kind == FileTruthProtocolRequestKind.ReadFile &&
               readFileRequest.Path == "Models/Demo.cs" &&
               readFileRequest.WorkspaceId == "ABC-1" &&
               readFileRequest.Output == ChatProtocolOutputMode.Markdown &&
               readFileRequest.IsValid,
               "Chat-ABC-Protokoll erkennt READ-FILE ohne öffentliche Protokoll-API-Erweiterung.");
        Assert(parser.TryParseFileTruth(
                   "CHAT-ABC-REQUEST: WORKTREE-FILES",
                   out var worktreeFilesRequest) &&
               worktreeFilesRequest?.Kind == FileTruthProtocolRequestKind.WorktreeFiles &&
               worktreeFilesRequest.IsValid,
               "Chat-ABC-Protokoll erkennt WORKTREE-FILES.");
        Assert(parser.TryParseFileTruth(
                   "CHAT-ABC-REQUEST: READ-FILE",
                   out var invalidReadFileRequest) &&
               invalidReadFileRequest is not null &&
               !invalidReadFileRequest.IsValid &&
               invalidReadFileRequest.ValidationError?.Contains("PATH", StringComparison.Ordinal) == true,
               "READ-FILE verlangt einen expliziten PATH.");
        Assert(parser.TryParse("CHAT-ABC-REQUEST: CHANGES-SINCE-SYNC", out var syncRequest) &&
               syncRequest?.Kind == ChatProtocolRequestKind.ChangesSinceSync,
               "Chat-ABC-Protokoll erkennt Änderungen seit Sync.");
        Assert(parser.TryParse(
                   "CHAT-ABC-REQUEST: FULL\nWORKSPACE-ID: ABC-1",
                   out var fullVerificationRequest) &&
               fullVerificationRequest?.Kind == ChatProtocolRequestKind.FullVerification &&
               fullVerificationRequest.WorkspaceId == "ABC-1" &&
               fullVerificationRequest.IsValid,
               "Chat-ABC-Protokoll erkennt FULL als read-only Verifikations-Shortcut.");
        Assert(parser.TryParse(
                   "CHAT-ABC-REQUEST: CURRENT-FILES\nWORKSPACE-ID: ABC-1",
                   out var currentFilesWithoutPaths) &&
               currentFilesWithoutPaths is not null &&
               !currentFilesWithoutPaths.IsValid &&
               currentFilesWithoutPaths.ValidationError?.Contains("mindestens einen Dateipfad", StringComparison.Ordinal) == true,
               "CURRENT-FILES ohne Dateipfad wird als ungültiger erkannter Request klassifiziert.");

        Assert(parser.TryParse(
                   "CHAT-ABC-REQUEST: SEARCH-INDEX\nWORKSPACE-ID: ABC-1",
                   out var searchIndexWithoutQuery) &&
               searchIndexWithoutQuery is not null &&
               !searchIndexWithoutQuery.IsValid &&
               searchIndexWithoutQuery.ValidationError?.Contains("QUERY", StringComparison.Ordinal) == true,
               "SEARCH-INDEX ohne QUERY wird als ungültiger erkannter Request klassifiziert.");

        Assert(parser.TryParseChangePackage(
                   "CHAT-ABC-REQUEST: APPLY-CHANGE-PACKAGE\nPACKAGE: change.chatabc-change.zip",
                   out var fastChangePackageRequest) &&
               fastChangePackageRequest?.Kind == ChangePackageProtocolRequestKind.ApplyChangePackage &&
               fastChangePackageRequest.VerifyMode == ChangePackageVerifyMode.Fast &&
               fastChangePackageRequest.IsValid,
               "APPLY-CHANGE-PACKAGE verwendet ohne VERIFY-Angabe den FAST-Modus.");
        Assert(parser.TryParseChangePackage(
                   "CHAT-ABC-REQUEST: APPLY-CHANGE-PACKAGE\nPACKAGE: change.chatabc-change.zip\nVERIFY: FULL",
                   out var fullChangePackageRequest) &&
               fullChangePackageRequest?.VerifyMode == ChangePackageVerifyMode.Full &&
               fullChangePackageRequest.IsValid,
               "APPLY-CHANGE-PACKAGE erkennt VERIFY FULL.");
        Assert(parser.TryParseChangePackage(
                   "CHAT-ABC-REQUEST: APPLY-CHANGE-PACKAGE\nPACKAGE: change.chatabc-change.zip\nVERIFY: TURBO",
                   out var invalidVerifyRequest) &&
               invalidVerifyRequest is not null &&
               !invalidVerifyRequest.IsValid &&
               invalidVerifyRequest.ValidationError?.Contains("FAST oder FULL", StringComparison.Ordinal) == true,
               "APPLY-CHANGE-PACKAGE lehnt unbekannte VERIFY-Modi ab.");
        Assert(parser.TryParseUpdatePackage(
                   "CHAT-ABC-REQUEST: UPDATE-STATUS\nPACKAGE: $HOME\\Downloads\\CHAT_PATCH_Demo.chatabc-update.zip\nWORKSPACE-ID: ABC-1",
                   out var updateStatusRequest) &&
               updateStatusRequest?.Kind == UpdatePackageProtocolRequestKind.UpdateStatus &&
               updateStatusRequest.IsValid,
               "UPDATE-STATUS erkennt den offiziellen Safe-ZIP-Statusweg.");
        Assert(parser.TryParseUpdatePackage(
                   "CHAT-ABC-REQUEST: APPLY-UPDATE\nPACKAGE: CHAT_PATCH_Demo.chatabc-update.zip\nVERIFY: FULL",
                   out var applyUpdateRequest) &&
               applyUpdateRequest?.Kind == UpdatePackageProtocolRequestKind.ApplyUpdate &&
               applyUpdateRequest.VerifyMode == ChangePackageVerifyMode.Full &&
               applyUpdateRequest.IsValid,
               "APPLY-UPDATE erkennt FULL-Verifikation.");
        Assert(parser.TryParse(
                   "CHAT-ABC-REQUEST: SYMBOL-INDEX\nQUERY: MainView",
                   out var symbolIndexRequest) &&
               symbolIndexRequest?.Kind == ChatProtocolRequestKind.SymbolIndex &&
               symbolIndexRequest.Query == "MainView",
               "Chat-ABC-Protokoll erkennt SYMBOL-INDEX.");
        Assert(parser.TryParse(
                   "CHAT-ABC-REQUEST: FIND-SYMBOL\nQUERY: RunDemo",
                   out var findSymbolRequest) &&
               findSymbolRequest?.Kind == ChatProtocolRequestKind.FindSymbol &&
               findSymbolRequest.Query == "RunDemo" &&
               findSymbolRequest.IsValid,
               "Chat-ABC-Protokoll erkennt FIND-SYMBOL.");
        Assert(parser.TryParse(
                   "CHAT-ABC-REQUEST: FIND-REFERENCES\nQUERY: RunDemo",
                   out var findReferencesRequest) &&
               findReferencesRequest?.Kind == ChatProtocolRequestKind.FindReferences &&
               findReferencesRequest.Query == "RunDemo" &&
               findReferencesRequest.IsValid,
               "Chat-ABC-Protokoll erkennt FIND-REFERENCES.");
        Assert(parser.TryParse(
                   "CHAT-ABC-REQUEST: FIND-SYMBOL",
                   out var invalidFindSymbolRequest) &&
               invalidFindSymbolRequest is not null &&
               !invalidFindSymbolRequest.IsValid &&
               invalidFindSymbolRequest.ValidationError?.Contains("QUERY", StringComparison.Ordinal) == true,
               "FIND-SYMBOL verlangt QUERY.");

        Assert(parser.TryParse(
                   "CHAT-ABC-REQUEST: PREPARE-OPERATION\nOPERATION: SELF_UPDATE\nFILES:\nServices/ChatTrainingService.cs\nTesting/Phase1SelfTest.cs\nOUTPUT: ZIP\nWORKSPACE-ID: ABC-1",
                   out var prepareOperationRequest) &&
               prepareOperationRequest?.Kind == ChatProtocolRequestKind.PrepareOperation &&
               prepareOperationRequest.Operation == "SELF_UPDATE" &&
               prepareOperationRequest.Query == $"Services/ChatTrainingService.cs{Environment.NewLine}Testing/Phase1SelfTest.cs" &&
               prepareOperationRequest.Output == ChatProtocolOutputMode.Zip &&
               prepareOperationRequest.IsValid,
               "Chat-ABC-Protokoll erkennt PREPARE-OPERATION mit Operation und Dateiliste.");
        Assert(
            parser.TryParse(
                "CHAT-ABC-REQUEST: PREPARE-OPERATION\nOPERATION: READ_CODE\nDIRECTORIES:\nsrc/Core\ntests/Core.Tests\nOUTPUT: ZIP",
                out var prepareDirectoriesRequest) &&
            prepareDirectoriesRequest is not null &&
            prepareDirectoriesRequest.IsValid &&
            prepareDirectoriesRequest.Query is null &&
            prepareDirectoriesRequest.Directories?.Contains("src/Core", StringComparison.Ordinal) == true,
            "PREPARE-OPERATION erkennt DIRECTORIES für READ_CODE ohne FILES.");
        Assert(parser.TryParse(
                   "CHAT-ABC-REQUEST: PREPARE-OPERATION\nOPERATION: SELF_UPDATE\nFILES:",
                   out var invalidPrepareOperationRequest) &&
               invalidPrepareOperationRequest is not null &&
               !invalidPrepareOperationRequest.IsValid &&
               invalidPrepareOperationRequest.ValidationError?.Contains("Dateipfad", StringComparison.Ordinal) == true,
               "PREPARE-OPERATION verlangt für SELF_UPDATE mindestens einen Dateipfad.");
        Assert(parser.TryParse(
                   "CHAT-ABC-REQUEST: PREPARE-OPERATION\nOPERATION: READ_CODE\nOUTPUT: ZIP",
                   out var invalidPrepareReadCodeRequest) &&
               invalidPrepareReadCodeRequest is not null &&
               !invalidPrepareReadCodeRequest.IsValid &&
               invalidPrepareReadCodeRequest.ValidationError?.Contains("FILES: oder DIRECTORIES:", StringComparison.Ordinal) == true,
               "PREPARE-OPERATION verlangt für READ_CODE FILES oder DIRECTORIES.");
        Assert(parser.TryParse(
                   "CHAT-ABC-REQUEST: PREPARE-OPERATION\nOPERATION: CHANGE_PACKAGE\nOUTPUT: ZIP",
                   out var invalidPrepareChangePackageRequest) &&
               invalidPrepareChangePackageRequest is not null &&
               !invalidPrepareChangePackageRequest.IsValid &&
               invalidPrepareChangePackageRequest.ValidationError?.Contains("FILES: oder DIRECTORIES:", StringComparison.Ordinal) == true,
               "PREPARE-OPERATION verlangt für CHANGE_PACKAGE FILES oder DIRECTORIES.");
        Assert(parser.TryParse(
                   "CHAT-ABC-REQUEST: PREPARE-OPERATION\nOPERATION: GIT_DIAGNOSTICS\nOUTPUT: ZIP",
                   out var prepareGitDiagnosticsRequest) &&
               prepareGitDiagnosticsRequest is not null &&
               prepareGitDiagnosticsRequest.IsValid &&
               prepareGitDiagnosticsRequest.Query is null &&
               prepareGitDiagnosticsRequest.Output == ChatProtocolOutputMode.Zip,
               "PREPARE-OPERATION erlaubt GIT_DIAGNOSTICS ohne FILES.");
        Assert(parser.TryParse(
                   "CHAT-ABC-REQUEST: PREPARE-OPERATION\nOPERATION: EXEC_SCRIPT\nOUTPUT: ZIP",
                   out var prepareExecScriptRequest) &&
               prepareExecScriptRequest is not null &&
               prepareExecScriptRequest.IsValid &&
               prepareExecScriptRequest.Query is null &&
               prepareExecScriptRequest.Output == ChatProtocolOutputMode.Zip,
               "PREPARE-OPERATION erlaubt EXEC_SCRIPT gemäß Contract ohne FILES.");
        Assert(parser.TryParse(
                   "CHAT-ABC-REQUEST: PREPARE-OPERATION\nOPERATION: SELF_UPDATE\nFILES:\nTesting/Phase1SelfTest.cs\nOUTPUT: MARKDOWN",
                   out var invalidPrepareOutputRequest) &&
               invalidPrepareOutputRequest is not null &&
               !invalidPrepareOutputRequest.IsValid &&
               invalidPrepareOutputRequest.ValidationError?.Contains("AUTO oder OUTPUT: ZIP", StringComparison.Ordinal) == true,
               "PREPARE-OPERATION lehnt MARKDOWN ab, weil der kombinierte Contract-Datei-Export immer ein ZIP ist.");

        Assert(parser.TryParse(
                   "CHAT-ABC-REQUEST: OPERATION-CONTRACT\nOPERATION: CHANGE_PACKAGE\nWORKSPACE-ID: ABC-1",
                   out var operationContractRequest) &&
               operationContractRequest?.Kind == ChatProtocolRequestKind.OperationContract &&
               operationContractRequest.Query == "CHANGE_PACKAGE" &&
               operationContractRequest.WorkspaceId == "ABC-1" &&
               operationContractRequest.IsValid,
               "Chat-ABC-Protokoll erkennt OPERATION-CONTRACT mit Operationsnamen.");
        Assert(parser.TryParse(
                   "CHAT-ABC-REQUEST: OPERATION-CONTRACT",
                   out var invalidOperationContractRequest) &&
               invalidOperationContractRequest is not null &&
               !invalidOperationContractRequest.IsValid &&
               invalidOperationContractRequest.ValidationError?.Contains("OPERATION", StringComparison.Ordinal) == true,
               "OPERATION-CONTRACT verlangt OPERATION.");
        Assert(parser.TryParse(
                   "CHAT-ABC-REQUEST: GIT_PUBLISH\nWORKSPACE-ID: ABC-1\nFILES:\nDemo.cs\nCOMMIT-MESSAGE: Publish demo\nREMOTE: origin\nTARGET-BRANCH: main",
                   out var gitPublishRequest) &&
               gitPublishRequest?.Kind == ChatProtocolRequestKind.GitPublish &&
               gitPublishRequest.IsValid &&
               gitPublishRequest.Query == "Demo.cs" &&
               gitPublishRequest.CommitMessage == "Publish demo",
               "Chat-ABC-Protokoll erkennt ausschließlich die dokumentierte GIT_PUBLISH-Syntax.");

        Assert(parser.TryParse("CHAT-ABC-REQUEST: ADVANCED-CAPABILITIES\nWORKSPACE-ID: ABC-1", out var advancedCapabilitiesRequest) &&
               advancedCapabilitiesRequest?.Kind == ChatProtocolRequestKind.AdvancedCapabilities &&
               advancedCapabilitiesRequest.WorkspaceId == "ABC-1",
               "Chat-ABC-Protokoll erkennt ADVANCED-CAPABILITIES.");
        Assert(parser.TryParse("CHAT-ABC-REQUEST: EXPERT-CAPABILITIES\nWORKSPACE-ID: ABC-1", out var expertCapabilitiesRequest) &&
               expertCapabilitiesRequest?.Kind == ChatProtocolRequestKind.ExpertCapabilities &&
               expertCapabilitiesRequest.WorkspaceId == "ABC-1",
               "Chat-ABC-Protokoll erkennt EXPERT-CAPABILITIES.");
        Assert(parser.TryParse(
                   "CHAT-ABC-REQUEST: CURRENT-FILES\nMainWindow.xaml\nViewModels/MainViewModel.cs\nOUTPUT: ZIP\nWORKSPACE-ID: ABC-1",
                   out var currentFilesRequest) &&
               currentFilesRequest?.Kind == ChatProtocolRequestKind.CurrentFiles &&
               currentFilesRequest.Query == $"MainWindow.xaml{Environment.NewLine}ViewModels/MainViewModel.cs" &&
               currentFilesRequest.WorkspaceId == "ABC-1" &&
               currentFilesRequest.Output == ChatProtocolOutputMode.Zip &&
               currentFilesRequest.IsValid,
               "Chat-ABC-Protokoll erkennt CURRENT-FILES und OUTPUT ZIP und trennt Metadaten von Dateiverweisen.");
        Assert(parser.TryParse(
                   "CHAT-ABC-REQUEST: CURRENT-FILES\nMainWindow.xaml",
                   out var defaultOutputRequest) &&
               defaultOutputRequest?.Output == ChatProtocolOutputMode.Auto &&
               defaultOutputRequest.IsValid,
               "Fehlendes OUTPUT ergibt AUTO.");
        Assert(parser.TryParse(
                   "CHAT-ABC-REQUEST: CURRENT-FILES\nMainWindow.xaml\nOUTPUT: AUTO",
                   out var automaticOutputRequest) &&
               automaticOutputRequest?.Output == ChatProtocolOutputMode.Auto &&
               automaticOutputRequest.IsValid,
               "OUTPUT AUTO wird erkannt.");
        Assert(parser.TryParse(
                   "CHAT-ABC-REQUEST: CURRENT-FILES\nMainWindow.xaml\nOUTPUT: MARKDOWN",
                   out var markdownOutputRequest) &&
               markdownOutputRequest?.Output == ChatProtocolOutputMode.Markdown &&
               markdownOutputRequest.Query == "MainWindow.xaml" &&
               markdownOutputRequest.IsValid,
               "OUTPUT MARKDOWN wird erkannt und nicht als Dateipfad interpretiert.");
        Assert(parser.TryParse(
                   "CHAT-ABC-REQUEST: CURRENT-FILES\nMainWindow.xaml\nOUTPUT: PDF",
                   out var invalidOutputRequest) &&
               invalidOutputRequest?.Output == ChatProtocolOutputMode.Auto &&
               invalidOutputRequest.ValidationError?.Contains("PDF", StringComparison.Ordinal) == true &&
               !invalidOutputRequest.IsValid &&
               invalidOutputRequest.Query == "MainWindow.xaml",
               "Ungültiges OUTPUT wird klar markiert und nicht als Dateipfad interpretiert.");
        var searchWorkspace = new WorkspaceProfile(
            "ABC-SEARCH",
            "Search Workspace",
            @"C:\SearchWorkspace",
            @"C:\SearchWorkspace\ChatABC.slnx",
            "search-workspace",
            DateTimeOffset.UtcNow);
        var searchGit = new GitContextSummary(
            "feature/test-foundation",
            "1aa9cc765d9e440e04a4de34ac1bb4cdf7d5d6da",
            true,
            "## feature/test-foundation");
        var searchMarkdown = MainViewModel.CreateSearchIndexMarkdown(
            searchWorkspace,
            searchGit,
            Array.Empty<WorkspaceFile>(),
            "src");
        Assert(
            searchMarkdown.Contains("feature/test-foundation", StringComparison.Ordinal) &&
            searchMarkdown.Contains("1aa9cc765d9e440e04a4de34ac1bb4cdf7d5d6da", StringComparison.Ordinal) &&
            searchMarkdown.Contains("Working Tree: sauber", StringComparison.Ordinal) &&
            !searchMarkdown.Contains("(kein Git-Repository)", StringComparison.Ordinal),
            "SEARCH-INDEX verwendet verbindliche Git-Metadaten des aktiven Workspace.");

        messages.Add("PASS: Chat-ABC-Protokoll Current Files / Overview / Suchindex mit Git-Metadaten / Git-Request");
    }

    private static async Task TestSafeUpdatePackageAsync(
        string root,
        ICollection<string> messages)
    {
        static async Task RunGitAsync(string arguments, string directory)
        {
            using var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "git",
                    Arguments = arguments,
                    WorkingDirectory = directory,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                }
            };
            process.Start();
            var output = process.StandardOutput.ReadToEndAsync();
            var error = process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync();
            if (process.ExitCode != 0)
            {
                throw new InvalidOperationException($"Safe-ZIP-Selftest Git '{arguments}' fehlgeschlagen: {(await error).Trim()} {(await output).Trim()}");
            }
        }

        static async Task WritePackageAsync(
            string packagePath,
            WorkspaceProfile workspace,
            string expectedBranch,
            string expectedHash,
            string newContent,
            bool extraFile = false)
        {
            var newBytes = System.Text.Encoding.UTF8.GetBytes(newContent);
            using var archive = ZipFile.Open(packagePath, ZipArchiveMode.Create);
            var manifest = archive.CreateEntry("manifest.json");
            await using (var manifestStream = manifest.Open())
            {
                await JsonSerializer.SerializeAsync(manifestStream, new
                {
                    format = "chatabc-update/v1",
                    workspaceId = workspace.WorkspaceId,
                    repository = workspace.RootPath,
                    expectedBranch,
                    packageId = "safe-update-selftest",
                    description = "Safe-ZIP Selftest",
                    files = new[]
                    {
                        new
                        {
                            path = "demo.txt",
                            expectedSha256 = expectedHash,
                            newSha256 = Convert.ToHexString(SHA256.HashData(newBytes))
                        }
                    }
                });
            }
            var file = archive.CreateEntry("files/demo.txt");
            await using (var stream = file.Open()) await stream.WriteAsync(newBytes);
            if (extraFile)
            {
                var extra = archive.CreateEntry("files/not-in-manifest.txt");
                await using var stream = extra.Open();
                await stream.WriteAsync(System.Text.Encoding.UTF8.GetBytes("extra"));
            }
        }

        var repository = Path.Combine(root, "SafeUpdateRepo");
        Directory.CreateDirectory(repository);
        await RunGitAsync("init", repository);
        await RunGitAsync("config user.email selftest@example.invalid", repository);
        await RunGitAsync("config user.name ChatABC-SelfTest", repository);
        await File.WriteAllTextAsync(Path.Combine(repository, "demo.txt"), "alt\n");
        await File.WriteAllTextAsync(Path.Combine(repository, "foreign.txt"), "fremd\n");
        await RunGitAsync("add demo.txt foreign.txt", repository);
        await RunGitAsync("commit -m baseline", repository);
        await RunGitAsync("checkout -b feature/safe-update", repository);
        await File.WriteAllTextAsync(Path.Combine(repository, "foreign.txt"), "fremd lokal\n");

        var workspace = WorkspaceProfileFactory.Create(repository, DateTimeOffset.UtcNow);
        var parser = new ChatProtocolRequestParser();
        var service = new UpdatePackageService(new GitStatusService());
        var oldBytes = await File.ReadAllBytesAsync(Path.Combine(repository, "demo.txt"));
        var oldHash = Convert.ToHexString(SHA256.HashData(oldBytes));
        var packagePath = Path.Combine(root, "CHAT_PATCH_SafeUpdate.chatabc-update.zip");
        await WritePackageAsync(packagePath, workspace, "feature/safe-update", oldHash, "neu\n");

        Assert(parser.TryParseUpdatePackage(
                   $"CHAT-ABC-REQUEST: UPDATE-STATUS\nPACKAGE: {packagePath}\nWORKSPACE-ID: {workspace.WorkspaceId}",
                   out var statusRequest) && statusRequest is not null,
            "Safe-ZIP-Statusrequest wird geparst.");
        var applicable = await service.GetStatusAsync(workspace, statusRequest!);
        Assert(applicable.Status == UpdatePackageStatus.Applicable &&
               applicable.Markdown.StartsWith("CHAT-ABC-RESULT: UPDATE-STATUS", StringComparison.Ordinal) &&
               applicable.Markdown.Contains("FOREIGN-WORKTREE-FILES: 1", StringComparison.Ordinal),
            "Safe-ZIP meldet APPLICABLE im UPDATE-STATUS-Format und zählt fremde Working-Tree-Dateien ohne Mutation.");

        Assert(parser.TryParseUpdatePackage(
                   $"CHAT-ABC-REQUEST: APPLY-UPDATE\nPACKAGE: {packagePath}\nWORKSPACE-ID: {workspace.WorkspaceId}\nVERIFY: FAST",
                   out var applyRequest) && applyRequest is not null,
            "Safe-ZIP-Applyrequest wird geparst.");
        var applied = await service.ApplyAsync(workspace, applyRequest!);
        Assert(applied.Status == UpdatePackageStatus.Success &&
               (await File.ReadAllTextAsync(Path.Combine(repository, "demo.txt"))).Trim() == "neu" &&
               (await File.ReadAllTextAsync(Path.Combine(repository, "foreign.txt"))).Trim() == "fremd lokal",
            "Safe-ZIP schreibt nur das Manifest-Ziel und lässt fremde Working-Tree-Dateien unangetastet.");

        var alreadyApplied = await service.GetStatusAsync(workspace, statusRequest!);
        Assert(alreadyApplied.Status == UpdatePackageStatus.AlreadyApplied,
            "Safe-ZIP erkennt newSha256 vollständig als ALREADY_APPLIED.");

        var badHashPackage = Path.Combine(root, "CHAT_PATCH_BadHash.chatabc-update.zip");
        await WritePackageAsync(badHashPackage, workspace, "feature/safe-update", oldHash, "andere\n");
        Assert(parser.TryParseUpdatePackage($"CHAT-ABC-REQUEST: UPDATE-STATUS\nPACKAGE: {badHashPackage}", out var changedStatus) && changedStatus is not null &&
               (await service.GetStatusAsync(workspace, changedStatus!)).Status == UpdatePackageStatus.Conflict,
            "Abweichender expectedSha256 erzeugt CONFLICT ohne Schreiben.");

        var extraPackage = Path.Combine(root, "CHAT_PATCH_Extra.chatabc-update.zip");
        await WritePackageAsync(extraPackage, workspace, "feature/safe-update", Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(Path.Combine(repository, "demo.txt")))), "nochmal\n", extraFile: true);
        Assert(parser.TryParseUpdatePackage($"CHAT-ABC-REQUEST: UPDATE-STATUS\nPACKAGE: {extraPackage}", out var extraStatus) && extraStatus is not null &&
               (await service.GetStatusAsync(workspace, extraStatus!)).Status == UpdatePackageStatus.Conflict,
            "Zusätzliche ZIP-Datei ohne Manifest-Eintrag wird vor jeder Mutation blockiert.");

        Assert(parser.TryParseUpdatePackage($"CHAT-ABC-REQUEST: UPDATE-STATUS\nPACKAGE: {packagePath}\nWORKSPACE-ID: falsch", out var wrongWorkspace) && wrongWorkspace is not null &&
               (await service.GetStatusAsync(workspace, wrongWorkspace!)).Status == UpdatePackageStatus.WrongWorkspace,
            "Falsche Workspace-ID wird vor dem ZIP-Lesen blockiert.");

        var protectedManifestPackage = Path.Combine(root, "CHAT_PATCH_ProtectedManifestBranch.chatabc-update.zip");
        await WritePackageAsync(protectedManifestPackage, workspace, "main", Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(Path.Combine(repository, "demo.txt")))), "protected manifest\n");
        Assert(parser.TryParseUpdatePackage($"CHAT-ABC-REQUEST: UPDATE-STATUS\nPACKAGE: {protectedManifestPackage}", out var protectedManifestStatus) && protectedManifestStatus is not null,
            "Safe-ZIP mit geschütztem Manifest-Branch wird geparst.");
        var protectedManifestResult = await service.GetStatusAsync(workspace, protectedManifestStatus!);
        Assert(protectedManifestResult.Status == UpdatePackageStatus.WrongBranch &&
               protectedManifestResult.Markdown.Contains("Manifest-Branch 'main' ist als geschützter Branch", StringComparison.Ordinal) &&
               !protectedManifestResult.Markdown.Contains("passt nicht zum aktiven Branch", StringComparison.Ordinal),
            "Geschützter Manifest-Branch wird fachlich korrekt und nicht als Branch-Mismatch gemeldet.");

        var activeProtectedService = new UpdatePackageService(
            new StubGitStatusService(new GitContextSummary("main", "abc", false, "## main")));
        var activeProtectedResult = await activeProtectedService.GetStatusAsync(workspace, statusRequest!);
        Assert(activeProtectedResult.Status == UpdatePackageStatus.WrongBranch &&
               activeProtectedResult.Markdown.Contains("Aktiver Branch 'main' ist als geschützter Branch", StringComparison.Ordinal),
            "Geschützter aktiver Branch wird fachlich korrekt als geschützter Branch gemeldet.");

        var mismatchService = new UpdatePackageService(
            new StubGitStatusService(new GitContextSummary("feature/other", "abc", false, "## feature/other")));
        var mismatchResult = await mismatchService.GetStatusAsync(workspace, statusRequest!);
        Assert(mismatchResult.Status == UpdatePackageStatus.WrongBranch &&
               mismatchResult.Markdown.Contains("Manifest-Branch 'feature/safe-update' passt nicht zum aktiven Branch 'feature/other'", StringComparison.Ordinal),
            "Echter Arbeitsbranch-Mismatch behält die konkrete Mismatch-Meldung.");

        var safeDownloads = Path.Combine(root, "SafeUpdateDownloads");
        Directory.CreateDirectory(safeDownloads);
        var lifecycleService = new UpdatePackageService(new GitStatusService(), safeDownloads);
        var currentHash = Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(Path.Combine(repository, "demo.txt"))));
        var successPackage = Path.Combine(safeDownloads, "CHAT_PATCH_Lifecycle.chatabc-update.zip");
        await WritePackageAsync(successPackage, workspace, "feature/safe-update", currentHash, "fertig\n");
        Assert(parser.TryParseUpdatePackage($"CHAT-ABC-REQUEST: APPLY-UPDATE\nPACKAGE: {successPackage}\nVERIFY: FAST", out var successRequest) && successRequest is not null &&
               (await lifecycleService.ApplyAsync(workspace, successRequest!)).Status == UpdatePackageStatus.Success &&
               !File.Exists(successPackage),
            "SUCCESS löscht ausschließlich das erfolgreich verifizierte Safe-ZIP aus Downloads.");

        var alreadyPackage = Path.Combine(safeDownloads, "CHAT_PATCH_Already.chatabc-update.zip");
        await WritePackageAsync(alreadyPackage, workspace, "feature/safe-update", currentHash, "fertig\n");

        var alreadyPackageBytes = await File.ReadAllBytesAsync(alreadyPackage);
        var alreadyTargetBytes = await File.ReadAllBytesAsync(Path.Combine(repository, "demo.txt"));

        Assert(parser.TryParseUpdatePackage($"CHAT-ABC-REQUEST: UPDATE-STATUS\nPACKAGE: {alreadyPackage}", out var lifecycleStatus) && lifecycleStatus is not null &&
               (await lifecycleService.GetStatusAsync(workspace, lifecycleStatus!)).Status == UpdatePackageStatus.AlreadyApplied &&
               File.Exists(alreadyPackage) &&
               System.Linq.Enumerable.SequenceEqual(alreadyPackageBytes, await File.ReadAllBytesAsync(alreadyPackage)) &&
               System.Linq.Enumerable.SequenceEqual(alreadyTargetBytes, await File.ReadAllBytesAsync(Path.Combine(repository, "demo.txt"))),
            "UPDATE-STATUS / ALREADY_APPLIED lässt Paket und Zieldatei bytegenau unverändert.");

        Assert(parser.TryParseUpdatePackage($"CHAT-ABC-REQUEST: APPLY-UPDATE\nPACKAGE: {alreadyPackage}\nVERIFY: FAST", out var alreadyApplyRequest) && alreadyApplyRequest is not null &&
               (await lifecycleService.ApplyAsync(workspace, alreadyApplyRequest!)).Status == UpdatePackageStatus.AlreadyApplied &&
               !File.Exists(alreadyPackage) &&
               System.Linq.Enumerable.SequenceEqual(alreadyTargetBytes, await File.ReadAllBytesAsync(Path.Combine(repository, "demo.txt"))),
            "Erst APPLY-UPDATE darf ein bereits angewendetes Safe-ZIP entfernen; das Ziel bleibt unverändert.");

        messages.Add("PASS: Safe-ZIP UPDATE-STATUS / APPLY-UPDATE / Hash-Preflight / Idempotenz / Branch-Diagnostik / fremde Änderungen / Download-Lebenszyklus");
    }

    private static async Task TestSafeUpdatePackageWithoutGitAsync(
        string root,
        ICollection<string> messages)
    {
        var workspaceRoot = Path.Combine(root, "SafeUpdateNoGit");
        Directory.CreateDirectory(workspaceRoot);
        var targetPath = Path.Combine(workspaceRoot, "Plain.txt");
        await File.WriteAllTextAsync(targetPath, "before\n");
        var workspace = new WorkspaceProfile(
            "ABC-SAFE-NOGIT",
            "Safe Update No Git",
            workspaceRoot,
            targetPath,
            "safe-update-no-git",
            DateTimeOffset.UtcNow);
        var oldBytes = await File.ReadAllBytesAsync(targetPath);
        var newBytes = System.Text.Encoding.UTF8.GetBytes("after\n");
        var packagePath = Path.Combine(root, "NoGit.chatabc-update.zip");
        using (var archive = ZipFile.Open(packagePath, ZipArchiveMode.Create))
        {
            var manifest = archive.CreateEntry("manifest.json");
            await using (var manifestStream = manifest.Open())
            {
                await JsonSerializer.SerializeAsync(manifestStream, new
                {
                    format = "chatabc-update/v1",
                    workspaceId = workspace.WorkspaceId,
                    repository = workspace.RootPath,
                    expectedBranch = "main",
                    files = new[]
                    {
                        new
                        {
                            path = "Plain.txt",
                            expectedSha256 = Convert.ToHexString(SHA256.HashData(oldBytes)),
                            newSha256 = Convert.ToHexString(SHA256.HashData(newBytes))
                        }
                    }
                });
            }
            var file = archive.CreateEntry("files/Plain.txt");
            await using var fileStream = file.Open();
            await fileStream.WriteAsync(newBytes);
        }

        var parser = new ChatProtocolRequestParser();
        var service = new UpdatePackageService(new NullGitStatusService());
        Assert(parser.TryParseUpdatePackage(
                   $"CHAT-ABC-REQUEST: UPDATE-STATUS\nPACKAGE: {packagePath}\nWORKSPACE-ID: {workspace.WorkspaceId}",
                   out var statusRequest) && statusRequest is not null,
            "Non-Git-Safe-ZIP-Statusrequest wird geparst.");
        var status = await service.GetStatusAsync(workspace, statusRequest!);
        Assert(status.Status == UpdatePackageStatus.Applicable &&
               status.Markdown.Contains("BRANCH: (kein Git-Repository)", StringComparison.Ordinal) &&
               status.Markdown.Contains("FOREIGN-WORKTREE-FILES: (nicht verfügbar)", StringComparison.Ordinal),
            "Safe-ZIP bleibt ohne Git APPLICABLE und meldet Git-Daten ehrlich als nicht verfügbar.");

        Assert(parser.TryParseUpdatePackage(
                   $"CHAT-ABC-REQUEST: APPLY-UPDATE\nPACKAGE: {packagePath}\nVERIFY: FAST",
                   out var applyRequest) && applyRequest is not null,
            "Non-Git-Safe-ZIP-Applyrequest wird geparst.");
        var applied = await service.ApplyAsync(workspace, applyRequest!);
        Assert(applied.Status == UpdatePackageStatus.Success &&
               (await File.ReadAllTextAsync(targetPath)).Trim() == "after" &&
               applied.Markdown.Contains("git diff --check: ÜBERSPRUNGEN", StringComparison.Ordinal),
            "Safe-ZIP wendet im Non-Git-Workspace nur die geprüfte Datei an und überspringt ausschließlich Git-Verifikation.");

        messages.Add("PASS: Safe-ZIP ohne Git / Workspace- und Hash-Guards / FAST ohne git diff --check");
    }

    private static async Task TestSafeUpdatePackagePostApplyWorkspaceLaunchAsync(
        string root,
        ICollection<string> messages)
    {
        static async Task WritePackageAsync(
            string packagePath,
            WorkspaceProfile workspace,
            string expectedHash,
            string content,
            object? postApply = null,
            string? expectedBranch = null)
        {
            var bytes = System.Text.Encoding.UTF8.GetBytes(content);
            using var archive = ZipFile.Open(packagePath, ZipArchiveMode.Create);
            var manifest = archive.CreateEntry("manifest.json");
            object manifestData = new
            {
                format = "chatabc-update/v1",
                workspaceId = workspace.WorkspaceId,
                repository = workspace.RootPath,
                expectedBranch,
                files = new[]
                {
                    new
                    {
                        path = "Demo.cs",
                        expectedSha256 = expectedHash,
                        newSha256 = Convert.ToHexString(SHA256.HashData(bytes))
                    }
                }
            };
            if (postApply is not null)
            {
                manifestData = new
                {
                    format = "chatabc-update/v1",
                    workspaceId = workspace.WorkspaceId,
                    repository = workspace.RootPath,
                    expectedBranch,
                    files = new[]
                    {
                        new
                        {
                            path = "Demo.cs",
                            expectedSha256 = expectedHash,
                            newSha256 = Convert.ToHexString(SHA256.HashData(bytes))
                        }
                    },
                    postApply
                };
            }
            await using (var manifestStream = manifest.Open())
            {
                await JsonSerializer.SerializeAsync(manifestStream, manifestData);
            }
            var file = archive.CreateEntry("files/Demo.cs");
            await using var fileStream = file.Open();
            await fileStream.WriteAsync(bytes);
        }

        var workspaceRoot = Path.Combine(root, "SafeUpdatePostApply");
        Directory.CreateDirectory(workspaceRoot);
        var targetPath = Path.Combine(workspaceRoot, "Demo.cs");
        await File.WriteAllTextAsync(targetPath, "// before\n");
        var workspace = WorkspaceProfileFactory.Create(workspaceRoot, DateTimeOffset.UtcNow);
        var knownExecutable = Path.Combine(workspaceRoot, "bin", "Debug", "Demo.exe");
        var launcher = new TrackingApplicationLauncher();
        var locator = new StubDebugExecutableLocator(knownExecutable);
        var parser = new ChatProtocolRequestParser();

        var firstHash = Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(targetPath)));
        var launchPackage = Path.Combine(root, "CHAT_PATCH_PostApply.chatabc-update.zip");
        await WritePackageAsync(launchPackage, workspace, firstHash, "// launched\n", new { launchWorkspaceApp = true });
        Assert(parser.TryParseUpdatePackage($"CHAT-ABC-REQUEST: UPDATE-STATUS\nPACKAGE: {launchPackage}", out var launchStatusRequest) && launchStatusRequest is not null,
            "Post-Apply-Safe-ZIP-Statusrequest wird geparst.");
        var service = new UpdatePackageService(new NullGitStatusService(), debugExecutableLocator: locator, applicationLauncher: launcher);
        var launchStatus = await service.GetStatusAsync(workspace, launchStatusRequest!);
        Assert(launchStatus.Status == UpdatePackageStatus.Applicable && launchStatus.LaunchWorkspaceApp &&
               launchStatus.Markdown.Contains("POST-APPLY-LAUNCH: angefordert · verfügbar", StringComparison.Ordinal),
            "Post-Apply-Launch wird im read-only Preflight eindeutig als verfügbar ausgewiesen.");
        Assert(parser.TryParseUpdatePackage($"CHAT-ABC-REQUEST: APPLY-UPDATE\nPACKAGE: {launchPackage}\nVERIFY: FAST", out var launchApplyRequest) && launchApplyRequest is not null &&
               (await service.ApplyAsync(workspace, launchApplyRequest!)).Status == UpdatePackageStatus.Success && launcher.CallCount == 1,
            "Manuelles APPLY-UPDATE startet ausschließlich nach erfolgreichem Apply und FAST-Verify die bekannte Workspace-App.");
        var alreadyAppliedWithoutDefinition = new UpdatePackageService(new NullGitStatusService(), debugExecutableLocator: new StubDebugExecutableLocator(null));
        Assert((await alreadyAppliedWithoutDefinition.GetStatusAsync(workspace, launchStatusRequest!)).Status == UpdatePackageStatus.AlreadyApplied,
            "Ein bereits angewendetes Launch-Paket bleibt idempotent erfolgreich, wenn die Startdefinition später nicht mehr verfügbar ist.");

        var secondHash = Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(targetPath)));
        var runningPackage = Path.Combine(root, "CHAT_PATCH_PostApplyRunning.chatabc-update.zip");
        await WritePackageAsync(runningPackage, workspace, secondHash, "// running\n", new { launchWorkspaceApp = true });
        var alreadyRunningLauncher = new TrackingApplicationLauncher();
        var runningService = new UpdatePackageService(new NullGitStatusService(), debugExecutableLocator: locator, applicationLauncher: alreadyRunningLauncher, isApplicationRunning: _ => true);
        Assert(parser.TryParseUpdatePackage($"CHAT-ABC-REQUEST: APPLY-UPDATE\nPACKAGE: {runningPackage}\nVERIFY: FAST", out var runningApplyRequest) && runningApplyRequest is not null &&
               (await runningService.ApplyAsync(workspace, runningApplyRequest!)).Status == UpdatePackageStatus.Success && alreadyRunningLauncher.CallCount == 0,
            "Eine bereits laufende bekannte Workspace-App wird weder beendet noch ein zweites Mal gestartet.");

        var thirdHash = Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(targetPath)));
        var applyFailurePackage = Path.Combine(root, "CHAT_PATCH_PostApplyApplyFailure.chatabc-update.zip");
        await WritePackageAsync(applyFailurePackage, workspace, thirdHash, "// must not write\n", new { launchWorkspaceApp = true });
        var applyFailureLauncher = new TrackingApplicationLauncher();
        var applyFailureService = new UpdatePackageService(new NullGitStatusService(), debugExecutableLocator: locator, applicationLauncher: applyFailureLauncher);
        await using (var lockedTarget = new FileStream(targetPath, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            Assert(parser.TryParseUpdatePackage($"CHAT-ABC-REQUEST: APPLY-UPDATE\nPACKAGE: {applyFailurePackage}\nVERIFY: FAST", out var applyFailureRequest) && applyFailureRequest is not null &&
                   ((await applyFailureService.ApplyAsync(workspace, applyFailureRequest!)).Status is UpdatePackageStatus.FailedRolledBack or UpdatePackageStatus.FailedRollbackIncomplete) && applyFailureLauncher.CallCount == 0,
                "Ein Schreibfehler während Apply startet keine Workspace-App und nutzt den bestehenden Rollback-Weg.");
        }

        thirdHash = Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(targetPath)));
        var failedLaunchPackage = Path.Combine(root, "CHAT_PATCH_PostApplyFailure.chatabc-update.zip");
        await WritePackageAsync(failedLaunchPackage, workspace, thirdHash, "// launch failure keeps update\n", new { launchWorkspaceApp = true });
        var throwingLauncher = new TrackingApplicationLauncher(throwOnLaunch: true);
        var failedLaunchService = new UpdatePackageService(new NullGitStatusService(), debugExecutableLocator: locator, applicationLauncher: throwingLauncher);
        Assert(parser.TryParseUpdatePackage($"CHAT-ABC-REQUEST: APPLY-UPDATE\nPACKAGE: {failedLaunchPackage}\nVERIFY: FAST", out var failedLaunchRequest) && failedLaunchRequest is not null &&
               (await failedLaunchService.ApplyAsync(workspace, failedLaunchRequest!)).Status == UpdatePackageStatus.SuccessLaunchFailed &&
               (await File.ReadAllTextAsync(targetPath)).Contains("launch failure keeps update", StringComparison.Ordinal),
            "Ein Launch-Fehler nach erfolgreichem Update löst kein Rollback aus und wird separat gemeldet.");

        var fourthHash = Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(targetPath)));
        var verifyFailurePackage = Path.Combine(root, "CHAT_PATCH_PostApplyVerifyFailure.chatabc-update.zip");
        await WritePackageAsync(verifyFailurePackage, workspace, fourthHash, "// must roll back\n", new { launchWorkspaceApp = true }, "feature/post-apply");
        var verifyFailureLauncher = new TrackingApplicationLauncher();
        var verifyFailureService = new UpdatePackageService(
            new StubGitStatusService(new GitContextSummary("feature/post-apply", "abc", false, "## feature/post-apply")),
            debugExecutableLocator: locator,
            applicationLauncher: verifyFailureLauncher);
        Assert(parser.TryParseUpdatePackage($"CHAT-ABC-REQUEST: APPLY-UPDATE\nPACKAGE: {verifyFailurePackage}\nVERIFY: FAST", out var verifyFailureRequest) && verifyFailureRequest is not null &&
               (await verifyFailureService.ApplyAsync(workspace, verifyFailureRequest!)).Status == UpdatePackageStatus.FailedRolledBack &&
               !(await File.ReadAllTextAsync(targetPath)).Contains("must roll back", StringComparison.Ordinal) && verifyFailureLauncher.CallCount == 0,
            "Bei fehlgeschlagener Verifikation wird zurückgerollt und keine Workspace-App gestartet.");

        var missingDefinitionPackage = Path.Combine(root, "CHAT_PATCH_PostApplyNoDefinition.chatabc-update.zip");
        await WritePackageAsync(missingDefinitionPackage, workspace, fourthHash, "// no definition\n", new { launchWorkspaceApp = true });
        var noDefinitionService = new UpdatePackageService(new NullGitStatusService(), debugExecutableLocator: new StubDebugExecutableLocator(null));
        Assert(parser.TryParseUpdatePackage($"CHAT-ABC-REQUEST: UPDATE-STATUS\nPACKAGE: {missingDefinitionPackage}", out var missingDefinitionRequest) && missingDefinitionRequest is not null &&
               (await noDefinitionService.GetStatusAsync(workspace, missingDefinitionRequest!)).Status == UpdatePackageStatus.Conflict,
            "Eine fehlende sichere Workspace-Startdefinition wird ohne beliebigen Fallback abgelehnt.");

        var maliciousPackage = Path.Combine(root, "CHAT_PATCH_PostApplyMalicious.chatabc-update.zip");
        await WritePackageAsync(maliciousPackage, workspace, fourthHash, "// malicious\n", new { executablePath = "C:\\Windows\\System32\\cmd.exe" });
        Assert(parser.TryParseUpdatePackage($"CHAT-ABC-REQUEST: UPDATE-STATUS\nPACKAGE: {maliciousPackage}", out var maliciousRequest) && maliciousRequest is not null &&
               (await service.GetStatusAsync(workspace, maliciousRequest!)).Status == UpdatePackageStatus.Conflict,
            "Post-Apply-Manifeste mit EXE-Pfad oder Command-artigen Daten werden vor jeder Mutation abgelehnt.");

        messages.Add("PASS: Safe-ZIP Post-Apply Workspace-Launch / Preflight / Start / laufende App / Verify-Rollback / Launch-Fehler / Manifest-Sperre");
    }

    private static async Task TestUpdatePackageDownloadWatcherAsync(
        string root,
        ICollection<string> messages)
    {
        var downloads = Path.Combine(root, "SafeUpdateWatcherDownloads");
        Directory.CreateDirectory(downloads);
        Assert(
            UpdatePackageDownloadWatcher.IsChangePackagePath(Path.Combine(downloads, "FeatureFix.chatabc-change.zip")) &&
            UpdatePackageDownloadWatcher.IsChangePackagePath(Path.Combine(downloads, "FeatureFix.chatabc-change(1).zip")) &&
            UpdatePackageDownloadWatcher.IsChangePackagePath(Path.Combine(downloads, "FeatureFix.chatabc-change (2).zip")) &&
            UpdatePackageDownloadWatcher.IsChangePackagePath(Path.Combine(downloads, "FeatureFix (3).chatabc-change.zip")) &&
            !UpdatePackageDownloadWatcher.IsChangePackagePath(Path.Combine(downloads, "FeatureFix.chatabc-change(copy).zip")) &&
            !UpdatePackageDownloadWatcher.IsChangePackagePath(Path.Combine(downloads, "FeatureFix.chatabc-change(0).zip")),
            "Download-Watcher akzeptiert Browser-Duplikatnamen für Change Packages, aber keine beliebigen Suffixe.");

        var existingAtStart = Path.Combine(downloads, "CHAT_PATCH_Existing.chatabc-update.zip");
        await File.WriteAllTextAsync(existingAtStart, "already downloaded");
        using (var startupWatcher = new UpdatePackageDownloadWatcher())
        {
            var startupRaised = new List<UpdatePackageDownloadReady>();
            startupWatcher.PackageReady += (_, package) => startupRaised.Add(package);
            startupWatcher.Start(downloads);
            await WaitUntilAsync(
                () => startupRaised.Count == 1,
                "Download-Watcher hat ein beim Start bereits vorhandenes Safe-ZIP nicht berücksichtigt.");
            Assert(string.Equals(startupRaised[0].PackagePath, existingAtStart, StringComparison.OrdinalIgnoreCase),
                "Bestandsabgleich meldet den tatsächlichen Pfad eines bereits vorhandenen Downloads.");
        }
        File.Delete(existingAtStart);

        var oldScript = Path.Combine(downloads, "AlreadyThere.ps1");
        await File.WriteAllTextAsync(oldScript, "Write-Host 'old'");
        using var watcher = new UpdatePackageDownloadWatcher();
        var scripts = new System.Collections.Concurrent.ConcurrentQueue<ScriptDownloadReady>();
        watcher.ScriptReady += (_, script) => scripts.Enqueue(script);
        var raised = new List<UpdatePackageDownloadReady>();
        var changePackages = new List<ChangePackageDownloadReady>();
        watcher.PackageReady += (_, package) => raised.Add(package);
        watcher.ChangePackageReady += (_, package) => changePackages.Add(package);
        watcher.Start(downloads);

        await File.WriteAllTextAsync(
            Path.Combine(downloads, "ordinary.chatabc-update.zip"),
            "not reserved");
        await Task.Delay(1200);
        Assert(raised.Count == 0,
            "Download-Watcher ignoriert Pakete außerhalb des reservierten CHAT_PATCH_-Namensschemas.");

        var reservedPath = Path.Combine(downloads, "CHAT_PATCH_Watcher.chatabc-update.zip");
        await using (var stream = new FileStream(
                         reservedPath,
                         FileMode.Create,
                         FileAccess.Write,
                         FileShare.None))
        {
            var bytes = System.Text.Encoding.UTF8.GetBytes("not yet complete");
            await stream.WriteAsync(bytes);
            await stream.FlushAsync();
            await Task.Delay(1200);
            Assert(raised.Count == 0,
                "Download-Watcher verarbeitet einen noch exklusiv geöffneten Download nicht.");
        }

        await WaitUntilAsync(
            () => raised.Count == 1,
            "Download-Watcher hat das vollständig geschriebene reservierte Safe-ZIP nicht gemeldet.");
        await File.WriteAllTextAsync(reservedPath, "not yet complete");
        await Task.Delay(1500);
        Assert(
            raised.Count == 1 &&
            string.Equals(raised[0].PackagePath, reservedPath, StringComparison.OrdinalIgnoreCase) &&
            !string.IsNullOrWhiteSpace(raised[0].Sha256),
            "Download-Watcher meldet ein Safe-ZIP höchstens einmal pro Hash und liefert dessen Hash.");

        var changePath = Path.Combine(downloads, "FeatureFix.chatabc-change.zip");
        await File.WriteAllTextAsync(changePath, "stable change package");
        await WaitUntilAsync(
            () => changePackages.Count == 1,
            "Download-Watcher hat das stabile Change Package nicht gemeldet.");
        Assert(
            string.Equals(changePackages[0].PackagePath, changePath, StringComparison.OrdinalIgnoreCase) &&
            !string.IsNullOrWhiteSpace(changePackages[0].Sha256),
            "Download-Watcher erkennt .chatabc-change.zip unabhängig vom Safe-Update-Namensschema.");

        var browserDuplicatePath = Path.Combine(downloads, "FeatureFix.chatabc-change(1).zip");
        await File.WriteAllTextAsync(browserDuplicatePath, "stable browser duplicate package");
        await WaitUntilAsync(
            () => changePackages.Count == 2,
            "Download-Watcher hat einen Browser-Duplikatnamen ohne Leerzeichen nicht gemeldet.");
        Assert(
            string.Equals(changePackages[1].PackagePath, browserDuplicatePath, StringComparison.OrdinalIgnoreCase),
            "Download-Watcher liefert für Browser-Duplikatnamen den tatsächlichen Paketpfad.");

        var browserDuplicateWithSpacePath = Path.Combine(downloads, "FeatureFix.chatabc-change (2).zip");
        await File.WriteAllTextAsync(browserDuplicateWithSpacePath, "stable browser duplicate package with space");
        await WaitUntilAsync(
            () => changePackages.Count == 3,
            "Download-Watcher hat einen Browser-Duplikatnamen mit Leerzeichen nicht gemeldet.");

        await File.WriteAllTextAsync(Path.Combine(downloads, "ordinary.zip"), "ignore");
        await Task.Delay(1200);
        Assert(changePackages.Count == 3 && raised.Count == 1,
            "Download-Watcher ignoriert gewöhnliche ZIP-Dateien vollständig.");

        Assert(scripts.IsEmpty, "Unveränderte PS1 vor Programmstart wird nicht automatisch angeboten.");
        var scriptPath = Path.Combine(downloads, "NewScript.ps1");
        var temporaryScript = scriptPath + ".crdownload";
        await File.WriteAllTextAsync(temporaryScript, "Write-Host 'new'");
        File.Move(temporaryScript, scriptPath);
        await WaitUntilAsync(() => scripts.Count == 1, "Fertig umbenannter PS1-Download wurde nicht erkannt.");
        Assert(scripts.TryPeek(out var downloaded) && downloaded.ScriptPath == scriptPath &&
               downloaded.Sha256 == Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(scriptPath))),
            "PS1-Download meldet tatsächlichen Pfad und Hash.");
        await File.WriteAllTextAsync(Path.Combine(downloads, "NewScript (1).ps1"), "Write-Host 'new'");
        await Task.Delay(1500);
        Assert(scripts.Count == 1, "Identischer PS1-Download darf keinen zweiten automatischen Toast auslösen.");
        var slowScript = Path.Combine(downloads, "SlowScript.ps1");
        var slowReady = new TaskCompletionSource<ScriptDownloadReady>(TaskCreationOptions.RunContinuationsAsynchronously);
        watcher.ScriptReady += (_, item) =>
        {
            if (string.Equals(item.ScriptPath, slowScript, StringComparison.OrdinalIgnoreCase)) slowReady.TrySetResult(item);
        };
        await using (var stream = new FileStream(slowScript, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            await stream.WriteAsync(System.Text.Encoding.UTF8.GetBytes("Write-Host 'slow'"));
            await stream.FlushAsync();
            await Task.Delay(TimeSpan.FromSeconds(9));
            Assert(!slowReady.Task.IsCompleted, "Exklusiv geöffneter PS1-Download darf nicht angeboten werden.");
        }
        var slow = await slowReady.Task.WaitAsync(TimeSpan.FromSeconds(15));
        Assert(slow.Sha256 == Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(slowScript))),
            "Periodischer Abgleich erkennt PS1 auch nach ausgeschöpfter erster Stabilitätsprüfung.");
        messages.Add("PASS: Download-Watcher Safe-ZIP + Change Package + PS1 / Browser-Duplikate / vollständiger Download / Duplikat-Hash / Alt-Skripte ignoriert / langer Download");
    }

    private static async Task TestAutomaticChangePackageDownloadAsync(
        string root,
        ICollection<string> messages)
    {
        var workspaceRoot = Path.Combine(root, "AutoChangeWorkspace");
        var downloads = Path.Combine(root, "AutoChangeDownloads");
        Directory.CreateDirectory(Path.Combine(workspaceRoot, "Models"));
        Directory.CreateDirectory(downloads);
        var targetPath = Path.Combine(workspaceRoot, "Models", "Demo.cs");
        var targetBytes = System.Text.Encoding.UTF8.GetBytes("namespace AutoChange; public sealed class Demo { }\n");
        await File.WriteAllBytesAsync(targetPath, targetBytes);

        var workspaceDialog = new ScriptedWorkspaceDialogService();
        var clipboard = new StubClipboardService();
        var watcher = new UpdatePackageDownloadWatcher();
        var prompt = new ScriptedAppDialogService();
        using var viewModel = CreateWorkflowViewModel(
            workspaceRoot,
            downloads,
            workspaceDialog,
            clipboard,
            new StubClipboardMonitorService(),
            new CountingFileRequestResolver(),
            new StubExecScriptPromptService(),
            new ImmediateExecScriptLauncher(new ExecScriptProcessResult(true, 0, null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow)),
            gitStatusService: new NullGitStatusService(),
            appDialogService: prompt,
            updatePackageDownloadWatcher: watcher);
        var toasts = new List<AppToast>();
        viewModel.ToastRequested += (_, toast) => toasts.Add(toast);

        workspaceDialog.Enqueue(workspaceRoot);
        await viewModel.ChooseWorkspaceCommand.ExecuteAsync(null);
        var workspace = viewModel.ActiveWorkspace
            ?? throw new InvalidOperationException("Auto-Change-Selbsttest benötigt einen aktiven Workspace.");
        var progressStarted = 0;
        var progressVisible = 0;
        viewModel.OperationProgressFactory = name =>
        {
            Assert(name == workspace.DisplayName, "Busy zeigt ausschließlich den zuständigen Workspace.");
            progressStarted++;
            return new OperationProgressScope(() => progressVisible++, () => progressVisible--, _ => Task.CompletedTask);
        };
        prompt.OnConfirmApply = () => Assert(progressStarted == 0 && progressVisible == 0,
            "Human Gate findet vor dem Busy-Lifecycle statt und wird nicht blockiert.");
        var targetHash = Convert.ToHexString(SHA256.HashData(targetBytes));
        var packagePath = Path.Combine(downloads, "AlreadyApplied.chatabc-change.zip");
        using (var archive = ZipFile.Open(packagePath, ZipArchiveMode.Create))
        {
            var manifestEntry = archive.CreateEntry("manifest.json");
            await using (var stream = manifestEntry.Open())
            {
                await JsonSerializer.SerializeAsync(stream, new
                {
                    schemaVersion = 2,
                    workspaceId = workspace.WorkspaceId,
                    repository = workspace.RootPath,
                    packageName = "auto-already-applied",
                    verifyMode = "FAST",
                    files = new[]
                    {
                        new
                        {
                            path = "Models/Demo.cs",
                            operation = "modify",
                            oldSha256 = new string('0', 64),
                            newSha256 = targetHash
                        }
                    }
                });
            }
            var payload = archive.CreateEntry("files/Models/Demo.cs");
            await using var payloadStream = payload.Open();
            await payloadStream.WriteAsync(targetBytes);
        }

        var waitingConfirmation = new Window();
        try
        {
            Assert(DialogOwnerPolicy.TryRegisterConfirmation(waitingConfirmation),
                "Für den Warteschlangentest steht genau eine Bestätigung aus.");
            viewModel.QueueWatchedChangePackage(new ChangePackageDownloadReady(packagePath, "auto-hash"));
            Assert(!viewModel.IsBusy && prompt.ConfirmApplyCount == 0 &&
                   !toasts.Any(toast => toast.Title == "Chat ABC · Change Package bereits angewendet"),
                "Ein Download bleibt während einer Benutzerbestätigung in der Warteschlange.");
        }
        finally
        {
            waitingConfirmation.Close();
            DialogOwnerPolicy.ReleaseConfirmation(waitingConfirmation);
        }
        viewModel.ResumeWatchedPackages();
        await WaitUntilAsync(
            () => !viewModel.IsBusy && clipboard.FilePath is not null &&
                  viewModel.ActivityText.Contains("AlreadyApplied", StringComparison.Ordinal),
            "Automatisch erkanntes Change Package wurde nicht bis zum Ergebnis verarbeitet.");

        Assert(
            prompt.ConfirmApplyCount == 0 &&
            !toasts.Any(toast => toast.Title == "Chat ABC · Change Package angenommen") &&
            toasts.Any(toast => toast.Title == "Chat ABC · Change Package bereits angewendet" && toast.TimeoutMilliseconds == 2500) &&
            (await File.ReadAllBytesAsync(targetPath)).SequenceEqual(targetBytes),
            "ALREADY_APPLIED benötigt keine Bestätigung, zeigt nur das Ergebnis und mutiert den Zielzustand nicht.");

        var changedBytes = System.Text.Encoding.UTF8.GetBytes("namespace AutoChange; public sealed class Demo { public int Value => 2; }\n");
        var applicablePackagePath = Path.Combine(downloads, "Applicable.chatabc-change.zip");
        using (var archive = ZipFile.Open(applicablePackagePath, ZipArchiveMode.Create))
        {
            var manifestEntry = archive.CreateEntry("manifest.json");
            await using (var stream = manifestEntry.Open())
            {
                await JsonSerializer.SerializeAsync(stream, new
                {
                    schemaVersion = 2,
                    workspaceId = workspace.WorkspaceId,
                    repository = workspace.RootPath,
                    packageName = "auto-applicable",
                    files = new[]
                    {
                        new
                        {
                            path = "Models/Demo.cs",
                            operation = "modify",
                            oldSha256 = targetHash,
                            newSha256 = Convert.ToHexString(SHA256.HashData(changedBytes))
                        }
                    }
                });
            }
            var payload = archive.CreateEntry("files/Models/Demo.cs");
            await using var payloadStream = payload.Open();
            await payloadStream.WriteAsync(changedBytes);
        }

        prompt.NextConfirmation = false;
        await viewModel.ProcessWatchedChangePackageAsync(new ChangePackageDownloadReady(applicablePackagePath, "cancel-hash"));
        Assert(progressStarted == 0 && progressVisible == 0 && File.Exists(applicablePackagePath) &&
               (await File.ReadAllBytesAsync(targetPath)).SequenceEqual(targetBytes),
            "Benutzerablehnung erzeugt kein Busy und verändert weder Paket noch Zieldatei.");
        prompt.NextConfirmation = true;
        await viewModel.ProcessWatchedChangePackageAsync(new ChangePackageDownloadReady(applicablePackagePath, "apply-hash"));
        var confirmationMessage = prompt.LastMessage ?? string.Empty;
        Assert(
            prompt.ConfirmApplyCount == 2 && progressStarted == 1 && progressVisible == 0 &&
            prompt.LastTitle == "Change Package anwenden" &&
            confirmationMessage.Contains("1 Datei", StringComparison.Ordinal) &&
            confirmationMessage.Contains("Freshness- und Sicherheitsprüfungen waren erfolgreich", StringComparison.Ordinal) &&
            confirmationMessage.Contains("VERIFY: FAST", StringComparison.Ordinal) &&
            confirmationMessage.Contains("Paket-SHA256:", StringComparison.Ordinal) &&
            confirmationMessage.Contains("Models/Demo.cs", StringComparison.Ordinal) &&
            confirmationMessage.Contains("oldSha256:", StringComparison.Ordinal) &&
            (await File.ReadAllBytesAsync(targetPath)).SequenceEqual(changedBytes),
            "APPLICABLE zeigt genau einen aussagekräftigen Bestätigungsdialog vor der Mutation und wendet danach den FAST-Patch ohne weitere Routine-Bestätigung an.");

        var diagnosticResult = await File.ReadAllTextAsync(clipboard.FilePath!);
        Assert(diagnosticResult.Contains("DIAGNOSTIC-SNAPSHOT:", StringComparison.Ordinal) &&
               diagnosticResult.Contains("CORRELATION-ID:", StringComparison.Ordinal) &&
               diagnosticResult.Contains("LAST-SUCCESSFUL-STAGE: RESULT", StringComparison.Ordinal) &&
               diagnosticResult.Contains("WORKSPACE-AFTER", StringComparison.Ordinal),
            "Realer automatischer Apply-Handoff enthält konsistente Operation-Diagnose und beobachtete Ziel-Hashes.");
        var blockPackage = Path.Combine(downloads, "BlockPatch.chatabc-change.zip");
        var patchedBytes = System.Text.Encoding.UTF8.GetBytes("namespace AutoChange; public sealed class Demo { public int Value => 3; }\n");
        using (var archive = ZipFile.Open(blockPackage, ZipArchiveMode.Create))
        using (var stream = archive.CreateEntry("manifest.json").Open())
        {
            await JsonSerializer.SerializeAsync(stream, new
            {
                schemaVersion = 3,
                workspaceId = workspace.WorkspaceId,
                repository = workspace.RootPath,
                verifyMode = "FAST",
                files = new[] { new { path = "Models/Demo.cs", operation = "patch",
                    oldSha256 = Convert.ToHexString(SHA256.HashData(changedBytes)),
                    newSha256 = Convert.ToHexString(SHA256.HashData(patchedBytes)),
                    blocks = new[] { new { operation = "ReplaceBlock", oldText = "=> 2;", newText = "=> 3;" } } } }
            });
        }
        prompt.OnConfirmApply = () => Assert(progressStarted == 1 && progressVisible == 0,
            "Block-Patch-Bestätigung findet vor dem Apply-Busy-Lifecycle statt.");
        prompt.NextConfirmation = false;
        await viewModel.ProcessWatchedChangePackageAsync(new ChangePackageDownloadReady(blockPackage, "block-cancel-hash"));
        Assert(prompt.ConfirmApplyCount == 3 && progressStarted == 1 && File.Exists(blockPackage) &&
               (await File.ReadAllBytesAsync(targetPath)).SequenceEqual(changedBytes),
            "v3-Abbruch verändert weder Zieldatei noch Package.");
        prompt.NextConfirmation = true;
        await viewModel.ProcessWatchedChangePackageAsync(new ChangePackageDownloadReady(blockPackage, "block-apply-hash"));
        var blockConfirmation = prompt.LastMessage ?? string.Empty;
        Assert(prompt.ConfirmApplyCount == 4 && progressStarted == 2 && progressVisible == 0 &&
               blockConfirmation.Contains("PATCH: 1", StringComparison.Ordinal) &&
               blockConfirmation.Contains("Zeile 1", StringComparison.Ordinal) &&
               blockConfirmation.Contains("-1 / +1 Blockzeilen", StringComparison.Ordinal) &&
               (await File.ReadAllBytesAsync(targetPath)).SequenceEqual(patchedBytes),
            "Produktionskonstruktor und Watcher unterstützen Manifest v3 mit konkreter Vorschau, genau einer Freigabe und bytegenauem Zielzustand.");
        prompt.OnConfirmApply = null;
        messages.Add("PASS: Auto Change Package / ALREADY_APPLIED ohne Dialog / genau eine Apply-Bestätigung / FAST-Standard / Projekt ohne Build-Einstieg / Operation-Diagnose / v3 Block-Patch Apply und Cancel");
    }

    private static async Task TestVerificationProcessTimeoutAsync(ICollection<string> messages)
    {
        var started = Stopwatch.StartNew();
        var result = await ChangePackageService.RunProcessAsync(
            "ping.exe",
            new[] { "127.0.0.1", "-n", "30" },
            Environment.CurrentDirectory,
            CancellationToken.None,
            TimeSpan.FromMilliseconds(250));
        started.Stop();

        Assert(!result.IsSuccess && result.TimedOut && result.Message.Contains("Zeitlimit", StringComparison.Ordinal),
            "Verify-Prozess-Timeout liefert einen eindeutigen Timeout-Status.");
        Assert(started.Elapsed < TimeSpan.FromSeconds(5),
            "Verify-Prozess-Timeout beendet einen hängenden externen Prozess zeitnah.");
        messages.Add("PASS: Change-Package Verify-Prozess-Timeout / Prozessbeendigung / kein permanentes BUSY");
    }

    private static Task TestChangePackageVerificationSemanticsAsync(
        string root,
        ICollection<string> messages)
    {
        var artifactRoot = Path.Combine(root, "VerificationSemantics");
        Directory.CreateDirectory(artifactRoot);
        var appHost = Path.Combine(artifactRoot, "Demo.exe");
        var appAssembly = Path.Combine(artifactRoot, "Demo.dll");
        File.WriteAllBytes(appHost, new byte[] { 77, 90 });
        File.WriteAllText(appAssembly, "ordinary app");
        Assert(!ChangePackageService.ArtifactDeclaresSelfTest(appHost),
            "Fremde App ohne Marker wird nicht als '--self-test'-fähig behandelt.");
        File.WriteAllText(appAssembly, "contains --self-test contract");
        Assert(ChangePackageService.ArtifactDeclaresSelfTest(appHost),
            "Expliziter '--self-test'-Marker im gebauten App-Artefakt wird erkannt.");
        Assert(ChangePackageService.ResolveManifestVerifyMode("FAST") == ChangePackageVerifyMode.Fast &&
               ChangePackageService.ResolveManifestVerifyMode(null) == ChangePackageVerifyMode.Fast,
            "Change-Package verifyMode respektiert FAST und verwendet FAST als Standard bei fehlender Manifest-Angabe.");
        Assert(!ChangePackageService.IsRestoreRelevantChange("Services/Demo.cs") &&
               ChangePackageService.IsRestoreRelevantChange("ChatABC.csproj") &&
               ChangePackageService.IsRestoreRelevantChange("Directory.Packages.props") &&
               ChangePackageService.IsRestoreRelevantChange("global.json") &&
               ChangePackageService.IsRestoreRelevantChange("ChatABC.slnx"),
            "Restore-Wiederverwendung bleibt auf eindeutig restore-neutrale Changes begrenzt.");

        var trxRoot = Path.Combine(artifactRoot, "trx");
        Directory.CreateDirectory(trxRoot);
        Assert(ChangePackageService.ReadTestResultSummary(trxRoot).Total == 0,
            "Fehlende TRX-Ergebnisse werden als 'keine Tests' und nicht als bestandene Tests gewertet.");
        File.WriteAllText(
            Path.Combine(trxRoot, "result.trx"),
            "<TestRun><ResultSummary><Counters total=\"3\" passed=\"2\" failed=\"0\" notExecuted=\"1\" /></ResultSummary></TestRun>");
        var summary = ChangePackageService.ReadTestResultSummary(trxRoot);
        Assert(summary.Total == 3 && summary.Passed == 2 && summary.Failed == 0 && summary.Skipped == 1,
            "TRX-Zähler werden für die Change-Package-Testauswertung korrekt gelesen.");

        var baselineTests = new ChangePackageService.TestRunSnapshot(
            "VSTest/Legacy", true, null,
            new[]
            {
                new ChangePackageService.TestCaseResult("Stable", "Passed", string.Empty),
                new ChangePackageService.TestCaseResult("Known", "Failed", "S3 mock differs")
            });
        var unchangedTests = ChangePackageService.CompareTestRuns(
            baselineTests,
            new ChangePackageService.TestRunSnapshot(
                "VSTest/Legacy", true, null,
                new[]
                {
                    new ChangePackageService.TestCaseResult("Stable", "Passed", string.Empty),
                    new ChangePackageService.TestCaseResult("Known", "Failed", "S3 mock differs")
                }));
        var newFailureTests = ChangePackageService.CompareTestRuns(
            baselineTests,
            new ChangePackageService.TestRunSnapshot(
                "VSTest/Legacy", true, null,
                new[]
                {
                    new ChangePackageService.TestCaseResult("Stable", "Failed", "new failure"),
                    new ChangePackageService.TestCaseResult("Known", "Failed", "S3 mock differs")
                }));
        Assert(unchangedTests.IsComparable && unchangedTests.IsSafe &&
               unchangedTests.ExistingFailures.SequenceEqual(new[] { "Known" }) &&
               !newFailureTests.IsSafe && newFailureTests.NewFailures.SequenceEqual(new[] { "Stable" }),
            "Test-Baseline akzeptiert ausschließlich identische bekannte Fehler und erkennt neue Fehler pro stabiler Testidentität.");

        messages.Add("PASS: Change-Package verifyMode / Restore-Relevanz / Test-Erkennung / kein Fake-Selftest / TRX-Auswertung / Test-Baseline");
        return Task.CompletedTask;
    }

    private static async Task TestOneClickSafeUpdateAsync(
        string root,
        ICollection<string> messages)
    {
        static async Task WritePackageAsync(
            string packagePath,
            WorkspaceProfile workspace,
            string expectedHash,
            string content,
            bool launchWorkspaceApp = false)
        {
            var bytes = System.Text.Encoding.UTF8.GetBytes(content);
            using var archive = ZipFile.Open(packagePath, ZipArchiveMode.Create);
            var manifest = archive.CreateEntry("manifest.json");
            await using (var manifestStream = manifest.Open())
            {
                object manifestData = new
                {
                    format = "chatabc-update/v1",
                    workspaceId = workspace.WorkspaceId,
                    repository = workspace.RootPath,
                    files = new[]
                    {
                        new
                        {
                            path = "Models/Demo.cs",
                            expectedSha256 = expectedHash,
                            newSha256 = Convert.ToHexString(SHA256.HashData(bytes))
                        }
                    }
                };
                if (launchWorkspaceApp)
                {
                    manifestData = new
                    {
                        format = "chatabc-update/v1",
                        workspaceId = workspace.WorkspaceId,
                        repository = workspace.RootPath,
                        postApply = new { launchWorkspaceApp = true },
                        files = new[]
                        {
                            new
                            {
                                path = "Models/Demo.cs",
                                expectedSha256 = expectedHash,
                                newSha256 = Convert.ToHexString(SHA256.HashData(bytes))
                            }
                        }
                    };
                }
                await JsonSerializer.SerializeAsync(manifestStream, manifestData);
            }
            var file = archive.CreateEntry("files/Models/Demo.cs");
            await using var fileStream = file.Open();
            await fileStream.WriteAsync(bytes);
        }

        var workspaceRoot = Path.Combine(root, "OneClickWorkspace");
        Directory.CreateDirectory(Path.Combine(workspaceRoot, "Models"));
        await File.WriteAllTextAsync(
            Path.Combine(workspaceRoot, "Models", "Demo.cs"),
            "namespace OneClick; public sealed class Demo { }\n");
        var downloads = Path.Combine(workspaceRoot, "OneClickDownloads");
        Directory.CreateDirectory(downloads);
        var workspaceDialog = new ScriptedWorkspaceDialogService();
        var prompt = new ScriptedAppDialogService();
        var postApplyLauncher = new TrackingApplicationLauncher();
        using var viewModel = CreateWorkflowViewModel(
            workspaceRoot,
            downloads,
            workspaceDialog,
            new StubClipboardService(),
            new StubClipboardMonitorService(),
            new CountingFileRequestResolver(),
            new StubExecScriptPromptService(),
            new ImmediateExecScriptLauncher(new ExecScriptProcessResult(true, 0, null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow)),
            gitStatusService: new NullGitStatusService(),
            appDialogService: prompt,
            updatePackageDownloadWatcher: new UpdatePackageDownloadWatcher(),
            applicationLauncher: postApplyLauncher,
            updatePackageDebugExecutableLocator: new StubDebugExecutableLocator(Path.Combine(workspaceRoot, "bin", "Debug", "OneClick.exe")));
        workspaceDialog.Enqueue(workspaceRoot);
        await viewModel.ChooseWorkspaceCommand.ExecuteAsync(null);
        var workspace = viewModel.ActiveWorkspace
            ?? throw new InvalidOperationException("One-Click-Selbsttest benötigt einen aktiven Workspace.");
        var targetPath = Path.Combine(workspaceRoot, "Models", "Demo.cs");
        var updateToasts = new List<AppToast>();
        viewModel.ToastRequested += (_, toast) => updateToasts.Add(toast);

        var originalHash = Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(targetPath)));
        var applyPackage = Path.Combine(workspaceRoot, "CHAT_PATCH_OneClickApply.chatabc-update.zip");
        await WritePackageAsync(applyPackage, workspace, originalHash, "// one-click apply\n");
        prompt.NextConfirmation = true;
        await viewModel.ProcessWatchedUpdatePackageAsync(new UpdatePackageDownloadReady(applyPackage, "apply-hash"));
        Assert(prompt.ConfirmApplyCount == 1 &&
               (await File.ReadAllTextAsync(targetPath)).Contains("one-click apply", StringComparison.Ordinal),
            "APPLICABLE aus dem Watcher bietet Apply an und verwendet danach denselben Safe-ZIP-Apply-Core.");
        Assert(updateToasts.Any(toast => toast.Title == "Chat ABC · Safe-ZIP erkannt") &&
               updateToasts.Any(toast => toast.Title == "Chat ABC · Update erfolgreich angewendet (VERIFY FAST)" &&
                   toast.Message.Contains(Path.GetFileName(applyPackage), StringComparison.Ordinal)),
            "Safe-ZIP meldet Erkennung und erfolgreiche Anwendung sichtbar mit Paketnamen.");

        var appliedHash = Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(targetPath)));
        var cancelPackage = Path.Combine(workspaceRoot, "CHAT_PATCH_OneClickCancel.chatabc-update.zip");
        await WritePackageAsync(cancelPackage, workspace, appliedHash, "// must stay unapplied\n");
        prompt.NextConfirmation = false;
        await viewModel.ProcessWatchedUpdatePackageAsync(new UpdatePackageDownloadReady(cancelPackage, "cancel-hash"));
        Assert(prompt.ConfirmApplyCount == 2 &&
               File.Exists(cancelPackage) &&
               !(await File.ReadAllTextAsync(targetPath)).Contains("must stay unapplied", StringComparison.Ordinal),
            "Cancel verändert keine Zieldatei und behält das Paket ohne Apply.");
        Assert(updateToasts.Any(toast => toast.Title == "Chat ABC · Safe-ZIP abgebrochen"),
            "Safe-ZIP meldet Benutzerabbruch sichtbar.");

        var conflictPackage = Path.Combine(workspaceRoot, "CHAT_PATCH_OneClickConflict.chatabc-update.zip");
        await WritePackageAsync(conflictPackage, workspace, "00", "// conflict must not apply\n");
        await viewModel.ProcessWatchedUpdatePackageAsync(new UpdatePackageDownloadReady(conflictPackage, "conflict-hash"));
        Assert(prompt.ConfirmApplyCount == 2 && File.Exists(conflictPackage),
            "CONFLICT bietet keinen Apply-Dialog an und behält das Paket.");
        Assert(updateToasts.Any(toast => toast.Title == "Chat ABC · UPDATE-STATUS · Conflict" &&
                   toast.Message.Contains(Path.GetFileName(conflictPackage), StringComparison.Ordinal)),
            "Safe-ZIP meldet Konflikt sichtbar mit Paketnamen.");

        var beforeRaceHash = Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(targetPath)));
        var racePackage = Path.Combine(workspaceRoot, "CHAT_PATCH_OneClickRace.chatabc-update.zip");
        await WritePackageAsync(racePackage, workspace, beforeRaceHash, "// race must not apply\n");
        prompt.NextConfirmation = true;
        prompt.OnConfirmApply = () => File.WriteAllText(targetPath, "// foreign update between status and apply\n");
        await viewModel.ProcessWatchedUpdatePackageAsync(new UpdatePackageDownloadReady(racePackage, "race-hash"));
        prompt.OnConfirmApply = null;
        Assert((await File.ReadAllTextAsync(targetPath)).Contains("foreign update", StringComparison.Ordinal) &&
               File.Exists(racePackage),
            "Apply wiederholt den Preflight und überschreibt keine Datei, die sich nach Status geändert hat.");

        var launchHash = Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(targetPath)));
        var launchPackage = Path.Combine(workspaceRoot, "CHAT_PATCH_OneClickLaunch.chatabc-update.zip");
        await WritePackageAsync(launchPackage, workspace, launchHash, "// one-click launch\n", launchWorkspaceApp: true);
        prompt.NextConfirmation = true;
        await viewModel.ProcessWatchedUpdatePackageAsync(new UpdatePackageDownloadReady(launchPackage, "launch-hash"));
        Assert(prompt.LastTitle?.Contains("Apply & Start", StringComparison.Ordinal) == true &&
               postApplyLauncher.CallCount == 1 &&
               (await File.ReadAllTextAsync(targetPath)).Contains("one-click launch", StringComparison.Ordinal),
            "Watcher-One-Click zeigt Apply & Start und nutzt denselben Post-Apply-Safe-ZIP-Core.");

        messages.Add("PASS: One-Click Safe-ZIP Apply/Cancel / Konflikt ohne Dialog / erneuter Preflight / Apply & Start");
    }

    private static async Task TestCppNoGitWorkspaceAsync(
        string root,
        ICollection<string> messages)
    {
        var workspaceRoot = Path.Combine(root, "CppNoGitWorkspace");
        var downloads = Path.Combine(root, "CppNoGitDownloads");
        Directory.CreateDirectory(workspaceRoot);
        Directory.CreateDirectory(downloads);

        await File.WriteAllTextAsync(
            Path.Combine(workspaceRoot, "Engine.cpp"),
            "int RunEngine() { return 1; }");
        await File.WriteAllTextAsync(
            Path.Combine(workspaceRoot, "Engine.h"),
            "int RunEngine();");
        await File.WriteAllTextAsync(
            Path.Combine(workspaceRoot, "WME.vcxproj"),
            "<Project />");
        await File.WriteAllTextAsync(
            Path.Combine(workspaceRoot, "WME.vcxproj.filters"),
            "<Project />");

        var index = await new FileIndexService().BuildAsync(workspaceRoot);
        Assert(
            index.Files.Any(file => file.RelativePath == "Engine.cpp") &&
            index.Files.Any(file => file.RelativePath == "Engine.h") &&
            index.Files.Any(file => file.RelativePath == "WME.vcxproj") &&
            index.Files.Any(file => file.RelativePath == "WME.vcxproj.filters"),
            "C/C++ und Visual-C++-Projektdateien werden im Workspace indexiert.");
        Assert(
            FileTypeCatalog.GetMarkdownLanguage("Engine.cpp") == "cpp" &&
            FileTypeCatalog.GetMarkdownLanguage("Engine.h") == "cpp" &&
            FileTypeCatalog.GetMarkdownLanguage("WME.vcxproj") == "xml" &&
            FileTypeCatalog.GetMarkdownLanguage("WME.vcxproj.filters") == "xml",
            "C/C++ und Visual-C++-Projektdateien erhalten die vereinbarten Markdown-Sprachkennungen.");

        var workspace = new WorkspaceProfile(
            "ABC-CPP-NOGIT",
            "C++ No Git",
            workspaceRoot,
            Path.Combine(workspaceRoot, "WME.vcxproj"),
            "cpp-no-git",
            DateTimeOffset.UtcNow);
        var engineFiles = index.Files
            .Where(file => file.RelativePath is "Engine.cpp" or "Engine.h")
            .ToList();

        var contextDocument = await new ContextDocumentBuilder().BuildAsync(
            workspace,
            "Engine.cpp und Engine.h",
            engineFiles);
        Assert(
            contextDocument.Contains("Branch: `(kein Git-Repository)`", StringComparison.Ordinal) &&
            contextDocument.Contains("Commit/Baseline: `(nicht verfügbar)`", StringComparison.Ordinal) &&
            contextDocument.Contains("```cpp", StringComparison.Ordinal),
            "CURRENT-FILES-Markdown ist ohne Git ehrlich und markiert C++ als cpp.");

        var searchMarkdown = MainViewModel.CreateSearchIndexMarkdown(
            workspace,
            git: null,
            engineFiles,
            "Engine");
        Assert(
            searchMarkdown.Contains("Engine.cpp", StringComparison.Ordinal) &&
            searchMarkdown.Contains("Engine.h", StringComparison.Ordinal) &&
            searchMarkdown.Contains("Branch: `(kein Git-Repository)`", StringComparison.Ordinal) &&
            searchMarkdown.Contains("Working Tree: (nicht verfügbar)", StringComparison.Ordinal),
            "SEARCH-INDEX kann ohne Git-Metadaten formatiert werden.");

        var noGit = new NullGitStatusService();
        var exportService = new ContextExportService(
            new ContextDocumentBuilder(),
            gitStatusService: noGit);
        var zipPath = Path.Combine(
            workspaceRoot,
            "NoGit.chatabc.context.zip");

        await exportService.WriteContextPackageZipAsync(
            zipPath,
            workspace,
            "Engine.cpp und Engine.h",
            engineFiles,
            "No-Git-Selbsttest");

        using (var archive = ZipFile.OpenRead(zipPath))
        {
            var manifestEntry = archive.GetEntry("manifest.json")
                ?? throw new InvalidOperationException(
                    "No-Git-Kontextpaket enthält kein manifest.json.");
            await using var manifestStream = manifestEntry.Open();
            using var manifestReader = new StreamReader(manifestStream);
            var manifestJson = await manifestReader.ReadToEndAsync();

            using var manifestDocument =
                System.Text.Json.JsonDocument.Parse(manifestJson);
            var manifestRoot = manifestDocument.RootElement;

            Assert(
                manifestRoot.GetProperty("branch").GetString() == "(kein Git-Repository)" &&
                manifestRoot.GetProperty("commit").GetString() == "(nicht verfügbar)" &&
                manifestRoot.GetProperty("workingTreeClean").ValueKind ==
                    System.Text.Json.JsonValueKind.Null &&
                archive.GetEntry("files/Engine.cpp") is not null &&
                archive.GetEntry("files/Engine.h") is not null,
                "CURRENT-FILES-ZIP funktioniert ohne Git und kennzeichnet Git-Metadaten ehrlich.");
        }

        var snapshotPath = Path.Combine(
            workspaceRoot,
            "NoGit.chatabc.solution-snapshot.zip");
        await exportService.WriteFullSolutionSnapshotZipAsync(
            snapshotPath,
            workspace,
            index,
            git: null,
            guidance: null);

        using (var archive = ZipFile.OpenRead(snapshotPath))
        {
            static async Task<string> ReadEntryAsync(
                ZipArchive archive,
                string entryName)
            {
                var entry = archive.GetEntry(entryName)
                    ?? throw new InvalidOperationException(
                        $"No-Git-Snapshot-Eintrag fehlt: {entryName}");
                await using var stream = entry.Open();
                using var reader = new StreamReader(stream);
                return await reader.ReadToEndAsync();
            }

            var projectMap = await ReadEntryAsync(
                archive,
                "project-map.md");
            var fileIndex = await ReadEntryAsync(
                archive,
                "file-index.md");
            var manifestJson = await ReadEntryAsync(
                archive,
                "manifest.json");

            using var manifestDocument =
                System.Text.Json.JsonDocument.Parse(manifestJson);

            Assert(
                projectMap.Contains("Branch: `(kein Git-Repository)`", StringComparison.Ordinal) &&
                projectMap.Contains("Commit/Baseline: `(nicht verfügbar)`", StringComparison.Ordinal) &&
                fileIndex.Contains("`Engine.cpp`", StringComparison.Ordinal) &&
                fileIndex.Contains("`Engine.h`", StringComparison.Ordinal) &&
                manifestDocument.RootElement
                    .GetProperty("workingTreeClean")
                    .ValueKind == System.Text.Json.JsonValueKind.Null,
                "Full Solution Snapshot funktioniert ohne Git mit Project Map, File Index und nullable Working Tree.");
        }

        var workspaceDialog = new ScriptedWorkspaceDialogService();
        var clipboard = new StubClipboardService();
        var monitor = new StubClipboardMonitorService();
        var resolver = new CountingFileRequestResolver();
        using var viewModel = CreateWorkflowViewModel(
            workspaceRoot,
            downloads,
            workspaceDialog,
            clipboard,
            monitor,
            resolver,
            new StubExecScriptPromptService(),
            new ImmediateExecScriptLauncher(
                new ExecScriptProcessResult(
                    true,
                    0,
                    null,
                    DateTimeOffset.UtcNow,
                    DateTimeOffset.UtcNow)),
            gitStatusService: noGit);

        workspaceDialog.Enqueue(workspaceRoot);
        await viewModel.ChooseWorkspaceCommand.ExecuteAsync(null);

        monitor.RaiseAddressed(viewModel,
            700,
            "CHAT-ABC-REQUEST: SEARCH-INDEX\nQUERY: Engine");
        await WaitUntilAsync(
            () => clipboard.FilePath?.EndsWith(
                "ChatABC-Search-Index.md",
                StringComparison.OrdinalIgnoreCase) == true,
            "SEARCH-INDEX ohne Git wurde im echten Protokollfluss nicht geliefert.");

        var searchIndexPath = clipboard.FilePath!;
        Assert(
            File.Exists(searchIndexPath),
            "SEARCH-INDEX ohne Git verweist auf eine vorhandene Markdown-Datei.");

        var searchIndexMarkdown = await File.ReadAllTextAsync(searchIndexPath);
        Assert(
            searchIndexMarkdown.Contains("Engine.cpp", StringComparison.Ordinal) &&
            searchIndexMarkdown.Contains("Engine.h", StringComparison.Ordinal) &&
            searchIndexMarkdown.Contains("(kein Git-Repository)", StringComparison.Ordinal),
            "SEARCH-INDEX ohne Git liefert echte C++-Treffer.");

        monitor.RaiseAddressed(viewModel,
            701,
            "CHAT-ABC-REQUEST: GIT-CHANGES");
        await WaitUntilAsync(
            () => !viewModel.IsBusy && viewModel.ActivityText.Contains(
                "Git-Metadaten konnten",
                StringComparison.Ordinal),
            "GIT-CHANGES ohne Git wurde nicht vollständig verarbeitet.");
        Assert(
            clipboard.FilePath?.EndsWith(
                "ChatABC-Request-Error.md",
                StringComparison.OrdinalIgnoreCase) == true &&
            File.Exists(clipboard.FilePath) &&
            viewModel.ActivityText.Contains(
                "Git-Metadaten konnten",
                StringComparison.Ordinal),
            "GIT-CHANGES bleibt bei fehlendem Git sauber begrenzt und ersetzt den Request durch einen Fehlerbericht.");

        monitor.RaiseAddressed(viewModel,
            702,
            "CHAT-ABC-REQUEST: CURRENT-FILES\nEngine.cpp\nEngine.h\nOUTPUT: AUTO");
        await WaitUntilAsync(
            () => !viewModel.IsBusy && !viewModel.IsClipboardRequestInFlight && clipboard.FilePath?.EndsWith(
                ".chatabc.context.md",
                StringComparison.OrdinalIgnoreCase) == true,
            "CURRENT-FILES AUTO ohne Git lieferte kein Markdown-Kontextpaket.");

        monitor.RaiseAddressed(viewModel,
            703,
            "CHAT-ABC-REQUEST: CURRENT-FILES\nEngine.cpp\nEngine.h\nOUTPUT: ZIP");
        await WaitUntilAsync(
            () => clipboard.FileWithTextCount >= 1 &&
                  clipboard.FilePath?.EndsWith(
                      ".chatabc.context.zip",
                      StringComparison.OrdinalIgnoreCase) == true,
            $"CURRENT-FILES ZIP ohne Git lieferte kein ZIP-Kontextpaket. Zustand beim Start: {viewModel.ActivityText} · Busy={viewModel.IsBusy} · InFlight={viewModel.IsClipboardRequestInFlight}");

        Assert(
            File.Exists(clipboard.FilePath!),
            "CURRENT-FILES ZIP ohne Git verweist auf eine vorhandene ZIP-Datei.");

        messages.Add(
            "PASS: C/C++ Textindex / cpp+xml Markdown / SEARCH-INDEX + CURRENT-FILES AUTO/ZIP + Full Snapshot ohne Git / GIT-CHANGES bleibt Git-pflichtig");
    }

    private static void TestContextOutputDecision(ICollection<string> messages)
    {
        var service = new ContextOutputDecisionService();

        static WorkspaceFile CreateFile(string relativePath, long length) => new(
            Path.Combine(@"C:\Demo", relativePath.Replace('/', Path.DirectorySeparatorChar)),
            relativePath,
            Path.GetFileName(relativePath),
            length);

        var tenSmallTextFiles = Enumerable.Range(1, 10)
            .Select(index => CreateFile($"File{index}.cs", 1024))
            .ToArray();
        var elevenSmallTextFiles = Enumerable.Range(1, 11)
            .Select(index => CreateFile($"File{index}.cs", 1024))
            .ToArray();

        var tenFiles = service.Decide(
            ChatProtocolOutputMode.Auto,
            tenSmallTextFiles,
            isFullSnapshot: false);
        var elevenFiles = service.Decide(
            ChatProtocolOutputMode.Auto,
            elevenSmallTextFiles,
            isFullSnapshot: false);

        Assert(
            tenFiles.Output == ChatProtocolOutputMode.Markdown &&
            elevenFiles.Output == ChatProtocolOutputMode.Zip &&
            elevenFiles.Reason.Contains("mehr als 10", StringComparison.Ordinal),
            "AUTO verwendet Markdown bis 10 Dateien und ZIP ab 11 Dateien.");

        var exactSingleLimit = service.Decide(
            ChatProtocolOutputMode.Auto,
            new[] { CreateFile("Exact.cs", 100 * 1024) },
            isFullSnapshot: false);
        var aboveSingleLimit = service.Decide(
            ChatProtocolOutputMode.Auto,
            new[] { CreateFile("TooLarge.cs", (100 * 1024) + 1) },
            isFullSnapshot: false);

        Assert(
            exactSingleLimit.Output == ChatProtocolOutputMode.Markdown &&
            aboveSingleLimit.Output == ChatProtocolOutputMode.Zip &&
            aboveSingleLimit.Reason.Contains("TooLarge.cs", StringComparison.Ordinal),
            "AUTO verwendet Markdown bis 100 KiB pro Datei und ZIP darüber.");

        var exactTotalLimit = service.Decide(
            ChatProtocolOutputMode.Auto,
            new[]
            {
                CreateFile("A.cs", 100 * 1024),
                CreateFile("B.cs", 100 * 1024),
                CreateFile("C.cs", 50 * 1024)
            },
            isFullSnapshot: false);
        var aboveTotalLimit = service.Decide(
            ChatProtocolOutputMode.Auto,
            new[]
            {
                CreateFile("A.cs", 100 * 1024),
                CreateFile("B.cs", 100 * 1024),
                CreateFile("C.cs", (50 * 1024) + 1)
            },
            isFullSnapshot: false);

        Assert(
            exactTotalLimit.Output == ChatProtocolOutputMode.Markdown &&
            aboveTotalLimit.Output == ChatProtocolOutputMode.Zip &&
            aboveTotalLimit.Reason.Contains("Gesamtgröße", StringComparison.Ordinal),
            "AUTO verwendet Markdown bis 250 KiB Gesamtgröße und ZIP darüber.");

        var binary = service.Decide(
            ChatProtocolOutputMode.Auto,
            new[] { CreateFile("image.png", 4) },
            isFullSnapshot: false);
        var fullSnapshot = service.Decide(
            ChatProtocolOutputMode.Auto,
            new[] { CreateFile("App.xaml.cs", 1024) },
            isFullSnapshot: true);

        Assert(
            binary.Output == ChatProtocolOutputMode.Zip &&
            binary.Reason.Contains("image.png", StringComparison.Ordinal) &&
            fullSnapshot.Output == ChatProtocolOutputMode.Zip &&
            fullSnapshot.Reason.Contains("Snapshot", StringComparison.Ordinal),
            "AUTO verwendet ZIP für Nicht-Textdateien und vollständige Snapshots.");

        var explicitMarkdown = service.Decide(
            ChatProtocolOutputMode.Markdown,
            elevenSmallTextFiles,
            isFullSnapshot: true);
        var explicitZip = service.Decide(
            ChatProtocolOutputMode.Zip,
            new[] { CreateFile("Small.cs", 1) },
            isFullSnapshot: false);

        Assert(
            explicitMarkdown.Output == ChatProtocolOutputMode.Markdown &&
            explicitMarkdown.Reason.Contains("ausdrücklich", StringComparison.Ordinal) &&
            explicitZip.Output == ChatProtocolOutputMode.Zip &&
            explicitZip.Reason.Contains("ausdrücklich", StringComparison.Ordinal),
            "Ausdrückliches OUTPUT MARKDOWN oder ZIP hat Vorrang vor AUTO.");

        messages.Add("PASS: Zentrale OUTPUT-Entscheidung explizit / AUTO-Grenzen / Binärdatei / Vollsnapshot");
    }

    private static void TestSolutionOverview(string root, WorkspaceIndex index, ICollection<string> messages)
    {
        var workspace = WorkspaceProfileFactory.Create(root, DateTimeOffset.UtcNow);
        var git = new GitContextSummary(
            "feature/overview",
            "abc123",
            true,
            "## feature/overview");
        var overview = SolutionOverviewFormatter.Format(
            workspace,
            index,
            git);
        var projectMap = SolutionOverviewFormatter.FormatProjectMap(
            workspace,
            index,
            git,
            guidance: null);
        var fileIndex = SolutionOverviewFormatter.FormatFileIndex(
            workspace,
            index,
            git);

        Assert(
            overview.Contains("# Chat ABC · Solution Overview", StringComparison.Ordinal) &&
            overview.Contains("ChatABC.slnx", StringComparison.Ordinal) &&
            overview.Contains("ChatABC.csproj", StringComparison.Ordinal) &&
            overview.Contains("Views", StringComparison.Ordinal) &&
            overview.Contains("ViewModels/MainViewModel.cs", StringComparison.Ordinal) &&
            overview.Contains("feature/overview", StringComparison.Ordinal) &&
            !overview.Contains("SECRET=test", StringComparison.Ordinal),
            "Solution Overview enthält Ziel, Git-Basis, Projektdateien, Architektur und sichere indexierte Dateiübersicht.");

        Assert(
            projectMap.Contains("# Chat ABC · Project Map", StringComparison.Ordinal) &&
            projectMap.Contains("ChatABC.slnx", StringComparison.Ordinal) &&
            projectMap.Contains("ChatABC.csproj", StringComparison.Ordinal) &&
            projectMap.Contains("feature/overview", StringComparison.Ordinal) &&
            !projectMap.Contains("## Relevante Dateiübersicht", StringComparison.Ordinal) &&
            !projectMap.Contains("SECRET=test", StringComparison.Ordinal),
            "Project Map enthält Projektstruktur und Git-Ziel ohne gekürzten oder vollständigen Dateiinhaltsblock.");

        Assert(
            fileIndex.Contains("# Chat ABC · File Index", StringComparison.Ordinal) &&
            fileIndex.Contains($"Indexierte Dateien: {index.Files.Count}", StringComparison.Ordinal) &&
            index.Files.All(file =>
                fileIndex.Contains($"`{file.RelativePath}`", StringComparison.Ordinal)) &&
            !fileIndex.Contains("SECRET=test", StringComparison.Ordinal),
            "File Index listet alle sicheren indexierten Dateien ungekürzt.");

        messages.Add("PASS: Solution Overview / Project Map / vollständiger File Index");
    }

    private static async Task TestWorkspacePersistenceAndGuardAsync(
        string root,
        ICollection<string> messages)
    {
        var storePath = Path.Combine(root, ".selftest", "workspaces.v1.json");
        var store = new JsonWorkspaceStore(storePath);
        var profile = CreateTestWorkspace(root);
        var catalog = new WorkspaceCatalog(
            WorkspaceCatalog.CurrentSchemaVersion,
            profile.WorkspaceId,
            new[] { profile });

        await store.SaveAsync(catalog);
        var loaded = await store.LoadAsync();
        Assert(
            loaded.SchemaVersion == WorkspaceCatalog.CurrentSchemaVersion &&
            loaded.ActiveWorkspaceId == profile.WorkspaceId &&
            loaded.Workspaces.Single().RootPath == Path.GetFullPath(root),
            "Workspace-Persistenz erhält Schema, aktive ID und kanonischen Root-Pfad.");

        var json = await File.ReadAllTextAsync(storePath);
        Assert(
            json.Contains("\"schemaVersion\": 1", StringComparison.Ordinal) &&
            json.Contains(profile.WorkspaceId, StringComparison.Ordinal) &&
            !json.Contains("SECRET=test", StringComparison.Ordinal),
            "Workspace-Datei ist versioniert und enthält keinen Quellcode oder Secret-Inhalt.");

        var index = await new FileIndexService().BuildAsync(root);
        var guard = new WorkspaceGuard();
        guard.EnsureActiveWorkspace(profile, index);
        guard.EnsureFilesBelongToWorkspace(profile, new[] { index.Files.First() });

        try
        {
            guard.EnsureFilesBelongToWorkspace(profile, new[]
            {
                new WorkspaceFile(
                    Path.Combine(Path.GetDirectoryName(root)!, "Outside.cs"),
                    "Outside.cs",
                    "Outside.cs",
                    0)
            });
            throw new InvalidOperationException("Selbsttest fehlgeschlagen: Workspace Guard ließ eine fremde Datei zu.");
        }
        catch (InvalidOperationException exception) when (
            exception.Message.Contains("außerhalb", StringComparison.OrdinalIgnoreCase))
        {
        }

        var downloads = Path.Combine(root, "Downloads");
        Directory.CreateDirectory(downloads);
        var scriptPath = Path.Combine(downloads, "guarded.ps1");
        await File.WriteAllTextAsync(
            scriptPath,
            $"# ChatABC-WorkspaceId: {profile.WorkspaceId}\n" +
            $"# ChatABC-WorkspaceRoot: {profile.RootPath}\n" +
            "# ChatABC-Branch: feature/workspace-guard\n" +
            "Write-Host 'guarded'");
        var parser = new ExecScriptParser(downloads);
        var scriptCommand = $"{ExecScriptParser.AddressMarker}\npowershell.exe -NoProfile -ExecutionPolicy Bypass -File \"{scriptPath}\"";
        Assert(
            parser.TryParse(scriptCommand, out var request, out _) &&
            request?.ExpectedWorkspaceId == profile.WorkspaceId &&
            request.ExpectedWorkspaceRoot == profile.RootPath &&
            request.ExpectedBranch == "feature/workspace-guard",
            "Exec-Script-Parser liest den Workspace-Zielvertrag aus Kommentaren.");

        var git = new GitContextSummary("feature/workspace-guard", "abc123", false, "## feature/workspace-guard");
        Assert(
            request is not null && guard.TryValidateScriptTarget(request, profile, git, out _),
            "Workspace Guard akzeptiert nur den passenden Workspace-Zielvertrag.");
        Assert(
            request is not null && !guard.TryValidateScriptTarget(
                request with { ExpectedWorkspaceId = "ABC-FALSCH" },
                profile,
                git,
                out _),
            "Workspace Guard blockiert eine abweichende Workspace-ID.");
        Assert(
            request is not null && !guard.TryValidateScriptTarget(
                request with { ExpectedBranch = "main" },
                profile,
                new GitContextSummary("main", "abc123", false, "## main"),
                out _),
            "Workspace Guard blockiert scharfe Skriptstarts auf main.");

        var noGitRoot = Path.Combine(root, "NoGitWorkspace");
        Directory.CreateDirectory(noGitRoot);
        var noGitProfile = new WorkspaceProfile(
            "ABC-NOGIT-GUARD",
            "No Git Guard",
            noGitRoot,
            Path.Combine(noGitRoot, "NoGit.txt"),
            "no-git-guard",
            DateTimeOffset.UtcNow);

        Assert(
            request is not null && guard.TryValidateScriptTarget(
                request with
                {
                    ExpectedWorkspaceId = noGitProfile.WorkspaceId,
                    ExpectedWorkspaceRoot = noGitProfile.RootPath,
                    ExpectedBranch = "(kein Git-Repository)"
                },
                noGitProfile,
                null,
                out _),
            "Workspace Guard akzeptiert '(kein Git-Repository)' für einen Non-Git-Workspace.");

        Assert(
            request is not null && !guard.TryValidateScriptTarget(
                request with
                {
                    ExpectedWorkspaceId = noGitProfile.WorkspaceId,
                    ExpectedWorkspaceRoot = noGitProfile.RootPath,
                    ExpectedBranch = "feature/workspace-guard"
                },
                noGitProfile,
                null,
                out _),
            "Workspace Guard verlangt beim Non-Git-Workspace den expliziten Non-Git-Branchmarker.");

        Assert(
            request is not null && !guard.TryValidateScriptTarget(
                request with
                {
                    ExpectedWorkspaceId = noGitProfile.WorkspaceId,
                    ExpectedWorkspaceRoot = Path.Combine(noGitProfile.RootPath, "Falsch"),
                    ExpectedBranch = "(kein Git-Repository)"
                },
                noGitProfile,
                null,
                out _),
            "Workspace Guard hält den Workspace-Root auch beim Non-Git-Workspace als harte Sicherheitsgrenze.");

        var duplicateNewer = new WorkspaceProfile(
            "ABC-DUP-NEW",
            "Demo",
            profile.RootPath,
            profile.PreferredSolutionPath,
            profile.WorkspaceKey,
            DateTimeOffset.UtcNow.AddMinutes(1));
        var duplicateOlder = new WorkspaceProfile(
            "ABC-DUP-OLD",
            "Demo alt",
            Path.Combine(Path.GetTempPath(), "ChatABC-Duplicate-Other-Root"),
            profile.PreferredSolutionPath,
            profile.WorkspaceKey,
            DateTimeOffset.UtcNow);
        var normalizedWorkspaces = MainViewModel.NormalizeWorkspaces(new[]
        {
            duplicateOlder,
            duplicateNewer,
            profile
        });
        Assert(
            normalizedWorkspaces.Count == 1 &&
            normalizedWorkspaces[0].WorkspaceId == duplicateNewer.WorkspaceId,
            "Workspace-Normalisierung entfernt fachliche Duplikate nach WorkspaceKey auch bei unterschiedlichen Root-Pfaden und behält den zuletzt verwendeten Eintrag.");

        messages.Add("PASS: Workspace-Persistenz Schema v1 / stabile ID / Root- und Script-Guard / Duplikat-Normalisierung");
    }

    private static void TestParser(ICollection<string> messages)
    {
        var requests = new FileRequestParser().Parse(
            "1. `src/Controls/XDataGrid.cs`\n" +
            "2) My Folder/Feature File.cs\n" +
            "- Feature #1/HashFile.cs\n" +
            "- Program.cs\n" +
            "https://example.com/file.cs\n" +
            "openai.com");

        AssertContains(requests, "src/Controls/XDataGrid.cs", "Parser erkennt Backticks und nummerierte Liste.");
        AssertContains(requests, "My Folder/Feature File.cs", "Parser erkennt Pfade mit Leerzeichen.");
        AssertContains(requests, "Feature #1/HashFile.cs", "Parser erkennt Pfade mit #.");
        AssertContains(requests, "Program.cs", "Parser erkennt Dateinamen allein.");
        Assert(!requests.Any(request => request.Contains("example.com", StringComparison.OrdinalIgnoreCase) ||
                                        request.Equals("file.cs", StringComparison.OrdinalIgnoreCase) ||
                                        request.Equals("openai.com", StringComparison.OrdinalIgnoreCase)),
            $"Parser ignoriert URLs und Domains. Erkannt: {string.Join(", ", requests)}");

        var dottedFolderRequests = new FileRequestParser().Parse("src/AGW.Core/AGW.Core.csproj");
        Assert(
            dottedFolderRequests.Count == 1 &&
            dottedFolderRequests[0].Equals("src/AGW.Core/AGW.Core.csproj", StringComparison.OrdinalIgnoreCase) &&
            !dottedFolderRequests.Contains("AGW.Core", StringComparer.OrdinalIgnoreCase) &&
            !dottedFolderRequests.Contains("Core.csproj", StringComparer.OrdinalIgnoreCase),
            $"Parser behandelt gepunktete Ordner und Dateinamen nicht zusätzlich als Teiltreffer. Erkannt: {string.Join(", ", dottedFolderRequests)}");

        var hyphenatedPathRequests = new FileRequestParser().Parse(
            "Guidance/general-development-quality.v1.md");
        Assert(
            hyphenatedPathRequests.Count == 1 &&
            hyphenatedPathRequests[0].Equals(
                "Guidance/general-development-quality.v1.md",
                StringComparison.OrdinalIgnoreCase) &&
            !hyphenatedPathRequests.Contains(
                "development-quality.v1.md",
                StringComparer.OrdinalIgnoreCase),
            $"Parser erzeugt aus Bindestrich-Dateinamen keine Teiltreffer. Erkannt: {string.Join(", ", hyphenatedPathRequests)}");

        var hyphenatedBareRequests = new FileRequestParser().Parse(
            "general-development-quality.v1.md");
        Assert(
            hyphenatedBareRequests.Count == 1 &&
            hyphenatedBareRequests[0].Equals(
                "general-development-quality.v1.md",
                StringComparison.OrdinalIgnoreCase),
            $"Parser erkennt einen vollständigen Bindestrich-Dateinamen weiterhin als Einzeldatei. Erkannt: {string.Join(", ", hyphenatedBareRequests)}");

        var spacedBareRequests = new FileRequestParser().Parse(
            "Peterchens Mondfahrt.cs");
        Assert(
            spacedBareRequests.Count == 1 &&
            spacedBareRequests[0].Equals(
                "Peterchens Mondfahrt.cs",
                StringComparison.OrdinalIgnoreCase) &&
            !spacedBareRequests.Contains(
                "Mondfahrt.cs",
                StringComparer.OrdinalIgnoreCase),
            $"Parser behandelt einen vollständigen Dateinamen mit Leerzeichen als genau einen Request-Pfad. Erkannt: {string.Join(", ", spacedBareRequests)}");

        messages.Add("PASS: Parser-Sonderfälle / URL-Filter / gepunktete Ordner / Bindestrich- und Leerzeichen-Dateinamen");
    }

    private static void TestClipboardRequestDetector(ICollection<string> messages)
    {
        var detector = new ClipboardRequestDetector(new FileRequestParser());

        const string naturalRequest =
            "Benötigt:\n" +
            "- Views/MainView.xaml\n" +
            "- ViewModels/MainViewModel.cs";
        Assert(
            !detector.TryDetect(
                naturalRequest,
                out var naturalPaths,
                out var naturalReason) &&
            naturalPaths.Count == 0 &&
            naturalReason is null,
            "Natürliche Dateilisten ohne CHAT-ABC-REQUEST werden vollständig ignoriert.");

        Assert(
            !detector.TryDetect(
                "Views/MainView.xaml",
                out _),
            "Ein einzelner normaler Dateipfad darf keinen Chat-ABC-Request auslösen.");

        Assert(
            !detector.TryDetect(
                "project-map.md\nfile-index.md",
                out _),
            "Normale Dateinamen im Clipboard werden nicht als implizite Dateianforderung übernommen.");

        Assert(
            !detector.TryDetect(
                "https://example.com/file.cs",
                out _),
            "Normale URLs im Clipboard werden ignoriert.");

        const string embeddedRequestDocumentation =
            "# Dokumentation\n\n" +
            "Beispiel:\n" +
            "CHAT-ABC-REQUEST: CURRENT-FILES\n" +
            "Views/MainView.xaml";
        Assert(
            !ClipboardRequestDetector.IsExplicitlyAddressed(embeddedRequestDocumentation) &&
            !detector.TryDetect(embeddedRequestDocumentation, out _),
            "Ein nur in normaler Dokumentation eingebetteter CHAT-ABC-REQUEST adressiert Chat ABC nicht.");

        const string fencedRequestExample =
            "```text\n" +
            "CHAT-ABC-REQUEST: CURRENT-FILES\n" +
            "Views/MainView.xaml\n" +
            "```";
        Assert(
            !ClipboardRequestDetector.IsExplicitlyAddressed(fencedRequestExample) &&
            !detector.TryDetect(fencedRequestExample, out _),
            "Ein Request-Beispiel in einem Markdown-Codeblock adressiert Chat ABC nicht.");

        const string embeddedExecExample =
            "PowerShell-Beispiel für die Dokumentation:\n" +
            "CHAT-ABC-EXEC-SCRIPT:\n" +
            "powershell -File C:\\Temp\\demo.ps1";
        Assert(
            !ClipboardRequestDetector.IsExplicitlyAddressed(embeddedExecExample),
            "Ein nur in normalem Text eingebetteter Exec-Script-Marker adressiert Chat ABC nicht.");

        Assert(
            ClipboardRequestDetector.IsExplicitlyAddressed(
                "\n  CHAT-ABC-REQUEST: CURRENT-FILES\nViews/MainView.xaml") &&
            ClipboardRequestDetector.IsExplicitlyAddressed(
                "\r\nCHAT-ABC-EXEC-SCRIPT:\r\npowershell -File C:\\Temp\\demo.ps1"),
            "Nur der erste relevante Clipboard-Inhalt bestimmt die explizite Adressierung.");

        const string explicitRequest =
            "CHAT-ABC-REQUEST: CURRENT-FILES\n" +
            "Views/MainView.xaml\n" +
            "ViewModels/MainViewModel.cs\n" +
            "OUTPUT: MARKDOWN";
        Assert(
            detector.TryDetect(
                explicitRequest,
                out var explicitPaths) &&
            explicitPaths.Count == 2 &&
            explicitPaths.Contains(
                "Views/MainView.xaml",
                StringComparer.OrdinalIgnoreCase) &&
            explicitPaths.Contains(
                "ViewModels/MainViewModel.cs",
                StringComparer.OrdinalIgnoreCase),
            "Nur ein explizit adressiertes CURRENT-FILES wird als Dateianforderung erkannt.");

        var oversizedNaturalList = string.Join(
            '\n',
            Enumerable.Range(
                    1,
                    ClipboardRequestDetector.MaximumRequestedPaths + 1)
                .Select(index => $"Views/File{index}.xaml"));
        Assert(
            !detector.TryDetect(
                oversizedNaturalList,
                out _,
                out var oversizedNaturalReason) &&
            oversizedNaturalReason is null,
            "Auch große normale Dateilisten werden ohne Chat-ABC-Marker still ignoriert.");

        var oversizedExplicitRequest =
            "CHAT-ABC-REQUEST: CURRENT-FILES\n" +
            oversizedNaturalList;
        Assert(
            !detector.TryDetect(
                oversizedExplicitRequest,
                out _,
                out var oversizedExplicitReason) &&
            oversizedExplicitReason?.Contains(
                "mehr als",
                StringComparison.Ordinal) == true,
            "Explizite Chat-ABC-Dateianforderungen behalten die Verweisobergrenze.");

        const string contextPackage =
            "# Chat ABC Context Package\n\n" +
            "## Dateimanifest\n\n" +
            "SHA-256\n\n" +
            "## Dateien\n\n" +
            "Original request:\n" +
            "CHAT-ABC-REQUEST: CURRENT-FILES\n" +
            "Views/MainView.xaml";
        Assert(
            !detector.TryDetect(
                contextPackage,
                out _,
                out var contextReason) &&
            contextReason is null,
            "Ein Chat-ABC-Kontextpaket mit nur eingebettetem Request wird bereits an der Adressgrenze still ignoriert.");

        Assert(
            detector.TryDetect(
                explicitRequest,
                out _),
            "Derselbe explizite Request darf bei einem neuen Copy-Vorgang erneut erkannt werden.");

        var sequenceTracker = new ClipboardSequenceTracker();
        Assert(
            sequenceTracker.IsNew(100),
            "Clipboard Bongo akzeptiert einen neuen Clipboard-Vorgang.");
        sequenceTracker.MarkProcessed(100);
        Assert(
            !sequenceTracker.IsNew(100),
            "Unveränderte Clipboard-Sequenz löst nicht erneut aus.");
        Assert(
            sequenceTracker.IsNew(101),
            "Ein erneuter Copy-Vorgang mit identischem Text wird akzeptiert.");

        messages.Add(
            "PASS: Clipboard Bongo verarbeitet nur am ersten relevanten Inhalt explizit adressierte CHAT-ABC-REQUESTs/EXEC-SCRIPTs / eingebettete Beispiele und normale Clipboard-Inhalte bleiben unangetastet / Großkopie-Schutz / Copy-Sequenz");
    }

    private static void TestClipboardMonitorRetries(ICollection<string> messages)
    {
        uint sequenceNumber = 100;
        var clipboard = new ScriptedClipboardService();
        var diagnostics = new List<string>();
        var received = new List<ClipboardTextChangedEventArgs>();
        using var monitor = new ClipboardMonitorService(
            clipboard,
            () => sequenceNumber,
            diagnostics.Add,
            maximumReadAttempts: 3);
        monitor.TextChanged += (_, eventArgs) => received.Add(eventArgs);
        monitor.Start();

        sequenceNumber = 101;
        clipboard.Enqueue(() => null);
        clipboard.Enqueue(() => "erster Blick leer, zweiter Blick Text");
        monitor.ProcessClipboardChange();
        Assert(received.Count == 0, "Erster leerer Leseversuch verwirft die Sequenz nicht.");
        monitor.ProcessClipboardChange();
        Assert(received.Count == 1 && received[0].SequenceNumber == 101,
            "Zweiter erfolgreicher Leseversuch löst genau ein Ereignis aus.");
        monitor.ProcessClipboardChange();
        Assert(received.Count == 1, "Eine unveränderte Sequenz löst kein zweites Ereignis aus.");

        sequenceNumber = 102;
        clipboard.Enqueue(() => "erster Blick leer, zweiter Blick Text");
        monitor.ProcessClipboardChange();
        Assert(received.Count == 2 && received[1].SequenceNumber == 102,
            "Ein neuer Copy-Vorgang mit identischem Text löst erneut genau ein Ereignis aus.");

        sequenceNumber = 103;
        clipboard.Enqueue(() => throw new ExternalException("Clipboard vorübergehend belegt"));
        clipboard.Enqueue(() => "nach COM-Fehler lesbar");
        monitor.ProcessClipboardChange();
        monitor.ProcessClipboardChange();
        Assert(received.Count == 3 && received[2].SequenceNumber == 103,
            "Ein vorübergehender Clipboard-/COM-Fehler wird begrenzt wiederholt und danach zugestellt.");

        sequenceNumber = 104;
        clipboard.Enqueue(() => null);
        clipboard.Enqueue(() => string.Empty);
        clipboard.Enqueue(() => "   ");
        var readsBeforeEmpty = clipboard.ReadCount;
        monitor.ProcessClipboardChange();
        monitor.ProcessClipboardChange();
        monitor.ProcessClipboardChange();
        monitor.ProcessClipboardChange();
        Assert(
            clipboard.ReadCount - readsBeforeEmpty == 3 &&
            received.Count == 3 &&
            diagnostics.Any(message => message.Contains("keinen Text", StringComparison.Ordinal)),
            "Dauerhaft leerer oder Nicht-Text-Inhalt endet nach der begrenzten Versuchszahl.");

        sequenceNumber = 105;
        clipboard.Enqueue(() =>
        {
            sequenceNumber = 106;
            return "veraltete Sequenz";
        });
        clipboard.Enqueue(() => "aktuelle Sequenz");
        monitor.ProcessClipboardChange();
        Assert(received.Count == 3, "Eine während des Lesens veraltete Sequenz wird nicht zugestellt.");
        monitor.ProcessClipboardChange();
        Assert(received.Count == 4 && received[3].SequenceNumber == 106 && received[3].Text == "aktuelle Sequenz",
            "Eine neuere Sequenz erhält während eines Retries Vorrang.");

        sequenceNumber = 107;
        clipboard.Enqueue(() => null);
        monitor.ProcessClipboardChange();
        var readsBeforeStop = clipboard.ReadCount;
        monitor.Stop();
        clipboard.Enqueue(() => "darf nach Stop nicht gelesen werden");
        monitor.ProcessClipboardChange();
        Assert(clipboard.ReadCount == readsBeforeStop && !monitor.IsRunning,
            "Stop beendet ausstehende und weitere Leseversuche.");

        monitor.Start();
        monitor.ProcessClipboardChange();
        Assert(clipboard.ReadCount == readsBeforeStop,
            "Erneutes Starten behandelt den bereits vorhandenen Clipboard-Inhalt nicht als neu.");
        sequenceNumber = 108;
        monitor.ProcessClipboardChange();
        Assert(monitor.IsRunning && received.Count == 5 && received[4].SequenceNumber == 108,
            "Nach erneutem Start wird der nächste echte Copy-Vorgang wieder erkannt.");

        uint receiverSequence = 200;
        var receiverClipboard = new ScriptedClipboardService();
        var receiverDiagnostics = new List<string>();
        using var receiverMonitor = new ClipboardMonitorService(
            receiverClipboard,
            () => receiverSequence,
            receiverDiagnostics.Add,
            maximumReadAttempts: 2);
        var healthyReceiverCalls = 0;
        receiverMonitor.TextChanged += (_, _) => throw new InvalidOperationException("Empfängerfehler");
        receiverMonitor.TextChanged += (_, _) => healthyReceiverCalls++;
        receiverMonitor.Start();
        receiverSequence = 201;
        receiverClipboard.Enqueue(() => "Empfängertest");
        receiverMonitor.ProcessClipboardChange();
        Assert(
            healthyReceiverCalls == 1 &&
            receiverDiagnostics.Any(message => message.Contains("TextChanged-Empfänger", StringComparison.Ordinal)),
            "Empfängerfehler werden getrennt diagnostiziert und nicht als Clipboard-Lesefehler verschluckt.");

        messages.Add("PASS: Clipboard-Monitor Retry / Sequenzvorrang / Stop-Start / Empfängerdiagnose");
    }

    private static void TestClipboardBongoStartup(string root, ICollection<string> messages)
    {
        var clipboardMonitor = new StubClipboardMonitorService();
        var processTime = new DateTimeOffset(2026, 8, 2, 10, 0, 0, TimeSpan.FromHours(2));
        using var viewModel = new MainViewModel(
            new FileRequestParser(),
            new FileIndexService(),
            new FileRequestResolver(),
            new StubClipboardService(),
            new WorkspaceDialogService(),
            new MemoryWorkspaceStore(),
            new WorkspaceGuard(),
            new ContextExportService(
                new ContextDocumentBuilder(),
                gitStatusService: new StubGitStatusService(
                    new GitContextSummary("test", "abc123", false, "## test"))),
            new StubAppDialogService(),
            new StubAudioService(),
            new StubGitStatusService(new GitContextSummary("test", "abc123", false, "## test")),
            clipboardMonitor,
            new ClipboardRequestDetector(new FileRequestParser()),
            new ExecScriptParser(root),
            new StubExecScriptPromptService(),
            new ExecScriptExecutionService(
                new ImmediateExecScriptLauncher(
                    new ExecScriptProcessResult(true, 0, null, processTime, processTime)),
                new StubDebugExecutableLocator(null)),
            new StubExecScriptResultDialogService(),
            new StubApplicationLauncher());

        Assert(
            clipboardMonitor.IsRunning &&
            clipboardMonitor.StartCount == 1 &&
            viewModel.IsClipboardBongoEnabled &&
            viewModel.ClipboardBongoButtonText == "Clipboard Bongo ausschalten",
            "Clipboard Bongo startet aktiv und Banane zeigt den aktiven Zustand.");

        viewModel.ToggleClipboardBongoCommand.Execute(null);
        Assert(!clipboardMonitor.IsRunning && !viewModel.IsClipboardBongoEnabled,
            "Clipboard Bongo lässt sich nach dem automatischen Start ausschalten.");
        viewModel.ToggleClipboardBongoCommand.Execute(null);
        Assert(clipboardMonitor.IsRunning && viewModel.IsClipboardBongoEnabled && clipboardMonitor.StartCount == 2,
            "Clipboard Bongo lässt sich anschließend wieder einschalten.");
        messages.Add("PASS: Clipboard Bongo beim Programmstart aktiv / Banana-Toggle synchron");
    }

    private static async Task TestUnifiedBananaWorkflowAsync(string root, ICollection<string> messages)
    {
        var request = "CHAT-ABC-REQUEST: CURRENT-FILES\nViews/MainView.xaml\nViewModels/MainViewModel.cs\ndocs/Guide.md";
        var wrongWorkspace = Path.Combine(root, "WrongWorkspace");
        Directory.CreateDirectory(wrongWorkspace);
        await File.WriteAllTextAsync(Path.Combine(wrongWorkspace, "Other.txt"), "unrelated");

        var workspaceDialog = new ScriptedWorkspaceDialogService();
        var clipboard = new StubClipboardService();
        var monitor = new StubClipboardMonitorService();
        var resolver = new CountingFileRequestResolver();
        var prompt = new StubExecScriptPromptService();
        var launcher = new ImmediateExecScriptLauncher(
            new ExecScriptProcessResult(
                true,
                0,
                null,
                DateTimeOffset.UtcNow,
                DateTimeOffset.UtcNow));
        var downloads = Path.Combine(root, "Downloads");
        Directory.CreateDirectory(downloads);

        using var viewModel = CreateWorkflowViewModel(
            root,
            downloads,
            workspaceDialog,
            clipboard,
            monitor,
            resolver,
            prompt,
            launcher);
        var toasts = new List<AppToast>();
        viewModel.ToastRequested += (_, toast) => toasts.Add(toast);

        workspaceDialog.Enqueue(root);
        viewModel.ShowCoconutCommand.Execute(null);
        await viewModel.ChooseWorkspaceCommand.ExecuteAsync(null);
        Assert(
            viewModel.SelectedSection == MainSection.Coconut &&
            viewModel.WorkspacePath == Path.GetFullPath(root),
            "Manuelle Workspace-Auswahl lädt den Workspace ohne überraschenden Seitenwechsel.");

        monitor.RaiseAddressed(viewModel, 1, request);
        await WaitUntilAsync(
            () => !viewModel.IsBusy && viewModel.RequestedFiles.Count == 3 && resolver.CallCount == 3,
            "Automatisch erkannte Dateianforderung wurde nicht verarbeitet.");
        Assert(
            viewModel.SelectedSection == MainSection.Banana &&
            viewModel.FoundCount == 3 &&
            !viewModel.HasPendingClipboardRequest &&
            viewModel.RequestPreview == "3 Dateiverweise aus der Zwischenablage verarbeitet." &&
            viewModel.ClipboardBongoStatus.Contains("3 Verweis(e) verarbeitet", StringComparison.Ordinal) &&
            viewModel.CopyContextCommand.CanExecute(null) &&
            viewModel.ExportContextCommand.CanExecute(null) &&
            viewModel.ClearRequestCommand.CanExecute(null),
            "Automatische Erkennung öffnet Banane, löst alle Dateien genau einmal auf und aktiviert nur passende Aktionen.");
        var automaticMarkdownPath = clipboard.FilePath
            ?? throw new InvalidOperationException(
                "Eindeutige sichere Treffer haben keinen Markdown-Dateipfad geliefert.");
        Assert(
            File.Exists(automaticMarkdownPath) &&
            automaticMarkdownPath.EndsWith(
                ".chatabc.context.md",
                StringComparison.OrdinalIgnoreCase) &&
            clipboard.Text is null,
            "Eindeutige sichere Treffer legen den fertigen Kontext automatisch als echte Markdown-Datei ins Clipboard.");
        Assert(
            toasts.Count == 0 &&
            clipboard.FilePath == automaticMarkdownPath &&
            File.Exists(automaticMarkdownPath),
            "Routine-CURRENT-FILES bleibt ohne Erkannt-/Erfolg-Ballon; das Clipboard-Ergebnis ist nach Abschluss direkt verfügbar.");

        await Task.Delay(100);
        Assert(
            resolver.CallCount == 3,
            "Die eigene dateibasierte Kontextausgabe löst keine Clipboard-Schleife aus.");

        monitor.RaiseAddressed(viewModel, 3, request);
        await WaitUntilAsync(
            () => !viewModel.IsBusy && resolver.CallCount == 6,
            "Identische neue Clipboard-Anforderung wurde nicht erneut verarbeitet.");
        Assert(viewModel.RequestedFiles.Count == 3, "Identischer neuer Copy-Vorgang ersetzt Ergebnisse ohne Duplikate.");

        viewModel.ClearRequestCommand.Execute(null);
        Assert(
            viewModel.RequestedFiles.Count == 0 &&
            !viewModel.HasResults &&
            !viewModel.HasPendingClipboardRequest &&
            viewModel.RequestPreview == "Kopiere eine Dateianforderung aus dem Chat." &&
            viewModel.ClipboardBongoStatus.Contains("wartet", StringComparison.Ordinal) &&
            !viewModel.CopyContextCommand.CanExecute(null) &&
            !viewModel.ExportContextCommand.CanExecute(null) &&
            !viewModel.ClearRequestCommand.CanExecute(null),
            "Leeren setzt Anforderung, Ergebnisse, ausstehende Daten und Status vollständig zurück und deaktiviert leere Aktionen.");

        monitor.RaiseAddressed(viewModel, 3, request);
        await WaitUntilAsync(
            () => !viewModel.IsBusy && resolver.CallCount == 9 && viewModel.RequestedFiles.Count == 3,
            "Gleiche Anforderung wurde nach Leeren nicht erneut verarbeitet.");

        viewModel.ShowCoconutCommand.Execute(null);
        workspaceDialog.Enqueue(wrongWorkspace);
        await viewModel.ChooseWorkspaceCommand.ExecuteAsync(null);
        Assert(
            viewModel.SelectedSection == MainSection.Coconut &&
            viewModel.FoundCount == 0 &&
            viewModel.MissingCount == 3 &&
            viewModel.DetectionHeadline == "Keine eindeutige Datei gefunden" &&
            viewModel.DetectionSummary == "0 gefunden · 0 mehrdeutig · 3 nicht gefunden" &&
            !viewModel.DetectionSummary.Contains("Möglicherweise", StringComparison.Ordinal) &&
            !viewModel.CopyContextCommand.CanExecute(null) &&
            !viewModel.ExportContextCommand.CanExecute(null) &&
            viewModel.ClearRequestCommand.CanExecute(null),
            "Komplett fehlende Treffer werden einmal im Workspace-Warnbereich angezeigt und deaktivieren den Export.");

        workspaceDialog.Enqueue(root);
        await viewModel.ChooseWorkspaceCommand.ExecuteAsync(null);
        Assert(
            viewModel.SelectedSection == MainSection.Coconut && viewModel.FoundCount == 3,
            "Workspace-Wechsel löst die bestehende Anforderung sofort neu auf und wahrt die aktuelle Seite.");

        viewModel.ClearRequestCommand.Execute(null);
        clipboard.Text = request.Replace("CHAT-ABC-REQUEST: CURRENT-FILES", $"CHAT-ABC-REQUEST: CURRENT-FILES\nWORKSPACE-ID: {viewModel.WorkspaceId}", StringComparison.Ordinal);
        await viewModel.PasteFromClipboardCommand.ExecuteAsync(null);
        await WaitUntilAsync(() => !viewModel.IsBusy && viewModel.FoundCount == 3, "Manueller adressierter Request wurde nicht verarbeitet.");
        Assert(
            viewModel.SelectedSection == MainSection.Banana &&
            viewModel.FoundCount == 3 &&
            viewModel.CopyContextCommand.CanExecute(null) &&
            viewModel.ClipboardBongoStatus.Contains("3 Verweis(e) verarbeitet", StringComparison.Ordinal),
            "Manuelles Einfügen bleibt als Fallback vollständig funktionsfähig und aktualisiert Status und Aktionen.");

        var resolverCallsBeforeMixedOutput = resolver.CallCount;
        var toastsBeforeMixedOutput = toasts.Count;
        var sectionBeforeMixedOutput = viewModel.SelectedSection;
        const string mixedConsoleOutput =
            "## codex/07-solution-bongo\n" +
            " M Views/MainView.xaml\n" +
            " M ViewModels/MainViewModel.cs\n" +
            "* codex/07-solution-bongo 49876ed Fix parser requests\n" +
            "  main 49876ed [origin/main] Fix parser requests\n" +
            "origin https://github.com/example/demo.git (fetch)";

        monitor.RaiseAddressed(viewModel, 20, mixedConsoleOutput);
        await Task.Delay(100);
        Assert(
            resolver.CallCount == resolverCallsBeforeMixedOutput &&
            toasts.Count == toastsBeforeMixedOutput &&
            viewModel.SelectedSection == sectionBeforeMixedOutput,
            "Gemischte Git-/Konsolenausgabe wird vom Clipboard Bongo vollständig ignoriert.");

        viewModel.ClearRequestCommand.Execute(null);
        const string naturalRequestWithMention =
            "Hinweis README.md, benötigt werden:\n" +
            "- Views/MainView.xaml\n" +
            "- ViewModels/MainViewModel.cs";
        var resolverCallsBeforeNaturalRequest = resolver.CallCount;
        var toastsBeforeNaturalRequest = toasts.Count;
        var sectionBeforeNaturalRequest = viewModel.SelectedSection;

        monitor.RaiseAddressed(viewModel, 21, naturalRequestWithMention);
        await Task.Delay(100);

        Assert(
            resolver.CallCount == resolverCallsBeforeNaturalRequest &&
            viewModel.RequestedFiles.Count == 0 &&
            !viewModel.HasPendingClipboardRequest &&
            toasts.Count == toastsBeforeNaturalRequest &&
            viewModel.SelectedSection == sectionBeforeNaturalRequest,
            "Natürliche Dateilisten ohne CHAT-ABC-REQUEST werden vom Clipboard Bongo vollständig ignoriert.");

        var scriptPath = Path.Combine(downloads, "workflow-test.ps1");
        await File.WriteAllTextAsync(scriptPath,
            $"# ChatABC-WorkspaceId: {viewModel.WorkspaceId}\n# ChatABC-WorkspaceRoot: {viewModel.WorkspacePath}\n# ChatABC-Branch: test\nWrite-Host 'test'");
        var toastCountBeforeExec = toasts.Count;
        monitor.RaiseAddressed(viewModel,
            4,
            $"powershell.exe -NoProfile -ExecutionPolicy Bypass -File \"{scriptPath}\"");
        Assert(
            prompt.ShowCount == 0 &&
            launcher.CallCount == 0 &&
            toasts.Count == toastCountBeforeExec,
            "Nicht adressierte PowerShell-Startzeilen werden vollständig ignoriert.");

        monitor.RaiseAddressed(viewModel,
            5,
            $"{ExecScriptParser.AddressMarker}\npowershell.exe -NoProfile -ExecutionPolicy Bypass -File \"{scriptPath}\"");

        Assert(
            prompt.ShowCount == 0 &&
            launcher.CallCount == 0 &&
            toasts.Count == toastCountBeforeExec + 1,
            "Exec-Script-Erkennung öffnet kein Popup und startet niemals automatisch.");

        var execToast = toasts[^1];
        Assert(
            execToast.Title == "Chat ABC · Exec Script bereit" &&
            execToast.Message.Contains(
                "Hier klicken, um den Start zu prüfen.",
                StringComparison.Ordinal) &&
            execToast.ClickAction is not null,
            "Exec-Script-Erkennung erzeugt einen anklickbaren Prüf-Toast.");

        execToast.ClickAction!();
        Assert(
            prompt.ShowCount == 1 &&
            launcher.CallCount == 0,
            "Erst der bewusste Exec-Toast-Klick öffnet den vorhandenen Prompt; gestartet wird weiterhin nichts.");

        var cancelDialog = new ScriptedWorkspaceDialogService();
        var cancelMonitor = new StubClipboardMonitorService();
        var cancelResolver = new CountingFileRequestResolver();
        using var cancelViewModel = CreateWorkflowViewModel(
            root,
            downloads,
            cancelDialog,
            new StubClipboardService(),
            cancelMonitor,
            cancelResolver,
            new StubExecScriptPromptService(),
            launcher);
        cancelDialog.Enqueue(null);
        cancelMonitor.Raise(1, request);
        await Task.Delay(50);
        Assert(!cancelViewModel.HasPendingClipboardRequest && cancelViewModel.RequestedFiles.Count == 0 && cancelResolver.CallCount == 0,
            "Ohne aktiven Workspace wird ein Clipboard-Request vollständig still ignoriert.");

        viewModel.Dispose();
        cancelDialog.Enqueue(root);
        cancelDialog.Enqueue(root);
        await cancelViewModel.ChooseWorkspaceCommand.ExecuteAsync(null);
        // Discard the cancelled selection first; a fresh user action activates root.
        if (cancelViewModel.ActiveWorkspace is null) await cancelViewModel.ChooseWorkspaceCommand.ExecuteAsync(null);
        cancelMonitor.RaiseAddressed(cancelViewModel, 2, request);
        await WaitUntilAsync(() => !cancelViewModel.IsBusy && cancelViewModel.FoundCount == 3, "Adressierter Request nach Aktivierung fehlt.");
        Assert(
            cancelViewModel.FoundCount == 3 &&
            cancelResolver.CallCount == 3 &&
            !cancelViewModel.HasPendingClipboardRequest,
            "Nach expliziter Workspace-Auswahl wird ein frisch adressierter Request verarbeitet.");

        messages.Add("PASS: Einheitlicher Banana-Ablauf Auto/Manuell/Leeren/Workspace/Exec-Toast ohne Auto-Popup");
    }

    private static async Task TestProtocolOutputClipboardAsync(
        string root,
        ICollection<string> messages)
    {
        var downloads = Path.Combine(root, "ProtocolOutputDownloads");
        Directory.CreateDirectory(downloads);

        var dialog = new ScriptedWorkspaceDialogService();
        var clipboard = new StubClipboardService();
        var monitor = new StubClipboardMonitorService();
        using var viewModel = CreateWorkflowViewModel(
            root,
            downloads,
            dialog,
            clipboard,
            monitor,
            new CountingFileRequestResolver(),
            new StubExecScriptPromptService(),
            new ImmediateExecScriptLauncher(
                new ExecScriptProcessResult(
                    true,
                    0,
                    null,
                    DateTimeOffset.UtcNow,
                    DateTimeOffset.UtcNow)),
            gitStatusService: new NullGitStatusService());

        dialog.Enqueue(root);
        await viewModel.ChooseWorkspaceCommand.ExecuteAsync(null);

        var clipboardFileBeforeNormalCopy = clipboard.FilePath;
        const string normalClipboardText =
            "C:\\Temp\\eigene-arbeit\\Notizen.txt";
        clipboard.Text = normalClipboardText;
        monitor.RaiseAddressed(viewModel, 499, normalClipboardText);
        await Task.Delay(50);
        Assert(
            clipboard.FilePath == clipboardFileBeforeNormalCopy &&
            string.Equals(
                clipboard.Text,
                normalClipboardText,
                StringComparison.Ordinal) &&
            !viewModel.HasPendingClipboardRequest,
            "Normale Clipboard-Inhalte dürfen weder ersetzt noch als Chat-ABC-Anforderung übernommen werden.");

        const string wrongWorkspaceRequest =
            "CHAT-ABC-REQUEST: CURRENT-FILES\n" +
            "Models/Demo.cs\n" +
            "OUTPUT: MARKDOWN\n" +
            "WORKSPACE-ID: ABC-FALSCH";

        clipboard.Text = wrongWorkspaceRequest;
        monitor.RaiseAddressed(viewModel, 500, wrongWorkspaceRequest);
        await Task.Delay(50);

        Assert(
            viewModel.RequestedFiles.Count == 0 &&
            clipboard.Text == wrongWorkspaceRequest && clipboard.FilePath == clipboardFileBeforeNormalCopy &&
            !viewModel.HasPendingClipboardRequest,
            "Workspace-Mismatch bleibt vollständig still und verändert Clipboard oder Pending-State nicht.");

        const string zipRequest =
            "CHAT-ABC-REQUEST: CURRENT-FILES\n" +
            "Models/Demo.cs\n" +
            "Views/MainView.xaml\n" +
            "docs/Guide.md\n" +
            "OUTPUT: ZIP";

        monitor.RaiseAddressed(viewModel, 501, zipRequest);
        await WaitUntilAsync(
            () => !viewModel.IsBusy &&
                  clipboard.FileWithTextCount == 1,
            "OUTPUT ZIP wurde nicht als Datei mit Begleittext bereitgestellt.");

        var zipPath = clipboard.FilePath
            ?? throw new InvalidOperationException(
                "OUTPUT ZIP hat keinen ZIP-Pfad geliefert.");
        var companionPath = clipboard.CompanionFilePath
            ?? throw new InvalidOperationException(
                "OUTPUT ZIP hat keinen Begleitdateipfad geliefert.");

        Assert(
            File.Exists(zipPath) &&
            zipPath.EndsWith(
                ".chatabc.context.zip",
                StringComparison.OrdinalIgnoreCase) &&
            File.Exists(companionPath) &&
            companionPath.EndsWith(
                ".Begleittext.md",
                StringComparison.OrdinalIgnoreCase) &&
            clipboard.Text is null &&
            viewModel.ActivityText.Contains(
                "ZIP-Kontext",
                StringComparison.Ordinal),
            "OUTPUT ZIP legt ZIP und Begleit-Markdown als zwei echte Dateien ohne konkurrierendes Textformat ins Clipboard.");

        var companionText = await File.ReadAllTextAsync(companionPath);
        Assert(
            companionText.Contains(
                "Context Package als ZIP",
                StringComparison.Ordinal) &&
            companionText.Contains(
                "3 Originaldatei(en)",
                StringComparison.Ordinal),
            "Die Begleitdatei beschreibt ZIP-Inhalt und Dateianzahl.");

        using (var archive = ZipFile.OpenRead(zipPath))
        {
            Assert(
                archive.GetEntry("manifest.md") is not null &&
                archive.GetEntry("manifest.json") is not null &&
                archive.GetEntry("files/Models/Demo.cs") is not null &&
                archive.GetEntry("files/Views/MainView.xaml") is not null &&
                archive.GetEntry("files/docs/Guide.md") is not null,
                "Der integrierte OUTPUT-ZIP-Pfad enthält Manifeste und Originalpfade.");
        }

        const string markdownRequest =
            "CHAT-ABC-REQUEST: CURRENT-FILES\n" +
            "Models/Demo.cs\n" +
            "OUTPUT: MARKDOWN";

        monitor.RaiseAddressed(viewModel, 502, markdownRequest);
        await WaitUntilAsync(
            () => !viewModel.IsBusy &&
                  clipboard.FilePath is not null &&
                  clipboard.Text is null,
            "OUTPUT MARKDOWN wurde nicht als Markdown-Datei bereitgestellt.");

        var markdownPath = clipboard.FilePath
            ?? throw new InvalidOperationException(
                "OUTPUT MARKDOWN hat keinen Dateipfad geliefert.");
        Assert(
            File.Exists(markdownPath) &&
            markdownPath.EndsWith(
                ".chatabc.context.md",
                StringComparison.OrdinalIgnoreCase) &&
            (await File.ReadAllTextAsync(markdownPath)).Contains(
                markdownRequest,
                StringComparison.Ordinal) &&
            viewModel.ActivityText.Contains(
                "Markdown-Datei",
                StringComparison.Ordinal),
            "OUTPUT MARKDOWN legt eine echte Markdown-Datei mit vollständiger Originalanforderung ins Clipboard.");

        monitor.RaiseAddressed(viewModel,
            503,
            "CHAT-ABC-REQUEST: CURRENT-FILES\nModels/Demo.cs\nOUTPUT: PDF");
        await WaitUntilAsync(
            () => clipboard.FilePath?.EndsWith("ChatABC-Request-Error.md", StringComparison.OrdinalIgnoreCase) == true &&
                  !viewModel.IsBusy,
            "Ungültiges OUTPUT erzeugte keinen strukturierten Fehlerbericht.");

        Assert(
            viewModel.ActivityText.Contains(
                "Ungültiger OUTPUT-Wert",
                StringComparison.Ordinal),
            "Ungültiges OUTPUT wird vor Auflösung klar abgelehnt und als Fehlerbericht ausgegeben.");

        var filePathBeforeInvalid = clipboard.FilePath;
        var fileWithTextCountBeforeInvalid = clipboard.FileWithTextCount;

        const string smallAutoRequest =
            "CHAT-ABC-REQUEST: CURRENT-FILES\n" +
            "Models/Demo.cs\n" +
            "OUTPUT: AUTO";

        monitor.RaiseAddressed(viewModel, 504, smallAutoRequest);
        await WaitUntilAsync(
            () => !viewModel.IsBusy &&
                  clipboard.FilePath is not null &&
                  !string.Equals(
                      clipboard.FilePath,
                      filePathBeforeInvalid,
                      StringComparison.OrdinalIgnoreCase),
            "OUTPUT AUTO wurde bei einer kleinen Textdatei nicht als neue Markdown-Datei bereitgestellt.");

        var smallAutoPath = clipboard.FilePath
            ?? throw new InvalidOperationException(
                "OUTPUT AUTO hat keinen Markdown-Dateipfad geliefert.");
        Assert(
            File.Exists(smallAutoPath) &&
            smallAutoPath.EndsWith(
                ".chatabc.context.md",
                StringComparison.OrdinalIgnoreCase) &&
            clipboard.Text is null,
            "OUTPUT AUTO legt bei kleinem Textkontext eine echte Markdown-Datei ins Clipboard.");

        var autoPaths = string.Join(
            '\n',
            Enumerable.Range(0, 11)
                .Select(index => $"Services/Service{index:000}.cs"));

        monitor.RaiseAddressed(viewModel,
            505,
            $"CHAT-ABC-REQUEST: CURRENT-FILES\n{autoPaths}\nOUTPUT: AUTO");

        await WaitUntilAsync(
            () => !viewModel.IsBusy &&
                  clipboard.FileWithTextCount == fileWithTextCountBeforeInvalid + 1,
            "OUTPUT AUTO hat bei 11 Dateien nicht ZIP gewählt.");

        var autoZipPath = clipboard.FilePath
            ?? throw new InvalidOperationException(
                "OUTPUT AUTO hat keinen ZIP-Pfad geliefert.");
        var autoCompanionPath = clipboard.CompanionFilePath
            ?? throw new InvalidOperationException(
                "OUTPUT AUTO hat keinen Begleitdateipfad geliefert.");

        Assert(
            File.Exists(autoZipPath) &&
            File.Exists(autoCompanionPath) &&
            (await File.ReadAllTextAsync(autoCompanionPath)).Contains(
                "mehr als 10 Dateien",
                StringComparison.Ordinal),
            "AUTO-Entscheidung ist im echten Clipboard-Ablauf wirksam und in der Begleitdatei begründet.");

        const string partialRequest =
            "CHAT-ABC-REQUEST: CURRENT-FILES\n" +
            "Models/Demo.cs\n" +
            "Peterchens Mondfahrt.cs\n" +
            "OUTPUT: MARKDOWN";
        var fileWithTextCountBeforePartial = clipboard.FileWithTextCount;
        monitor.RaiseAddressed(viewModel, 506, partialRequest);
        await WaitUntilAsync(
            () => !viewModel.IsBusy &&
                  clipboard.FilePath is not null,
            "CURRENT-FILES-Teiltreffer hat kein ZIP geliefert.");
        var partialZipPath = clipboard.FilePath
            ?? throw new InvalidOperationException("Teiltreffer hat keinen ZIP-Pfad geliefert.");
        Assert(
            partialZipPath.EndsWith(".chatabc.context.zip", StringComparison.OrdinalIgnoreCase) &&
            clipboard.CompanionFilePath is null &&
            clipboard.FileWithTextCount == fileWithTextCountBeforePartial,
            "Teiltreffer legt genau das ZIP ins Clipboard; keine separate Begleitdatei.");

        using (var partialArchive = ZipFile.OpenRead(partialZipPath))
        {
            var resultEntry = partialArchive.GetEntry("result.md")
                ?? throw new InvalidOperationException(
                    "Teiltreffer-ZIP enthält keine result.md.");

            await using var resultStream = resultEntry.Open();
            using var resultReader = new StreamReader(resultStream);
            var embeddedResult = await resultReader.ReadToEndAsync();

            Assert(
                embeddedResult.Contains(
                    "CHAT-ABC-RESULT: CURRENT-FILES",
                    StringComparison.Ordinal) &&
                embeddedResult.Contains(
                    "FOUND: 1",
                    StringComparison.Ordinal) &&
                embeddedResult.Contains(
                    "MISSING: 1",
                    StringComparison.Ordinal) &&
                embeddedResult.Contains(
                    "Peterchens Mondfahrt.cs",
                    StringComparison.Ordinal),
                "Teiltreffer-ZIP enthält result.md mit derselben konkreten Missing-Rückmeldung.");
        }

        monitor.RaiseAddressed(viewModel,
            507,
            "CHAT-ABC-REQUEST: CURRENT-FILES\nPeterchens Mondfahrt.cs\nOUTPUT: ZIP");
        await WaitUntilAsync(
            () => clipboard.FilePath?.EndsWith(
                      "ChatABC-Current-Files.md",
                      StringComparison.OrdinalIgnoreCase) == true,
            "0-Treffer-CURRENT-FILES hat keine strukturierte Clipboard-Rückmeldung geliefert.");

        var missingOnlyPath = clipboard.FilePath!;
        Assert(
            File.Exists(missingOnlyPath),
            "0-Treffer-CURRENT-FILES verweist auf eine vorhandene Markdown-Datei.");

        var missingOnlyResult = await File.ReadAllTextAsync(missingOnlyPath);
        Assert(
            missingOnlyResult.Contains("CHAT-ABC-RESULT: CURRENT-FILES", StringComparison.Ordinal) &&
            missingOnlyResult.Contains("FOUND: 0", StringComparison.Ordinal) &&
            missingOnlyResult.Contains("MISSING: 1", StringComparison.Ordinal) &&
            missingOnlyResult.Contains("Peterchens Mondfahrt.cs", StringComparison.Ordinal),
            "0 Treffer liefert nur die konkrete Missing-Rückmeldung statt der alten Anfrage.");

        monitor.RaiseAddressed(viewModel,
            509,
            "CHAT-ABC-REQUEST: READ-FILE\nPATH: Models/Demo.cs\nOUTPUT: MARKDOWN");
        await WaitUntilAsync(
            () => clipboard.FilePath?.EndsWith(
                      "ChatABC-Read-File.md",
                      StringComparison.OrdinalIgnoreCase) == true,
            "READ-FILE hat die vollständige Datei mit SHA-256 nicht geliefert.");

        var readFileMarkdown = await File.ReadAllTextAsync(clipboard.FilePath!);
        Assert(
            readFileMarkdown.Contains("CHAT-ABC-RESULT: READ-FILE", StringComparison.Ordinal) &&
            readFileMarkdown.Contains("SHA-256:", StringComparison.Ordinal) &&
            readFileMarkdown.Contains("PATH: Models/Demo.cs", StringComparison.Ordinal) &&
            readFileMarkdown.Contains("public sealed class DemoType", StringComparison.Ordinal) &&
            readFileMarkdown.Contains("public void RunDemo()", StringComparison.Ordinal),
            "READ-FILE liefert Pfad, SHA-256 und den tatsächlichen vollständigen Fixture-Inhalt.");

        monitor.RaiseAddressed(viewModel, 510, "CHAT-ABC-REQUEST: WORKTREE-FILES");
        await WaitUntilAsync(
            () => clipboard.FilePath?.EndsWith(
                      "ChatABC-Worktree-Files.md",
                      StringComparison.OrdinalIgnoreCase) == true,
            "WORKTREE-FILES hat im Nicht-Git-Testworkspace keine klare Antwort geliefert.");

        var worktreeMarkdown = await File.ReadAllTextAsync(clipboard.FilePath!);
        Assert(
            worktreeMarkdown.Contains("CHAT-ABC-RESULT: WORKTREE-FILES", StringComparison.Ordinal) &&
            worktreeMarkdown.Contains("STATUS: NOT_GIT", StringComparison.Ordinal),
            "WORKTREE-FILES benennt die Git-Grenze klar.");

        var activeWorkspaceId = viewModel.ActiveWorkspace?.WorkspaceId
            ?? throw new InvalidOperationException("Capability-Test benötigt einen aktiven Workspace.");
        var advancedRequest =
            "CHAT-ABC-REQUEST: ADVANCED-CAPABILITIES\n" +
            $"WORKSPACE-ID: {activeWorkspaceId}";
        monitor.RaiseAddressed(viewModel, 511, advancedRequest);
        await WaitUntilAsync(
            () => clipboard.FilePath?.EndsWith(
                      "ChatABC-Training.md",
                      StringComparison.OrdinalIgnoreCase) == true &&
                  viewModel.ActivityText.Contains(
                      "Banana Academy",
                      StringComparison.Ordinal),
            "ADVANCED-CAPABILITIES wurden nicht als gestufte Chat-Schule in die Zwischenablage gelegt.");

        var advancedMarkdown = await File.ReadAllTextAsync(clipboard.FilePath!);
        Assert(
            viewModel.ActivityText.Contains("Banana Academy", StringComparison.Ordinal) &&
            advancedMarkdown.Contains("Training-Level: ADVANCED", StringComparison.Ordinal) &&
            advancedMarkdown.Contains("## CORE", StringComparison.Ordinal) &&
            advancedMarkdown.Contains("OPERATION-CONTRACT", StringComparison.Ordinal) &&
            advancedMarkdown.Contains("PREPARE-OPERATION", StringComparison.Ordinal) &&
            !advancedMarkdown.Contains("schemaVersion: 2", StringComparison.Ordinal),
            "ADVANCED-CAPABILITIES laufen durch den echten Clipboard-Protokollweg und liefern den kompakten v15-Core mit bedarfsgeladenen Operation Contracts.");

        var expertRequest =
            "CHAT-ABC-REQUEST: EXPERT-CAPABILITIES\n" +
            $"WORKSPACE-ID: {activeWorkspaceId}";
        monitor.RaiseAddressed(viewModel, 512, expertRequest);
        await WaitUntilAsync(
            () => clipboard.FilePath?.EndsWith(
                      "ChatABC-Training.md",
                      StringComparison.OrdinalIgnoreCase) == true &&
                  viewModel.ActivityText.Contains(
                      "Coconut Black Belt",
                      StringComparison.Ordinal),
            "EXPERT-CAPABILITIES wurden nicht als gestufte Chat-Schule in die Zwischenablage gelegt.");

        var expertMarkdown = await File.ReadAllTextAsync(clipboard.FilePath!);
        Assert(
            expertMarkdown.Contains("Training-Level: EXPERT", StringComparison.Ordinal) &&
            expertMarkdown.Contains("## CORE", StringComparison.Ordinal) &&
            expertMarkdown.Contains("READ_CODE", StringComparison.Ordinal) &&
            expertMarkdown.Contains("CHANGE_PACKAGE", StringComparison.Ordinal) &&
            expertMarkdown.Contains("SELF_UPDATE", StringComparison.Ordinal) &&
            expertMarkdown.Contains("eigenständige Windows-EXE", StringComparison.Ordinal) &&
            expertMarkdown.Contains("kein ChatGPT-Plugin", StringComparison.Ordinal) &&
            expertMarkdown.Contains("kein MCP-Tool", StringComparison.Ordinal) &&
            expertMarkdown.Contains("erste relevante Clipboard-Inhalt", StringComparison.Ordinal) &&
            expertMarkdown.Contains("CHAT-ABC-REQUEST:", StringComparison.Ordinal) &&
            expertMarkdown.Contains("CHAT-ABC-EXEC-SCRIPT:", StringComparison.Ordinal) &&
            !expertMarkdown.Contains("Microsoft.Testing.Platform", StringComparison.Ordinal) &&
            !expertMarkdown.Contains("schemaVersion: 2", StringComparison.Ordinal),
            "EXPERT-CAPABILITIES liefern den kompakten v15-Core; Detailregeln bleiben in den passenden Operation Contracts.");

        var prepareRequest =
            "CHAT-ABC-REQUEST: PREPARE-OPERATION\n" +
            "OPERATION: SELF_UPDATE\n" +
            "FILES:\n" +
            "Models/Demo.cs\n" +
            "OUTPUT: ZIP\n" +
            $"WORKSPACE-ID: {activeWorkspaceId}";
        monitor.RaiseAddressed(viewModel, 513, prepareRequest);
        await WaitUntilAsync(
            () => !viewModel.IsBusy &&
                  clipboard.FilePath?.EndsWith(".chatabc.context.zip", StringComparison.OrdinalIgnoreCase) == true &&
                  viewModel.ActivityText.Contains("Operation vorbereitet: SELF_UPDATE", StringComparison.Ordinal),
            "PREPARE-OPERATION hat Contract und aktuelle Datei nicht gemeinsam als ZIP geliefert.");

        var prepareZipPath = clipboard.FilePath
            ?? throw new InvalidOperationException("PREPARE-OPERATION hat keinen ZIP-Pfad geliefert.");
        using (var prepareArchive = ZipFile.OpenRead(prepareZipPath))
        {
            var contractEntry = prepareArchive.GetEntry("operation-contract.md")
                ?? throw new InvalidOperationException("PREPARE-OPERATION-ZIP enthält keinen operation-contract.md.");
            var sourceEntry = prepareArchive.GetEntry("files/Models/Demo.cs")
                ?? throw new InvalidOperationException("PREPARE-OPERATION-ZIP enthält die aktuelle Originaldatei nicht.");

            await using var contractStream = contractEntry.Open();
            using var contractReader = new StreamReader(contractStream);
            var contractText = await contractReader.ReadToEndAsync();
            Assert(
                contractText.Contains("Operation: SELF_UPDATE", StringComparison.Ordinal) &&
                contractText.Contains("## SELF_UPDATE", StringComparison.Ordinal) &&
                sourceEntry.Length > 0,
                "PREPARE-OPERATION liefert den passenden Operation Contract und die angeforderte aktuelle Originaldatei gemeinsam.");
        }

        messages.Add(
            "PASS: OUTPUT MARKDOWN/ZIP/AUTO / Teiltreffer-ZIP / Missing-Rückmeldung / READ-FILE / WORKTREE-FILES / gestufte Capabilities / PREPARE-OPERATION");
    }

    private static async Task TestMultiInstanceRoutingAsync(string root, ICollection<string> messages)
    {
        var rootA = Path.Combine(root, "RoutingA");
        var rootB = Path.Combine(root, "RoutingB");
        var rootC = Path.Combine(root, "RoutingC");
        var downloads = Path.Combine(root, "RoutingDownloads");
        Directory.CreateDirectory(rootA);
        Directory.CreateDirectory(rootB);
        Directory.CreateDirectory(rootC);
        Directory.CreateDirectory(downloads);
        await File.WriteAllTextAsync(Path.Combine(rootA, "A.cs"), "// A");
        await File.WriteAllTextAsync(Path.Combine(rootB, "B.cs"), "// B");
        var dialogA = new ScriptedWorkspaceDialogService();
        var dialogB = new ScriptedWorkspaceDialogService();
        var clipboardA = new StubClipboardService();
        var clipboardB = new StubClipboardService();
        var monitorA = new StubClipboardMonitorService();
        var monitorB = new StubClipboardMonitorService();
        var promptA = new StubExecScriptPromptService();
        var promptB = new StubExecScriptPromptService();
        var resolverA = new CountingFileRequestResolver();
        var resolverB = new CountingFileRequestResolver();
        var launcher = new ImmediateExecScriptLauncher(new ExecScriptProcessResult(true, 0, null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow));
        using var a = CreateWorkflowViewModel(rootA, downloads, dialogA, clipboardA, monitorA, resolverA, promptA, launcher);
        using var b = CreateWorkflowViewModel(rootB, downloads, dialogB, clipboardB, monitorB, resolverB, promptB, launcher);
        var progressA = 0;
        var progressB = 0;
        var progressC = 0;
        a.OperationProgressFactory = _ =>
        {
            progressA++;
            return new OperationProgressScope(() => { }, () => { }, token => Task.Delay(Timeout.Infinite, token));
        };
        b.OperationProgressFactory = _ =>
        {
            progressB++;
            return new OperationProgressScope(() => { }, () => { }, token => Task.Delay(Timeout.Infinite, token));
        };
        var toastsA = new List<AppToast>();
        var toastsB = new List<AppToast>();
        a.ToastRequested += (_, toast) => toastsA.Add(toast);
        b.ToastRequested += (_, toast) => toastsB.Add(toast);
        dialogA.Enqueue(rootA);
        dialogB.Enqueue(rootB);
        await a.ChooseWorkspaceCommand.ExecuteAsync(null);
        await b.ChooseWorkspaceCommand.ExecuteAsync(null);
        Assert(a.ActiveWorkspace is not null && b.ActiveWorkspace is not null, "Verschiedene Workspaces sind gleichzeitig aktiv.");
        var dialogC = new ScriptedWorkspaceDialogService();
        var clipboardC = new StubClipboardService();
        var monitorC = new StubClipboardMonitorService();
        var promptC = new StubExecScriptPromptService();
        using var c = CreateWorkflowViewModel(rootC, downloads, dialogC, clipboardC, monitorC, new CountingFileRequestResolver(), promptC, launcher);
        c.OperationProgressFactory = _ =>
        {
            progressC++;
            return new OperationProgressScope(() => { }, () => { }, token => Task.Delay(Timeout.Infinite, token));
        };
        dialogC.Enqueue(rootC);
        await c.ChooseWorkspaceCommand.ExecuteAsync(null);
        const string discoveryRequest = "CHAT-ABC-REQUEST: LIST-WORKSPACES";
        monitorA.Raise(800, discoveryRequest);
        monitorB.Raise(800, discoveryRequest);
        monitorC.Raise(800, discoveryRequest);
        var discoveryClipboards = new[] { clipboardA, clipboardB, clipboardC };
        await WaitUntilAsync(() => discoveryClipboards.Count(clipboard =>
                clipboard.FilePath?.EndsWith("ChatABC-Workspaces.md", StringComparison.Ordinal) == true) == 1 &&
                !a.IsClipboardRequestInFlight && !b.IsClipboardRequestInFlight && !c.IsClipboardRequestInFlight,
            "Discovery lieferte keine einzelne finale Markdown-Datei.");
        var discoveryPath = discoveryClipboards.Single(clipboard =>
            clipboard.FilePath?.EndsWith("ChatABC-Workspaces.md", StringComparison.Ordinal) == true).FilePath!;
        var discovery = await File.ReadAllTextAsync(discoveryPath);
        Assert(discovery.StartsWith("# Chat ABC · verfügbare Workspaces", StringComparison.Ordinal) &&
               discoveryClipboards.All(clipboard => clipboard.Text is null &&
                   !clipboard.WrittenTexts.Any(text => text.StartsWith("CHAT-ABC-RESULT: WORKSPACES", StringComparison.Ordinal))) &&
               !discovery.StartsWith("WORKSPACE-ID:", StringComparison.Ordinal),
            "Genau eine globale MD-Datei ohne fremde Herkunft, niemals eine finale Discovery-Rohtextausgabe im Clipboard.");
        Assert(discovery.Contains("COUNT: 3", StringComparison.Ordinal) &&
               discovery.Contains($"WORKSPACE-ID: {a.WorkspaceId}", StringComparison.Ordinal) &&
               discovery.Contains($"WORKSPACE-ID: {b.WorkspaceId}", StringComparison.Ordinal) &&
               discovery.Contains($"WORKSPACE-ID: {c.WorkspaceId}", StringComparison.Ordinal), "Discovery liefert alle drei aktiven Workspaces.");
        var discoveryWrites = discoveryClipboards.Sum(clipboard => clipboard.WriteCount);
        monitorA.Raise(800, discoveryRequest);
        monitorB.Raise(800, discoveryRequest);
        monitorC.Raise(800, discoveryRequest);
        Assert(discoveryClipboards.Sum(clipboard => clipboard.WriteCount) == discoveryWrites, "Dieselbe Discovery-Sequenz wird auch verspätet nicht erneut beantwortet.");

        async Task SendToAAndAssertBIsSilent(string text)
        {
            var status = b.ClipboardBongoStatus;
            var activity = b.ActivityText;
            var busy = b.IsBusy;
            var writes = clipboardB.WriteCount;
            var toastCount = toastsB.Count;
            var pending = b.HasPendingClipboardRequest;
            var resolves = resolverB.CallCount;
            monitorA.Raise(900, text);
            monitorB.Raise(900, text);
            await Task.Delay(50);
            Assert(b.ClipboardBongoStatus == status && b.ActivityText == activity && b.IsBusy == busy &&
                   clipboardB.WriteCount == writes && toastsB.Count == toastCount &&
                   b.HasPendingClipboardRequest == pending && resolverB.CallCount == resolves && promptB.ShowCount == 0,
                "Fremde Instanz bleibt ohne PROCESSING, finale Ausgabe, Toast/Dialog, Busy/Pending- oder fachliche Änderung.");
        }

        await SendToAAndAssertBIsSilent($"CHAT-ABC-REQUEST: CURRENT-FILES\nWORKSPACE-ID: {a.WorkspaceId}\nA.cs");
        await WaitUntilAsync(() => clipboardA.FilePath is not null && a.FoundCount == 1, "Request A fehlt.");
        var aWrites = clipboardA.WriteCount;
        await SendToAAndAssertBIsSilent($"CHAT-ABC-REQUEST: READ-FILE\nWORKSPACE-ID: {a.WorkspaceId}");
        Assert(clipboardA.WriteCount > aWrites && a.ActivityText.Contains("PATH", StringComparison.Ordinal), "Ungültiger, eindeutig adressierter Request darf nur in A Fehler melden.");
        var requestB = $"CHAT-ABC-REQUEST: READ-FILE\nWORKSPACE-ID: {b.WorkspaceId}\nPATH: B.cs";
        aWrites = clipboardA.WriteCount;
        var cWrites = clipboardC.WriteCount;
        var cActivity = c.ActivityText;
        var cStatus = c.ClipboardBongoStatus;
        monitorA.Raise(901, requestB);
        monitorB.Raise(901, requestB);
        monitorC.Raise(901, requestB);
        await WaitUntilAsync(() => clipboardB.FilePath?.EndsWith("ChatABC-Read-File.md", StringComparison.Ordinal) == true, "Request B fehlt.");
        Assert(clipboardA.WriteCount == aWrites, "Request B erzeugt keine Antwort von A.");
        Assert(clipboardC.WriteCount == cWrites && c.ActivityText == cActivity && c.ClipboardBongoStatus == cStatus &&
               !c.HasPendingClipboardRequest && !c.IsBusy && promptC.ShowCount == 0, "Nach Discovery bleibt auch C bei Requests für B vollständig still.");
        var resultB = await File.ReadAllTextAsync(clipboardB.FilePath!);
        Assert(resultB.Contains($"WORKSPACE-ID: {b.WorkspaceId}", StringComparison.Ordinal) &&
               resultB.Contains($"WORKSPACE-NAME: {b.WorkspaceName}", StringComparison.Ordinal), "Workspacebezogene Ergebnisse tragen ID und Namen ihrer Herkunft.");
        aWrites = clipboardA.WriteCount;
        cWrites = clipboardC.WriteCount;
        var writeRequestB = $"CHAT-ABC-REQUEST: APPLY-UPDATE\nWORKSPACE-ID: {b.WorkspaceId}";
        monitorA.Raise(910, writeRequestB);
        monitorB.Raise(910, writeRequestB);
        monitorC.Raise(910, writeRequestB);
        await WaitUntilAsync(() => b.ActivityText.Contains("PACKAGE", StringComparison.Ordinal), "Mutierender Request für discoverten Workspace B umgeht seine Vertragsprüfung.");
        Assert(clipboardA.WriteCount == aWrites && clipboardC.WriteCount == cWrites &&
               (await File.ReadAllTextAsync(clipboardB.FilePath!)).Contains($"WORKSPACE-ID: {b.WorkspaceId}", StringComparison.Ordinal),
            "Auch mutierende Requests werden ausschließlich über Workspace-ID geroutet; vorhandene Paketprüfung bleibt wirksam.");
        Assert(progressA == 0 && progressB == 0 && progressC == 0,
            "Discovery, Reads, fremde und formal ungültige mutierende Requests erzeugen keinen Busy-Lifecycle.");
        await WaitUntilAsync(() => !b.IsBusy && !b.IsClipboardRequestInFlight, "Voriger Request B läuft noch.");
        var applyRequestB = $"CHAT-ABC-REQUEST: APPLY-CHANGE-PACKAGE\nWORKSPACE-ID: {b.WorkspaceId}\nPACKAGE: {Path.Combine(downloads, "Absent.chatabc-change.zip")}\nVERIFY: FAST";
        monitorA.Raise(911, applyRequestB);
        monitorB.Raise(911, applyRequestB);
        monitorC.Raise(911, applyRequestB);
        await WaitUntilAsync(() => progressB == 1 && !b.IsBusy && !b.IsClipboardRequestInFlight,
            "Zuständiger Apply-Workflow B hat seinen Busy-Lifecycle nicht abgeschlossen.");
        Assert(progressA == 0 && progressC == 0,
            "Nur zuständige Instanz B beginnt den Apply-Busy-Lifecycle, auch bei anschließendem Paketfehler.");
        var diagnosticB = await File.ReadAllTextAsync(clipboardB.FilePath!);
        Assert(diagnosticB.Contains("DIAGNOSTIC-SNAPSHOT:", StringComparison.Ordinal) &&
               diagnosticB.Contains($"WORKSPACE-ID: {b.WorkspaceId}", StringComparison.Ordinal) &&
               !diagnosticB.Contains($"WORKSPACE-ID: {a.WorkspaceId}", StringComparison.Ordinal) &&
               !diagnosticB.Contains($"WORKSPACE-ID: {c.WorkspaceId}", StringComparison.Ordinal) &&
               clipboardA.WriteCount == aWrites && clipboardC.WriteCount == cWrites,
            "Operation-Diagnose entsteht nur in B; fremde Instanzen erzeugen weder Snapshot noch Handoff.");

        aWrites = clipboardA.WriteCount;
        var bWrites = clipboardB.WriteCount;
        monitorA.Raise(902, "CHAT-ABC-REQUEST: PROJECT-OVERVIEW");
        monitorB.Raise(902, "CHAT-ABC-REQUEST: PROJECT-OVERVIEW");
        Assert(clipboardA.WriteCount == aWrites && clipboardB.WriteCount == bWrites, "Unadressierter Bootstrap bleibt in allen Instanzen still.");
        await SendToAAndAssertBIsSilent(WorkspaceRequestRouting.CreateBootstrapRequest(a.WorkspaceId));
        await WaitUntilAsync(() => clipboardA.FilePath?.EndsWith("ChatABC-Project-Overview.md", StringComparison.Ordinal) == true, "Gezielter Bootstrap fehlt.");

        var scriptPath = Path.Combine(downloads, "Routing.ps1");
        await File.WriteAllTextAsync(scriptPath, $"# ChatABC-WorkspaceId: {a.WorkspaceId}\n# ChatABC-WorkspaceRoot: {rootA}\n# ChatABC-Branch: test\nWrite-Host 'ok'");
        var scriptBlock = $"CHAT-ABC-EXEC-SCRIPT:\npowershell.exe -NoProfile -ExecutionPolicy Bypass -File \"{scriptPath}\"";
        await SendToAAndAssertBIsSilent(scriptBlock);
        Assert(toastsA[^1].ClickAction is not null && promptA.ShowCount == 0, "Script A bietet den bisherigen Bestätigungsweg an.");
        var offeredScriptClick = toastsA[^1].ClickAction!;
        offeredScriptClick();
        await WaitUntilAsync(() => promptA.ShowCount == 1, "Script-Prompt A fehlt.");
        await File.WriteAllTextAsync(scriptPath, $"# ChatABC-WorkspaceId: {a.WorkspaceId}\n# ChatABC-WorkspaceRoot: {rootB}\n# ChatABC-Branch: test\nWrite-Host 'wrong root'");
        await SendToAAndAssertBIsSilent(scriptBlock);
        Assert(a.ActivityText.Contains("Root", StringComparison.OrdinalIgnoreCase) && promptA.ShowCount == 1, "Falscher Root wird innerhalb A vor einem weiteren Prompt abgelehnt.");
        await File.WriteAllTextAsync(scriptPath, $"# ChatABC-WorkspaceId: {a.WorkspaceId}\n# ChatABC-WorkspaceRoot: {rootA}\n# ChatABC-Branch: wrong\nWrite-Host 'wrong branch'");
        await SendToAAndAssertBIsSilent(scriptBlock);
        Assert(a.ActivityText.Contains("Branch", StringComparison.OrdinalIgnoreCase) && promptA.ShowCount == 1, "Falscher Branch wird innerhalb A abgelehnt.");
        promptA.ConfirmLaunch!();
        await WaitUntilAsync(() => !a.IsBusy, "Geänderter Scriptvertrag wurde nicht geprüft.");
        Assert(launcher.CallCount == 0, "Ein vor dem Start geänderter Zielvertrag startet kein Script.");
        await File.WriteAllTextAsync(scriptPath, $"# ChatABC-WorkspaceId: {b.WorkspaceId}\n# ChatABC-WorkspaceRoot: {rootB}\n# ChatABC-Branch: test\nWrite-Host 'changed owner'");
        aWrites = clipboardA.WriteCount;
        var promptCount = promptA.ShowCount;
        var activityBeforeForeignScript = a.ActivityText;
        offeredScriptClick();
        promptA.ConfirmLaunch!();
        await Task.Delay(50);
        Assert(clipboardA.WriteCount == aWrites && promptA.ShowCount == promptCount &&
               a.ActivityText == activityBeforeForeignScript && launcher.CallCount == 0,
            "Ein nach dem Angebot fremd adressiertes Script bleibt beim Dialog- und Startversuch still.");

        var watchedScriptPath = Path.Combine(downloads, "AutoRouting.ps1");
        var watchedScriptText = $"# ChatABC-WorkspaceId: {a.WorkspaceId}\n# ChatABC-WorkspaceRoot: {rootA}\n# ChatABC-Branch: test\nWrite-Host 'auto'";
        await File.WriteAllTextAsync(watchedScriptPath, watchedScriptText);
        var watchedScript = new ScriptDownloadReady(watchedScriptPath,
            Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(watchedScriptPath))));
        var autoToastsA = toastsA.Count;
        var autoToastsB = toastsB.Count;
        var autoPromptA = promptA.ShowCount;
        b.QueueWatchedScript(watchedScript);
        a.QueueWatchedScript(watchedScript);
        await WaitUntilAsync(() => toastsA.Count == autoToastsA + 1, "Automatischer Script-Toast A fehlt.");
        Assert(toastsB.Count == autoToastsB && promptA.ShowCount == autoPromptA && launcher.CallCount == 0,
            "Automatischer PS1-Download bleibt in B still und startet nicht ohne Bestätigung.");
        var autoClick = toastsA[^1].ClickAction!;
        autoClick();
        await WaitUntilAsync(() => promptA.ShowCount == autoPromptA + 1, "Automatischer Script-Prompt A fehlt.");
        await File.WriteAllTextAsync(watchedScriptPath, watchedScriptText + "\n# changed after confirmation dialog");
        promptA.ConfirmLaunch!();
        await Task.Delay(50);
        Assert(launcher.CallCount == 0, "Geänderter PS1-Hash verhindert automatischen Scriptstart trotz unverändertem Zielvertrag.");

        dialogB.Enqueue(rootA);
        await b.ChooseWorkspaceCommand.ExecuteAsync(null);
        Assert(b.WorkspacePath == rootB && b.ActivityText.Contains("anderen Chat-ABC-Instanz", StringComparison.Ordinal), "Doppelaktivierung erhält B und lehnt A kontrolliert ab.");
        messages.Add("PASS: Multi-Instance Routing A/B/C / Discovery genau eine Antwort / Herkunft / adressierte READ- und WRITE-Requests / Bootstrap / Exec-Script-Zielguard / Doppelaktivierung");
    }

    private static async Task TestClipboardProcessingRaceAsync(
        string root,
        ICollection<string> messages)
    {
        var downloads = Path.Combine(root, "ClipboardProcessingRaceDownloads");
        Directory.CreateDirectory(downloads);

        var dialog = new ScriptedWorkspaceDialogService();
        var clipboard = new BlockingFinalClipboardService();
        var monitor = new StubClipboardMonitorService();
        using var viewModel = CreateWorkflowViewModel(
            root,
            downloads,
            dialog,
            clipboard,
            monitor,
            new CountingFileRequestResolver(),
            new StubExecScriptPromptService(),
            new ImmediateExecScriptLauncher(
                new ExecScriptProcessResult(
                    true,
                    0,
                    null,
                    DateTimeOffset.UtcNow,
                    DateTimeOffset.UtcNow)),
            gitStatusService: new NullGitStatusService());

        dialog.Enqueue(root);
        await viewModel.ChooseWorkspaceCommand.ExecuteAsync(null);

        const string request =
            "CHAT-ABC-REQUEST: OPERATION-CONTRACT\n" +
            "OPERATION: GIT_DIAGNOSTICS";

        clipboard.Text = request;
        monitor.RaiseAddressed(viewModel, 610, request);

        await WaitUntilAsync(
            () => clipboard.Text?.StartsWith(
                      "CHAT-ABC-RESULT: PROCESSING",
                      StringComparison.Ordinal) == true &&
                  clipboard.FinalWriteStarted,
            "Gültiger Clipboard-Request wurde nicht vor der Verarbeitung durch PROCESSING/BUSY ersetzt.");

        Assert(
            clipboard.Text is not null &&
            clipboard.Text.Contains("STATUS: BUSY", StringComparison.Ordinal) &&
            clipboard.Text.Contains("REQUEST: OPERATION-CONTRACT", StringComparison.Ordinal) &&
            !ClipboardRequestDetector.IsExplicitlyAddressed(clipboard.Text) &&
            clipboard.ProcessingWriteCount == 1,
            "PROCESSING-Status ist eindeutig, nicht erneut adressiert und wurde genau einmal geschrieben.");

        monitor.RaiseAddressed(viewModel, 611, request);
        await Task.Delay(50);

        Assert(
            clipboard.ProcessingWriteCount == 1 &&
            clipboard.FinalWriteAttemptCount == 1 &&
            viewModel.ActivityText.Contains(
                "Doppelstart",
                StringComparison.Ordinal),
            "Ein schneller identischer zweiter Clipboard-Event darf keinen zweiten Vorgang starten.");

        monitor.Raise(612, "CHAT-ABC-REQUEST: LIST-WORKSPACES");
        await WaitUntilAsync(() => clipboard.FilePath?.EndsWith("ChatABC-Workspaces.md", StringComparison.Ordinal) == true,
            "Discovery muss auch bei laufendem Workspace-Auftrag genau eine Markdown-Datei bereitstellen können.");
        Assert(clipboard.ProcessingWriteCount == 1 && clipboard.FinalWriteAttemptCount == 1 &&
               clipboard.DiscoveryWriteCount == 1 && clipboard.Text is null && viewModel.IsClipboardRequestInFlight &&
               (await File.ReadAllTextAsync(clipboard.FilePath!)).Contains("CHAT-ABC-RESULT: WORKSPACES", StringComparison.Ordinal),
            "Read-only Discovery startet keine zweite fachliche Verarbeitung und wahrt den bestehenden In-flight-Schutz.");
        clipboard.ReleaseFinalWrite();

        await WaitUntilAsync(
            () => clipboard.FilePath is not null &&
                  !clipboard.FilePath.EndsWith("ChatABC-Workspaces.md", StringComparison.Ordinal) &&
                  clipboard.Text is null &&
                  !viewModel.IsClipboardRequestInFlight,
            "Finales Ergebnis hat den PROCESSING-Status nicht ersetzt.");

        var finalContent = await File.ReadAllTextAsync(clipboard.FilePath!);
        Assert(
            File.Exists(clipboard.FilePath!) &&
            finalContent.Contains(
                "# Chat ABC · Operation Contract",
                StringComparison.Ordinal) &&
            finalContent.Contains(
                "Operation: GIT_DIAGNOSTICS",
                StringComparison.Ordinal) &&
            !viewModel.ActivityText.Contains(
                "Ergebnis nicht bereit",
                StringComparison.Ordinal),
            "Nach erfolgreichem finalem Clipboard-Schreiben liegt der angeforderte Operation Contract vollständig bereit.");

        messages.Add("PASS: Clipboard Request-Handoff PROCESSING/BUSY / kein Doppelstart / finales Ergebnis");
    }

    private static async Task TestWorkPackageImportAsync(string root, ICollection<string> messages)
    {
        var downloads = Path.Combine(root, "ImportDownloads");
        Directory.CreateDirectory(downloads);
        var dialog = new ScriptedWorkspaceDialogService();
        var clipboard = new StubClipboardService();
        var sessions = new MemoryDevelopmentSessionStore();
        using var viewModel = CreateWorkflowViewModel(
            root,
            downloads,
            dialog,
            clipboard,
            new StubClipboardMonitorService(),
            new CountingFileRequestResolver(),
            new StubExecScriptPromptService(),
            new ImmediateExecScriptLauncher(new ExecScriptProcessResult(true, 0, null, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow)), sessions);
        dialog.Enqueue(root);
        await viewModel.ChooseWorkspaceCommand.ExecuteAsync(null);

        var workspaceKey = WorkspaceProfileFactory.Create(root, DateTimeOffset.UtcNow).WorkspaceKey
            ?? throw new InvalidOperationException("Selbsttest benötigt einen WorkspaceKey.");
        var packagePath = Path.Combine(root, "work-package.json");
        await File.WriteAllTextAsync(packagePath, HieraxPackageJson.Serialize(new WorkPackageV1(
            WorkPackageV1.SchemaName,
            "9ce9c643-8119-469f-92c5-bde387cd35a2",
            "42",
            "184",
            workspaceKey,
            "Import testen",
            "Workspace auflösen")));

        await viewModel.ImportWorkPackageAsync(packagePath);
        Assert(
            viewModel.ActiveWorkPackage?.Title == "Import testen" &&
            viewModel.SelectedSection == MainSection.Banana &&
            viewModel.ActivityText.Contains("Work Package importiert", StringComparison.Ordinal),
            "Work Package löst WorkspaceKey lokal auf und aktiviert den passenden Workspace.");
        await viewModel.CopyResultPackageAsync();
        var resultPackagePath = clipboard.FilePath
            ?? throw new InvalidOperationException(
                "Result Package hat keinen JSON-Dateipfad geliefert.");
        Assert(
            File.Exists(resultPackagePath) &&
            resultPackagePath.EndsWith(
                "ChatABC-Result-Package.json",
                StringComparison.OrdinalIgnoreCase),
            "Result Package liegt als JSON-Datei in der Zwischenablage.");

        var resultPackageJson = await File.ReadAllTextAsync(resultPackagePath);
        Assert(clipboard.CompanionFilePath is not null &&
               (await File.ReadAllTextAsync(clipboard.CompanionFilePath)) == WorkspaceTargetFormatter.FormatOrigin(viewModel.ActiveWorkspace!),
            "Unverändertes Result-Package-Schema wird durch begleitende Workspace-ID und Namen eindeutig zugeordnet.");
        Assert(
            HieraxPackageJson.DeserializeResultPackage(resultPackageJson).CorrelationId == "9ce9c643-8119-469f-92c5-bde387cd35a2" &&
            resultPackageJson.Contains("\"buildResult\": \"NotRun\"", StringComparison.Ordinal) &&
            viewModel.ActivityText.Contains("Result Package als JSON-Datei bereit", StringComparison.Ordinal),
            "Result Package verbindet Work Package, lokale Session und ehrlichen Build/Test-Zwischenstand.");

        var sessionCountBeforeSwitch = sessions.SaveCount;
        var workspaceB = Path.Combine(root, "WorkspaceB");
        Directory.CreateDirectory(workspaceB);
        await File.WriteAllTextAsync(Path.Combine(workspaceB, "Other.cs"), "// B");
        dialog.Enqueue(workspaceB);
        await viewModel.ChooseWorkspaceCommand.ExecuteAsync(null);

        var clipboardFileBeforeRejectedResult = clipboard.FilePath;
        await viewModel.CopyResultPackageAsync();
        Assert(
            viewModel.ActiveWorkPackage is null &&
            viewModel.ActiveDevelopmentSessionId is null &&
            string.Equals(
                clipboard.FilePath,
                clipboardFileBeforeRejectedResult,
                StringComparison.OrdinalIgnoreCase) &&
            sessions.SaveCount == sessionCountBeforeSwitch,
            "Workspace-Wechsel ungültigiert Work Package und Session; Result Package und Persistenz bleiben für Session A aus.");
        messages.Add("PASS: Work Package Import / lokale WorkspaceKey-Auflösung");
    }

    private static MainViewModel CreateWorkflowViewModel(
        string root,
        string downloads,
        IWorkspaceDialogService workspaceDialog,
        IClipboardService clipboard,
        IClipboardMonitorService monitor,
        IFileRequestResolver resolver,
        IExecScriptPromptService prompt,
        IExecScriptLauncher launcher,
        IDevelopmentSessionStore? developmentSessionStore = null,
        IGitStatusService? gitStatusService = null,
        IAppDialogService? appDialogService = null,
        UpdatePackageDownloadWatcher? updatePackageDownloadWatcher = null,
        IApplicationLauncher? applicationLauncher = null,
        IDebugExecutableLocator? updatePackageDebugExecutableLocator = null)
    {
        var parser = new FileRequestParser();
        gitStatusService ??= new StubGitStatusService(
            new GitContextSummary("test", "abc123", false, "## test"));

        return new MainViewModel(
            parser,
            new FileIndexService(),
            resolver,
            clipboard,
            workspaceDialog,
            new MemoryWorkspaceStore(),
            new WorkspaceGuard(),
            new ContextExportService(
                new ContextDocumentBuilder(),
                gitStatusService: gitStatusService),
            appDialogService ?? new StubAppDialogService(),
            new StubAudioService(),
            gitStatusService,
            monitor,
            new ClipboardRequestDetector(parser),
            new ExecScriptParser(downloads),
            prompt,
            new ExecScriptExecutionService(launcher, new StubDebugExecutableLocator(null)),
            new StubExecScriptResultDialogService(),
            applicationLauncher ?? new StubApplicationLauncher(),
            developmentSessionStore: developmentSessionStore,
            updatePackageDownloadWatcher: updatePackageDownloadWatcher,
            updatePackageDebugExecutableLocator: updatePackageDebugExecutableLocator)
        { DiscoveryDirectory = Path.Combine(downloads, ".discovery-runtime") };
    }

    private static async Task WaitUntilAsync(Func<bool> condition, string failureMessage)
    {
        var timeout = DateTime.UtcNow.AddSeconds(5);
        while (!condition() && DateTime.UtcNow < timeout)
        {
            await Task.Delay(20);
        }

        Assert(condition(), failureMessage);
    }

    private static async Task TestExecScriptParserAsync(string root, ICollection<string> messages)
    {
        var downloads = Path.Combine(root, "Downloads");
        var outside = Path.Combine(root, "Outside");
        Directory.CreateDirectory(downloads);
        Directory.CreateDirectory(outside);
        await File.WriteAllTextAsync(Path.Combine(downloads, "allowed.ps1"), "Write-Host 'ok'");
        await File.WriteAllTextAsync(Path.Combine(downloads, "wrong.txt"), "not a script");
        await File.WriteAllTextAsync(Path.Combine(outside, "outside.ps1"), "Write-Host 'outside'");

        var parser = new ExecScriptParser(downloads);
        const string allowedPath = "$HOME\\Downloads\\allowed.ps1";
        var pattern1 = $"{ExecScriptParser.AddressMarker}\nUnblock-File \"{allowedPath}\"\n& \"{allowedPath}\"";
        var pattern2 = $"{ExecScriptParser.AddressMarker}\npowershell.exe -NoProfile -ExecutionPolicy Bypass -File '{allowedPath}'";

        Assert(parser.TryParse(pattern1, out var first, out _) && first?.ScriptName == "allowed.ps1", "Exec Script erkennt Muster 1.");
        Assert(parser.TryParse(pattern2, out var second, out _) && second?.ScriptName == "allowed.ps1", "Exec Script erkennt Muster 2.");

        AssertRejected(parser, $"powershell.exe -NoProfile -ExecutionPolicy Bypass -File '{allowedPath}'", "nicht adressierter Startblock");

        AssertRejected(parser, "powershell.exe -NoProfile -ExecutionPolicy Bypass -File \"https://example.com/a.ps1\"", "URL");
        AssertRejected(parser, pattern2 + "\niex 'x'", "iex");
        AssertRejected(parser, pattern2 + "\nInvoke-Expression 'x'", "Invoke-Expression");
        AssertRejected(parser, pattern2 + " -EncodedCommand AAA", "EncodedCommand");
        AssertRejected(parser, pattern2 + " -WindowStyle Hidden", "Hidden");
        AssertRejected(parser, pattern2 + " -Verb RunAs", "RunAs");
        AssertRejected(parser, $"powershell.exe -NoProfile -ExecutionPolicy Bypass -File \"{Path.Combine(outside, "outside.ps1")}\"", "Pfad außerhalb Downloads");
        AssertRejected(parser, "powershell.exe -NoProfile -ExecutionPolicy Bypass -File \"$HOME\\Downloads\\missing.ps1\"", "nicht existierende Datei");
        AssertRejected(parser, "powershell.exe -NoProfile -ExecutionPolicy Bypass -File \"$HOME\\Downloads\\wrong.txt\"", "falsche Dateiendung");
        AssertRejected(parser, pattern2 + "\nWrite-Host 'fremd'", "zusätzlicher Fremdbefehl");

        messages.Add("PASS: Exec Script Parser / Verbote");
    }

    private static void AssertRejected(ExecScriptParser parser, string text, string scenario)
    {
        Assert(!parser.TryParse(text, out _, out _), $"Exec Script lehnt ab: {scenario}.");
    }

    private static void TestExecScriptConfirmation(ICollection<string> messages)
    {
        var request = new ScriptLaunchRequest("C:\\Users\\Demo\\Downloads\\demo.ps1", "demo.ps1", "Test");
        var executions = 0;

        var cancelled = new ExecScriptConfirmationSession(request, _ => executions++);
        cancelled.Cancel();
        Assert(!cancelled.TryExecute() && executions == 0, "Schließen, Escape und Fenster-X führen kein Skript aus.");

        var confirmed = new ExecScriptConfirmationSession(request, _ => executions++);
        Assert(confirmed.TryExecute() && !confirmed.TryExecute() && executions == 1, "Ausführen startet genau einmal.");

        var promptState = new ExecScriptPromptState();
        promptState.Open(request);
        Assert(promptState.IsCurrent(request), "Ein identischer Request erkennt den bereits geöffneten Dialog.");
        promptState.Close();
        Assert(!promptState.IsCurrent(request), "Nach dem Schließen darf derselbe Request erneut erscheinen.");
        messages.Add("PASS: Exec Script Bestätigung / Einzelfenster / erneutes Öffnen");
    }

    private static async Task TestExecScriptPopupLifetimeAsync(ICollection<string> messages)
    {
        var originalMainWindow = Application.Current.MainWindow;
        var owner = new Window
        {
            Width = 800,
            Height = 600,
            Left = -30000,
            Top = -30000,
            ShowInTaskbar = false,
            WindowStartupLocation = WindowStartupLocation.Manual
        };
        var promptService = new ExecScriptPromptService();
        var request = new ScriptLaunchRequest(
            @"C:\Users\Demo\Downloads\demo.ps1",
            "demo.ps1",
            "Test");
        var executions = 0;

        try
        {
            Application.Current.MainWindow = owner;
            owner.Show();
            promptService.Show(request, _ => executions++);
            await Task.Delay(100);
            Assert(
                owner.IsVisible &&
                owner.WindowState == WindowState.Normal &&
                promptService.IsPopupVisible &&
                promptService.PopupOwner is null &&
                promptService.PopupShowInTaskbar == true &&
                DialogOwnerPolicy.HasPendingConfirmation,
                "Bestätigung bleibt auch bei sichtbarem Hauptfenster eigenständig und über die Taskleiste erreichbar.");

            owner.Hide();
            Assert(promptService.IsPopupVisible && DialogOwnerPolicy.HasPendingConfirmation,
                "Nachträgliches Verbergen des Hauptfensters verbirgt die Bestätigung nicht.");
            promptService.Dismiss();
            Assert(!DialogOwnerPolicy.HasPendingConfirmation, "Schließen beendet den wartenden Bestätigungszustand.");
            owner.WindowState = WindowState.Minimized;
            owner.Hide();
            promptService.Show(request, _ => executions++);
            await Task.Delay(100);
            Assert(
                !owner.IsVisible &&
                owner.WindowState == WindowState.Minimized &&
                promptService.IsPopupVisible &&
                promptService.PopupOwner is null &&
                promptService.PopupStartupLocation == WindowStartupLocation.CenterScreen &&
                promptService.PopupShowInTaskbar == true,
                "Popup erscheint eigenständig, ohne ein minimiertes Hauptfenster wiederherzustellen.");
            promptService.Dismiss();
            Assert(!owner.IsVisible && owner.WindowState == WindowState.Minimized,
                "Nach dem Schließen bleibt das Hauptfenster minimiert und verborgen.");

            owner.WindowState = WindowState.Normal;
            owner.Hide();
            promptService.Show(request, _ => executions++);
            await Task.Delay(100);
            Assert(
                !owner.IsVisible &&
                owner.WindowState == WindowState.Normal &&
                promptService.IsPopupVisible &&
                promptService.PopupOwner is null &&
                promptService.PopupStartupLocation == WindowStartupLocation.CenterScreen &&
                promptService.PopupShowInTaskbar == true,
                "Popup erscheint eigenständig, während das Hauptfenster im Tray verborgen bleibt.");

            var creationCount = promptService.PopupCreationCount;
            promptService.Show(request, _ => executions++);
            Assert(promptService.PopupCreationCount == creationCount,
                "Derselbe Request erzeugt während eines offenen Popups kein zweites Fenster.");
            var otherRequest = new ScriptLaunchRequest(@"C:\Users\Demo\Downloads\other.ps1", "other.ps1", "Test");
            promptService.Show(otherRequest, _ => executions++);
            Assert(promptService.PopupCreationCount == creationCount && DialogOwnerPolicy.HasPendingConfirmation,
                "Ein anderer Script-Request ersetzt keine wartende Bestätigung.");
            Assert(!new AppDialogService().ConfirmApply("Konkurrierend", "Darf nicht erscheinen"),
                "Während einer Script-Bestätigung darf kein zweiter Apply-Dialog geöffnet werden.");

            owner.Activate();
            await Task.Delay(150);
            Assert(promptService.HasOpenPopup,
                "Fokusverlust schließt das Exec-Script-Popup nicht.");
            await Dispatcher.CurrentDispatcher.InvokeAsync(
                () => { },
                DispatcherPriority.ApplicationIdle);
            Assert(
                promptService.HasOpenPopup &&
                promptService.IsPopupVisible &&
                promptService.PopupCreationCount == creationCount,
                "Exec-Script-Popup bleibt ohne automatische Schließlogik geöffnet.");
            promptService.Dismiss();
            Assert(executions == 0 && !promptService.HasOpenPopup,
                "Schließen beendet das Popup ohne Launcher-Aufruf.");
            Assert(!owner.IsVisible && owner.WindowState == WindowState.Normal,
                "Nach dem Schließen bleibt der vorherige Tray-Zustand erhalten.");

            promptService.Show(request, _ => executions++);
            Assert(promptService.PopupCreationCount == creationCount + 1,
                "Nach dem Schließen öffnet derselbe bewusst kopierte Request wieder ein Popup.");
            promptService.Dismiss();

            for (var index = 0; index < 3; index++)
            {
                promptService.Show(request, _ => executions++);
                promptService.Dismiss();
            }

            Assert(executions == 0 && !promptService.HasOpenPopup,
                "Wiederholtes Öffnen und Schließen bleibt ausnahmesicher und führt nichts aus.");
            messages.Add("PASS: Exec-Script-Popup sichtbar / Hauptfensterzustand bewahrt / >9 Sekunden / eindeutig");
        }
        finally
        {
            promptService.Dispose();
            owner.Close();
            Application.Current.MainWindow = originalMainWindow;
        }
    }

    private static void TestExecScriptResultDialogOwnerPolicy(ICollection<string> messages)
    {
        var originalMainWindow = Application.Current.MainWindow;
        var mainWindow = new Window
        {
            Width = 800,
            Height = 600,
            Left = -30000,
            Top = -30000,
            ShowInTaskbar = false,
            WindowStartupLocation = WindowStartupLocation.Manual
        };

        try
        {
            Application.Current.MainWindow = mainWindow;
            mainWindow.Show();
            var visibleDialog = new Window();
            Assert(DialogOwnerPolicy.AttachToVisibleMainWindow(visibleDialog) &&
                   ReferenceEquals(visibleDialog.Owner, mainWindow) &&
                   !visibleDialog.ShowInTaskbar,
                "Ergebnisdialog wird einem bereits sichtbaren Hauptfenster zugeordnet.");
            visibleDialog.Close();

            mainWindow.WindowState = WindowState.Normal;
            mainWindow.Hide();
            var successDialog = new Window();
            var failureDialog = new Window();

            Assert(!DialogOwnerPolicy.AttachToVisibleMainWindow(successDialog) &&
                   successDialog.Owner is null &&
                   successDialog.ShowInTaskbar,
                "Erfolgsdialog erhält bei verborgenem Hauptfenster keinen unsichtbaren Owner.");
            Assert(!DialogOwnerPolicy.AttachToVisibleMainWindow(failureDialog) &&
                   failureDialog.Owner is null &&
                   failureDialog.ShowInTaskbar,
                "Fehlerdialog erhält bei verborgenem Hauptfenster keinen unsichtbaren Owner.");
            Assert(!mainWindow.IsVisible && mainWindow.WindowState == WindowState.Normal,
                "Erfolgs- und Fehlerdialog-Policy verändert den Tray-Zustand nicht.");

            successDialog.Close();
            failureDialog.Close();
            messages.Add("PASS: Erfolgs-/Fehlerdialog bewahren verborgenen Hauptfensterzustand");
        }
        finally
        {
            mainWindow.Close();
            Application.Current.MainWindow = originalMainWindow;
        }
    }

    private static async Task TestExecScriptExecutionAsync(string root, ICollection<string> messages)
    {
        var request = new ScriptLaunchRequest(Path.Combine(root, "Downloads", "allowed.ps1"), "allowed.ps1", "Test");
        var startedAt = new DateTimeOffset(2026, 8, 2, 9, 30, 0, TimeSpan.FromHours(2));
        var endedAt = startedAt.AddSeconds(3);
        var deferredLauncher = new DeferredExecScriptLauncher();
        var service = new ExecScriptExecutionService(deferredLauncher, new StubDebugExecutableLocator(@"C:\Demo\unrelated.exe"));

        var pendingExecution = service.ExecuteAsync(request, root);
        Assert(!pendingExecution.IsCompleted, "Die sichtbare PowerShell-Ausführung blockiert den Aufrufer nicht.");
        deferredLauncher.Complete(new ExecScriptProcessResult(true, 0, null, startedAt, endedAt));
        var successfulOutcome = await pendingExecution;
        Assert(successfulOutcome.IsSuccess && successfulOutcome.ExitCode == 0, "Erfolg wird erst nach Exitcode 0 gemeldet.");
        Assert(successfulOutcome.DebugExecutablePath is null, "Generische Skripte dürfen keine fremde Debug-EXE anbieten.");

        var failedLauncher = new ImmediateExecScriptLauncher(
            new ExecScriptProcessResult(true, 7, null, startedAt, endedAt, "Build fehlgeschlagen", false));
        var failedService = new ExecScriptExecutionService(
            failedLauncher,
            new StubDebugExecutableLocator(null));
        var failedOutcome = await failedService.ExecuteAsync(request, root);
        Assert(
            !failedOutcome.IsSuccess &&
            failedOutcome.ExitCode == 7 &&
            failedOutcome.DebugExecutablePath is null &&
            failedOutcome.FailureReport is not null,
            "Fehlerhafter Exitcode erzeugt nur einen Fehlerbericht und kein App-Start-Angebot.");
        Assert(failedLauncher.CallCount == 1, "Ein Fehlschlag führt zu keiner automatischen Wiederholung.");

        var startErrorService = new ExecScriptExecutionService(
            new ImmediateExecScriptLauncher(new ExecScriptProcessResult(false, null, "Startfehler", startedAt, endedAt)),
            new StubDebugExecutableLocator(null));
        var startError = await startErrorService.ExecuteAsync(request, root);
        Assert(
            !startError.IsSuccess &&
            startError.Message.Contains("Startfehler", StringComparison.Ordinal) &&
            startError.FailureReport?.StartErrorMessage == "Startfehler",
            "Konkrete Startfehler werden im strukturierten Bericht festgehalten.");
        messages.Add("PASS: Exec Script Prozessende / Exitcode / asynchroner Ablauf / kein Auto-Retry");
    }

    private static async Task TestExecScriptFailureReportAsync(ICollection<string> messages)
    {
        var report = new ExecScriptFailureReport(
            "demo.ps1",
            @"C:\Users\Demo\Downloads\demo.ps1",
            new DateTimeOffset(2026, 8, 2, 9, 30, 0, TimeSpan.FromHours(2)),
            new DateTimeOffset(2026, 8, 2, 9, 30, 4, TimeSpan.FromHours(2)),
            5,
            null,
            "PRIVATE_COOKIE_CONTENT",
            true);
        var copyCount = 0;
        string? copiedText = null;
        var session = new ExecScriptFailureSession(report, text =>
        {
            copyCount++;
            copiedText = text;
            return Task.CompletedTask;
        });

        await session.CopyForChatAsync();

        Assert(copyCount == 1, "Für Chat kopieren führt ausschließlich genau einen Clipboard-Schreibvorgang aus.");
        Assert(copiedText is not null &&
               copiedText.Contains("demo.ps1", StringComparison.Ordinal) &&
               copiedText.Contains(report.ScriptPath, StringComparison.Ordinal) &&
               copiedText.Contains("2026-08-02 09:30:00.000 +02:00", StringComparison.Ordinal) &&
               copiedText.Contains("2026-08-02 09:30:04.000 +02:00", StringComparison.Ordinal) &&
               copiedText.Contains("Exitcode 5", StringComparison.Ordinal) &&
               !copiedText.Contains("PRIVATE_COOKIE_CONTENT", StringComparison.Ordinal) &&
               copiedText.Contains("Rohe Konsolen-/Fehlerausgaben bleiben lokal", StringComparison.Ordinal) &&
               copiedText.Contains("Rücknahme: erfolgreich", StringComparison.Ordinal) &&
               copiedText.Contains("bereits Änderungen vorgenommen", StringComparison.Ordinal) &&
               copiedText.Contains("nicht erneut ausgeführt", StringComparison.Ordinal) &&
               copiedText.Contains("erneut heruntergeladen, erkannt und ausdrücklich bestätigt", StringComparison.Ordinal),
            "Der Chat-Bericht enthält alle geforderten Fehler- und Sicherheitshinweise.");
        messages.Add("PASS: Exec-Script-Fehlerdialog / strukturierter Chat-Bericht / reines Kopieren");
    }

    private static async Task TestDebugExecutableLocatorAsync(string root, ICollection<string> messages)
    {
        var locator = new DebugExecutableLocator();
        var locatorRoot = Path.Combine(root, "DebugLocator");
        Directory.CreateDirectory(locatorRoot);
        Assert(locator.FindUnique(locatorRoot) is null, "Ohne passende Debug-EXE wird kein App-Start angeboten.");

        const string project = "<Project><PropertyGroup><OutputType>WinExe</OutputType><TargetFramework>net10.0-windows</TargetFramework></PropertyGroup></Project>";
        await WriteAsync(locatorRoot, "Demo/Demo.csproj", project);
        var firstExecutable = Path.Combine(locatorRoot, "Demo", "bin", "Debug", "net10.0-windows", "Demo.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(firstExecutable)!);
        await File.WriteAllBytesAsync(firstExecutable, new byte[] { 77, 90 });
        Assert(string.Equals(locator.FindUnique(locatorRoot), firstExecutable, StringComparison.OrdinalIgnoreCase), "Genau eine deklarierte Debug-EXE wird eindeutig bestimmt.");

        await WriteAsync(locatorRoot, "Other/Other.csproj", project);
        var secondExecutable = Path.Combine(locatorRoot, "Other", "bin", "Debug", "net10.0-windows", "Other.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(secondExecutable)!);
        await File.WriteAllBytesAsync(secondExecutable, new byte[] { 77, 90 });
        Assert(locator.FindUnique(locatorRoot) is null, "Mehrere passende Debug-EXEs verhindern den App-Start.");

        var wpfRoot = Path.Combine(root, "DebugLocatorWpf");
        await WriteAsync(wpfRoot, "Directory.Build.props", "<Project><PropertyGroup><UseWPF>true</UseWPF></PropertyGroup></Project>");
        await WriteAsync(wpfRoot, "src/AGW.Editor.Wpf/AGW.Editor.Wpf.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><TargetFramework>net9.0-windows</TargetFramework></PropertyGroup></Project>");
        await WriteAsync(wpfRoot, "src/AGW.Editor.Wpf/App.xaml", "<Application />");
        var wpfExecutable = Path.Combine(wpfRoot, "src", "AGW.Editor.Wpf", "bin", "Debug", "net9.0-windows", "win-x64", "AGW.Editor.Wpf.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(wpfExecutable)!);
        await File.WriteAllBytesAsync(wpfExecutable, new byte[] { 77, 90 });
        await WriteAsync(wpfRoot, "src/AGW.Editor.Wpf.Tests/AGW.Editor.Wpf.Tests.csproj", project);
        var testExecutable = Path.Combine(wpfRoot, "src", "AGW.Editor.Wpf.Tests", "bin", "Debug", "net10.0-windows", "AGW.Editor.Wpf.Tests.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(testExecutable)!);
        await File.WriteAllBytesAsync(testExecutable, new byte[] { 77, 90 });
        Assert(string.Equals(locator.FindUnique(wpfRoot), wpfExecutable, StringComparison.OrdinalIgnoreCase),
            "WPF-App mit geerbter Konfiguration und Runtime-Unterordner wird eindeutig bestimmt; Test-EXE bleibt ausgeschlossen.");

        await WriteAsync(wpfRoot, "src/AGW.Runtime.Wpf/AGW.Runtime.Wpf.csproj", project);
        var runtimeExecutable = Path.Combine(wpfRoot, "src", "AGW.Runtime.Wpf", "bin", "Debug", "net10.0-windows", "AGW.Runtime.Wpf.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(runtimeExecutable)!);
        await File.WriteAllBytesAsync(runtimeExecutable, new byte[] { 77, 90 });
        var editorTarget = Path.Combine(wpfRoot, "src", "AGW.Editor.Wpf", "Views", "SceneView.xaml");
        await WriteAsync(wpfRoot, "src/AGW.Editor.Wpf/Views/SceneView.xaml", "<UserControl />");
        Assert(locator.FindUnique(wpfRoot) is null,
            "Zwei echte Nicht-Test-App-Kandidaten bleiben ohne Manifest-Zielbezug mehrdeutig.");
        Assert(string.Equals(
                   locator.FindUniqueForTargets(wpfRoot, new[] { editorTarget }),
                   wpfExecutable,
                   StringComparison.OrdinalIgnoreCase) &&
               locator.DescribeCandidates(wpfRoot, new[] { editorTarget }).Contains("AGW.Runtime.Wpf", StringComparison.Ordinal) &&
               locator.DescribeCandidates(wpfRoot, new[] { editorTarget }).Contains("VERWORFEN", StringComparison.Ordinal),
            "Mehrere App-Kandidaten werden ausschließlich über vollständig enthaltene, bereits geprüfte Manifest-Ziele eindeutig aufgelöst.");
        messages.Add("PASS: Debug-EXE eindeutig / fehlend / mehrdeutig / WPF-geerbt / Runtime-Unterordner / Testausschluss / Manifest-Zielbindung");
    }

    private static void TestExecScriptSuccessSession(ICollection<string> messages)
    {
        var launches = 0;
        var okSession = new ExecScriptSuccessSession("C:\\Demo\\Demo.exe", _ => launches++);
        okSession.Close();
        Assert(!okSession.TryStartApplication() && launches == 0, "OK startet keine App.");

        var startSession = new ExecScriptSuccessSession("C:\\Demo\\Demo.exe", _ => launches++);
        Assert(startSession.TryStartApplication() && !startSession.TryStartApplication() && launches == 1, "App starten startet genau einmal.");

        var unavailableSession = new ExecScriptSuccessSession(null, _ => launches++);
        Assert(!unavailableSession.CanStartApplication && !unavailableSession.TryStartApplication(), "Fehlende oder mehrdeutige EXE verhindert App-Start.");
        messages.Add("PASS: Erfolgsdialog OK / bestätigter App-Start / Eindeutigkeit");
    }

    private static void TestOperationProgressWindow(ICollection<string> messages)
    {
        var originalMainWindow = Application.Current.MainWindow;
        var status = new ProgressTestStatus { BusyText = "Build läuft" };
        var window = new OperationProgressWindow("Test")
        {
            DataContext = status,
            WindowStartupLocation = WindowStartupLocation.Manual,
            Left = -30000,
            Top = -30000
        };
        try
        {
            window.Show();
            var phase = (TextBlock)window.FindName("PhaseText");
            var bar = (System.Windows.Controls.ProgressBar)window.FindName("OperationProgressBar");
            phase.GetBindingExpression(TextBlock.TextProperty)?.UpdateTarget();
            Assert(window.IsVisible && window.Topmost && !window.ShowActivated && !window.ShowInTaskbar &&
                   bar.IsIndeterminate && phase.Text == "Build läuft", "Fortschrittsfenster zeigt die tatsächliche Phase ohne Aktivierung.");
            status.BusyText = "Tests laufen";
            phase.GetBindingExpression(TextBlock.TextProperty)?.UpdateTarget();
            Assert(phase.Text == "Tests laufen", "Fortschrittsfenster aktualisiert die Phase.");
        }
        finally
        {
            window.Complete();
            Application.Current.MainWindow = originalMainWindow;
        }
        Assert(!window.IsVisible, "Fortschrittsfenster wird geschlossen.");
        messages.Add("PASS: Fortschrittsfenster Topmost / Statusbindung / Abschluss");
    }

    private sealed class ProgressTestStatus
    {
        public string BusyText { get; set; } = string.Empty;
    }

    private static async Task TestNestedOperationProgressAsync(ICollection<string> messages)
    {
        var previous = Application.Current.MainWindow;
        var owner = new Window { DataContext = new ProgressTestStatus { BusyText = "Test" } };
        Application.Current.MainWindow = owner;
        try
        {
            using var outer = OperationProgressScope.Start("Test");
            var inner = OperationProgressScope.Start("Test");
            try
            {
                await outer.PendingDisplay;
                Assert(Application.Current.Windows.OfType<OperationProgressWindow>().Count() == 1,
                    "Verschachtelte Aktionen teilen ein Fortschrittsfenster.");
                inner.Dispose();
                Assert(Application.Current.Windows.OfType<OperationProgressWindow>().Count() == 1,
                    "Ein verschachtelter Abschluss schließt das äußere Fortschrittsfenster nicht.");
            }
            finally { inner.Dispose(); }
        }
        finally
        {
            Application.Current.MainWindow = previous;
            owner.Close();
        }
        Assert(!Application.Current.Windows.OfType<OperationProgressWindow>().Any(),
            "Der letzte Abschluss schließt das gemeinsame Fortschrittsfenster.");
        messages.Add("PASS: Verschachtelte Fortschrittsbereiche teilen ein Fenster");
    }

    private static void TestTrayIconLifecycle(ICollection<string> messages)
    {
        var openedCount = 0;
        var trainingCopyCount = 0;
        using var trayIcon = new TrayIconService(
            true,
            () => openedCount++,
            () => { },
            () => { },
            chooseWorkspace: null,
            activateWorkspace: null,
            openWorkspaceFolder: null,
            openDownloadsFolder: null,
            copyTraining: () => trainingCopyCount++);
        Assert(
            TrayIconService.HasActiveIcon && trayIcon.IsVisible && trayIcon.TooltipText == "Chat ABC",
            "Der Start erzeugt genau ein sichtbares Tray-Icon mit dem richtigen Tooltip.");
        Assert(
            trayIcon.ClipboardBongoMenuText == "Clipboard Bongo ausschalten",
            "Das Tray-Menü zeigt beim aktiven Clipboard-Startzustand sofort die passende Aktion.");

        trayIcon.CopyTrainingFromMenu();
        Assert(
            trainingCopyCount == 1,
            "Training kopieren im Tray verwendet genau den bereitgestellten offiziellen Training-Pfad.");

        var duplicateRoot = Path.Combine(Path.GetTempPath(), "ChatABC-Tray-Duplicate");
        Directory.CreateDirectory(duplicateRoot);
        var trayWorkspaceNew = new WorkspaceProfile(
            "ABC-TRAY-NEW",
            "Tray Demo",
            duplicateRoot,
            null,
            "tray-demo",
            DateTimeOffset.UtcNow.AddMinutes(1));
        var trayWorkspaceOld = new WorkspaceProfile(
            "ABC-TRAY-OLD",
            "Tray Demo alt",
            Path.Combine(Path.GetTempPath(), "ChatABC-Tray-Duplicate-Other-Root"),
            null,
            "tray-demo",
            DateTimeOffset.UtcNow);
        trayIcon.UpdateWorkspaces(
            new[] { trayWorkspaceOld, trayWorkspaceNew },
            trayWorkspaceNew);
        Assert(
            trayIcon.WorkspaceMenuEntryCount == 1,
            "Das Tray-Menü zeigt denselben fachlichen WorkspaceKey auch bei unterschiedlichen gespeicherten Root-Pfaden nur einmal.");

        trayIcon.SetClipboardBongoEnabled(true);
        Assert(
            trayIcon.ClipboardBongoMenuText == "Clipboard Bongo ausschalten",
            "Das Tray-Menü kann Clipboard Bongo sichtbar ausschalten.");

        trayIcon.HandleMouseClick(System.Windows.Forms.MouseButtons.Left, 0);
        Assert(openedCount == 0, "Ein einfacher Linksklick öffnet das Tray-Menü und nicht das MainWindow.");
        trayIcon.HandleMouseClick(System.Windows.Forms.MouseButtons.Right, 1);
        Assert(openedCount == 0, "Ein Rechtsklick bleibt ebenfalls dem Tray-Menü vorbehalten.");

        // Exercise real modal WPF confirmations, not the stubbed Apply path.
        foreach (var isChangePackage in new[] { false, true })
        {
            var title = isChangePackage ? "Selftest Change Package" : "Selftest Safe ZIP";
            var observed = false;
            Exception? dialogError = null;
            Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() =>
            {
                var dialog = DialogOwnerPolicy.PendingConfirmation;
                try
                {
                    Assert(dialog is not null && dialog.Title == title && dialog.IsVisible && dialog.Topmost && dialog.ShowInTaskbar && dialog.Owner is null &&
                           DialogOwnerPolicy.HasPendingConfirmation && trayIcon.TooltipText.StartsWith("Bestätigung wartet", StringComparison.Ordinal),
                        "Die wartende Bestätigung ist eigenständig sichtbar und im Tray markiert.");
                    dialog!.WindowState = WindowState.Minimized;
                    trayIcon.HandleMouseClick(System.Windows.Forms.MouseButtons.Left, 1);
                    Assert(dialog.WindowState == WindowState.Normal && dialog.IsVisible && openedCount == 0,
                        "Linksklick stellt genau die wartende Bestätigung wieder her, ohne ein weiteres Fenster zu öffnen.");
                    Assert(!new AppDialogService().ConfirmApply("Konkurrierend", "Darf nicht erscheinen"),
                        "Ein zweiter Apply-Dialog wird während der Bestätigung nicht geöffnet.");
                    observed = true;
                }
                catch (Exception exception) { dialogError = exception; }
                finally { dialog?.Close(); }
            }));
            var service = new AppDialogService();
            var approved = isChangePackage ? service.ConfirmChangePackage(title, "Test") : service.ConfirmApply(title, "Test");
            if (dialogError is not null) throw new InvalidOperationException("Bestätigungsdialog-Selftest", dialogError);
            Assert(observed && !approved && !DialogOwnerPolicy.HasPendingConfirmation &&
                   !trayIcon.TooltipText.StartsWith("Bestätigung wartet", StringComparison.Ordinal),
                "Schließen bestätigt nichts und räumt Tray-Warnzustand vollständig auf.");
        }
        var toast = new AppToast(
            "Chat ABC · Kontext bereit",
            "Demo: Im Chat Strg+V drücken.",
            4000);
        trayIcon.ShowToast(toast);
        Assert(
            trayIcon.LastToast == toast,
            "Tray-Toast übernimmt Titel, Text und Laufzeit.");
        trayIcon.OpenApplicationFromToast();
        Assert(
            openedCount == 1,
            "Ein normaler Klick auf den Tray-Toast öffnet weiterhin Chat ABC.");

        var execToastClickCount = 0;
        var execToast = new AppToast(
            "Chat ABC · Exec Script bereit",
            "Demo",
            4000)
        {
            ClickAction = () => execToastClickCount++
        };
        trayIcon.ShowToast(execToast);
        trayIcon.OpenApplicationFromToast();
        Assert(
            execToastClickCount == 1 &&
            openedCount == 1,
            "Ein Exec-Toast führt seine eigene Aktion genau statt des normalen App-Öffnens aus.");

        try
        {
            using var duplicate = new TrayIconService(true, () => { }, () => { }, () => { });
            throw new InvalidOperationException("Selbsttest fehlgeschlagen: Ein zweites Tray-Icon wurde zugelassen.");
        }
        catch (InvalidOperationException exception) when (
            exception.Message.Contains("bereits ein Chat-ABC-Tray-Icon", StringComparison.Ordinal))
        {
        }

        trayIcon.Dispose();
        Assert(
            !trayIcon.IsVisible && !TrayIconService.HasActiveIcon,
            "Dispose entfernt das Tray-Icon vollständig und mehrfach sicher.");
        trayIcon.Dispose();
        messages.Add("PASS: Tray-Icon eindeutig / Linksklick-Menü / Training kopieren / Workspace-Deduplizierung / MainWindow nur explizit / normale Toasts / Exec-Toast-Aktion / Clipboard-Menü / sauberes Dispose");
    }

    private static void TestCodeNavigation(WorkspaceIndex index, ICollection<string> messages)
    {
        var symbols = CodeNavigationService.BuildSymbolIndex(index);
        var demoType = symbols.FirstOrDefault(symbol =>
            string.Equals(symbol.Name, "DemoType", StringComparison.Ordinal));
        var demoMethod = symbols.FirstOrDefault(symbol =>
            string.Equals(symbol.Name, "RunDemo", StringComparison.Ordinal));
        var references = CodeNavigationService.FindReferences(index, "RunDemo");

        Assert(
            demoType is not null &&
            demoType.Kind == "class" &&
            demoType.RelativePath == "Models/Demo.cs",
            "Code-Navigation indexiert C#-Typdeklarationen mit Datei und Zeile.");
        Assert(
            demoMethod is not null &&
            demoMethod.Kind == "method" &&
            references.Any(reference => reference.RelativePath == "Models/Demo.cs"),
            "Code-Navigation indexiert Methodendeklarationen und findet textuelle Identifier-Vorkommen.");
        messages.Add("PASS: C# Source-Symbolindex / FIND-SYMBOL-Basis / textuelle FIND-REFERENCES-Basis");
    }

    private static void TestIndex(WorkspaceIndex index, ICollection<string> messages)
    {
        Assert(index.Files.Any(file => file.RelativePath == "src/Controls/XDataGrid.cs"), "Index enthält Textdateien.");
        Assert(!index.Files.Any(file => file.RelativePath.Contains("bin/", StringComparison.OrdinalIgnoreCase) ||
                                      file.RelativePath.Contains("obj/", StringComparison.OrdinalIgnoreCase) ||
                                      file.RelativePath.Contains(".git/", StringComparison.OrdinalIgnoreCase) ||
                                      file.RelativePath.Contains(".vs/", StringComparison.OrdinalIgnoreCase) ||
                                      file.RelativePath.Contains(".vs2ai/", StringComparison.OrdinalIgnoreCase) ||
                                      file.RelativePath.Contains(".chatabc-backup/", StringComparison.OrdinalIgnoreCase) ||
                                      file.RelativePath.Contains(".chatabc-backup-", StringComparison.OrdinalIgnoreCase)),
            "Index ignoriert Build-, IDE-, Export- und beide Chat-ABC-Backup-Verzeichnisformen.");
        Assert(!index.Files.Any(file => file.FileName == "image.png"), "Index ignoriert Binärdateien.");
        Assert(!index.Files.Any(file => SensitiveFilePolicy.IsBlocked(file.RelativePath)), "Index blockiert typische sensible Dateien.");
        messages.Add("PASS: Dateiindex-Ausschlüsse");
    }

    private static async Task TestSensitiveContextExportAsync(string root, ICollection<string> messages)
    {
        var path = Path.Combine(root, ".env");
        var file = new WorkspaceFile(path, ".env", ".env", new FileInfo(path).Length);

        try
        {
            await new ContextExportService(new ContextDocumentBuilder())
                .BuildAsync(CreateTestWorkspace(root), "Secret-Test", new[] { file });
            throw new InvalidOperationException("Selbsttest fehlgeschlagen: Sensible Datei wurde unerwartet exportiert.");
        }
        catch (InvalidOperationException exception) when (
            exception.Message.Contains("sensible Datei", StringComparison.OrdinalIgnoreCase) &&
            exception.Message.Contains(".env", StringComparison.OrdinalIgnoreCase))
        {
            messages.Add("PASS: Kontext-Export blockiert sensible Dateien");
        }
    }

    private static void TestResolver(
        string root,
        WorkspaceIndex index,
        ICollection<string> messages)
    {
        var resolver = new FileRequestResolver();
        Assert(resolver.Resolve("src/Controls/XDataGrid.cs", index).Status == FileMatchStatus.Found, "Resolver: exact relative path.");
        Assert(resolver.Resolve("HashFile.cs", index).Status == FileMatchStatus.Found, "Resolver: unique filename.");
        Assert(resolver.Resolve("Program.cs", index).Status == FileMatchStatus.Ambiguous, "Resolver: ambiguous filename.");
        Assert(resolver.Resolve("MissingView.xaml", index).Status == FileMatchStatus.Missing, "Resolver: missing file.");

        var freshPath = Path.Combine(root, "Services", "FreshUntrackedAfterIndex.cs");
        File.WriteAllText(freshPath, "// fresh after index");
        var freshResult = resolver.Resolve(
            "Services/FreshUntrackedAfterIndex.cs",
            index);
        Assert(
            freshResult.Status == FileMatchStatus.Found &&
            freshResult.File?.RelativePath == "Services/FreshUntrackedAfterIndex.cs",
            "Resolver liest eine nach dem Workspace-Index neu entstandene explizite Datei direkt von der Platte.");

        messages.Add("PASS: Resolver exact / unique / ambiguous / missing / frische untracked Datei nach Index");
    }

    private static void TestAmbiguousCandidateSelection(WorkspaceIndex index, ICollection<string> messages)
    {
        var result = new FileRequestResolver().Resolve("Program.cs", index);
        var item = new RequestedFileItemViewModel(result);
        var selectedCandidate = item.Candidates.Single(candidate => candidate.RelativePath == "Client/Program.cs");
        var selectionChangedCount = 0;
        item.SelectionChanged += (_, _) => selectionChangedCount++;

        selectedCandidate.SelectCommand.Execute(null);

        Assert(item.Status == FileMatchStatus.Found, "Kandidatenauswahl löst mehrdeutigen Status auf.");
        Assert(item.File?.RelativePath == "Client/Program.cs", "Kandidatenauswahl übernimmt den gewählten Pfad.");
        Assert(item.IsSelected && item.IsSelectable, "Gewählter Kandidat ist für den Kontext ausgewählt.");
        Assert(!item.IsAmbiguous && item.CandidateCountText.Length == 0, "Mehrdeutigkeitsanzeige verschwindet nach Auswahl.");
        Assert(selectionChangedCount == 1, "Kandidatenauswahl meldet genau eine Auswahländerung.");
        messages.Add("PASS: Banana löst mehrdeutige Kandidaten per Auswahl auf");
    }

    private static void TestWorkspaceTree(WorkspaceIndex index, ICollection<string> messages)
    {
        var root = new WorkspaceTreeBuilder().Build(index);
        Assert(root.IsExpanded && root.Name.Length > 0, "WorkspaceTree besitzt einen geöffneten Root.");
        var requiredGroups = new[] { "Solution", "App", "Views", "ViewModels", "Services", "Models", "Themes", "Extensions", "Testing", "Docs", "Sonstige Dateien" };
        Assert(requiredGroups.All(name => root.Children.Any(child => child.Name == name)), "WorkspaceTree enthält alle logischen Gruppen.");
        var services = root.Children.Single(child => child.Name == "Services");
        Assert(services.Children.Count <= WorkspaceTreeBuilder.MaximumFilesPerGroup + 1, "WorkspaceTree begrenzt Gruppen.");
        Assert(services.Children.Any(child => child.Name.StartsWith("… weitere ", StringComparison.Ordinal)), "WorkspaceTree zeigt Kürzungsknoten.");
        Assert(CountNodes(root) <= WorkspaceTreeBuilder.MaximumTreeItems, "WorkspaceTree bleibt unter dem Gesamtlímit.");
        messages.Add("PASS: WorkspaceTree-Gruppen und Limits");
    }

    private static async Task TestContextDocumentAsync(string root, WorkspaceIndex index, ICollection<string> messages)
    {
        var file = index.Files.Single(item => item.RelativePath == "src/Controls/XDataGrid.cs");
        var workspace = CreateTestWorkspace(root);
        var gitSummary = new GitContextSummary(
            "feature/context-bongo",
            "0123456789abcdef",
            false,
            "## feature/context-bongo\n M MainWindow.xaml");
        var document = await new ContextDocumentBuilder(new StubGitStatusService(gitSummary))
            .BuildAsync(workspace, "Bitte Datei bereitstellen.", new[] { file });
        Assert(document.Contains("## Dateimanifest", StringComparison.Ordinal), "Kontextdokument enthält Manifest.");
        Assert(document.Contains("SHA-256:", StringComparison.Ordinal), "Kontextdokument enthält SHA-256.");
        Assert(document.Contains("````csharp", StringComparison.Ordinal), "Kontextdokument erweitert Fence bei Backticks.");
        Assert(document.Contains("## Git-Basis", StringComparison.Ordinal) &&
               document.Contains("## Verbindliches Änderungsziel", StringComparison.Ordinal) &&
               document.Contains(workspace.WorkspaceId, StringComparison.Ordinal) &&
               document.Contains("0123456789abcdef", StringComparison.Ordinal) &&
               document.Contains("feature/context-bongo", StringComparison.Ordinal) &&
               document.Contains("Working Tree: unrein", StringComparison.Ordinal),
            "Kontextdokument enthält Git-Basisdaten.");
        messages.Add("PASS: ContextDocument Manifest / SHA-256 / Backtick-Fence / Git-Basis");
    }

    private static async Task TestContextZipPackageAsync(
        string root,
        ICollection<string> messages)
    {
        var sourceDirectory = Path.Combine(root, "ZipSource");
        var exportDirectory = Path.Combine(root, "ZipExports");
        Directory.CreateDirectory(sourceDirectory);
        Directory.CreateDirectory(exportDirectory);

        var textPath = Path.Combine(sourceDirectory, "Utf8Bom.cs");
        var binaryPath = Path.Combine(sourceDirectory, "raw.bin");
        var textBytes = new byte[]
        {
            0xEF, 0xBB, 0xBF,
            0x61, 0x0D, 0x0A,
            0x62, 0x0D, 0x0A
        };
        var binaryBytes = new byte[] { 0x00, 0xFF, 0x01, 0x02, 0x7F };

        await File.WriteAllBytesAsync(textPath, textBytes);
        await File.WriteAllBytesAsync(binaryPath, binaryBytes);

        var files = new[]
        {
            new WorkspaceFile(
                textPath,
                "ZipSource/Utf8Bom.cs",
                "Utf8Bom.cs",
                textBytes.LongLength),
            new WorkspaceFile(
                binaryPath,
                "ZipSource/raw.bin",
                "raw.bin",
                binaryBytes.LongLength)
        };

        var git = new GitContextSummary(
            "feature/zip-package",
            "0123456789abcdef0123456789abcdef01234567",
            false,
            "## feature/zip-package");
        var service = new ContextExportService(
            new ContextDocumentBuilder(),
            gitStatusService: new StubGitStatusService(git));
        var zipPath = Path.Combine(
            exportDirectory,
            "Test.chatabc.context.zip");

        const string originalRequest =
            "CHAT-ABC-REQUEST: CURRENT-FILES\nZipSource/Utf8Bom.cs\nZipSource/raw.bin\nOUTPUT: ZIP";
        const string decisionReason =
            "AUTO verwendet ZIP wegen einer Nicht-Textdatei.";

        await service.WriteContextPackageZipAsync(
            zipPath,
            CreateTestWorkspace(root),
            originalRequest,
            files,
            decisionReason);

        Assert(File.Exists(zipPath), "Echtes ZIP-Kontextpaket wurde erzeugt.");

        using var archive = ZipFile.OpenRead(zipPath);
        var entryNames = archive.Entries
            .Select(entry => entry.FullName)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        Assert(
            entryNames.SequenceEqual(
                new[]
                {
                    "files/ZipSource/Utf8Bom.cs",
                    "files/ZipSource/raw.bin",
                    "manifest.json",
                    "manifest.md"
                },
                StringComparer.Ordinal),
            "ZIP enthält ausschließlich manifest.md, manifest.json und Originaldateien unter files/.");

        static async Task<byte[]> ReadEntryBytesAsync(ZipArchiveEntry entry)
        {
            await using var stream = entry.Open();
            using var memory = new MemoryStream();
            await stream.CopyToAsync(memory);
            return memory.ToArray();
        }

        var zippedTextBytes = await ReadEntryBytesAsync(
            archive.GetEntry("files/ZipSource/Utf8Bom.cs")
            ?? throw new InvalidOperationException("Textdatei fehlt im ZIP."));
        var zippedBinaryBytes = await ReadEntryBytesAsync(
            archive.GetEntry("files/ZipSource/raw.bin")
            ?? throw new InvalidOperationException("Binärdatei fehlt im ZIP."));

        Assert(
            textBytes.SequenceEqual(zippedTextBytes) &&
            binaryBytes.SequenceEqual(zippedBinaryBytes),
            "ZIP erhält Encoding, BOM, Zeilenenden und Binärbytes bytegenau.");

        var manifestJsonBytes = await ReadEntryBytesAsync(
            archive.GetEntry("manifest.json")
            ?? throw new InvalidOperationException("manifest.json fehlt."));
        using var manifest = JsonDocument.Parse(manifestJsonBytes);
        var rootElement = manifest.RootElement;

        Assert(
            rootElement.GetProperty("protocol").GetString() == "ChatABC.Context/1.0" &&
            rootElement.GetProperty("workspaceId").GetString() == "ABC-TEST0001" &&
            rootElement.GetProperty("workspaceName").GetString() ==
                new DirectoryInfo(root).Name &&
            rootElement.GetProperty("repositoryRoot").GetString() ==
                Path.GetFullPath(root) &&
            rootElement.GetProperty("solution").GetString() == "ChatABC.slnx" &&
            rootElement.GetProperty("branch").GetString() ==
                "feature/zip-package" &&
            rootElement.GetProperty("commit").GetString() ==
                "0123456789abcdef0123456789abcdef01234567" &&
            !rootElement.GetProperty("workingTreeClean").GetBoolean() &&
            rootElement.GetProperty("originalRequest").GetString() ==
                originalRequest &&
            rootElement.GetProperty("output").GetString() == "ZIP" &&
            rootElement.GetProperty("decisionReason").GetString() ==
                decisionReason,
            "manifest.json enthält Workspace-, Git-, Request- und Ausgabe-Metadaten.");

        var manifestFiles = rootElement.GetProperty("files")
            .EnumerateArray()
            .ToDictionary(
                item => item.GetProperty("path").GetString()
                    ?? throw new InvalidOperationException("Manifestpfad fehlt."),
                StringComparer.Ordinal);

        var textManifest = manifestFiles["ZipSource/Utf8Bom.cs"];
        var binaryManifest = manifestFiles["ZipSource/raw.bin"];
        var expectedTextHash = Convert.ToHexString(
            SHA256.HashData(textBytes)).ToLowerInvariant();
        var expectedBinaryHash = Convert.ToHexString(
            SHA256.HashData(binaryBytes)).ToLowerInvariant();

        Assert(
            textManifest.GetProperty("sha256").GetString() ==
                expectedTextHash &&
            textManifest.GetProperty("size").GetInt64() ==
                textBytes.LongLength &&
            textManifest.GetProperty("encoding").GetString() ==
                "utf-8-bom" &&
            textManifest.GetProperty("lineEnding").GetString() ==
                "CRLF" &&
            binaryManifest.GetProperty("sha256").GetString() ==
                expectedBinaryHash &&
            binaryManifest.GetProperty("size").GetInt64() ==
                binaryBytes.LongLength &&
            binaryManifest.GetProperty("encoding").GetString() ==
                "binary-or-unknown",
            "manifest.json enthält SHA-256, echte Bytegröße, Encoding und Zeilenenden.");

        var manifestMarkdownBytes = await ReadEntryBytesAsync(
            archive.GetEntry("manifest.md")
            ?? throw new InvalidOperationException("manifest.md fehlt."));
        var manifestMarkdown = new System.Text.UTF8Encoding(
            encoderShouldEmitUTF8Identifier: false,
            throwOnInvalidBytes: true).GetString(manifestMarkdownBytes);

        Assert(
            manifestMarkdown.Contains("Ausgabe: `ZIP`", StringComparison.Ordinal) &&
            manifestMarkdown.Contains(decisionReason, StringComparison.Ordinal) &&
            manifestMarkdown.Contains("ZipSource/Utf8Bom.cs", StringComparison.Ordinal) &&
            manifestMarkdown.Contains("ZipSource/raw.bin", StringComparison.Ordinal) &&
            manifestMarkdown.Contains(expectedTextHash, StringComparison.Ordinal) &&
            manifestMarkdown.Contains(expectedBinaryHash, StringComparison.Ordinal),
            "manifest.md beschreibt Ausgabegrund, Originalpfade und SHA-256.");

        messages.Add(
            "PASS: Echtes ZIP manifest.md / manifest.json / Originalpfade / Originalbytes / SHA-256");
    }

    private static async Task TestFullSolutionSnapshotZipAsync(
        string root,
        ICollection<string> messages)
    {
        var exportDirectory = Path.Combine(root, "FullSnapshotExports");
        Directory.CreateDirectory(exportDirectory);

        var index = await new FileIndexService().BuildAsync(root);
        var workspace = CreateTestWorkspace(root);
        var git = new GitContextSummary(
            "feature/full-snapshot",
            "fedcba9876543210fedcba9876543210fedcba98",
            false,
            "## feature/full-snapshot");
        var service = new ContextExportService(new ContextDocumentBuilder());
        var zipPath = Path.Combine(
            exportDirectory,
            "Full.chatabc.solution-snapshot.zip");

        await service.WriteFullSolutionSnapshotZipAsync(
            zipPath,
            workspace,
            index,
            git,
            guidance: null);

        using var archive = ZipFile.OpenRead(zipPath);

        Assert(
            archive.GetEntry("manifest.json") is not null &&
            archive.GetEntry("manifest.md") is not null &&
            archive.GetEntry("project-map.md") is not null &&
            archive.GetEntry("file-index.md") is not null,
            "Full Snapshot enthält manifest.json, manifest.md, project-map.md und file-index.md.");

        Assert(
            index.Files.All(file =>
                archive.GetEntry("files/" + file.RelativePath) is not null),
            "Full Snapshot enthält jede sichere indexierte Datei unter files/ mit relativem Originalpfad.");

        static async Task<string> ReadTextEntryAsync(
            ZipArchive archive,
            string entryName)
        {
            var entry = archive.GetEntry(entryName)
                ?? throw new InvalidOperationException(
                    $"Snapshot-Eintrag fehlt: {entryName}");
            await using var stream = entry.Open();
            using var reader = new StreamReader(stream);
            return await reader.ReadToEndAsync();
        }

        var projectMap = await ReadTextEntryAsync(
            archive,
            "project-map.md");
        var fileIndex = await ReadTextEntryAsync(
            archive,
            "file-index.md");

        Assert(
            projectMap.Contains("# Chat ABC · Project Map", StringComparison.Ordinal) &&
            projectMap.Contains("feature/full-snapshot", StringComparison.Ordinal),
            "Full Snapshot Project Map enthält Projektkarte und dieselbe Git-Basis.");

        Assert(
            fileIndex.Contains("# Chat ABC · File Index", StringComparison.Ordinal) &&
            fileIndex.Contains($"Indexierte Dateien: {index.Files.Count}", StringComparison.Ordinal) &&
            index.Files.All(file =>
                fileIndex.Contains($"`{file.RelativePath}`", StringComparison.Ordinal)),
            "Full Snapshot File Index ist vollständig und ungekürzt.");

        messages.Add(
            "PASS: Full Solution Snapshot ZIP / Project Map / vollständiger File Index / alle Originaldateien");
    }

    private static async Task TestUnreadableContextFileAsync(string root, WorkspaceIndex index, ICollection<string> messages)
    {
        var file = index.Files.Single(item => item.RelativePath == "src/Controls/XDataGrid.cs");
        await using var lockStream = new FileStream(file.AbsolutePath, FileMode.Open, FileAccess.Read, FileShare.None);

        try
        {
            await new ContextDocumentBuilder().BuildAsync(
                CreateTestWorkspace(root),
                "Lock-Test",
                new[] { file });
            throw new InvalidOperationException("Selbsttest fehlgeschlagen: Gesperrte Datei wurde unerwartet exportiert.");
        }
        catch (InvalidOperationException exception) when (
            exception.Message.Contains(file.RelativePath, StringComparison.OrdinalIgnoreCase) &&
            exception.InnerException is IOException)
        {
            messages.Add("PASS: ContextDocument meldet gesperrte Datei verständlich");
        }
    }

    private static async Task TestGitStatusServiceAsync(string root, ICollection<string> messages)
    {
        static async Task RunGitAsync(
            string arguments,
            string workingDirectory)
        {
            using var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "git",
                    Arguments = arguments,
                    WorkingDirectory = workingDirectory,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    StandardOutputEncoding = System.Text.Encoding.UTF8,
                    StandardErrorEncoding = System.Text.Encoding.UTF8,
                    UseShellExecute = false,
                    CreateNoWindow = true
                }
            };

            process.Start();
            var outputTask = process.StandardOutput.ReadToEndAsync();
            var errorTask = process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync();
            var output = await outputTask;
            var error = await errorTask;

            if (process.ExitCode != 0)
            {
                throw new InvalidOperationException(
                    $"Selftest-Git-Befehl '{arguments}' fehlgeschlagen: " +
                    $"{(string.IsNullOrWhiteSpace(error) ? output : error).Trim()}");
            }
        }

        var result = await new GitStatusService().GetStatusAsync(root);
        Assert(result.Contains("git status --short --branch", StringComparison.Ordinal), "GitStatusService führt Statusabfrage aus.");
        Assert(result.Contains("git diff --stat", StringComparison.Ordinal), "GitStatusService führt Diff-Stat-Abfrage aus.");

        var unicodeRepository = Path.Combine(root, "GitUnicode");
        Directory.CreateDirectory(unicodeRepository);

        await RunGitAsync("init", unicodeRepository);
        await RunGitAsync(
            "config user.email selftest@example.invalid",
            unicodeRepository);
        await RunGitAsync(
            "config user.name ChatABC-SelfTest",
            unicodeRepository);

        var unicodeFile = Path.Combine(
            unicodeRepository,
            "Unicode.md");
        await File.WriteAllTextAsync(
            unicodeFile,
            "Ausgang\n");

        await RunGitAsync(
            "add Unicode.md",
            unicodeRepository);
        await RunGitAsync(
            "commit -m baseline",
            unicodeRepository);

        const string unicodeChange =
            "Änderung · vollständig • geprüft";
        await File.WriteAllTextAsync(
            unicodeFile,
            unicodeChange + "\n");

        var changeContext = await new GitStatusService()
            .BuildChangeContextAsync(unicodeRepository);

        Assert(
            changeContext.IsRepository &&
            changeContext.IsSafe &&
            changeContext.Markdown.Contains(
                unicodeChange,
                StringComparison.Ordinal) &&
            !changeContext.Markdown.Contains(
                "Ã",
                StringComparison.Ordinal) &&
            !changeContext.Markdown.Contains(
                "Â·",
                StringComparison.Ordinal) &&
            !changeContext.Markdown.Contains(
                "â€¢",
                StringComparison.Ordinal),
            "Git-Änderungen erhalten UTF-8-Umlaute und Sonderzeichen aus echtem git diff ohne Mojibake.");

        var untrackedDirectory = Path.Combine(unicodeRepository, "Effects");
        Directory.CreateDirectory(untrackedDirectory);
        await File.WriteAllTextAsync(
            Path.Combine(untrackedDirectory, "MovementMountPresentationController.cs"),
            "// untracked\n");
        var gitSummary = await new GitStatusService()
            .GetContextSummaryAsync(unicodeRepository);
        Assert(
            gitSummary is not null &&
            gitSummary.ShortStatus.Contains(
                "?? Effects/MovementMountPresentationController.cs",
                StringComparison.Ordinal) &&
            !gitSummary.ShortStatus.Contains(
                "?? Effects/\n",
                StringComparison.Ordinal),
            "Git-Status löst untracked Verzeichnisse mit --untracked-files=all in einzelne Dateien auf.");

        messages.Add("PASS: GitStatusService read-only / reales git diff UTF-8 / untracked einzeln / keine Mojibake-Ausgabe");
    }

    private static void TestGitChangeContextFormatter(ICollection<string> messages)
    {
        var markdown = GitChangeContextFormatter.Format(
            "feature/demo",
            "0123456789abcdef",
            "## feature/demo\n M MainWindow.xaml",
            "MainWindow.xaml | 2 ++",
            "diff --git a/MainWindow.xaml b/MainWindow.xaml",
            string.Empty,
            new[] { "MainWindow.xaml" });

        Assert(markdown.Contains("# Chat ABC · Git-Änderungen", StringComparison.Ordinal), "Diff Bongo besitzt eine klare Überschrift.");
        Assert(markdown.Contains("git status --short --branch", StringComparison.Ordinal), "Diff Bongo enthält Git-Status.");
        Assert(markdown.Contains("git diff --stat", StringComparison.Ordinal), "Diff Bongo enthält Diff-Stat.");
        Assert(markdown.Contains("MainWindow.xaml", StringComparison.Ordinal), "Diff Bongo listet betroffene Dateien.");
        messages.Add("PASS: Diff Bongo Markdown-Format");
    }

    private static async Task TestGitChangesWorkspaceTargetConsistencyAsync(
        string root,
        ICollection<string> messages)
    {
        const string branch = "feature/test-foundation";
        const string commit = "1aa9cc765d9e440e04a4de34ac1bb4cdf7d5d6da";
        var gitSummary = new GitContextSummary(
            branch,
            commit,
            true,
            "## feature/test-foundation");

        var changeMarkdown = GitChangeContextFormatter.Format(
            branch,
            commit,
            "## feature/test-foundation",
            "Keine Änderungen.",
            "Keine Änderungen.",
            "Keine Änderungen.",
            Array.Empty<string>());

        var gitService = new StubGitStatusService(
            gitSummary,
            new GitChangeContextResult(
                true,
                true,
                changeMarkdown,
                "Git-Änderungen sind für den Chat aufbereitet."));

        var downloads = Path.Combine(root, "GitChangesDownloads");
        Directory.CreateDirectory(downloads);
        var dialog = new ScriptedWorkspaceDialogService();
        var clipboard = new StubClipboardService();
        using var viewModel = CreateWorkflowViewModel(
            root,
            downloads,
            dialog,
            clipboard,
            new StubClipboardMonitorService(),
            new CountingFileRequestResolver(),
            new StubExecScriptPromptService(),
            new ImmediateExecScriptLauncher(
                new ExecScriptProcessResult(
                    true,
                    0,
                    null,
                    DateTimeOffset.UtcNow,
                    DateTimeOffset.UtcNow)),
            gitStatusService: gitService);

        dialog.Enqueue(root);
        await viewModel.ChooseWorkspaceCommand.ExecuteAsync(null);
        await viewModel.CopyGitChangesAsync();

        var markdownPath = clipboard.FilePath
            ?? throw new InvalidOperationException(
                "Git-Änderungen haben keinen Markdown-Dateipfad geliefert.");

        Assert(
            File.Exists(markdownPath) &&
            markdownPath.EndsWith(
                "ChatABC-Git-Changes.md",
                StringComparison.OrdinalIgnoreCase),
            "Git-Änderungen liegen als ChatABC-Git-Changes.md in der Zwischenablage.");

        var markdown = await File.ReadAllTextAsync(markdownPath);
        Assert(
            CountOccurrences(markdown, branch) >= 2 &&
            CountOccurrences(markdown, commit) >= 2 &&
            !markdown.Contains("(kein Git-Repository)", StringComparison.Ordinal) &&
            !markdown.Contains("(nicht verfügbar)", StringComparison.Ordinal),
            "Git-Änderungen verwenden im verbindlichen Änderungsziel und im Diff-Bongo dieselben Git-Metadaten.");

        messages.Add("PASS: Git-Änderungen Zielblock und Diff-Bongo verwenden identische Git-Metadaten");
    }

    private static int CountOccurrences(string text, string value)
    {
        var count = 0;
        var index = 0;

        while ((index = text.IndexOf(value, index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += value.Length;
        }

        return count;
    }

    private static async Task WriteAsync(string root, string relativePath, string content)
    {
        var path = Path.Combine(root, relativePath.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllTextAsync(path, content);
    }

    private static int CountNodes(WorkspaceTreeItemViewModel node) => 1 + node.Children.Sum(CountNodes);

    private static WorkspaceProfile CreateTestWorkspace(string root) => new(
        "ABC-TEST0001",
        new DirectoryInfo(root).Name,
        Path.GetFullPath(root),
        Path.Combine(root, "ChatABC.slnx"),
        "chatabc-test",
        new DateTimeOffset(2026, 8, 3, 12, 0, 0, TimeSpan.FromHours(2)));

    private static void AssertContains(IEnumerable<string> values, string expected, string message) =>
        Assert(values.Contains(expected, StringComparer.OrdinalIgnoreCase), message);

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("Selbsttest fehlgeschlagen: " + message);
    }

    private sealed class NullGitStatusService : IGitStatusService
    {
        public Task<string> GetStatusAsync(
            string workingDirectory,
            CancellationToken cancellationToken = default) =>
            Task.FromResult("Der Workspace ist kein Git-Repository.");

        public Task<GitContextSummary?> GetContextSummaryAsync(
            string workingDirectory,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<GitContextSummary?>(null);

        public Task<GitChangeContextResult> BuildChangeContextAsync(
            string workingDirectory,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(
                new GitChangeContextResult(
                    false,
                    true,
                    string.Empty,
                    "Der Workspace ist kein Git-Repository."));
    }

    private sealed class StubGitStatusService(
        GitContextSummary summary,
        GitChangeContextResult? changeContextResult = null) : IGitStatusService
    {
        public Task<string> GetStatusAsync(string workingDirectory, CancellationToken cancellationToken = default) =>
            Task.FromResult(summary.ShortStatus);

        public Task<GitContextSummary?> GetContextSummaryAsync(
            string workingDirectory,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<GitContextSummary?>(summary);

        public Task<GitChangeContextResult> BuildChangeContextAsync(
            string workingDirectory,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(
                changeContextResult ??
                new GitChangeContextResult(
                    false,
                    true,
                    string.Empty,
                    "Nicht im Stub benötigt."));
    }

    private sealed class DeferredExecScriptLauncher : IExecScriptLauncher
    {
        private readonly TaskCompletionSource<ExecScriptProcessResult> _completion =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task<ExecScriptProcessResult> LaunchAsync(
            ScriptLaunchRequest request,
            CancellationToken cancellationToken = default) => _completion.Task;

        public void Complete(ExecScriptProcessResult result) => _completion.SetResult(result);
    }

    private sealed class ImmediateExecScriptLauncher(ExecScriptProcessResult result) : IExecScriptLauncher
    {
        public int CallCount { get; private set; }

        public Task<ExecScriptProcessResult> LaunchAsync(
            ScriptLaunchRequest request,
            CancellationToken cancellationToken = default)
        {
            CallCount++;
            return Task.FromResult(result);
        }
    }

    private sealed class StubDebugExecutableLocator(string? path) : IDebugExecutableLocator
    {
        public string? FindUnique(string workspacePath) => path;
    }

    private sealed class StubClipboardMonitorService : IClipboardMonitorService
    {
        public event EventHandler<ClipboardTextChangedEventArgs>? TextChanged;

        public bool IsRunning { get; private set; }

        public int StartCount { get; private set; }

        public void Start()
        {
            StartCount++;
            IsRunning = true;
        }

        public void Stop() => IsRunning = false;

        public void Raise(uint sequenceNumber, string text)
        {
            if (IsRunning)
            {
                TextChanged?.Invoke(this, new ClipboardTextChangedEventArgs(sequenceNumber, text));
            }
        }

        public void RaiseAddressed(MainViewModel viewModel, uint sequenceNumber, string text)
        {
            // Existing workflow fixtures explicitly address the workspace they activated.
            // Raw routing/negative regressions use Raise, without this convenience helper.
            if (ClipboardRequestDetector.IsExplicitChatAbcRequest(text) &&
                !text.Contains("WORKSPACE-ID:", StringComparison.OrdinalIgnoreCase))
                text += $"\nWORKSPACE-ID: {viewModel.WorkspaceId}";
            Raise(sequenceNumber, text);
        }

        public void Dispose() => Stop();
    }

    private static void TestClipboardOwnOutputGuard(ICollection<string> messages)
    {
        var now = new DateTimeOffset(2026, 8, 3, 14, 0, 0, TimeSpan.Zero);
        var guard = new ClipboardOwnOutputGuard(() => now);

        guard.Register("eigener Kontext");
        Assert(!guard.ShouldSuppress("fremder Text"), "Eigenausgabe-Schutz unterdrückt keinen fremden Text.");
        Assert(guard.ShouldSuppress("eigener Kontext"), "Eigenausgabe wird genau einmal erkannt.");
        Assert(!guard.ShouldSuppress("eigener Kontext"), "Bewusstes erneutes Kopieren desselben Textes bleibt möglich.");

        guard.Register("veraltete Ausgabe");
        now = now.AddSeconds(11);
        Assert(!guard.ShouldSuppress("veraltete Ausgabe"), "Eigenausgabe-Marker verfällt kurzlebig.");
        messages.Add("PASS: Clipboard-Eigenausgabe exakt einmal / fremder Text / Ablaufzeit");
    }

    private sealed class MemoryWorkspaceStore : IWorkspaceStore
    {
        private WorkspaceCatalog _catalog = WorkspaceCatalog.Empty;

        public string StoragePath => "memory://workspaces.v1.json";

        public Task<WorkspaceCatalog> LoadAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(_catalog);

        public Task SaveAsync(WorkspaceCatalog catalog, CancellationToken cancellationToken = default)
        {
            _catalog = catalog;
            return Task.CompletedTask;
        }
    }

    private sealed class MemoryDevelopmentSessionStore : IDevelopmentSessionStore
    {
        public int SaveCount { get; private set; }

        public Task<DevelopmentSession?> LoadLatestAsync(string workspaceId, string correlationId, CancellationToken cancellationToken = default) =>
            Task.FromResult<DevelopmentSession?>(null);

        public Task SaveAsync(DevelopmentSession session, CancellationToken cancellationToken = default)
        {
            SaveCount++;
            return Task.CompletedTask;
        }
    }

    private sealed class StubClipboardService : IClipboardService
    {
        public List<string> WrittenTexts { get; } = new();
        public int WriteCount { get; private set; }
        public string? Text { get; set; }

        public string? FilePath { get; private set; }

        public string? CompanionFilePath { get; private set; }

        public int FileWithTextCount { get; private set; }

        public string? GetText() => Text;

        public Task SetTextAsync(string text, CancellationToken cancellationToken = default)
        {
            WrittenTexts.Add(text);
            WriteCount++;
            Text = text;
            FilePath = null;
            CompanionFilePath = null;
            return Task.CompletedTask;
        }

        public Task SetFileAsync(string filePath, CancellationToken cancellationToken = default)
        {
            WriteCount++;
            Text = null;
            FilePath = filePath;
            CompanionFilePath = null;
            return Task.CompletedTask;
        }

        public async Task SetFileWithTextAsync(
            string filePath,
            string text,
            CancellationToken cancellationToken = default)
        {
            FileWithTextCount++;
            WriteCount++;
            FilePath = filePath;
            CompanionFilePath = Path.Combine(
                Path.GetDirectoryName(filePath)
                    ?? throw new InvalidOperationException(
                        "Testpfad besitzt kein Verzeichnis."),
                Path.GetFileNameWithoutExtension(filePath) +
                ".Begleittext.md");

            await File.WriteAllTextAsync(
                CompanionFilePath,
                text,
                cancellationToken);
            Text = null;
        }
    }

    private sealed class BlockingFinalClipboardService : IClipboardService
    {
        private readonly TaskCompletionSource<bool> _releaseFinalWrite =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public string? Text { get; set; }

        public string? FilePath { get; private set; }

        public int ProcessingWriteCount { get; private set; }

        public int FinalWriteAttemptCount { get; private set; }
        public int DiscoveryWriteCount { get; private set; }

        public bool FinalWriteStarted => FinalWriteAttemptCount > 0;

        public string? GetText() => Text;

        public Task SetTextAsync(
            string text,
            CancellationToken cancellationToken = default)
        {
            Text = text;
            FilePath = null;
            if (text.StartsWith(
                    "CHAT-ABC-RESULT: PROCESSING",
                    StringComparison.Ordinal))
            {
                ProcessingWriteCount++;
            }

            return Task.CompletedTask;
        }

        public async Task SetFileAsync(
            string filePath,
            CancellationToken cancellationToken = default)
        {
            if (Path.GetFileName(filePath) == "ChatABC-Workspaces.md")
            {
                DiscoveryWriteCount++;
                FilePath = filePath;
                Text = null;
                return;
            }
            FinalWriteAttemptCount++;
            await _releaseFinalWrite.Task.WaitAsync(cancellationToken);
            FilePath = filePath;
            Text = null;
        }

        public async Task SetFileWithTextAsync(
            string filePath,
            string text,
            CancellationToken cancellationToken = default)
        {
            FinalWriteAttemptCount++;
            await _releaseFinalWrite.Task.WaitAsync(cancellationToken);
            FilePath = filePath;
            Text = null;
        }

        public void ReleaseFinalWrite() =>
            _releaseFinalWrite.TrySetResult(true);
    }

    private sealed class ScriptedClipboardService : IClipboardService
    {
        private readonly Queue<Func<string?>> _reads = new();

        public int ReadCount { get; private set; }

        public void Enqueue(Func<string?> read) => _reads.Enqueue(read);

        public string? GetText()
        {
            ReadCount++;
            return _reads.Count > 0 ? _reads.Dequeue()() : null;
        }

        public Task SetTextAsync(string text, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task SetFileAsync(string filePath, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task SetFileWithTextAsync(
            string filePath,
            string text,
            CancellationToken cancellationToken = default) => Task.CompletedTask;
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

    private sealed class StubAppDialogService : IAppDialogService
    {
        public void ShowAbout() { }
        public void ShowError(string title, string message) { }
        public void ShowInfo(string title, string message) { }
        public bool ConfirmApply(string title, string message) => false;
    }

    private sealed class ScriptedAppDialogService : IAppDialogService
    {
        public bool NextConfirmation { get; set; }
        public int ConfirmApplyCount { get; private set; }
        public string? LastTitle { get; private set; }
        public string? LastMessage { get; private set; }
        public Action? OnConfirmApply { get; set; }

        public void ShowAbout() { }
        public void ShowError(string title, string message) { }
        public void ShowInfo(string title, string message) { }

        public bool ConfirmApply(string title, string message)
        {
            ConfirmApplyCount++;
            LastTitle = title;
            LastMessage = message;
            OnConfirmApply?.Invoke();
            return NextConfirmation;
        }
    }

    private sealed class StubExecScriptPromptService : IExecScriptPromptService
    {
        public int ShowCount { get; private set; }
        public Action? ConfirmLaunch { get; private set; }

        public void Show(ScriptLaunchRequest request, Action<ScriptLaunchRequest> launch)
        {
            ShowCount++;
            ConfirmLaunch = () => launch(request);
        }
        public void Dismiss() { }
        public void Dispose() { }
    }

    private sealed class ScriptedWorkspaceDialogService : IWorkspaceDialogService
    {
        private readonly Queue<string?> _paths = new();

        public void Enqueue(string? path) => _paths.Enqueue(path);

        public string? SelectWorkspace(string? initialDirectory) =>
            _paths.Count > 0 ? _paths.Dequeue() : null;
    }

    private sealed class CountingFileRequestResolver : IFileRequestResolver
    {
        private readonly FileRequestResolver _inner = new();

        public int CallCount { get; private set; }

        public FileMatchResult Resolve(string requestedPath, WorkspaceIndex index)
        {
            CallCount++;
            return _inner.Resolve(requestedPath, index);
        }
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

    private sealed class TrackingApplicationLauncher(bool throwOnLaunch = false) : IApplicationLauncher
    {
        public int CallCount { get; private set; }
        public string? LastExecutablePath { get; private set; }

        public void Launch(string executablePath)
        {
            CallCount++;
            LastExecutablePath = executablePath;
            if (throwOnLaunch)
            {
                throw new InvalidOperationException("simulierter Startfehler");
            }
        }
    }
}
