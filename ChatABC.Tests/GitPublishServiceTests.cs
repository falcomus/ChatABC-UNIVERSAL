using System.Diagnostics;
using ChatABC.Models;
using ChatABC.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ChatABC.Tests;

[TestClass]
public sealed class GitPublishServiceTests
{
    private readonly List<string> _temporaryRepositories = new();

    [TestCleanup]
    public void CleanupRepositories()
    {
        var failures = new List<Exception>();
        foreach (var path in _temporaryRepositories)
        {
            try { DeleteGitTestDirectory(path); }
            catch (Exception exception) { failures.Add(new IOException($"Cleanup failed for {path}", exception)); }
        }
        if (failures.Count > 0) throw new AggregateException("Test repository cleanup failed.", failures);
    }

    [TestMethod]
    public void Parser_RecognizesOnlyDocumentedGitPublishSyntax()
    {
        var parser = new ChatProtocolRequestParser();
        Assert.IsTrue(parser.TryParse("""
            CHAT-ABC-REQUEST: GIT_PUBLISH
            WORKSPACE-ID: ABC-GIT
            FILES:
            src/Demo.txt
            COMMIT-MESSAGE: Publish demo
            REMOTE: origin
            TARGET-BRANCH: main
            """, out var request));

        Assert.IsNotNull(request);
        Assert.IsTrue(request!.IsValid);
        Assert.AreEqual(ChatProtocolRequestKind.GitPublish, request.Kind);
        Assert.AreEqual("src/Demo.txt", request.Query);
        Assert.AreEqual("Publish demo", request.CommitMessage);
        Assert.IsFalse(parser.TryParse("CHAT-ABC-REQUEST: GIT-PUBLISH", out _));
    }

