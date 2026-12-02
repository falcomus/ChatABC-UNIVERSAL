using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ChatABC.Models;

namespace ChatABC.Services;

public sealed class WorkspaceCommandRunner
{
    public async Task<BuildTestRunResult> RunDotNetAsync(string workingDirectory, params string[] arguments)
    {
        var started = Stopwatch.StartNew();
        try
        {
            var info = new ProcessStartInfo
            {
                FileName = "dotnet",
                WorkingDirectory = workingDirectory,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            foreach (var argument in arguments) info.ArgumentList.Add(argument);

            using var process = Process.Start(info);
            if (process is null)
            {
                return new BuildTestRunResult(
                    false,
                    null,
                    "dotnet konnte nicht gestartet werden.",
                    started.Elapsed);
            }

            var output = await process.StandardOutput.ReadToEndAsync();
            var error = await process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync();

            var combinedOutput = string.Join(
                    Environment.NewLine,
                    new[] { output, error }.Where(text => !string.IsNullOrWhiteSpace(text)))
                .Trim();
            var (passed, failed) = ParseTestCounts(combinedOutput);

            return new BuildTestRunResult(
                true,
                process.ExitCode,
                combinedOutput,
                started.Elapsed,
                passed,
                failed);
        }
        catch (Exception exception)
        {
            return new BuildTestRunResult(
                false,
                null,
                exception.Message,
                started.Elapsed);
        }
    }

    internal async Task<BuildTestRunResult> RunDotNetTestAsync(
        string workingDirectory,
        string target,
        string configuration = "Debug")
    {
        var invocation = CreateTestInvocation(
            workingDirectory,
            target,
            configuration);
        try
        {
            return await RunDotNetAsync(
                invocation.WorkingDirectory,
                invocation.Arguments.ToArray());
        }
        finally
        {
            if (invocation.TemporaryRunnerDirectory is not null)
            {
                try { Directory.Delete(invocation.TemporaryRunnerDirectory, recursive: true); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
    }

    internal static DotNetTestInvocation CreateTestInvocation(
        string workingDirectory,
        string target,
        string configuration,
        string? artifactsPath = null,
        string? resultsDirectory = null,
        bool noBuild = false,
        bool noRestore = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workingDirectory);
        ArgumentException.ThrowIfNullOrWhiteSpace(target);
        ArgumentException.ThrowIfNullOrWhiteSpace(configuration);

        var fullTarget = Path.GetFullPath(target);
        var targetDirectory = Path.GetDirectoryName(fullTarget);
        var commandWorkingDirectory = string.IsNullOrWhiteSpace(targetDirectory)
            ? Path.GetFullPath(workingDirectory)
            : targetDirectory;

        var globalJsonPath = FindGlobalJson(commandWorkingDirectory);
        var usesMicrosoftTestingPlatform = UsesMicrosoftTestingPlatform(globalJsonPath);
        string? temporaryRunnerDirectory = null;
        // A global.json inherited from a parent directory must not hide a test
        // project's explicit MTP configuration. An explicit runner selection next
        // to the target solution, however, is authoritative and must not be overridden.
        if (!usesMicrosoftTestingPlatform && TargetUsesMicrosoftTestingPlatform(fullTarget))
        {
            if (globalJsonPath is not null &&
                string.Equals(
                    Path.GetFullPath(globalJsonPath),
                    Path.Combine(commandWorkingDirectory, "global.json"),
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException(
                    "Das Testprojekt benötigt Microsoft.Testing.Platform, aber die lokale global.json wählt einen anderen Runner.");
            }

            // .NET 10 chooses the test runner from the process working directory's
            // global.json, not from the target project. Never modify the workspace.
            temporaryRunnerDirectory = string.IsNullOrWhiteSpace(resultsDirectory)
                ? Path.Combine(Path.GetTempPath(), "ChatABC", "mtp-runner", Guid.NewGuid().ToString("N"))
                : Path.Combine(Path.GetFullPath(resultsDirectory), "mtp-runner");
            Directory.CreateDirectory(temporaryRunnerDirectory);
            globalJsonPath = Path.Combine(temporaryRunnerDirectory, "global.json");
            if (File.Exists(globalJsonPath))
            {
                throw new InvalidDataException($"Temporäre MTP-Konfiguration existiert bereits: {globalJsonPath}");
            }
            File.WriteAllText(globalJsonPath, "{\"test\":{\"runner\":\"Microsoft.Testing.Platform\"}}");
            commandWorkingDirectory = temporaryRunnerDirectory;
            usesMicrosoftTestingPlatform = true;
        }

        var arguments = new List<string> { "test" };
        if (usesMicrosoftTestingPlatform)
        {
            arguments.Add(GetMicrosoftTestingPlatformTargetSelector(fullTarget));
            arguments.Add(fullTarget);
        }
        else
        {
            arguments.Add(fullTarget);
        }

        arguments.Add("-c");
        arguments.Add(configuration);

        if (!usesMicrosoftTestingPlatform)
        {
            arguments.Add("--nologo");
        }

        if (!string.IsNullOrWhiteSpace(artifactsPath))
        {
            arguments.Add("--artifacts-path");
            arguments.Add(Path.GetFullPath(artifactsPath));
        }

        if (!string.IsNullOrWhiteSpace(resultsDirectory))
        {
            arguments.Add("--results-directory");
            arguments.Add(Path.GetFullPath(resultsDirectory));
        }

        if (noBuild)
        {
            arguments.Add("--no-build");
        }

        if (noRestore)
        {
            arguments.Add("--no-restore");
        }

        if (usesMicrosoftTestingPlatform)
        {
            // Core-MTP-Option: verhindert einen erfolgreichen Verify-Lauf ohne ausgeführte Tests.
            arguments.Add("--minimum-expected-tests");
            arguments.Add("1");
        }
        else if (!string.IsNullOrWhiteSpace(resultsDirectory))
        {
            // TRX ist ein VSTest-Vertrag. In nativer MTP-Ausführung darf dieser Schalter
            // nicht blind an den Testhost weitergereicht werden.
            arguments.Add("--logger");
            arguments.Add("trx");
        }

        return new DotNetTestInvocation(
            commandWorkingDirectory,
            globalJsonPath,
            usesMicrosoftTestingPlatform
                ? "Microsoft.Testing.Platform"
                : "VSTest/Legacy",
            usesMicrosoftTestingPlatform,
            arguments,
            temporaryRunnerDirectory);
    }

    // Inspect actual projects, not their names or the presence of the MTP package alone.
    private static bool TargetUsesMicrosoftTestingPlatform(string fullTarget)
    {
        var extension = Path.GetExtension(fullTarget);
        IEnumerable<string> projectPaths;
        if (extension.Equals(".csproj", StringComparison.OrdinalIgnoreCase))
        {
            projectPaths = new[] { fullTarget };
        }
        else if (extension.Equals(".slnx", StringComparison.OrdinalIgnoreCase))
        {
            var solution = XDocument.Load(fullTarget);
            var root = Path.GetDirectoryName(fullTarget)!;
            projectPaths = solution.Descendants()
                .Where(element => element.Name.LocalName == "Project")
                .Select(element => (string?)element.Attribute("Path"))
                .Where(path => !string.IsNullOrWhiteSpace(path) &&
                               path.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
                .Select(path => Path.GetFullPath(Path.Combine(root, path!.Replace('\\', Path.DirectorySeparatorChar))))
                .ToArray();
        }
        else if (extension.Equals(".sln", StringComparison.OrdinalIgnoreCase))
        {
            var root = Path.GetDirectoryName(fullTarget)!;
            projectPaths = Regex.Matches(
                    File.ReadAllText(fullTarget),
                    "\"([^\"]+\\.csproj)\"",
                    RegexOptions.IgnoreCase)
                .Select(match => Path.GetFullPath(Path.Combine(root,
                    match.Groups[1].Value.Replace('\\', Path.DirectorySeparatorChar))))
                .ToArray();
        }
        else
        {
            return false;
        }

        var runnerSelections = new List<bool>();
        foreach (var project in projectPaths.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (!File.Exists(project))
                throw new InvalidDataException($"Projekt aus Solution fehlt: {project}");
            var document = XDocument.Load(project);
            var isMtp = document.Root?.Attribute("Sdk")?.Value
                    .StartsWith("MSTest.Sdk", StringComparison.OrdinalIgnoreCase) == true ||
                document.Descendants().Any(element =>
                    (element.Name.LocalName == "EnableMSTestRunner" ||
                     element.Name.LocalName == "UseMicrosoftTestingPlatformRunner") &&
                    string.Equals(element.Value.Trim(), "true", StringComparison.OrdinalIgnoreCase));
            // Only test projects participate in the runner decision.
            var isTestProject = isMtp ||
                document.Descendants().Any(element =>
                    element.Name.LocalName == "IsTestProject" &&
                    string.Equals(element.Value.Trim(), "true", StringComparison.OrdinalIgnoreCase)) ||
                document.Descendants().Any(element =>
                    element.Name.LocalName == "PackageReference" &&
                    new[] { "MSTest", "MSTest.TestFramework", "Microsoft.NET.Test.Sdk", "xunit", "NUnit" }
                        .Any(name => string.Equals(name, (string?)element.Attribute("Include"), StringComparison.OrdinalIgnoreCase)));
            if (isTestProject) runnerSelections.Add(isMtp);
        }
        if (runnerSelections.Contains(true) && runnerSelections.Contains(false))
            throw new InvalidDataException(
                "Solution enthält MTP- und VSTest-Testprojekte; automatischer Runnerwechsel wäre nicht eindeutig.");
        return runnerSelections.Count > 0 && runnerSelections.All(selection => selection);
    }

    internal static (int Passed, int Failed) ParseTestCounts(string output)
    {
        var passed = Regex.Match(
            output,
            @"(?:Passed|Succeeded):\s*(\d+)",
            RegexOptions.IgnoreCase);
        var failed = Regex.Match(
            output,
            @"Failed:\s*(\d+)",
            RegexOptions.IgnoreCase);

        return (
            passed.Success
                ? int.Parse(passed.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture)
                : 0,
            failed.Success
                ? int.Parse(failed.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture)
                : 0);
    }

    private static string? FindGlobalJson(string startDirectory)
    {
        var directory = new DirectoryInfo(Path.GetFullPath(startDirectory));
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "global.json");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        return null;
    }

    private static bool UsesMicrosoftTestingPlatform(string? globalJsonPath)
    {
        if (string.IsNullOrWhiteSpace(globalJsonPath))
        {
            return false;
        }

        try
        {
            using var document = JsonDocument.Parse(
                File.ReadAllText(globalJsonPath),
                new JsonDocumentOptions
                {
                    AllowTrailingCommas = true,
                    CommentHandling = JsonCommentHandling.Skip
                });

            return document.RootElement.TryGetProperty("test", out var testElement) &&
                   testElement.ValueKind == JsonValueKind.Object &&
                   testElement.TryGetProperty("runner", out var runnerElement) &&
                   runnerElement.ValueKind == JsonValueKind.String &&
                   string.Equals(
                       runnerElement.GetString(),
                       "Microsoft.Testing.Platform",
                       StringComparison.OrdinalIgnoreCase);
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException(
                $"global.json konnte nicht ausgewertet werden: {globalJsonPath}",
                exception);
        }
    }

    private static string GetMicrosoftTestingPlatformTargetSelector(string target)
    {
        var extension = Path.GetExtension(target);
        if (extension.Equals(".sln", StringComparison.OrdinalIgnoreCase) ||
            extension.Equals(".slnx", StringComparison.OrdinalIgnoreCase))
        {
            return "--solution";
        }

        if (extension.Equals(".csproj", StringComparison.OrdinalIgnoreCase) ||
            extension.Equals(".fsproj", StringComparison.OrdinalIgnoreCase) ||
            extension.Equals(".vbproj", StringComparison.OrdinalIgnoreCase))
        {
            return "--project";
        }

        if (extension.Equals(".dll", StringComparison.OrdinalIgnoreCase))
        {
            return "--test-modules";
        }

        throw new InvalidDataException(
            $"Microsoft Testing Platform benötigt ein unterstütztes Testziel; erhalten: {target}");
    }
}

internal sealed record DotNetTestInvocation(
    string WorkingDirectory,
    string? GlobalJsonPath,
    string RunnerName,
    bool UsesMicrosoftTestingPlatform,
    IReadOnlyList<string> Arguments,
    string? TemporaryRunnerDirectory = null);
