using System.Diagnostics;
using System.Security.Cryptography;
using ChatABC.Models;
using ChatABC.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ChatABC.Tests;

[TestClass]
public sealed class ChangePackageProtocolTests
{
    [TestMethod]
    public void TryParse_RecognizesFullVerificationShortcut()
    {
        var parser = new ChatProtocolRequestParser();

        Assert.IsTrue(parser.TryParse(
            "CHAT-ABC-REQUEST: FULL\nWORKSPACE-ID: ABC-TEST",
            out var request));
        Assert.IsNotNull(request);
        Assert.AreEqual(ChatProtocolRequestKind.FullVerification, request!.Kind);
        Assert.AreEqual("ABC-TEST", request.WorkspaceId);
        Assert.IsTrue(request.IsValid);
    }

    [TestMethod]
    public void TryParseChangePackage_RecognizesStatusAndApply()
    {
        var parser = new ChatProtocolRequestParser();

        Assert.IsTrue(parser.TryParseChangePackage(
            "CHAT-ABC-REQUEST: APPLY-CHANGE-PACKAGE\nPACKAGE: change.chatabc-change.zip\nWORKSPACE-ID: ABC-TEST",
            out var apply));
        Assert.IsNotNull(apply);
        Assert.AreEqual(ChangePackageProtocolRequestKind.ApplyChangePackage, apply!.Kind);
        Assert.AreEqual("change.chatabc-change.zip", apply.PackagePath);
        Assert.AreEqual("ABC-TEST", apply.WorkspaceId);
        Assert.AreEqual(ChangePackageVerifyMode.Fast, apply.VerifyMode);
        Assert.IsTrue(apply.IsValid);

        Assert.IsTrue(parser.TryParseChangePackage(
            "CHAT-ABC-REQUEST: APPLY-CHANGE-PACKAGE\nPACKAGE: change.chatabc-change.zip\nVERIFY: FULL",
            out var full));
        Assert.IsNotNull(full);
        Assert.AreEqual(ChangePackageVerifyMode.Full, full!.VerifyMode);
        Assert.IsTrue(full.IsValid);

        Assert.IsTrue(parser.TryParseChangePackage(
            "CHAT-ABC-REQUEST: PATCH-STATUS\nPACKAGE: change.chatabc-change.zip\nWORKSPACE-ID: ABC-TEST",
            out var status));
        Assert.IsNotNull(status);
        Assert.AreEqual(ChangePackageProtocolRequestKind.PatchStatus, status!.Kind);
        Assert.IsTrue(status.IsValid);
    }

    [TestMethod]
    public void TryParseChangePackage_RequiresPackageForApply()
    {
        var parser = new ChatProtocolRequestParser();

        Assert.IsTrue(parser.TryParseChangePackage(
            "CHAT-ABC-REQUEST: APPLY-CHANGE-PACKAGE",
            out var request));
        Assert.IsNotNull(request);
        Assert.IsFalse(request!.IsValid);
        StringAssert.Contains(request.ValidationError, "PACKAGE");
    }

    [TestMethod]
    public void TryParseChangePackage_RejectsUnknownVerifyMode()
    {
        var parser = new ChatProtocolRequestParser();

        Assert.IsTrue(parser.TryParseChangePackage(
            "CHAT-ABC-REQUEST: APPLY-CHANGE-PACKAGE\nPACKAGE: change.chatabc-change.zip\nVERIFY: TURBO",
            out var request));
        Assert.IsNotNull(request);
        Assert.IsFalse(request!.IsValid);
        StringAssert.Contains(request.ValidationError, "FAST oder FULL");
    }

    [TestMethod]
    public void TryParsePrepareOperation_SupportsDirectoriesAndCombinedFiles()
    {
        var parser = new ChatProtocolRequestParser();

        Assert.IsTrue(parser.TryParse(
            "CHAT-ABC-REQUEST: PREPARE-OPERATION\nOPERATION: READ_CODE\nDIRECTORIES:\nsrc/Core\ntests/Core.Tests\nOUTPUT: ZIP",
            out var directoriesOnly));
        Assert.IsNotNull(directoriesOnly);
        Assert.IsTrue(directoriesOnly!.IsValid);
        Assert.IsNull(directoriesOnly.Query);
        Assert.AreEqual("src/Core" + Environment.NewLine + "tests/Core.Tests", directoriesOnly.Directories);

        Assert.IsTrue(parser.TryParse(
            "CHAT-ABC-REQUEST: PREPARE-OPERATION\nOPERATION: CHANGE_PACKAGE\nFILES:\nREADME.md\nDIRECTORIES:\nsrc/Core\nGOAL: Demo\nOUTPUT: ZIP",
            out var combined));
        Assert.IsNotNull(combined);
        Assert.IsTrue(combined!.IsValid);
        Assert.AreEqual("README.md", combined.Query);
        Assert.AreEqual("src/Core", combined.Directories);
    }

    [TestMethod]
    public void TryParsePrepareOperation_KeepsLegacyFilesBehaviorAndRejectsDirectoriesForSelfUpdate()
    {
        var parser = new ChatProtocolRequestParser();

        Assert.IsTrue(parser.TryParse(
            "CHAT-ABC-REQUEST: PREPARE-OPERATION\nOPERATION: READ_CODE\nFILES:\nServices/Demo.cs\nOUTPUT: ZIP",
            out var legacy));
        Assert.IsNotNull(legacy);
        Assert.IsTrue(legacy!.IsValid);
        Assert.AreEqual("Services/Demo.cs", legacy.Query);
        Assert.IsNull(legacy.Directories);

        Assert.IsTrue(parser.TryParse(
            "CHAT-ABC-REQUEST: PREPARE-OPERATION\nOPERATION: SELF_UPDATE\nDIRECTORIES:\nServices\nOUTPUT: ZIP",
            out var invalid));
        Assert.IsNotNull(invalid);
        Assert.IsFalse(invalid!.IsValid);
        StringAssert.Contains(invalid.ValidationError, "DIRECTORIES");
    }

    [TestMethod]
    public void ResolveManifestVerifyMode_UsesExplicitValueAndFastDefault()
    {
        Assert.AreEqual(ChangePackageVerifyMode.Fast, ChangePackageService.ResolveManifestVerifyMode("FAST"));
        Assert.AreEqual(ChangePackageVerifyMode.Full, ChangePackageService.ResolveManifestVerifyMode("full"));
        Assert.AreEqual(ChangePackageVerifyMode.Fast, ChangePackageService.ResolveManifestVerifyMode(null));
        try
        {
            ChangePackageService.ResolveManifestVerifyMode("TURBO");
            Assert.Fail("Unbekannter Verify-Modus muss InvalidDataException ausloesen.");
        }
        catch (InvalidDataException)
        {
            // Erwartet.
        }
    }