    [TestMethod]
    public void Parser_PreservesPublishMetadata_ForCompleteThirtyNineFileRequest()
    {
        var files = new[]
        {
            ".gitignore", "App.xaml.cs", "ChatABC.Tests/ChangePackageProtocolTests.cs",
            "ChatABC.Tests/ContextExportServiceTests.cs", "ChatABC.Tests/WorkspaceDevelopmentSessionGuardTests.cs",
            "Guidance/general-development-quality.v1.md", "MainWindow.xaml", "Models/ChatProtocolRequest.cs",
            "Services/ChangePackageService.cs", "Services/ChatCapabilityManifestFormatter.cs",
            "Services/ChatProtocolRequestParser.cs", "Services/ChatTrainingService.cs",
            "Services/ClipboardRequestDetector.cs", "Services/ContextExportService.cs", "Services/ExecScriptParser.cs",
            "Services/IContextExportService.cs", "Services/JsonWorkspaceStore.cs", "Services/TrayIconService.cs",
            "Services/UpdatePackageService.cs", "Services/WorkspaceCommandRunner.cs", "Services/WorkspaceGuard.cs",
            "Services/WorkspaceTargetFormatter.cs", "Testing/Phase1SelfTest.cs", "ViewModels/MainViewModel.cs",
            "ChatABC.Tests/GitPublishServiceTests.cs", "ChatABC.Tests/MultiInstanceTests.cs",
            "ChatABC.Tests/OperationDiagnosticTests.cs", "ChatABC.Tests/OperationProgressScopeTests.cs",
            "ChatABC.Tests/WorkspaceDiscoveryTests.cs", "Models/GitPublishRequest.cs", "Services/GitPublishService.cs",
            "Services/OperationDiagnosticSnapshot.cs", "Services/OperationProgressScope.cs",
            "Services/WorkspaceDiscoveryRegistry.cs", "Services/WorkspaceInstanceLease.cs",
            "Services/WorkspaceRequestRouting.cs", "Views/OperationProgressWindow.xaml",
            "Views/OperationProgressWindow.xaml.cs", "docs/ChatABC-MultiInstance-Akzeptanztest.md"
        };
        var text = string.Join('\n', new[]
        {
            "CHAT-ABC-REQUEST: GIT_PUBLISH",
            "WORKSPACE-ID: ABC-D7330BB3",
            "FILES:"
        }.Concat(files).Concat(new[]
        {
            "COMMIT-MESSAGE: Chat ABC v15 - Multi-Instance, Diagnostics und Git Publish",
            "REMOTE: origin",
            "TARGET-BRANCH: chatabc/goal-guidance",
            "OUTPUT: AUTO"
        }));

        var parser = new ChatProtocolRequestParser();

        Assert.IsTrue(parser.TryParse(text, out var request));
        Assert.IsNotNull(request);
        Assert.IsTrue(request!.IsValid, request.ValidationError);
        Assert.AreEqual(ChatProtocolRequestKind.GitPublish, request.Kind);
        CollectionAssert.AreEqual(files, request.Query!.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries));
        Assert.AreEqual("Chat ABC v15 - Multi-Instance, Diagnostics und Git Publish", request.CommitMessage);
        Assert.AreEqual("origin", request.RemoteName);
        Assert.AreEqual("chatabc/goal-guidance", request.TargetBranch);
    }

    [TestMethod]
    public async Task Preview_IsReadOnly_AndBlocksPreexistingIndexAndSecrets()
    {
        var root = CreateRepository();
        var bare = Path.Combine(Path.GetTempPath(), "ChatABC.Tests", Guid.NewGuid().ToString("N") + ".git");
        _temporaryRepositories.Add(bare);
        {
            Git(root, "init", "--bare", bare);
            Git(root, "remote", "add", "origin", bare);
            await File.WriteAllTextAsync(Path.Combine(root, "Demo.txt"), "changed");
            var workspace = Workspace(root);
            var request = new GitPublishRequest("ABC-GIT", new[] { "Demo.txt" }, "Demo", "origin", "main");
            var beforeHead = Git(root, "rev-parse", "HEAD");
            var preview = await new GitPublishService().CreatePreviewAsync(workspace, request);
            Assert.IsTrue(preview.IsAllowed, preview.Message);
            Assert.AreEqual(beforeHead, Git(root, "rev-parse", "HEAD"));
            Assert.AreEqual(string.Empty, Git(root, "diff", "--cached", "--name-only"));

            Git(root, "add", "Demo.txt");
            var blocked = await new GitPublishService().CreatePreviewAsync(workspace, request);
            Assert.IsFalse(blocked.IsAllowed);
            StringAssert.Contains(blocked.Message, "Index");
            Git(root, "restore", "--staged", "Demo.txt");

            await File.WriteAllTextAsync(Path.Combine(root, ".env"), "secret=value");
            var secret = await new GitPublishService().CreatePreviewAsync(workspace,
                request with { Files = new[] { ".env" } });
            Assert.IsFalse(secret.IsAllowed);
            StringAssert.Contains(secret.Message, "gesperrt");
        }
    }

    [TestMethod]
    public async Task CommitAndPush_OnlyPublishConfirmedSelection_ToLocalBareRemote()
    {
        var root = CreateRepository();
        var bare = Path.Combine(Path.GetTempPath(), "ChatABC.Tests", Guid.NewGuid().ToString("N") + ".git");
        _temporaryRepositories.Add(bare);
        {
            Git(root, "init", "--bare", bare);
            Git(root, "remote", "add", "origin", bare);
            await File.WriteAllTextAsync(Path.Combine(root, "Demo.txt"), "published");
            await File.WriteAllTextAsync(Path.Combine(root, "Unselected.txt"), "leave me");
            var workspace = Workspace(root);
            var request = new GitPublishRequest("ABC-GIT", new[] { "Demo.txt" }, "Publish demo", "origin", "main");
            var service = new GitPublishService();
            var preview = await service.CreatePreviewAsync(workspace, request);
            Assert.IsTrue(preview.IsAllowed, preview.Message);
            var commit = await service.CommitAsync(workspace, request, preview);
            Assert.AreEqual(GitPublishStatus.Committed, commit.Status, commit.Message);
            StringAssert.Contains(Git(root, "show", "--format=", "--name-only", "HEAD"), "Demo.txt");
            Assert.IsFalse(Git(root, "show", "--format=", "--name-only", "HEAD").Contains("Unselected.txt", StringComparison.Ordinal));
            var push = await service.PushAsync(workspace, request, commit);
            Assert.AreEqual(GitPublishStatus.Pushed, push.Status, push.Message);
            StringAssert.Contains(Git(root, "ls-remote", "origin", "refs/heads/main"), commit.CommitId!);
        }
    }

    [TestMethod]
    public async Task Commit_AcceptsConfirmedRenameSourceAndTargetPaths()
    {
        var root = CreateRepository();
        var bare = Path.Combine(Path.GetTempPath(), "ChatABC.Tests", Guid.NewGuid().ToString("N") + ".git");
        _temporaryRepositories.Add(bare);
        {
            Git(root, "init", "--bare", bare);
            Git(root, "remote", "add", "origin", bare);
            Directory.CreateDirectory(Path.Combine(root, "ChatForge", "Controls"));
            var source = Path.Combine(root, "ChatForge", "Controls", "XGrid.cs");
            await File.WriteAllTextAsync(source, "public class XGrid { }\n");
            Git(root, "add", "ChatForge/Controls/XGrid.cs");
            Git(root, "commit", "-m", "track XGrid");

            Directory.CreateDirectory(Path.Combine(root, "ChatForge.UI", "Controls"));
            await File.WriteAllTextAsync(Path.Combine(root, "ChatForge.UI", "Controls", "XGrid.cs"), "public class XGrid { }\n");
            File.Delete(source);
            Git(root, "config", "diff.renames", "true");

            var request = new GitPublishRequest("ABC-GIT", new[]
            {
                "ChatForge/Controls/XGrid.cs",
                "ChatForge.UI/Controls/XGrid.cs"
            }, "Move XGrid", "origin", "main");
            var service = new GitPublishService();
            var preview = await service.CreatePreviewAsync(Workspace(root), request);

            Assert.IsTrue(preview.IsAllowed, preview.Message);
            var commit = await service.CommitAsync(Workspace(root), request, preview);

            Assert.AreEqual(GitPublishStatus.Committed, commit.Status, commit.Message);
            var committed = Git(root, "show", "--format=", "--no-renames", "--name-status", "HEAD")
                .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            CollectionAssert.AreEquivalent(new[]
            {
                "D\tChatForge/Controls/XGrid.cs",
                "A\tChatForge.UI/Controls/XGrid.cs"
            }, committed);
        }
    }

    private static void DeleteGitTestDirectory(string path)
    {
        if (!Directory.Exists(path)) return;

        // Git may create read-only object files on Windows. Clear that attribute
        // only inside the temporary repositories owned by these tests.
        var fullPath = Path.GetFullPath(path);
        var testRoot = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "ChatABC.Tests"))
            + Path.DirectorySeparatorChar;
        if (!fullPath.StartsWith(testRoot, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Git-Testbereinigung außerhalb des temporären Testbereichs verweigert.");

        DeleteEntries(new DirectoryInfo(fullPath));
    }

    private static void DeleteEntries(DirectoryInfo directory)
    {
        if ((directory.Attributes & FileAttributes.ReparsePoint) != 0)
        {
            directory.Delete();
            return;
        }

        foreach (var entry in directory.EnumerateFileSystemInfos())
        {
            if ((entry.Attributes & FileAttributes.ReparsePoint) != 0) entry.Delete();
            else if (entry is DirectoryInfo child) DeleteEntries(child);
            else
            {
                entry.Attributes &= ~FileAttributes.ReadOnly;
                entry.Delete();
            }
        }
        directory.Attributes &= ~FileAttributes.ReadOnly;
        directory.Delete();
    }

    private static WorkspaceProfile Workspace(string root) => new("ABC-GIT", "Git test", root, null, null, DateTimeOffset.UtcNow);

    private string CreateRepository()
    {
        var root = Path.Combine(Path.GetTempPath(), "ChatABC.Tests", Guid.NewGuid().ToString("N"));
        _temporaryRepositories.Add(root);
        Directory.CreateDirectory(root);
        Git(root, "init", "-b", "main");
        Git(root, "config", "user.email", "tests@example.invalid");
        Git(root, "config", "user.name", "ChatABC Tests");
        File.WriteAllText(Path.Combine(root, "Demo.txt"), "initial");
        Git(root, "add", "Demo.txt");
        Git(root, "commit", "-m", "initial");
        return root;
    }

    private static string Git(string directory, params string[] arguments)
    {
        var info = new ProcessStartInfo { FileName = "git", WorkingDirectory = directory, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true };
        foreach (var argument in arguments) info.ArgumentList.Add(argument);
        using var process = Process.Start(info)!;
        var output = process.StandardOutput.ReadToEnd();
        var error = process.StandardError.ReadToEnd();
        process.WaitForExit();
        if (process.ExitCode != 0) Assert.Fail($"git {string.Join(' ', arguments)} failed: {error}");
        return output.Trim();
    }
}
