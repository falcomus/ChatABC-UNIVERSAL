using System.Text;
using System.Text.Json;
using System.Xml.Linq;
using ChatABC.Models;

namespace ChatABC.Services;

public static class SolutionOverviewFormatter
{
    private const int MaximumListedFiles = 250;

    public static string Format(WorkspaceProfile workspace, WorkspaceIndex index, GitContextSummary? git) =>
        Format(workspace, index, git, guidance: null);

    public static string Format(
        WorkspaceProfile workspace,
        WorkspaceIndex index,
        GitContextSummary? git,
        AssistantGuidance? guidance)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(index);

        var builder = new StringBuilder();
        builder.AppendLine("# Chat ABC · Solution Overview");
        builder.AppendLine();
        WorkspaceTargetFormatter.AppendMarkdown(builder, workspace, git);
        if (guidance is not null)
        {
            builder.AppendLine(AssistantGuidanceFormatter.FormatFull(guidance));
            builder.AppendLine();
        }

        builder.AppendLine("## Projektkarte");
        builder.AppendLine();
        builder.AppendLine($"- Relevante indexierte Dateien: {index.Files.Count}");
        builder.AppendLine("- Ausgeschlossen: bin, obj, .git, .vs, node_modules, TestResults, Pakete/Artefakte, Binär- und sensible Dateien.");