    [TestMethod]
    public async Task GetStatusAsync_ExposesManifestVerifyModeForAutomaticApply()
    {
        var root = CreateTempDirectory();
        try
        {
            var targetPath = Path.Combine(root, "Demo.cs");
            var targetBytes = System.Text.Encoding.UTF8.GetBytes("namespace Demo; public sealed class Value { }\n");
            await File.WriteAllBytesAsync(targetPath, targetBytes);
            var targetHash = Convert.ToHexString(SHA256.HashData(targetBytes));
            var packagePath = Path.Combine(root, "Fast.chatabc-change.zip");

            using (var archive = System.IO.Compression.ZipFile.Open(packagePath, System.IO.Compression.ZipArchiveMode.Create))
            {
                var manifestEntry = archive.CreateEntry("manifest.json");
                await using (var stream = manifestEntry.Open())
                {
                    await System.Text.Json.JsonSerializer.SerializeAsync(stream, new
                    {
                        schemaVersion = 2,
                        workspaceId = "ABC-FAST",
                        repository = root,
                        packageName = "fast-auto",
                        verifyMode = "FAST",
                        files = new[]
                        {
                            new
                            {
                                path = "Demo.cs",
                                operation = "modify",
                                oldSha256 = new string('0', 64),
                                newSha256 = targetHash
                            }
                        }
                    });
                }
                var payload = archive.CreateEntry("files/Demo.cs");
                await using var payloadStream = payload.Open();
                await payloadStream.WriteAsync(targetBytes);
            }

            var workspace = new WorkspaceProfile("ABC-FAST", "Fast", root, null, null, DateTimeOffset.UtcNow);
            var request = new ChangePackageProtocolRequest(
                ChangePackageProtocolRequestKind.PatchStatus,
                packagePath,
                workspace.WorkspaceId,
                ChangePackageVerifyMode.Full,
                null);

            var result = await new ChangePackageService(new NoGitStatusService()).GetStatusAsync(workspace, request);

            Assert.AreEqual(ChangePackageStatus.AlreadyApplied, result.Status);
            Assert.AreEqual(ChangePackageVerifyMode.Fast, result.PackageVerifyMode);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [TestMethod]
    public async Task GetStatusAsync_ReportsMissingFilesPrefixWithoutAcceptingInvalidPackage()
    {
        var root = CreateTempDirectory();
        try
        {
            var data = System.Text.Encoding.UTF8.GetBytes("new content");
            var hash = Convert.ToHexString(SHA256.HashData(data));
            var packagePath = Path.Combine(root, "MissingPrefix.chatabc-change.zip");
            using (var archive = System.IO.Compression.ZipFile.Open(packagePath, System.IO.Compression.ZipArchiveMode.Create))
            {
                var manifest = archive.CreateEntry("manifest.json");
                await using (var stream = manifest.Open())
                    await System.Text.Json.JsonSerializer.SerializeAsync(stream, new
                    {
                        schemaVersion = 2,
                        workspaceId = "ABC-DIAG",
                        files = new[] { new { path = "src/Demo.cs", operation = "modify", oldSha256 = new string('0', 64), newSha256 = hash } }
                    });
                var payload = archive.CreateEntry("src/Demo.cs");
                await using var payloadStream = payload.Open();
                await payloadStream.WriteAsync(data);
            }

            var workspace = new WorkspaceProfile("ABC-DIAG", "Diagnose", root, null, null, DateTimeOffset.UtcNow);
            var request = new ChangePackageProtocolRequest(ChangePackageProtocolRequestKind.PatchStatus, packagePath, workspace.WorkspaceId, ChangePackageVerifyMode.Fast, null);
            var result = await new ChangePackageService(new NoGitStatusService()).GetStatusAsync(workspace, request);

            Assert.AreEqual(ChangePackageStatus.InvalidPackage, result.Status);
            StringAssert.Contains(result.Markdown, "files/src/Demo.cs");
            StringAssert.Contains(result.Markdown, "Gefunden: 'src/Demo.cs'");
            StringAssert.Contains(result.Markdown, "neu verpacken");
        }
        finally { Directory.Delete(root, recursive: true); }
    }

    [TestMethod]
    public async Task GetStatusAsync_RecognizesValidMultiFileSchema2Package()
    {
        var root = CreateTempDirectory();
        try
        {
            var contents = new[] { (Path: "src/One.cs", Bytes: System.Text.Encoding.UTF8.GetBytes("new-one")), (Path: "src/Two.cs", Bytes: System.Text.Encoding.UTF8.GetBytes("new-two")) };
            var oldHashes = new List<string>();
            foreach (var item in contents)
            {
                var oldBytes = System.Text.Encoding.UTF8.GetBytes("old-" + item.Path);
                var destination = Path.Combine(root, item.Path.Replace('/', Path.DirectorySeparatorChar));
                Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                await File.WriteAllBytesAsync(destination, oldBytes);
                oldHashes.Add(Convert.ToHexString(SHA256.HashData(oldBytes)));
            }
            var packagePath = Path.Combine(root, "ValidMulti.chatabc-change.zip");
            using (var archive = System.IO.Compression.ZipFile.Open(packagePath, System.IO.Compression.ZipArchiveMode.Create))
            {
                var manifest = archive.CreateEntry("manifest.json");
                await using (var stream = manifest.Open())
                    await System.Text.Json.JsonSerializer.SerializeAsync(stream, new
                    {
                        schemaVersion = 2,
                        workspaceId = "ABC-DIAG",
                        files = contents.Select((item, index) => new
                        {
                            path = item.Path,
                            operation = "modify",
                            oldSha256 = oldHashes[index],
                            newSha256 = Convert.ToHexString(SHA256.HashData(item.Bytes))
                        }).ToArray()
                    });
                foreach (var item in contents)
                {
                    var payload = archive.CreateEntry("files/" + item.Path);
                    await using var stream = payload.Open();
                    await stream.WriteAsync(item.Bytes);
                }
            }

            var workspace = new WorkspaceProfile("ABC-DIAG", "Diagnose", root, null, null, DateTimeOffset.UtcNow);
            var request = new ChangePackageProtocolRequest(ChangePackageProtocolRequestKind.PatchStatus, packagePath, workspace.WorkspaceId, ChangePackageVerifyMode.Fast, null);
            var result = await new ChangePackageService(new NoGitStatusService()).GetStatusAsync(workspace, request);
            Assert.AreEqual(ChangePackageStatus.Applicable, result.Status);
        }
        finally { Directory.Delete(root, recursive: true); }
    }

    [TestMethod]
    public void VerificationDiagnostics_AreBaselineAwareAndIgnoreLineEndingNotices()
    {
        var baseline = new[] { "Demo.cs:#:trailing whitespace." };
        var current = new[]
        {
            "Demo.cs:#:trailing whitespace.",
            "New.cs:#:space before tab in indent."
        };

        var introduced = ChangePackageService.GetNewDiagnostics(baseline, current);

        Assert.AreEqual(1, introduced.Count);
        Assert.AreEqual("New.cs:#:space before tab in indent.", introduced[0]);

        var output =
            "warning: in the working copy of 'Demo.cs', LF will be replaced by CRLF the next time Git touches it\n" +
            "Demo.cs:12: trailing whitespace.\nExitcode: 2";
        Assert.AreEqual(1, ChangePackageService.ExtractLineEndingNotices(output).Count);
        Assert.AreEqual(1, ChangePackageService.ExtractDiffCheckDiagnostics(output).Count);
    }

    [TestMethod]
    public void CompilerWarnings_AreComparedWithoutLineNumberNoise()
    {
        var before = ChangePackageService.ExtractCompilerWarnings(
            "C:\\src\\Demo.cs(10,5): warning CS0168: The variable 'x' is declared but never used [Demo.csproj]");
        var after = ChangePackageService.ExtractCompilerWarnings(
            "C:\\src\\Demo.cs(14,5): warning CS0168: The variable 'x' is declared but never used [Demo.csproj]\n" +
            "C:\\src\\Other.cs(20,9): warning CS0219: The variable 'y' is assigned but its value is never used [Demo.csproj]");

        var introduced = ChangePackageService.GetNewDiagnostics(before, after);

        Assert.AreEqual(1, introduced.Count);
        StringAssert.Contains(introduced[0], "CS0219");
    }

    [TestMethod]
    public void CompilerWarnings_IgnoreGeneratedWpfTemporaryProjectNames()
    {
        var before = ChangePackageService.ExtractCompilerWarnings(
            "C:\\repo\\Kanban\\Kanban_jrs2hd2o_wpftmp.csproj : warning NU1701: Package compatibility warning [C:\\repo\\Kanban\\Kanban.sln]");
        var after = ChangePackageService.ExtractCompilerWarnings(
            "C:\\repo\\Kanban\\Kanban_gyifbqdt_wpftmp.csproj : warning NU1701: Package compatibility warning [C:\\repo\\Kanban\\Kanban.sln]");

        var introduced = ChangePackageService.GetNewDiagnostics(before, after);

        Assert.AreEqual(0, introduced.Count);
        Assert.AreEqual(1, before.Count);
        StringAssert.Contains(before[0], "Kanban_wpftmp.csproj");
    }

    [TestMethod]
    public void LegacyApplyPatch_IsNotAChangePackageRequest()
    {
        var parser = new ChatProtocolRequestParser();

        Assert.IsFalse(parser.TryParseChangePackage(
            "CHAT-ABC-REQUEST: APPLY-PATCH\nPATCH: old.patch",
            out _));
    }

    [TestMethod]
    public void TryResolveBuildTargetForVerification_NoDotNetEntryIsNotApplicable()
    {
        var root = CreateTempDirectory();
        try
        {
            File.WriteAllText(Path.Combine(root, "index.html"), "<html></html>");
            var workspace = new WorkspaceProfile("ABC-WEB", "Web", root, null, null, DateTimeOffset.UtcNow);

            var resolved = ChangePackageService.TryResolveBuildTargetForVerification(
                workspace,
                out var buildTarget,
                out var reason);

            Assert.IsFalse(resolved);
            Assert.IsNull(buildTarget);
            Assert.IsNotNull(reason);
            StringAssert.Contains(reason!, "nicht anwendbar");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [TestMethod]
    public async Task ApplyAsync_StaticHtmlWithoutBuildEntry_SucceedsWithNotApplicableBuild()
    {
        var root = CreateTempDirectory();
        try
        {
            var targetPath = Path.Combine(root, "index.html");
            var oldBytes = System.Text.Encoding.UTF8.GetBytes("<html><body>old</body></html>\n");
            var newBytes = System.Text.Encoding.UTF8.GetBytes("<html><body>new</body></html>\n");
            await File.WriteAllBytesAsync(targetPath, oldBytes);

            var workspace = new WorkspaceProfile("ABC-WEB", "Web", root, null, null, DateTimeOffset.UtcNow);
            var packagePath = Path.Combine(root, "Web.chatabc-change.zip");
            using (var archive = System.IO.Compression.ZipFile.Open(packagePath, System.IO.Compression.ZipArchiveMode.Create))
            {
                var manifestEntry = archive.CreateEntry("manifest.json");
                await using (var stream = manifestEntry.Open())
                {
                    await System.Text.Json.JsonSerializer.SerializeAsync(stream, new
                    {
                        schemaVersion = 2,
                        workspaceId = workspace.WorkspaceId,
                        repository = workspace.RootPath,
                        packageName = "web-no-build",
                        files = new[]
                        {
                            new
                            {
                                path = "index.html",
                                operation = "modify",
                                oldSha256 = Convert.ToHexString(SHA256.HashData(oldBytes)),
                                newSha256 = Convert.ToHexString(SHA256.HashData(newBytes))
                            }
                        }
                    });
                }

                var payload = archive.CreateEntry("files/index.html");
                await using var payloadStream = payload.Open();
                await payloadStream.WriteAsync(newBytes);
            }

            var service = new ChangePackageService(new NoGitStatusService());
            var statusRequest = new ChangePackageProtocolRequest(
                ChangePackageProtocolRequestKind.PatchStatus,
                packagePath,
                workspace.WorkspaceId,
                ChangePackageVerifyMode.Full,
                null);
            var status = await service.GetStatusAsync(workspace, statusRequest);
            Assert.AreEqual(ChangePackageStatus.Applicable, status.Status);
            Assert.AreEqual(ChangePackageVerifyMode.Fast, status.PackageVerifyMode);
            Assert.AreEqual(1, status.ChangedFileCount);

            var applyRequest = new ChangePackageProtocolRequest(
                ChangePackageProtocolRequestKind.ApplyChangePackage,
                packagePath,
                workspace.WorkspaceId,
                status.PackageVerifyMode ?? ChangePackageVerifyMode.Fast,
                null);
            var result = await service.ApplyAsync(workspace, applyRequest);

            Assert.AreEqual(ChangePackageStatus.Applied, result.Status);
            CollectionAssert.AreEqual(newBytes, await File.ReadAllBytesAsync(targetPath));
            StringAssert.Contains(result.Markdown, "Build-Ziel: NOT APPLICABLE");
            StringAssert.Contains(result.Markdown, "Debug: NOT APPLICABLE");
            StringAssert.Contains(result.Markdown, "Tests: NOT APPLICABLE");
            StringAssert.Contains(result.Markdown, "Release: NOT APPLICABLE");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [TestMethod]
    public async Task RunFullVerificationAsync_NoBuildEntry_IsSuccessfulNotApplicable()
    {
        var root = CreateTempDirectory();
        try
        {
            File.WriteAllText(Path.Combine(root, "index.html"), "<html></html>");
            var workspace = new WorkspaceProfile("ABC-WEB", "Web", root, null, null, DateTimeOffset.UtcNow);

            var result = await new ChangePackageService(new NoGitStatusService())
                .RunFullVerificationAsync(workspace);

            Assert.IsTrue(result.IsSuccess);
            StringAssert.Contains(result.Markdown, "STATUS: PASS");
            StringAssert.Contains(result.Markdown, "STEP: DEBUG_BUILD");
            StringAssert.Contains(result.Markdown, "STATUS: NOT APPLICABLE");
            StringAssert.Contains(result.Markdown, "Release-Builds sind vorerst deaktiviert");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [TestMethod]
    public void ResolveBuildTargetForVerification_UsesPreferredWorkspaceSolution()
    {
        var root = CreateTempDirectory();
        try
        {
            var solutionPath = Path.Combine(root, "AnimationWizard.slnx");
            File.WriteAllText(solutionPath, "<Solution />");
            var workspace = new WorkspaceProfile("ABC-TEST", "AnimationWizard", root, solutionPath, null, DateTimeOffset.UtcNow);

            var resolved = ChangePackageService.ResolveBuildTargetForVerification(workspace);

            Assert.AreEqual(Path.GetFullPath(solutionPath), resolved);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [TestMethod]
    public void ResolveBuildTargetForVerification_RejectsPreferredPathOutsideWorkspace()
    {
        var root = CreateTempDirectory();
        var outsideRoot = CreateTempDirectory();
        try
        {
            var outsideSolution = Path.Combine(outsideRoot, "Foreign.slnx");
            File.WriteAllText(outsideSolution, "<Solution />");
            var workspace = new WorkspaceProfile("ABC-TEST", "AnimationWizard", root, outsideSolution, null, DateTimeOffset.UtcNow);

            try
            {
                _ = ChangePackageService.ResolveBuildTargetForVerification(workspace);
                Assert.Fail("Ein Build-Einstieg außerhalb des Workspace muss abgelehnt werden.");
            }
            catch (InvalidDataException)
            {
            }
        }
        finally
        {
            Directory.Delete(root, recursive: true);
            Directory.Delete(outsideRoot, recursive: true);
        }
    }

    [TestMethod]
    public void CreateTestInvocation_UsesNativeMicrosoftTestingPlatformSyntax()
    {
        var root = CreateTempDirectory();
        try
        {
            var solutionPath = Path.Combine(root, "VIA.Workbench.slnx");
            File.WriteAllText(solutionPath, "<Solution />");
            File.WriteAllText(
                Path.Combine(root, "global.json"),
                "{\n  \"sdk\": { \"version\": \"10.0.100\", \"rollForward\": \"latestFeature\" },\n  \"test\": { \"runner\": \"Microsoft.Testing.Platform\" }\n}");

            var invocation = WorkspaceCommandRunner.CreateTestInvocation(
                root,
                solutionPath,
                "Debug",
                Path.Combine(root, "artifacts"),
                Path.Combine(root, "results"));

            Assert.IsTrue(invocation.UsesMicrosoftTestingPlatform);
            Assert.AreEqual("Microsoft.Testing.Platform", invocation.RunnerName);
            Assert.AreEqual(Path.GetFullPath(root), invocation.WorkingDirectory);
            Assert.AreEqual(
                Path.GetFullPath(Path.Combine(root, "global.json")),
                invocation.GlobalJsonPath);
            Assert.AreEqual("test", invocation.Arguments[0]);
            Assert.AreEqual("--solution", invocation.Arguments[1]);
            Assert.AreEqual(Path.GetFullPath(solutionPath), invocation.Arguments[2]);
            Assert.IsTrue(invocation.Arguments.Contains("--minimum-expected-tests"));
            Assert.IsTrue(invocation.Arguments.Contains("--results-directory"));
            Assert.IsFalse(invocation.Arguments.Contains("--logger"));
            Assert.IsFalse(invocation.Arguments.Contains("--nologo"));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [TestMethod]
    public void CreateTestInvocation_DetectsMtpWithoutGlobalJsonAndKeepsWorkspaceUntouched()
    {
        var root = CreateTempDirectory();
        try
        {
            var solution = Path.Combine(root, "Demo.slnx");
            var testProject = Path.Combine(root, "Demo.Tests.csproj");
            File.WriteAllText(solution, "<Solution><Project Path=\"Demo.Tests.csproj\" /></Solution>");
            File.WriteAllText(testProject,
                "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><EnableMSTestRunner>true</EnableMSTestRunner></PropertyGroup></Project>");
            var results = Path.Combine(root, "results");
            var invocation = WorkspaceCommandRunner.CreateTestInvocation(
                root, solution, "Debug", Path.Combine(root, "artifacts"), results);

            Assert.IsTrue(invocation.UsesMicrosoftTestingPlatform);
            Assert.AreEqual("Microsoft.Testing.Platform", invocation.RunnerName);
            Assert.AreEqual(Path.Combine(results, "mtp-runner"), invocation.WorkingDirectory);
            Assert.IsTrue(File.Exists(Path.Combine(invocation.WorkingDirectory, "global.json")));
            Assert.IsFalse(File.Exists(Path.Combine(root, "global.json")));
            Assert.IsTrue(invocation.Arguments.Contains("--solution"));
            Assert.IsTrue(invocation.Arguments.Contains("--minimum-expected-tests"));
            Assert.IsFalse(invocation.Arguments.Contains("--logger"));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [TestMethod]
    public void CreateTestInvocation_MtpOverridesOnlyInheritedLegacyRunnerConfig()
    {
        var parent = CreateTempDirectory();
        try
        {
            var workspace = Path.Combine(parent, "workspace");
            Directory.CreateDirectory(workspace);
            File.WriteAllText(Path.Combine(parent, "global.json"),
                "{ \"test\": { \"runner\": \"VSTest\" } }");
            var solution = Path.Combine(workspace, "Demo.slnx");
            File.WriteAllText(solution, "<Solution><Project Path=\"Mtp.Tests.csproj\" /></Solution>");
            File.WriteAllText(Path.Combine(workspace, "Mtp.Tests.csproj"),
                "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><EnableMSTestRunner>true</EnableMSTestRunner></PropertyGroup></Project>");

            var invocation = WorkspaceCommandRunner.CreateTestInvocation(
                workspace, solution, "Debug", resultsDirectory: Path.Combine(parent, "results"));
            Assert.IsTrue(invocation.UsesMicrosoftTestingPlatform);
            Assert.IsNotNull(invocation.TemporaryRunnerDirectory);
            StringAssert.Contains(File.ReadAllText(Path.Combine(parent, "global.json")), "VSTest");
            Assert.IsFalse(File.Exists(Path.Combine(workspace, "global.json")));
            Assert.IsTrue(File.Exists(Path.Combine(invocation.WorkingDirectory, "global.json")));
        }
        finally
        {
            Directory.Delete(parent, recursive: true);
        }
    }

    [TestMethod]
    public void CreateTestInvocation_RejectsConflictingLocalRunnerConfiguration()
    {
        var root = CreateTempDirectory();
        try
        {
            var solution = Path.Combine(root, "Demo.slnx");
            File.WriteAllText(solution, "<Solution><Project Path=\"Mtp.Tests.csproj\" /></Solution>");
            File.WriteAllText(Path.Combine(root, "Mtp.Tests.csproj"),
                "<Project Sdk=\"MSTest.Sdk/4.3.3\" />");
            File.WriteAllText(Path.Combine(root, "global.json"),
                "{ \"test\": { \"runner\": \"VSTest\" } }");

            InvalidDataException? error = null;
            try { WorkspaceCommandRunner.CreateTestInvocation(root, solution, "Debug"); }
            catch (InvalidDataException exception) { error = exception; }
            Assert.IsNotNull(error);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [TestMethod]
    public void CreateTestInvocation_RejectsMixedMtpAndVstestWithoutGlobalJson()
    {
        var root = CreateTempDirectory();
        try
        {
            var solution = Path.Combine(root, "Demo.slnx");
            File.WriteAllText(solution,
                "<Solution><Project Path=\"Mtp.Tests.csproj\" /><Project Path=\"Legacy.Tests.csproj\" /></Solution>");
            File.WriteAllText(Path.Combine(root, "Mtp.Tests.csproj"),
                "<Project Sdk=\"MSTest.Sdk/4.3.3\" />");
            File.WriteAllText(Path.Combine(root, "Legacy.Tests.csproj"),
                "<Project Sdk=\"Microsoft.NET.Sdk\"><ItemGroup><PackageReference Include=\"Microsoft.NET.Test.Sdk\" Version=\"17.0.0\" /></ItemGroup></Project>");

            InvalidDataException? error = null;
            try { WorkspaceCommandRunner.CreateTestInvocation(root, solution, "Debug"); }
            catch (InvalidDataException exception) { error = exception; }
            Assert.IsNotNull(error);
            Assert.IsFalse(File.Exists(Path.Combine(root, "global.json")));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [TestMethod]
    public void CreateTestInvocation_KeepsTrxOnlyForLegacyVstest()
    {
        var root = CreateTempDirectory();
        try
        {
            var solutionPath = Path.Combine(root, "Legacy.slnx");
            File.WriteAllText(solutionPath, "<Solution />");
            File.WriteAllText(
                Path.Combine(root, "global.json"),
                "{ \"test\": { \"runner\": \"VSTest\" } }");

            var invocation = WorkspaceCommandRunner.CreateTestInvocation(
                root,
                solutionPath,
                "Debug",
                Path.Combine(root, "artifacts"),
                Path.Combine(root, "results"));

            Assert.IsFalse(invocation.UsesMicrosoftTestingPlatform);
            Assert.AreEqual("VSTest/Legacy", invocation.RunnerName);
            Assert.AreEqual("test", invocation.Arguments[0]);
            Assert.AreEqual(Path.GetFullPath(solutionPath), invocation.Arguments[1]);
            Assert.IsTrue(invocation.Arguments.Contains("--logger"));
            Assert.IsTrue(invocation.Arguments.Contains("trx"));
            Assert.IsTrue(invocation.Arguments.Contains("--nologo"));
            Assert.IsFalse(invocation.Arguments.Contains("--solution"));
            Assert.IsFalse(invocation.Arguments.Contains("--minimum-expected-tests"));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [TestMethod]
    public void CreateTestInvocation_CanReuseExistingBuildWithoutRestore()
    {
        var root = CreateTempDirectory();
        try
        {
            var solution = Path.Combine(root, "Demo.slnx");
            File.WriteAllText(solution, "<Solution />");
            var artifacts = Path.Combine(root, "artifacts");
            var results = Path.Combine(root, "results");

            var invocation = WorkspaceCommandRunner.CreateTestInvocation(
                root,
                solution,
                "Debug",
                artifacts,
                results,
                noBuild: true,
                noRestore: true);

            Assert.IsTrue(invocation.Arguments.Contains("--no-build"));
            Assert.IsTrue(invocation.Arguments.Contains("--no-restore"));
            Assert.AreEqual(1, invocation.Arguments.Count(argument => argument == "--artifacts-path"));
            Assert.IsTrue(invocation.Arguments.Contains(Path.GetFullPath(artifacts)));
            Assert.IsTrue(invocation.Arguments.Contains("--logger"));
            Assert.IsTrue(invocation.Arguments.Contains("trx"));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [TestMethod]
    public void RestoreRelevantChanges_AreDetectedConservatively()
    {
        Assert.IsFalse(ChangePackageService.IsRestoreRelevantChange("Services/Demo.cs"));
        Assert.IsTrue(ChangePackageService.IsRestoreRelevantChange("ChatABC.csproj"));
        Assert.IsTrue(ChangePackageService.IsRestoreRelevantChange("Directory.Packages.props"));
        Assert.IsTrue(ChangePackageService.IsRestoreRelevantChange("Directory.Build.targets"));
        Assert.IsTrue(ChangePackageService.IsRestoreRelevantChange("NuGet.config"));
        Assert.IsTrue(ChangePackageService.IsRestoreRelevantChange("global.json"));
        Assert.IsTrue(ChangePackageService.IsRestoreRelevantChange("packages.lock.json"));
        Assert.IsTrue(ChangePackageService.IsRestoreRelevantChange("ChatABC.slnx"));
        Assert.IsTrue(ChangePackageService.IsRestoreRelevantChange("subset.slnf"));
        Assert.IsTrue(ChangePackageService.IsRestoreRelevantChange("build.proj"));
    }

    [TestMethod]
    public void ParseTestCounts_RecognizesMicrosoftTestingPlatformSummary()
    {
        var (passed, failed) = WorkspaceCommandRunner.ParseTestCounts(
            "Test summary: total: 48, failed: 0, succeeded: 48, skipped: 0, duration: 1.2s");

        Assert.AreEqual(48, passed);
        Assert.AreEqual(0, failed);
    }

    [TestMethod]
    public void FindUniqueInArtifacts_UsesDeclaredWorkspaceApplicationInsteadOfToolName()
    {
        var root = CreateTempDirectory();
        var artifacts = CreateTempDirectory();
        try
        {
            var projectDirectory = Path.Combine(root, "AnimationWizard");
            Directory.CreateDirectory(projectDirectory);
            File.WriteAllText(
                Path.Combine(projectDirectory, "AnimationWizard.csproj"),
                "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><OutputType>WinExe</OutputType><AssemblyName>AnimationWizard.App</AssemblyName></PropertyGroup></Project>");

            var appOutput = Path.Combine(artifacts, "AnimationWizard", "debug");
            Directory.CreateDirectory(appOutput);
            var expected = Path.Combine(appOutput, "AnimationWizard.App.exe");
            File.WriteAllBytes(expected, Array.Empty<byte>());

            var testOutput = Path.Combine(artifacts, "AnimationWizard.Tests", "debug");
            Directory.CreateDirectory(testOutput);
            File.WriteAllBytes(Path.Combine(testOutput, "testhost.exe"), Array.Empty<byte>());

            var actual = new DebugExecutableLocator().FindUniqueInArtifacts(root, artifacts, "AnimationWizard");

            Assert.AreEqual(Path.GetFullPath(expected), actual);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
            Directory.Delete(artifacts, recursive: true);
        }
    }

    [TestMethod]
    public void FindUniqueInArtifacts_DllFallbackIgnoresCopiedDependencyFromTestProject()
    {
        var root = CreateTempDirectory();
        var artifacts = CreateTempDirectory();
        try
        {
            var appDirectory = Path.Combine(root, "AnimationWizard");
            Directory.CreateDirectory(appDirectory);
            File.WriteAllText(
                Path.Combine(appDirectory, "AnimationWizard.csproj"),
                "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><OutputType>WinExe</OutputType><AssemblyName>AnimationWizard.App</AssemblyName></PropertyGroup></Project>");

            var testDirectory = Path.Combine(root, "AnimationWizard.Tests");
            Directory.CreateDirectory(testDirectory);
            File.WriteAllText(
                Path.Combine(testDirectory, "AnimationWizard.Tests.csproj"),
                "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><IsTestProject>true</IsTestProject></PropertyGroup></Project>");

            var appOutput = Path.Combine(artifacts, "AnimationWizard", "debug");
            Directory.CreateDirectory(appOutput);
            var expected = Path.Combine(appOutput, "AnimationWizard.App.dll");
            File.WriteAllBytes(expected, Array.Empty<byte>());

            var copiedDependencyOutput = Path.Combine(artifacts, "AnimationWizard.Tests", "debug");
            Directory.CreateDirectory(copiedDependencyOutput);
            File.WriteAllBytes(
                Path.Combine(copiedDependencyOutput, "AnimationWizard.App.dll"),
                Array.Empty<byte>());

            var actual = new DebugExecutableLocator().FindUniqueInArtifacts(root, artifacts, "AnimationWizard");

            Assert.AreEqual(Path.GetFullPath(expected), actual);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
            Directory.Delete(artifacts, recursive: true);
        }
    }

    [TestMethod]
    public void ArtifactDeclaresSelfTest_RequiresCompiledMarker()
    {
        var root = CreateTempDirectory();
        try
        {
            var appHost = Path.Combine(root, "Demo.exe");
            var appAssembly = Path.Combine(root, "Demo.dll");
            File.WriteAllBytes(appHost, new byte[] { 77, 90 });
            File.WriteAllText(appAssembly, "ordinary application");
            Assert.IsFalse(ChangePackageService.ArtifactDeclaresSelfTest(appHost));

            File.WriteAllText(appAssembly, "compiled marker --self-test contract");
            Assert.IsTrue(ChangePackageService.ArtifactDeclaresSelfTest(appHost));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [TestMethod]
    public void ReadTestResultSummary_DistinguishesNoTestsFromPassedTests()
    {
        var root = CreateTempDirectory();
        try
        {
            var empty = ChangePackageService.ReadTestResultSummary(root);
            Assert.AreEqual(0, empty.Total);

            File.WriteAllText(
                Path.Combine(root, "result.trx"),
                "<TestRun><ResultSummary><Counters total=\"5\" passed=\"4\" failed=\"0\" notExecuted=\"1\" /></ResultSummary></TestRun>");
            var summary = ChangePackageService.ReadTestResultSummary(root);
            Assert.AreEqual(5, summary.Total);
            Assert.AreEqual(4, summary.Passed);
            Assert.AreEqual(0, summary.Failed);
            Assert.AreEqual(1, summary.Skipped);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [TestMethod]
    public void TestBaselineComparison_AllowsOnlyIdenticalKnownFailures()
    {
        var baseline = new ChangePackageService.TestRunSnapshot(
            "VSTest/Legacy",
            true,
            null,
            new[]
            {
                new ChangePackageService.TestCaseResult("A", "Passed", string.Empty),
                new ChangePackageService.TestCaseResult("B", "Failed", "S3Mock response differs")
            });
        var unchanged = new ChangePackageService.TestRunSnapshot(
            "VSTest/Legacy",
            true,
            null,
            new[]
            {
                new ChangePackageService.TestCaseResult("A", "Passed", string.Empty),
                new ChangePackageService.TestCaseResult("B", "Failed", "S3Mock response differs")
            });

        var comparison = ChangePackageService.CompareTestRuns(baseline, unchanged);

        Assert.IsTrue(comparison.IsComparable);
        Assert.IsTrue(comparison.IsSafe);
        CollectionAssert.AreEqual(new[] { "B" }, comparison.ExistingFailures.ToArray());
    }

    [TestMethod]
    public void TestBaselineComparison_ReportsNewChangedAndMissingTestsWithoutHidingFailures()
    {
        var baseline = new ChangePackageService.TestRunSnapshot(
            "VSTest/Legacy", true, null,
            new[]
            {
                new ChangePackageService.TestCaseResult("A", "Passed", string.Empty),
                new ChangePackageService.TestCaseResult("B", "Failed", "original failure")
            });
        var newFailure = new ChangePackageService.TestRunSnapshot(
            "VSTest/Legacy", true, null,
            new[]
            {
                new ChangePackageService.TestCaseResult("A", "Failed", "new failure"),
                new ChangePackageService.TestCaseResult("B", "Failed", "changed failure")
            });

        var changed = ChangePackageService.CompareTestRuns(baseline, newFailure);
        Assert.IsFalse(changed.IsSafe);
        CollectionAssert.AreEqual(new[] { "A" }, changed.NewFailures.ToArray());
        CollectionAssert.AreEqual(new[] { "B" }, changed.ChangedFailures.ToArray());

        var incomplete = ChangePackageService.CompareTestRuns(
            baseline,
            new ChangePackageService.TestRunSnapshot(
                "VSTest/Legacy", true, null,
                new[] { new ChangePackageService.TestCaseResult("A", "Passed", string.Empty) }));
        Assert.IsFalse(incomplete.IsComparable);
        Assert.IsFalse(incomplete.IsSafe);

        Assert.IsTrue(ChangePackageService.IsTestFailureOnly(newFailure));
        Assert.IsFalse(ChangePackageService.IsTestFailureOnly(
            new ChangePackageService.TestRunSnapshot(
                "VSTest/Legacy", false, "incomplete", Array.Empty<ChangePackageService.TestCaseResult>())));
    }

    [TestMethod]
    public async Task RunProcessAsync_TimesOutAndTerminatesLongRunningProcess()
    {
        var started = Stopwatch.StartNew();

        var result = await ChangePackageService.RunProcessAsync(
            "ping.exe",
            new[] { "127.0.0.1", "-n", "30" },
            Environment.CurrentDirectory,
            CancellationToken.None,
            TimeSpan.FromMilliseconds(250));

        started.Stop();
        Assert.IsFalse(result.IsSuccess);
        Assert.IsTrue(result.TimedOut);
        StringAssert.Contains(result.Message, "Zeitlimit");
        Assert.IsTrue(started.Elapsed < TimeSpan.FromSeconds(5), $"Timeout dauerte unerwartet lange: {started.Elapsed}.");
    }

    [TestMethod]
    public async Task GetStatusAsync_RejectsSensitiveManifestPath()
    {
        var root = CreateTempDirectory();
        try
        {
            var packagePath = Path.Combine(root, "Sensitive.chatabc-change.zip");
            using (var archive = System.IO.Compression.ZipFile.Open(
                       packagePath,
                       System.IO.Compression.ZipArchiveMode.Create))
            {
                var manifestEntry = archive.CreateEntry("manifest.json");
                await using var stream = manifestEntry.Open();
                await System.Text.Json.JsonSerializer.SerializeAsync(stream, new
                {
                    schemaVersion = 2,
                    workspaceId = "ABC-SENSITIVE",
                    repository = root,
                    packageName = "sensitive-test",
                    files = new[]
                    {
                        new
                        {
                            path = ".env",
                            operation = "modify",
                            oldSha256 = new string('0', 64),
                            newSha256 = new string('1', 64)
                        }
                    }
                });
            }

            var workspace = new WorkspaceProfile(
                "ABC-SENSITIVE",
                "Sensitive",
                root,
                null,
                null,
                DateTimeOffset.UtcNow);
            var request = new ChangePackageProtocolRequest(
                ChangePackageProtocolRequestKind.PatchStatus,
                packagePath,
                workspace.WorkspaceId,
                ChangePackageVerifyMode.Fast,
                null);

            var result = await new ChangePackageService(new NoGitStatusService())
                .GetStatusAsync(workspace, request);

            Assert.AreEqual(ChangePackageStatus.InvalidPackage, result.Status);
            StringAssert.Contains(result.Markdown, "sensible Datei");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [TestMethod]
    public async Task NpmVerification_CheckContractAndMultipleProjects_UsesEachDirectory()
    {
        var root = CreateTempDirectory();
        try
        {
            foreach (var name in new[] { "a", "b" })
            {
                var dir = Path.Combine(root, "packages", name); Directory.CreateDirectory(dir);
                await File.WriteAllTextAsync(Path.Combine(dir, "package.json"), NpmManifest);
            }
            var ignored = Path.Combine(root, "node_modules", "ignored"); Directory.CreateDirectory(ignored);
            await File.WriteAllTextAsync(Path.Combine(ignored, "package.json"), NpmManifest);
            var calls = new List<string>();
            var result = await NpmVerificationService.VerifyAsync(root, null, CancellationToken.None,
                (_, directory, script, _) => { calls.Add(Path.GetFileName(directory) + ":" + script); return Task.FromResult(new ChangePackageService.CommandResult(true, "ok", false, 0)); });
            Assert.IsTrue(result.Success, result.Details);
            CollectionAssert.AreEqual(new[] { "a:check", "b:check" }, calls);
            StringAssert.Contains(result.Details, "TypeScript: PASS");
        }
        finally { Directory.Delete(root, true); }
    }

    [TestMethod]
    public async Task NpmVerification_MissingScriptsOrTool_IsNotSuccessful()
    {
        var root = CreateTempDirectory();
        try
        {
            var package = Path.Combine(root, "package.json");
            await File.WriteAllTextAsync(package, """{"dependencies":{"react":"1"},"scripts":{"check":"echo ok"}}""");
            var missing = await NpmVerificationService.VerifyAsync(root, null, CancellationToken.None);
            Assert.IsFalse(missing.Success); StringAssert.Contains(missing.Details, "INCOMPLETE");
            await File.WriteAllTextAsync(package, NpmManifest);
            var tool = await NpmVerificationService.VerifyAsync(root, null, CancellationToken.None,
                (_, _, _, _) => Task.FromResult(new ChangePackageService.CommandResult(false, "npm fehlt", false, null)));
            Assert.IsFalse(tool.Success); StringAssert.Contains(tool.Details, "npm fehlt");
        }
        finally { Directory.Delete(root, true); }
    }

    [TestMethod]
    [DataRow(true, false, false, false)]
    [DataRow(false, false, false, false)]
    [DataRow(true, true, false, false)]
    [DataRow(false, true, false, false)]
    [DataRow(false, false, true, false)]
    [DataRow(true, false, false, true)]
    public async Task ApplyAsync_NpmCheck_RequiresSuccessAndRollsBackFailures(bool succeeds, bool mixed, bool cancel, bool modifiesTarget)
    {
        var root = CreateTempDirectory();
        try
        {
            var dir = Path.Combine(root, "frontend"); Directory.CreateDirectory(dir);
            await File.WriteAllTextAsync(Path.Combine(dir, "package.json"), NpmManifest);
            if (mixed)
            {
                var backend = Path.Combine(root, "backend"); Directory.CreateDirectory(backend);
                await File.WriteAllTextAsync(Path.Combine(backend, "Example.csproj"), "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup></Project>");
                await File.WriteAllTextAsync(Path.Combine(backend, "Example.slnx"), "<Solution><Project Path=\"Example.csproj\" /></Solution>");
                await File.WriteAllTextAsync(Path.Combine(backend, "package.json"), """{"devDependencies":{"typescript":"5"},"scripts":{"typecheck":"tsc --noEmit","openapi:check":"node scripts/check.mjs"}}""");
                await File.WriteAllTextAsync(Path.Combine(root, "global.json"), """{"sdk":{"version":"10.0.100","rollForward":"latestMajor"}}""");
            }
            var original = System.Text.Encoding.UTF8.GetBytes("old\n"); var modified = System.Text.Encoding.UTF8.GetBytes("new\n");
            var target = Path.Combine(dir, "app.ts"); await File.WriteAllBytesAsync(target, original);
            var packagePath = Path.Combine(root, "change.zip");
            using (var zip = System.IO.Compression.ZipFile.Open(packagePath, System.IO.Compression.ZipArchiveMode.Create))
            {
                var manifest = zip.CreateEntry("manifest.json");
                await using (var stream = manifest.Open()) await System.Text.Json.JsonSerializer.SerializeAsync(stream, new {
                    schemaVersion = 2, workspaceId = "ABC-WEB", repository = root, packageName = "npm-rollback",
                    files = new[] { new { path = "frontend/app.ts", operation = "modify", oldSha256 = Convert.ToHexString(SHA256.HashData(original)), newSha256 = Convert.ToHexString(SHA256.HashData(modified)) } }
                });
                var payload = zip.CreateEntry("files/frontend/app.ts"); await using var output = payload.Open(); await output.WriteAsync(modified);
            }
            var workspace = new WorkspaceProfile("ABC-WEB", "Web", root, null, null, DateTimeOffset.UtcNow);
            using var cancellation = new CancellationTokenSource();
            var service = new ChangePackageService(new NoGitStatusService()) {
                NpmRunner = (_, _, _, _) => { if (cancel) cancellation.Cancel(); if (modifiesTarget) File.WriteAllText(target, "unexpected"); return Task.FromResult(new ChangePackageService.CommandResult(succeeds, succeeds ? "npm passed" : "Vitest failed", false, succeeds ? 0 : 1)); }
            };
            var result = await service.ApplyAsync(workspace, new ChangePackageProtocolRequest(ChangePackageProtocolRequestKind.ApplyChangePackage, packagePath, workspace.WorkspaceId, ChangePackageVerifyMode.Fast, null), cancellationToken: cancellation.Token);
            Assert.AreEqual(succeeds && !modifiesTarget ? ChangePackageStatus.Applied : ChangePackageStatus.VerificationFailed, result.Status, result.Markdown);
            CollectionAssert.AreEqual(succeeds && !modifiesTarget ? modified : original, await File.ReadAllBytesAsync(target));
            if (!modifiesTarget) StringAssert.Contains(result.Markdown, succeeds ? "npm passed" : "Vitest failed");
            if (mixed)
            {
                StringAssert.Contains(result.Markdown, "Debug: OK");
                StringAssert.Contains(result.Markdown, "NPM-PROJEKT: backend/package.json");
                if (succeeds) StringAssert.Contains(result.Markdown, "NPM-PROJEKT: frontend/package.json");
            }
        }
        finally { Directory.Delete(root, true); }
    }

    [TestMethod]
    public async Task FullVerification_ReactOnly_UsesNpmAndReportsSuccess()
    {
        var root = CreateTempDirectory();
        try
        {
            await File.WriteAllTextAsync(Path.Combine(root, "package.json"), NpmManifest);
            var workspace = new WorkspaceProfile("ABC-WEB", "Web", root, null, null, DateTimeOffset.UtcNow);
            var service = new ChangePackageService(new NoGitStatusService()) {
                NpmRunner = (_, _, _, _) => Task.FromResult(new ChangePackageService.CommandResult(true, "checked", false, 0))
            };
            var result = await service.RunFullVerificationAsync(workspace);
            Assert.IsTrue(result.IsSuccess, result.Markdown);
            StringAssert.Contains(result.Markdown, "STEP: NPM_CHECK");
            StringAssert.Contains(result.Markdown, "Vite-Build: PASS");
        }
        finally { Directory.Delete(root, true); }
    }

    [TestMethod]
    public async Task NpmRunner_RejectsDirectoryOutsideWorkspace()
    {
        var root = CreateTempDirectory(); var outside = CreateTempDirectory();
        try
        {
            var result = await NpmVerificationService.RunNpmAsync(root, outside, "check", CancellationToken.None);
            Assert.IsFalse(result.IsSuccess); StringAssert.Contains(result.Message, "außerhalb");
        }
        finally { Directory.Delete(root, true); Directory.Delete(outside, true); }
    }

    [TestMethod]
    public async Task VerificationProcess_TimeoutAndCancellation_AreFailures()
    {
        var timeout = await ChangePackageService.RunProcessAsync("node", new[] { "-e", "setTimeout(() => {}, 30000)" }, Path.GetTempPath(), CancellationToken.None, TimeSpan.FromMilliseconds(200));
        Assert.IsFalse(timeout.IsSuccess); Assert.IsTrue(timeout.TimedOut);
        using var cancel = new CancellationTokenSource(TimeSpan.FromMilliseconds(200));
        var cancelled = await ChangePackageService.RunProcessAsync("node", new[] { "-e", "setTimeout(() => {}, 30000)" }, Path.GetTempPath(), cancel.Token, TimeSpan.FromSeconds(10));
        Assert.IsFalse(cancelled.IsSuccess); Assert.IsNull(cancelled.ExitCode);
    }


    [TestMethod]
    public async Task NpmProcessOutput_DecodesUtf8AndRemovesAnsiWithoutLosingErrors()
    {
        const string js = "process.stdout.write('\\x1b[32mGr\\u00fc\\u00dfe \\u2713\\x1b[0m\\n\\x1b]0;title\\x07\\u2502 Zeile\\n'); process.stderr.write('\\x1b[31mFehler \\u00e4\\x1b[0m\\nDetails\\n'); process.exitCode=7";
        var result = await ChangePackageService.RunProcessAsync("node", new[] { "-e", js }, Path.GetTempPath(), CancellationToken.None, TimeSpan.FromSeconds(10), npmOutput: true);
        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual(7, result.ExitCode);
        StringAssert.Contains(result.Message, "Grüße ✓");
        StringAssert.Contains(result.Message, "│ Zeile");
        StringAssert.Contains(result.Message, "Fehler ä");
        StringAssert.Contains(result.Message, "Details");
        Assert.IsFalse(result.Message.Contains('\u001b'));
    }

    [TestMethod]
    public async Task MixedRepository_UsesNestedSolutionAndSeparateNpmContracts()
    {
        var root = CreateTempDirectory();
        try
        {
            var backend = Path.Combine(root, "backend"); var frontend = Path.Combine(root, "frontend");
            Directory.CreateDirectory(backend); Directory.CreateDirectory(frontend);
            var solution = Path.Combine(backend, "VIA.MiniDocs.sln");
            await File.WriteAllTextAsync(solution, "Microsoft Visual Studio Solution File, Format Version 12.00");
            await File.WriteAllTextAsync(Path.Combine(backend, "package.json"), """{"devDependencies":{"typescript":"5"},"scripts":{"typecheck":"tsc --noEmit","openapi:check":"node scripts/check.mjs"}}""");
            await File.WriteAllTextAsync(Path.Combine(frontend, "package.json"), NpmManifest);
            var ignored = Path.Combine(root, "test-results", "backup"); Directory.CreateDirectory(ignored);
            await File.WriteAllTextAsync(Path.Combine(ignored, "Other.sln"), "ignored");
            await File.WriteAllTextAsync(Path.Combine(ignored, "package.json"), NpmManifest);
            var workspace = new WorkspaceProfile("ABC-MIXED", "Mixed", root, null, null, DateTimeOffset.UtcNow);
            var index = await new FileIndexService().BuildAsync(root);
            StringAssert.Contains(SolutionOverviewFormatter.Format(workspace, index, null), "backend/VIA.MiniDocs.sln");
            Assert.IsTrue(ChangePackageService.TryResolveBuildTargetForVerification(workspace, out var target, out _));
            Assert.AreEqual(solution, target);
            var calls = new List<string>();
            var npm = await NpmVerificationService.VerifyAsync(root, null, CancellationToken.None,
                (_, directory, script, _) => { calls.Add(Path.GetFileName(directory) + ":" + script); return Task.FromResult(new ChangePackageService.CommandResult(true, "ok", false, 0)); });
            Assert.IsTrue(npm.Success, npm.Details);
            CollectionAssert.AreEqual(new[] { "backend:typecheck", "backend:openapi:check", "frontend:check" }, calls);
            await File.WriteAllTextAsync(Path.Combine(frontend, "Other.sln"), "second");
            Assert.ThrowsExactly<InvalidDataException>(() => ChangePackageService.TryResolveBuildTargetForVerification(workspace, out _, out _));
        }
        finally { Directory.Delete(root, true); }
    }

    [TestMethod]
    public async Task NpmVerification_BackendContractFailureIsNotSuccessful()
    {
        var root = CreateTempDirectory();
        try
        {
            await File.WriteAllTextAsync(Path.Combine(root, "package.json"), """{"devDependencies":{"typescript":"5"},"scripts":{"typecheck":"tsc --noEmit","check:openapi":"node contract.mjs"}}""");
            var result = await NpmVerificationService.VerifyAsync(root, null, CancellationToken.None,
                (_, _, script, _) => Task.FromResult(new ChangePackageService.CommandResult(script == "typecheck", "checked", false, script == "typecheck" ? 0 : 7)));
            Assert.IsFalse(result.Success);
            StringAssert.Contains(result.Details, "check:openapi; COMMAND: npm run check:openapi; EXITCODE: 7");
            Assert.IsFalse(result.Details.Contains("Vite-Build: PASS", StringComparison.Ordinal));
        }
        finally { Directory.Delete(root, true); }
    }

    [TestMethod]
    public void DebugExecutableLocator_IgnoresForeignArtifactsAndWebHosts()
    {
        var root = CreateTempDirectory();
        try
        {
            void Project(string relative, bool web = false)
            {
                var dir = Path.Combine(root, relative); Directory.CreateDirectory(dir);
                var name = Path.GetFileName(dir);
                File.WriteAllText(Path.Combine(dir, name + ".csproj"), web ? "<Project Sdk=\"Microsoft.NET.Sdk.Web\"><PropertyGroup><OutputType>Exe</OutputType></PropertyGroup></Project>" : "<Project><PropertyGroup><OutputType>WinExe</OutputType></PropertyGroup></Project>");
                var output = Path.Combine(dir, "bin", "Debug", "net10.0"); Directory.CreateDirectory(output);
                File.WriteAllBytes(Path.Combine(output, name + ".exe"), new byte[] { 77, 90 });
            }
            foreach (var excluded in new[] { "test-results", "TestResults", "backup", "artifacts", "tmp", ".chatabc-backup-123" })
                Project(Path.Combine(excluded, "Foreign"));
            Project("backend", web: true);
            var locator = new DebugExecutableLocator();
            Assert.IsNull(locator.FindUnique(root));
            Project("Desktop");
            Assert.AreEqual(Path.Combine(root, "Desktop", "bin", "Debug", "net10.0", "Desktop.exe"), locator.FindUnique(root));
        }
        finally { Directory.Delete(root, true); }
    }

    [TestMethod]
    public void ExecScriptReport_OnlyExportsBoundedStructuredEvidence()
    {
        var root = CreateTempDirectory();
        try
        {
            var logs = Path.Combine(root, "test-results"); Directory.CreateDirectory(logs);
            File.WriteAllText(Path.Combine(logs, "suite.trx"), "PRIVATE_COOKIE_CONTENT");
            var path = Path.Combine(root, "result.json");
            File.WriteAllText(path, """{"steps":[{"command":"dotnet test","exitCode":5,"tests":{"passed":4,"failed":1,"skipped":0},"log":"test-results/suite.trx","output":"PRIVATE_COOKIE_CONTENT"},{"command":"curl --cookie SECRET","exitCode":0},{"command":"git diff --check","exitCode":0,"log":"test-results/../private.txt"}],"rollbackSucceeded":true}""");
            var report = ExecScriptReport.Read(path, root);
            StringAssert.Contains(report, "dotnet test: EXITCODE 5; FAIL; TESTS: 4 passed, 1 failed, 0 skipped; LOG: test-results/suite.trx");
            StringAssert.Contains(report, "ROLLBACK (SCRIPT-REPORTED): OK");
            StringAssert.Contains(report, "OMITTED: 1");
            Assert.IsFalse(report.Contains("PRIVATE_COOKIE_CONTENT") || report.Contains("SECRET") || report.Contains("../private.txt"));
            File.WriteAllText(path, new string('x', 32769));
            StringAssert.Contains(ExecScriptReport.Read(path, root), "TRUNCATED");
            File.Delete(path);
            StringAssert.Contains(ExecScriptReport.Read(path, root), "NOT AVAILABLE");
        }
        finally { Directory.Delete(root, true); }
    }

    [TestMethod]
    [DataRow("npm run lint && npm run test && npm run build && npm run typecheck", "check")]
    [DataRow("npm run lint && npm run typecheck", "check,test,build")]
    [DataRow("npm run lint || npm run typecheck", "typecheck,lint,test,build,check")]
    [DataRow("npm run lint && npm run missing", "typecheck,lint,test,build,check")]
    [DataRow("npm run check && npm run lint", "typecheck,lint,test,build,check")]
    [DataRow("npm run lint && npm run lint", "typecheck,lint,test,build,check")]
    public async Task NpmVerification_OnlySkipsProvablyCoveredChecks(string aggregate, string expected)
    {
        var root = CreateTempDirectory();
        try
        {
            var manifest = NpmManifest.Replace("npm run typecheck && npm run lint && npm test && npm run build", aggregate, StringComparison.Ordinal);
            await File.WriteAllTextAsync(Path.Combine(root, "package.json"), manifest);
            var calls = new List<string>();
            var result = await NpmVerificationService.VerifyAsync(root, null, CancellationToken.None,
                (_, _, script, _) => { calls.Add(script); return Task.FromResult(new ChangePackageService.CommandResult(true, "ok", false, 0)); });
            Assert.IsTrue(result.Success, result.Details);
            CollectionAssert.AreEqual(expected.Split(','), calls);
            Assert.AreEqual(expected.StartsWith("check", StringComparison.Ordinal), result.Details.Contains("NPM-COVERED:", StringComparison.Ordinal));
        }
        finally { Directory.Delete(root, true); }
    }

    [TestMethod]
    public async Task NpmVerification_AggregateFailureDoesNotClaimCoveredChecksPassed()
    {
        var root = CreateTempDirectory();
        try
        {
            await File.WriteAllTextAsync(Path.Combine(root, "package.json"), NpmManifest);
            var calls = new List<string>();
            var result = await NpmVerificationService.VerifyAsync(root, null, CancellationToken.None,
                (_, _, script, _) => { calls.Add(script); return Task.FromResult(new ChangePackageService.CommandResult(false, "failed", false, 1)); });
            Assert.IsFalse(result.Success);
            CollectionAssert.AreEqual(new[] { "check" }, calls);
            Assert.IsFalse(result.Details.Contains("NPM-COVERED:", StringComparison.Ordinal));
            Assert.IsFalse(result.Details.Contains("TypeScript: PASS", StringComparison.Ordinal));
        }
        finally { Directory.Delete(root, true); }
    }

    private const string NpmManifest = """{"dependencies":{"react":"1"},"devDependencies":{"typescript":"1","vite":"1"},"scripts":{"typecheck":"tsc --noEmit","lint":"eslint src","test":"vitest run","build":"tsc --noEmit && vite build","check":"npm run typecheck && npm run lint && npm test && npm run build"}}""";


    private static string CreateTempDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), "ChatABC.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    private sealed class NoGitStatusService : IGitStatusService
    {
        public Task<string> GetStatusAsync(
            string workingDirectory,
            CancellationToken cancellationToken = default) => Task.FromResult(string.Empty);

        public Task<GitContextSummary?> GetContextSummaryAsync(
            string workingDirectory,
            CancellationToken cancellationToken = default) => Task.FromResult<GitContextSummary?>(null);

        public Task<GitChangeContextResult> BuildChangeContextAsync(
            string workingDirectory,
            CancellationToken cancellationToken = default) => Task.FromResult(
                new GitChangeContextResult(
                    false,
                    true,
                    string.Empty,
                    "Kein Git im Test."));
    }
}
