using System.IO.Compression;
using ChatABC.Models;
using ChatABC.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ChatABC.Tests;

[TestClass]
public sealed class ContextExportServiceTests
{
    [TestMethod]
    public async Task WriteDocumentToFileAsync_WhenFileNameIsZip_CreatesSingleMarkdownEntry()
    {
        var tempDirectory = Path.Combine(Path.GetTempPath(), "ChatABC-ContextExportTests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDirectory);

        try
        {
            var zipPath = Path.Combine(tempDirectory, "ChatABC.20260805-171458.vs2ai.context.zip");
            const string document = "# VS2AI Context Export\n\nHallo Kamel.";

            await ContextExportService.WriteDocumentToFileAsync(zipPath, document);

            using var archive = ZipFile.OpenRead(zipPath);
            Assert.AreEqual(1, archive.Entries.Count);
            Assert.AreEqual("ChatABC.20260805-171458.vs2ai.context.md", archive.Entries[0].FullName);

            await using var entryStream = archive.Entries[0].Open();
            using var reader = new StreamReader(entryStream);
            Assert.AreEqual(document, await reader.ReadToEndAsync());
        }
        finally
        {
            Directory.Delete(tempDirectory, recursive: true);
        }
    }

    [TestMethod]
    public async Task WriteDocumentToFileAsync_WhenFileNameIsMarkdown_WritesPlainMarkdown()
    {
        var tempDirectory = Path.Combine(Path.GetTempPath(), "ChatABC-ContextExportTests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDirectory);

        try
        {
            var markdownPath = Path.Combine(tempDirectory, "ChatABC.20260805-171458.vs2ai.context.md");
            const string document = "# VS2AI Context Export\n\nPlain Markdown.";

            await ContextExportService.WriteDocumentToFileAsync(markdownPath, document);

            Assert.AreEqual(document, await File.ReadAllTextAsync(markdownPath));
        }
        finally
        {
            Directory.Delete(tempDirectory, recursive: true);
        }
    }

    [TestMethod]
    public void CreateZipEntryName_ForZipFile_ReturnsMarkdownNameInsideArchive()
    {
        var entryName = ContextExportService.CreateZipEntryName(
            @"C:\Temp\ChatABC.20260805-171458.vs2ai.context.zip");

        Assert.AreEqual("ChatABC.20260805-171458.vs2ai.context.md", entryName);
    }

    [TestMethod]
    public async Task WriteFullSolutionSnapshotZipAsync_CreatesNavigationAndAllOriginalFiles()
    {
        var tempDirectory = Path.Combine(
            Path.GetTempPath(),
            "ChatABC-FullSnapshotTests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDirectory);

        try
        {
            await File.WriteAllTextAsync(
                Path.Combine(tempDirectory, "ChatABC.slnx"),
                "<Solution />");
            await File.WriteAllTextAsync(
                Path.Combine(tempDirectory, "ChatABC.csproj"),
                "<Project><PropertyGroup><TargetFramework>net10.0-windows</TargetFramework></PropertyGroup></Project>");

            var servicesDirectory = Path.Combine(tempDirectory, "Services");
            var docsDirectory = Path.Combine(tempDirectory, "docs");
            Directory.CreateDirectory(servicesDirectory);
            Directory.CreateDirectory(docsDirectory);
            await File.WriteAllTextAsync(
                Path.Combine(servicesDirectory, "DemoService.cs"),
                "namespace Demo; public sealed class DemoService { }");
            await File.WriteAllTextAsync(
                Path.Combine(docsDirectory, "Guide.md"),
                "# Guide");

            var index = await new FileIndexService().BuildAsync(tempDirectory);
            var workspace = new WorkspaceProfile(
                "ABC-SNAPSHOT",
                "Snapshot Test",
                tempDirectory,
                Path.Combine(tempDirectory, "ChatABC.slnx"),
                "snapshot-test",
                DateTimeOffset.UtcNow);
            var git = new GitContextSummary(
                "feature/snapshot",
                "0123456789abcdef0123456789abcdef01234567",
                true,
                "## feature/snapshot");
            var service = new ContextExportService(new ContextDocumentBuilder());
            var zipPath = Path.Combine(
                tempDirectory,
                "Snapshot.chatabc.solution-snapshot.zip");

            await service.WriteFullSolutionSnapshotZipAsync(
                zipPath,
                workspace,
                index,
                git,
                guidance: null);

            using var archive = ZipFile.OpenRead(zipPath);
            Assert.IsNotNull(archive.GetEntry("manifest.json"));
            Assert.IsNotNull(archive.GetEntry("manifest.md"));
            Assert.IsNotNull(archive.GetEntry("project-map.md"));
            Assert.IsNotNull(archive.GetEntry("file-index.md"));

            foreach (var file in index.Files)
            {
                Assert.IsNotNull(
                    archive.GetEntry("files/" + file.RelativePath),
                    $"Originaldatei fehlt im Snapshot: {file.RelativePath}");
            }

            await using var mapStream = archive.GetEntry("project-map.md")!.Open();
            using var mapReader = new StreamReader(mapStream);
            var projectMap = await mapReader.ReadToEndAsync();

            await using var indexStream = archive.GetEntry("file-index.md")!.Open();
            using var indexReader = new StreamReader(indexStream);
            var fileIndex = await indexReader.ReadToEndAsync();

            StringAssert.Contains(projectMap, "# Chat ABC · Project Map");
            StringAssert.Contains(projectMap, "ChatABC.slnx");
            StringAssert.Contains(fileIndex, "# Chat ABC · File Index");

            foreach (var file in index.Files)
            {
                StringAssert.Contains(fileIndex, $"`{file.RelativePath}`");
            }
        }
        finally
        {
            Directory.Delete(tempDirectory, recursive: true);
        }
    }

    [TestMethod]
    public void ResolveDirectories_ResolvesSingleMultipleSkipsAndDeduplicates()
    {
        var root = Path.Combine(Path.GetTempPath(), "ChatABC-DirectoryResolveTests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            Directory.CreateDirectory(Path.Combine(root, "src", "Core"));
            Directory.CreateDirectory(Path.Combine(root, "src", "Core", "bin"));
            Directory.CreateDirectory(Path.Combine(root, "src", "Core", "obj"));
            Directory.CreateDirectory(Path.Combine(root, "src", "Core", ".git"));
            Directory.CreateDirectory(Path.Combine(root, "tests"));
            File.WriteAllText(Path.Combine(root, "src", "Core", "A.cs"), "class A {}\n");
            File.WriteAllText(Path.Combine(root, "src", "Core", "B.md"), "# B\n");
            File.WriteAllBytes(Path.Combine(root, "src", "Core", "raw.bin"), new byte[] { 0, 1, 2 });
            File.WriteAllText(Path.Combine(root, "src", "Core", "bin", "Generated.cs"), "class G {}\n");
            File.WriteAllText(Path.Combine(root, "src", "Core", "obj", "Generated.cs"), "class O {}\n");
            File.WriteAllText(Path.Combine(root, "src", "Core", ".git", "config"), "[core]\n");
            File.WriteAllText(Path.Combine(root, "tests", "T.cs"), "class T {}\n");

            var workspace = new WorkspaceProfile("ABC-DIRS", "Dirs", root, null, null, DateTimeOffset.UtcNow);
            var result = ContextExportService.ResolveDirectories(
                workspace,
                new[] { "src/Core", "src", "tests" });

            CollectionAssert.AreEquivalent(
                new[] { "src/Core/A.cs", "src/Core/B.md", "tests/T.cs" },
                result.Files.Select(file => file.RelativePath).ToArray());
            Assert.AreEqual(3, result.Metadata.FileCount);
            Assert.IsTrue(result.Metadata.SkippedEntries.Any(item => item.Path == "src/Core/bin"));
            Assert.IsTrue(result.Metadata.SkippedEntries.Any(item => item.Path == "src/Core/obj"));
            Assert.IsTrue(result.Metadata.SkippedEntries.Any(item => item.Path == "src/Core/.git"));
            Assert.IsTrue(result.Metadata.SkippedEntries.Any(item => item.Path == "src/Core/raw.bin"));
            Assert.IsTrue(result.Metadata.SkippedEntries.Any(item => item.Reason.Contains("Duplikat", StringComparison.Ordinal)));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [TestMethod]
    public void ResolveDirectories_RejectsMissingOutsideAndReparsePaths()
    {
        var root = Path.Combine(Path.GetTempPath(), "ChatABC-DirectoryGuardTests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(root, "safe", "nested"));
        try
        {
            var workspace = new WorkspaceProfile("ABC-DIRS", "Dirs", root, null, null, DateTimeOffset.UtcNow);

            Assert.ThrowsExactly<InvalidOperationException>(() =>
                ContextExportService.ResolveDirectories(workspace, new[] { "missing" }));
            Assert.ThrowsExactly<InvalidOperationException>(() =>
                ContextExportService.ResolveDirectories(workspace, new[] { "../outside" }));
            Assert.ThrowsExactly<InvalidOperationException>(() =>
                ContextExportService.ResolveDirectories(
                    workspace,
                    new[] { "safe/nested" },
                    path => path.EndsWith(Path.Combine("safe", "nested"), StringComparison.OrdinalIgnoreCase)
                        ? FileAttributes.Directory | FileAttributes.ReparsePoint
                        : File.GetAttributes(path)));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [TestMethod]
    public void ResolveDirectories_StopsWhenFileLimitIsExceeded()
    {
        var root = Path.Combine(Path.GetTempPath(), "ChatABC-DirectoryFileLimitTests-" + Guid.NewGuid().ToString("N"));
        var source = Path.Combine(root, "src");
        Directory.CreateDirectory(source);
        try
        {
            for (var index = 0; index <= ContextExportService.DirectoryExportMaxFiles; index++)
            {
                File.WriteAllText(Path.Combine(source, $"F{index:D4}.cs"), "class C {}\n");
            }

            var workspace = new WorkspaceProfile("ABC-DIRS", "Dirs", root, null, null, DateTimeOffset.UtcNow);
            var exception = Assert.ThrowsExactly<InvalidOperationException>(() =>
                ContextExportService.ResolveDirectories(workspace, new[] { "src" }));
            StringAssert.Contains(exception.Message, "keine Teilmenge");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [TestMethod]
    public void ResolveDirectories_StopsWhenSizeLimitIsExceeded()
    {
        var root = Path.Combine(Path.GetTempPath(), "ChatABC-DirectorySizeLimitTests-" + Guid.NewGuid().ToString("N"));
        var source = Path.Combine(root, "src");
        Directory.CreateDirectory(source);
        try
        {
            var largePath = Path.Combine(source, "Large.txt");
            using (var stream = new FileStream(largePath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                stream.SetLength(ContextExportService.DirectoryExportMaxBytes + 1);
            }

            var workspace = new WorkspaceProfile("ABC-DIRS", "Dirs", root, null, null, DateTimeOffset.UtcNow);
            var exception = Assert.ThrowsExactly<InvalidOperationException>(() =>
                ContextExportService.ResolveDirectories(workspace, new[] { "src" }));
            StringAssert.Contains(exception.Message, "keine Teilmenge");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [TestMethod]
    public async Task CreateZipPackageAsync_WithDirectoryMetadata_WritesResolutionManifest()
    {
        var root = Path.Combine(Path.GetTempPath(), "ChatABC-DirectoryManifestTests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(root, "src"));
        try
        {
            var path = Path.Combine(root, "src", "A.cs");
            await File.WriteAllTextAsync(path, "class A {}\n");
            var workspace = new WorkspaceProfile("ABC-DIRS", "Dirs", root, null, null, DateTimeOffset.UtcNow);
            var resolution = ContextExportService.ResolveDirectories(workspace, new[] { "src" });
            var service = new ContextExportService(new ContextDocumentBuilder(), gitStatusService: new NullGitStatusService());
            var zipPath = await service.CreateZipPackageAsync(
                workspace,
                "CHAT-ABC-REQUEST: PREPARE-OPERATION",
                resolution.Files,
                "test",
                resolution.Metadata);

            using var archive = ZipFile.OpenRead(zipPath);
            await using var stream = archive.GetEntry("manifest.json")!.Open();
            using var reader = new StreamReader(stream);
            var json = await reader.ReadToEndAsync();
            StringAssert.Contains(json, "requestedDirectories");
            StringAssert.Contains(json, "resolvedFiles");
            StringAssert.Contains(json, "skippedEntries");
            StringAssert.Contains(json, "src/A.cs");
            StringAssert.Contains(json, "fileCount");
            StringAssert.Contains(json, "totalBytes");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [DataTestMethod]
    [DataRow("demo.c", "cpp")]
    [DataRow("demo.cc", "cpp")]
    [DataRow("demo.cpp", "cpp")]
    [DataRow("demo.cxx", "cpp")]
    [DataRow("demo.h", "cpp")]
    [DataRow("demo.hh", "cpp")]
    [DataRow("demo.hpp", "cpp")]
    [DataRow("demo.hxx", "cpp")]
    [DataRow("demo.inl", "cpp")]
    [DataRow("demo.ipp", "cpp")]
    [DataRow("demo.vcproj", "xml")]
    [DataRow("demo.vcxproj", "xml")]
    [DataRow("demo.vcxproj.filters", "xml")]
    [DataRow("demo.rc", "text")]
    [DataRow("demo.rc2", "text")]
    [DataRow("demo.def", "text")]
    [DataRow("demo.idl", "text")]
    public void FileTypeCatalog_CppAndVisualCppFiles_AreSupportedText(
        string fileName,
        string expectedLanguage)
    {
        Assert.IsTrue(
            FileTypeCatalog.IsSupportedTextFile(fileName),
            $"{fileName} muss als sichere Textdatei unterstützt werden.");
        Assert.AreEqual(
            expectedLanguage,
            FileTypeCatalog.GetMarkdownLanguage(fileName));
    }

    [TestMethod]
    public async Task CreateZipPackageAsync_WithoutFiles_CreatesManifestOnlyPackage()
    {
        var tempDirectory = Path.Combine(
            Path.GetTempPath(),
            "ChatABC-EmptyContextZipTests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDirectory);

        string? zipPath = null;
        try
        {
            var workspace = new WorkspaceProfile(
                "ABC-EMPTY-ZIP",
                "Empty ZIP",
                tempDirectory,
                null,
                "empty-zip",
                DateTimeOffset.UtcNow);
            var service = new ContextExportService(
                new ContextDocumentBuilder(),
                gitStatusService: new NullGitStatusService());

            zipPath = await service.CreateZipPackageAsync(
                workspace,
                "CHAT-ABC-REQUEST: PREPARE-OPERATION\nOPERATION: GIT_DIAGNOSTICS\nOUTPUT: ZIP",
                Array.Empty<WorkspaceFile>(),
                "PREPARE-OPERATION: Operation Contract ohne Originaldateien");

            using (var archive = ZipFile.OpenRead(zipPath))
            {
                Assert.IsNotNull(archive.GetEntry("manifest.json"));
                Assert.IsNotNull(archive.GetEntry("manifest.md"));
                Assert.AreEqual(2, archive.Entries.Count);
                Assert.IsFalse(archive.Entries.Any(entry =>
                    entry.FullName.StartsWith("files/", StringComparison.OrdinalIgnoreCase)));

                await using var jsonStream = archive.GetEntry("manifest.json")!.Open();
                using var jsonReader = new StreamReader(jsonStream);
                var manifestJson = await jsonReader.ReadToEndAsync();
                using var manifestDocument = System.Text.Json.JsonDocument.Parse(manifestJson);
                Assert.AreEqual(
                    0,
                    manifestDocument.RootElement.GetProperty("files").GetArrayLength());

                await using var markdownStream = archive.GetEntry("manifest.md")!.Open();
                using var markdownReader = new StreamReader(markdownStream);
                var manifestMarkdown = await markdownReader.ReadToEndAsync();
                StringAssert.Contains(manifestMarkdown, "- Dateien: 0");
                StringAssert.Contains(
                    manifestMarkdown,
                    "Dieses Kontextpaket enthält keine Originaldateien.");
            }
        }
        finally
        {
            if (!string.IsNullOrWhiteSpace(zipPath) && File.Exists(zipPath))
            {
                File.Delete(zipPath);
            }

            Directory.Delete(tempDirectory, recursive: true);
        }
    }

    [TestMethod]
    public async Task WriteContextPackageZipAsync_WithoutGit_WritesExplicitNoGitManifest()
    {
        var tempDirectory = Path.Combine(
            Path.GetTempPath(),
            "ChatABC-NoGitZipTests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDirectory);

        try
        {
            var cppPath = Path.Combine(tempDirectory, "Engine.cpp");
            await File.WriteAllTextAsync(cppPath, "int main() { return 0; }");

            var workspace = new WorkspaceProfile(
                "ABC-NOGIT-ZIP",
                "No Git ZIP",
                tempDirectory,
                null,
                "no-git-zip",
                DateTimeOffset.UtcNow);
            var file = new WorkspaceFile(
                cppPath,
                "Engine.cpp",
                "Engine.cpp",
                new FileInfo(cppPath).Length);
            var service = new ContextExportService(
                new ContextDocumentBuilder(),
                gitStatusService: new NullGitStatusService());
            var zipPath = Path.Combine(
                tempDirectory,
                "NoGit.chatabc.context.zip");

            await service.WriteContextPackageZipAsync(
                zipPath,
                workspace,
                "Engine.cpp",
                new[] { file },
                "No-Git-Test");

            using var archive = ZipFile.OpenRead(zipPath);
            Assert.IsNotNull(archive.GetEntry("files/Engine.cpp"));

            await using var jsonStream = archive.GetEntry("manifest.json")!.Open();
            using var jsonReader = new StreamReader(jsonStream);
            var manifestJson = await jsonReader.ReadToEndAsync();

            await using var markdownStream = archive.GetEntry("manifest.md")!.Open();
            using var markdownReader = new StreamReader(markdownStream);
            var manifestMarkdown = await markdownReader.ReadToEndAsync();

            using var manifestDocument =
                System.Text.Json.JsonDocument.Parse(manifestJson);
            var manifestRoot = manifestDocument.RootElement;

            Assert.AreEqual(
                "(kein Git-Repository)",
                manifestRoot.GetProperty("branch").GetString());
            Assert.AreEqual(
                "(nicht verfügbar)",
                manifestRoot.GetProperty("commit").GetString());
            Assert.AreEqual(
                System.Text.Json.JsonValueKind.Null,
                manifestRoot.GetProperty("workingTreeClean").ValueKind);
            StringAssert.Contains(manifestMarkdown, "Branch: `(kein Git-Repository)`");
            StringAssert.Contains(manifestMarkdown, "Commit: `(nicht verfügbar)`");
            StringAssert.Contains(manifestMarkdown, "Working Tree: (nicht verfügbar)");
        }
        finally
        {
            Directory.Delete(tempDirectory, recursive: true);
        }
    }

    [TestMethod]
    public async Task WriteFullSolutionSnapshotZipAsync_WithoutGit_CreatesCompleteSnapshot()
    {
        var tempDirectory = Path.Combine(
            Path.GetTempPath(),
            "ChatABC-NoGitSnapshotTests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDirectory);

        try
        {
            await File.WriteAllTextAsync(
                Path.Combine(tempDirectory, "WME.vcxproj"),
                "<Project />");
            await File.WriteAllTextAsync(
                Path.Combine(tempDirectory, "WME.vcxproj.filters"),
                "<Project />");
            await File.WriteAllTextAsync(
                Path.Combine(tempDirectory, "Engine.cpp"),
                "int RunEngine() { return 1; }");
            await File.WriteAllTextAsync(
                Path.Combine(tempDirectory, "Engine.h"),
                "int RunEngine();");

            var index = await new FileIndexService().BuildAsync(tempDirectory);
            var workspace = new WorkspaceProfile(
                "ABC-NOGIT-SNAPSHOT",
                "No Git Snapshot",
                tempDirectory,
                Path.Combine(tempDirectory, "WME.vcxproj"),
                "no-git-snapshot",
                DateTimeOffset.UtcNow);
            var service = new ContextExportService(
                new ContextDocumentBuilder(),
                gitStatusService: new NullGitStatusService());
            var zipPath = Path.Combine(
                tempDirectory,
                "NoGit.chatabc.solution-snapshot.zip");

            await service.WriteFullSolutionSnapshotZipAsync(
                zipPath,
                workspace,
                index,
                git: null,
                guidance: null);

            using var archive = ZipFile.OpenRead(zipPath);
            Assert.IsNotNull(archive.GetEntry("project-map.md"));
            Assert.IsNotNull(archive.GetEntry("file-index.md"));
            Assert.IsNotNull(archive.GetEntry("files/Engine.cpp"));
            Assert.IsNotNull(archive.GetEntry("files/Engine.h"));
            Assert.IsNotNull(archive.GetEntry("files/WME.vcxproj.filters"));

            static async Task<string> ReadEntryAsync(
                ZipArchive archive,
                string entryName)
            {
                await using var stream = archive.GetEntry(entryName)!.Open();
                using var reader = new StreamReader(stream);
                return await reader.ReadToEndAsync();
            }

            var manifestJson = await ReadEntryAsync(archive, "manifest.json");
            var projectMap = await ReadEntryAsync(archive, "project-map.md");
            var fileIndex = await ReadEntryAsync(archive, "file-index.md");

            using var manifestDocument =
                System.Text.Json.JsonDocument.Parse(manifestJson);
            Assert.AreEqual(
                System.Text.Json.JsonValueKind.Null,
                manifestDocument.RootElement
                    .GetProperty("workingTreeClean")
                    .ValueKind);
            StringAssert.Contains(projectMap, "Branch: `(kein Git-Repository)`");
            StringAssert.Contains(projectMap, "Commit/Baseline: `(nicht verfügbar)`");
            StringAssert.Contains(fileIndex, "`Engine.cpp`");
            StringAssert.Contains(fileIndex, "`Engine.h`");
            StringAssert.Contains(fileIndex, "`WME.vcxproj.filters`");
        }
        finally
        {
            Directory.Delete(tempDirectory, recursive: true);
        }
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
}