        AppendSolutions(builder, index);
        AppendProjects(builder, index);
        AppendArchitecture(builder, index);
        AppendEntryPoints(builder, index);
        AppendCodeNavigation(builder, index);
        AppendFileMap(builder, index);
        return builder.ToString().TrimEnd();
    }

    internal static string FormatProjectMap(
        WorkspaceProfile workspace,
        WorkspaceIndex index,
        GitContextSummary? git,
        AssistantGuidance? guidance)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(index);

        var builder = new StringBuilder();
        builder.AppendLine("# Chat ABC · Project Map");
        builder.AppendLine();
        WorkspaceTargetFormatter.AppendMarkdown(builder, workspace, git);
        if (guidance is not null)
        {
            builder.AppendLine(AssistantGuidanceFormatter.FormatFull(guidance));
            builder.AppendLine();
        }

        builder.AppendLine("## Projektkarte");
        builder.AppendLine();
        builder.AppendLine($"- Relevante indexierte Dateien: {index.Files.Count}");
        builder.AppendLine("- Ausgeschlossen: bin, obj, .git, .vs, node_modules, TestResults, Pakete/Artefakte, Binär- und sensible Dateien.");

        AppendSolutions(builder, index);
        AppendProjects(builder, index);
        AppendArchitecture(builder, index);
        AppendEntryPoints(builder, index);
        AppendCodeNavigation(builder, index);
        return builder.ToString().TrimEnd();
    }

    internal static string FormatFileIndex(
        WorkspaceProfile workspace,
        WorkspaceIndex index,
        GitContextSummary? git)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(index);

        var builder = new StringBuilder();
        builder.AppendLine("# Chat ABC · File Index");
        builder.AppendLine();
        WorkspaceTargetFormatter.AppendMarkdown(builder, workspace, git);
        builder.AppendLine("## Vollständiger Dateiindex");
        builder.AppendLine();
        builder.AppendLine($"- Indexierte Dateien: {index.Files.Count}");
        builder.AppendLine("- Ausgeschlossen: bin, obj, .git, .vs, node_modules, TestResults, Pakete/Artefakte, Binär- und sensible Dateien.");
        builder.AppendLine();

        foreach (var file in index.Files)
        {
            builder.AppendLine($"- `{file.RelativePath}` ({file.Length:N0} B)");
        }

        return builder.ToString().TrimEnd();
    }

    private static void AppendSolutions(StringBuilder builder, WorkspaceIndex index)
    {
        var solutions = index.Files.Where(file => file.RelativePath.EndsWith(".slnx", StringComparison.OrdinalIgnoreCase) ||
                                                  file.RelativePath.EndsWith(".sln", StringComparison.OrdinalIgnoreCase));
        AppendList(builder, "Solutions", solutions.Select(file => file.RelativePath));
    }

    private static void AppendProjects(StringBuilder builder, WorkspaceIndex index)
    {
        var projects = index.Files.Where(file => file.RelativePath.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase)).ToList();
        builder.AppendLine();
        builder.AppendLine("## Projekte");
        builder.AppendLine();
        if (projects.Count == 0)
        {
            builder.AppendLine("- Keine .csproj-Datei im indexierten Workspace gefunden.");
        }

        foreach (var project in projects)
        {
            builder.AppendLine($"- `{project.RelativePath}`{DescribeProject(project.AbsolutePath)}");
        }

        foreach (var package in index.Files.Where(file =>
                     string.Equals(file.FileName, "package.json", StringComparison.OrdinalIgnoreCase)))
        {
            var description = DescribePackage(package.AbsolutePath);
            if (description is not null)
            {
                builder.AppendLine($"- `{package.RelativePath}` — {description}");
            }
        }
    }

    private static string? DescribePackage(string packagePath)
    {
        try
        {
            using var stream = File.OpenRead(packagePath);
            using var document = JsonDocument.Parse(stream);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return "package.json konnte nicht ausgewertet werden";
            }

            var technologies = new[] { (Name: "react", Label: "React"), (Name: "typescript", Label: "TypeScript"), (Name: "vite", Label: "Vite") }
                .Where(technology => HasDependency(root, "dependencies", technology.Name) ||
                                     HasDependency(root, "devDependencies", technology.Name))
                .Select(technology => technology.Label)
                .ToArray();
            return technologies.Length == 0 ? null : string.Join(", ", technologies);
        }
        catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
        {
            return "package.json konnte nicht ausgewertet werden";
        }
    }

    internal static bool HasDependency(JsonElement root, string section, string name) =>
        root.TryGetProperty(section, out var dependencies) &&
        dependencies.ValueKind == JsonValueKind.Object &&
        dependencies.TryGetProperty(name, out var value) &&
        value.ValueKind == JsonValueKind.String &&
        !string.IsNullOrWhiteSpace(value.GetString());

    private static string DescribeProject(string projectPath)
    {
        try
        {
            var document = XDocument.Load(projectPath);
            var targetFramework = document.Descendants().FirstOrDefault(element =>
                element.Name.LocalName is "TargetFramework" or "TargetFrameworks")?.Value.Trim();
            var packageCount = document.Descendants().Count(element => element.Name.LocalName == "PackageReference");
            var projectCount = document.Descendants().Count(element => element.Name.LocalName == "ProjectReference");
            var parts = new List<string>();
            if (!string.IsNullOrWhiteSpace(targetFramework)) parts.Add(targetFramework);
            if (packageCount > 0) parts.Add($"{packageCount} Paketverweis(e)");
            if (projectCount > 0) parts.Add($"{projectCount} Projektverweis(e)");
            return parts.Count == 0 ? string.Empty : $" — {string.Join(", ", parts)}";
        }
        catch
        {
            return " — Projektdatei konnte nicht gelesen werden";
        }
    }

    private static void AppendArchitecture(StringBuilder builder, WorkspaceIndex index)
    {
        var zones = new[] { "Views", "ViewModels", "Models", "Services", "Testing", "Tests", "Assets", "Themes", "Extensions", "docs" };
        var counts = zones
            .Select(zone => (Zone: zone, Count: index.Files.Count(file => file.RelativePath.StartsWith(zone + "/", StringComparison.OrdinalIgnoreCase))))
            .Where(item => item.Count > 0)
            .Select(item => $"{item.Zone}: {item.Count}");
        AppendList(builder, "Architekturhinweise", counts);
    }

    private static void AppendEntryPoints(StringBuilder builder, WorkspaceIndex index)
    {
        var candidates = index.Files.Where(file =>
            file.FileName is "App.xaml" or "App.xaml.cs" or "Program.cs" ||
            file.FileName.EndsWith(".slnx", StringComparison.OrdinalIgnoreCase) ||
            file.FileName.EndsWith(".sln", StringComparison.OrdinalIgnoreCase) ||
            file.FileName.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase) ||
            file.FileName.EndsWith(".fsproj", StringComparison.OrdinalIgnoreCase) ||
            file.FileName.EndsWith(".vbproj", StringComparison.OrdinalIgnoreCase));
        AppendList(builder, "Einstiegspunkte und Build", candidates.Select(file => file.RelativePath));
    }

    private static void AppendCodeNavigation(StringBuilder builder, WorkspaceIndex index)
    {
        var csharpFiles = index.Files.Count(file =>
            file.RelativePath.EndsWith(".cs", StringComparison.OrdinalIgnoreCase));

        builder.AppendLine();
        builder.AppendLine("## Code-Navigation");
        builder.AppendLine();
        builder.AppendLine($"- C#-Quelldateien für den Source-Symbolindex: {csharpFiles}");
        builder.AppendLine($"- TypeScript-/TSX-Quelldateien für den deklarationsbasierten Symbolindex: {index.Files.Count(file => file.RelativePath.EndsWith(".ts", StringComparison.OrdinalIgnoreCase) || file.RelativePath.EndsWith(".tsx", StringComparison.OrdinalIgnoreCase))}");
        builder.AppendLine("- `SYMBOL-INDEX` liefert Typ-, Methoden- und Property-Deklarationen mit Datei und Zeile.");
        builder.AppendLine("- `FIND-SYMBOL` sucht Deklarationen gezielt nach Symbolnamen.");
        builder.AppendLine("- `FIND-REFERENCES` liefert textuelle Identifier-Vorkommen in C#, XAML, TypeScript und TSX; keine compiler-semantische Referenzauflösung.");
    }

    private static void AppendFileMap(StringBuilder builder, WorkspaceIndex index)
    {
        builder.AppendLine();
        builder.AppendLine("## Relevante Dateiübersicht");
        builder.AppendLine();
        foreach (var file in index.Files.Take(MaximumListedFiles))
        {
            builder.AppendLine($"- `{file.RelativePath}` ({file.Length:N0} B)");
        }

        if (index.Files.Count > MaximumListedFiles)
        {
            builder.AppendLine($"- … {index.Files.Count - MaximumListedFiles} weitere indexierte Dateien nicht einzeln aufgeführt.");
        }
    }

    private static void AppendList(StringBuilder builder, string heading, IEnumerable<string> values)
    {
        var items = values.ToList();
        builder.AppendLine();
        builder.AppendLine($"## {heading}");
        builder.AppendLine();
        if (items.Count == 0)
        {
            builder.AppendLine("- Keine Einträge gefunden.");
            return;
        }

        foreach (var item in items)
        {
            builder.AppendLine($"- `{item}`");
        }
    }
}
