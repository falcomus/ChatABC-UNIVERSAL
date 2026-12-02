using System.Xml.Linq;
using System.Text;

namespace ChatABC.Services;

public sealed class DebugExecutableLocator : IDebugExecutableLocator
{
    public string? FindUnique(string workspacePath) =>
        FindUniqueCore(workspacePath, Array.Empty<string>());

    public string? FindUniqueForTargets(string workspacePath, IReadOnlyCollection<string> targetPaths) =>
        FindUniqueCore(workspacePath, targetPaths);

    public string? FindUniqueInArtifacts(string workspacePath, string artifactsRoot, string? preferredName = null)
    {
        if (!Directory.Exists(workspacePath) || !Directory.Exists(artifactsRoot)) return null;

        try
        {
            var candidates = FileIndexService.EnumerateSourceFiles(workspacePath, ignoreInaccessible: false)
                .Where(path => path.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
                .SelectMany(path => GetDeclaredArtifactExecutables(workspacePath, path, artifactsRoot))
                .GroupBy(candidate => candidate.ExecutablePath, StringComparer.OrdinalIgnoreCase)
                .Select(group => group.First())
                .ToList();

            if (!string.IsNullOrWhiteSpace(preferredName))
            {
                var preferred = candidates
                    .Where(candidate => string.Equals(candidate.AssemblyName, preferredName, StringComparison.OrdinalIgnoreCase))
                    .Select(candidate => candidate.ExecutablePath)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .Take(2)
                    .ToList();
                if (preferred.Count == 1) return preferred[0];
            }

            var executables = candidates
                .Select(candidate => candidate.ExecutablePath)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Take(2)
                .ToList();
            return executables.Count == 1 ? executables[0] : null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Xml.XmlException)
        {
            return null;
        }
    }

    public string DescribeCandidates(string workspacePath, IReadOnlyCollection<string> targetPaths)
    {
        var scan = Scan(workspacePath, targetPaths);
        var builder = new StringBuilder();
        if (scan.Error is not null)
        {
            return "LOCATOR: " + scan.Error;
        }

        builder.AppendLine($"LOCATOR-KANDIDATEN: {scan.AllCandidates.Count}");
        foreach (var candidate in scan.AllCandidates)
        {
            var applies = scan.SelectedCandidates.Any(selected =>
                string.Equals(selected.ExecutablePath, candidate.ExecutablePath, StringComparison.OrdinalIgnoreCase));
            builder.AppendLine($"- {(applies ? "ZIEL" : "VERWORFEN")}: {Path.GetRelativePath(workspacePath, candidate.ProjectPath)} → {Path.GetRelativePath(workspacePath, candidate.ExecutablePath)}" +
                (applies ? string.Empty : " · Manifest-Ziele liegen nicht vollständig im Projektverzeichnis."));
        }
        if (scan.AllCandidates.Count == 0)
        {
            builder.AppendLine("- Kein ausführbares Nicht-Testprojekt mit passender vorhandener Debug-EXE gefunden.");
        }
        else if (scan.SelectedCandidates.Count == 0 && targetPaths.Count > 0)
        {
            builder.AppendLine("- Kein App-Projekt enthält alle bereits validierten Manifest-Ziele.");
        }
        else if (scan.SelectedCandidates.Count > 1)
        {
            builder.AppendLine("- Mehrere App-Projekte enthalten alle Manifest-Ziele; Start bleibt gesperrt.");
        }
        return builder.ToString().TrimEnd();
    }

    private string? FindUniqueCore(string workspacePath, IReadOnlyCollection<string> targetPaths)
    {
        var scan = Scan(workspacePath, targetPaths);
        if (scan.Error is not null) return null;
        var executables = scan.SelectedCandidates
            .Select(candidate => candidate.ExecutablePath)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(2)
            .ToList();
        return executables.Count == 1 ? executables[0] : null;
    }

    private static LocatorScan Scan(string workspacePath, IReadOnlyCollection<string> targetPaths)
    {
        if (!Directory.Exists(workspacePath)) return LocatorScan.Failed("Workspace ist nicht erreichbar.");

        try
        {
            var allCandidates = FileIndexService.EnumerateSourceFiles(workspacePath, ignoreInaccessible: false)
                .Where(path => path.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
                .SelectMany(path => GetDeclaredDebugExecutables(workspacePath, path))
                .GroupBy(candidate => candidate.ExecutablePath, StringComparer.OrdinalIgnoreCase)
                .Select(group => group.First())
                .ToList();
            var validTargets = targetPaths
                .Select(Path.GetFullPath)
                .Where(path => IsWithinRoot(path, workspacePath) && !HasLinkedPathSegment(workspacePath, path))
                .ToList();
            if (validTargets.Count != targetPaths.Count) return LocatorScan.Failed("Mindestens ein Manifest-Ziel ist kein sicherer Workspace-Pfad.");

            var selected = validTargets.Count == 0
                ? allCandidates
                : allCandidates.Where(candidate => validTargets.All(target => IsWithinRoot(target, candidate.ProjectDirectory))).ToList();
            return new LocatorScan(allCandidates, selected, null);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Xml.XmlException)
        {
            return LocatorScan.Failed(exception.Message);
        }
    }

    private static IEnumerable<ArtifactExecutableCandidate> GetDeclaredArtifactExecutables(
        string workspacePath,
        string projectPath,
        string artifactsRoot)
    {
        var document = XDocument.Load(projectPath, LoadOptions.None);
        var properties = GetWorkspaceProjectProperties(workspacePath, projectPath, document);
        var projectDirectory = Path.GetDirectoryName(projectPath)!;
        if (!IsKnownApplicationProject(document, properties, projectDirectory))
        {
            return Array.Empty<ArtifactExecutableCandidate>();
        }

        var assemblyName = properties.GetValueOrDefault("AssemblyName");
        if (string.IsNullOrWhiteSpace(assemblyName))
        {
            assemblyName = Path.GetFileNameWithoutExtension(projectPath);
        }
        if (!IsSafeSinglePathSegment(assemblyName))
        {
            return Array.Empty<ArtifactExecutableCandidate>();
        }

        var artifactsProjectName = properties.GetValueOrDefault("ArtifactsProjectName");
        if (!IsSafeSinglePathSegment(artifactsProjectName ?? string.Empty))
        {
            artifactsProjectName = Path.GetFileNameWithoutExtension(projectPath);
        }
        if (string.IsNullOrWhiteSpace(artifactsProjectName) || !IsSafeSinglePathSegment(artifactsProjectName))
        {
            return Array.Empty<ArtifactExecutableCandidate>();
        }

        var projectArtifactsRoot = Path.Combine(artifactsRoot, artifactsProjectName);
        if (!Directory.Exists(projectArtifactsRoot) ||
            HasLinkedPathSegment(artifactsRoot, projectArtifactsRoot))
        {
            return Array.Empty<ArtifactExecutableCandidate>();
        }

        var executablePaths = FileIndexService.EnumerateSourceFiles(projectArtifactsRoot, ignoreInaccessible: false)
            .Where(path => string.Equals(Path.GetFileName(path), assemblyName + ".exe", StringComparison.OrdinalIgnoreCase))
            .Where(path => IsWithinRoot(path, projectArtifactsRoot) && !HasLinkedPathSegment(projectArtifactsRoot, path))
            .Select(Path.GetFullPath)
            .ToArray();
        if (executablePaths.Length > 0)
        {
            return executablePaths
                .Select(path => new ArtifactExecutableCandidate(assemblyName, path))
                .ToArray();
        }

        return FileIndexService.EnumerateSourceFiles(projectArtifactsRoot, ignoreInaccessible: false)
            .Where(path => string.Equals(Path.GetFileName(path), assemblyName + ".dll", StringComparison.OrdinalIgnoreCase))
            .Where(path => IsWithinRoot(path, projectArtifactsRoot) && !HasLinkedPathSegment(projectArtifactsRoot, path))
            .Select(path => new ArtifactExecutableCandidate(assemblyName, Path.GetFullPath(path)))
            .ToArray();
    }

    private static IEnumerable<DebugExecutableCandidate> GetDeclaredDebugExecutables(string workspacePath, string projectPath)
    {
        var document = XDocument.Load(projectPath, LoadOptions.None);
        var properties = GetWorkspaceProjectProperties(workspacePath, projectPath, document);

        var projectDirectory = Path.GetDirectoryName(projectPath)!;
        if (!IsKnownApplicationProject(document, properties, projectDirectory))
        {
            return Array.Empty<DebugExecutableCandidate>();
        }

        var assemblyName = properties.GetValueOrDefault("AssemblyName");
        if (string.IsNullOrWhiteSpace(assemblyName))
        {
            assemblyName = Path.GetFileNameWithoutExtension(projectPath);
        }

        if (!IsSafeSinglePathSegment(assemblyName))
        {
            return Array.Empty<DebugExecutableCandidate>();
        }

        var debugOutputDirectory = Path.Combine(projectDirectory, "bin", "Debug");
        if (!Directory.Exists(debugOutputDirectory) || HasLinkedPathSegment(projectDirectory, debugOutputDirectory))
        {
            return Array.Empty<DebugExecutableCandidate>();
        }

        try
        {
            return FileIndexService.EnumerateSourceFiles(debugOutputDirectory, ignoreInaccessible: false)
                .Where(path => string.Equals(Path.GetFileName(path), assemblyName + ".exe", StringComparison.OrdinalIgnoreCase))
                .Where(path => IsWithinRoot(path, debugOutputDirectory) && !HasLinkedPathSegment(debugOutputDirectory, path))
                .Select(path => new DebugExecutableCandidate(projectPath, projectDirectory, Path.GetFullPath(path)))
                .ToArray();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return Array.Empty<DebugExecutableCandidate>();
        }
    }

    private static Dictionary<string, string> GetWorkspaceProjectProperties(
        string workspacePath,
        string projectPath,
        XDocument projectDocument)
    {
        var properties = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var projectDirectory = Path.GetDirectoryName(projectPath)!;
        var directories = new Stack<string>();
        var current = projectDirectory;
        while (true)
        {
            directories.Push(current);
            if (WorkspaceGuard.PathsEqual(current, workspacePath)) break;
            var parent = Directory.GetParent(current);
            if (parent is null) break;
            current = parent.FullName;
        }

        while (directories.Count > 0)
        {
            var propsPath = Path.Combine(directories.Pop(), "Directory.Build.props");
            if (File.Exists(propsPath)) MergeProperties(properties, XDocument.Load(propsPath, LoadOptions.None));
        }
        MergeProperties(properties, projectDocument);
        return properties;
    }

    private static void MergeProperties(IDictionary<string, string> target, XDocument document)
    {
        foreach (var property in document.Root?
            .Elements()
            .Where(group =>
                group.Name.LocalName == "PropertyGroup" &&
                group.Attribute("Condition") is null)
            .SelectMany(group => group.Elements())
            ?? Enumerable.Empty<XElement>())
        {
            target[property.Name.LocalName] = property.Value.Trim();
        }
    }

    private static bool IsKnownApplicationProject(
        XDocument document,
        IReadOnlyDictionary<string, string> properties,
        string projectDirectory)
    {
        // Web app hosts are not desktop launch targets.
        if (document.Root?.Attribute("Sdk")?.Value.Contains("Microsoft.NET.Sdk.Web", StringComparison.OrdinalIgnoreCase) == true)
            return false;

        if (properties.TryGetValue("IsTestProject", out var isTestProject) &&
            bool.TryParse(isTestProject, out var isTest) && isTest)
        {
            return false;
        }

        var projectName = Path.GetFileName(projectDirectory);
        if (projectName.EndsWith(".Test", StringComparison.OrdinalIgnoreCase) ||
            projectName.EndsWith(".Tests", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (properties.TryGetValue("OutputType", out var outputType))
        {
            return outputType.Equals("Exe", StringComparison.OrdinalIgnoreCase) ||
                   outputType.Equals("WinExe", StringComparison.OrdinalIgnoreCase);
        }

        // WPF application projects commonly inherit WinExe from the SDK or Directory.Build.props.
        // App.xaml plus a matching, project-local Debug app host is the trusted fallback signal.
        return File.Exists(Path.Combine(projectDirectory, "App.xaml")) &&
               (properties.TryGetValue("UseWPF", out var useWpf) &&
                bool.TryParse(useWpf, out var isWpf) && isWpf ||
                document.Root?.Attribute("Sdk")?.Value.Contains("WindowsDesktop", StringComparison.OrdinalIgnoreCase) == true);
    }

    private static bool IsSafeSinglePathSegment(string value) =>
        !string.IsNullOrWhiteSpace(value) &&
        !value.Contains("..", StringComparison.Ordinal) &&
        !value.Contains("$(", StringComparison.Ordinal) &&
        value.IndexOfAny(new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar }) < 0 &&
        value.IndexOfAny(Path.GetInvalidFileNameChars()) < 0;

    private static bool IsWithinRoot(string path, string root)
    {
        var normalizedRoot = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        return Path.GetFullPath(path).StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase);
    }

    private static bool HasLinkedPathSegment(string root, string path)
    {
        var normalizedRoot = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var current = Directory.Exists(path) ? path : Path.GetDirectoryName(path);
        while (!string.IsNullOrWhiteSpace(current) && current.StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase))
        {
            if (new DirectoryInfo(current).LinkTarget is not null) return true;
            if (WorkspaceGuard.PathsEqual(current, normalizedRoot)) break;
            current = Directory.GetParent(current)?.FullName;
        }
        return File.Exists(path) && new FileInfo(path).LinkTarget is not null;
    }

    private sealed record ArtifactExecutableCandidate(string AssemblyName, string ExecutablePath);
    private sealed record DebugExecutableCandidate(string ProjectPath, string ProjectDirectory, string ExecutablePath);
    private sealed record LocatorScan(IReadOnlyList<DebugExecutableCandidate> AllCandidates, IReadOnlyList<DebugExecutableCandidate> SelectedCandidates, string? Error)
    {
        public static LocatorScan Failed(string error) => new(Array.Empty<DebugExecutableCandidate>(), Array.Empty<DebugExecutableCandidate>(), error);
    }
}
