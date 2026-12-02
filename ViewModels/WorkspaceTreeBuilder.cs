using ChatABC.Models;

namespace ChatABC.ViewModels;

public sealed class WorkspaceTreeBuilder
{
    public const int MaximumTreeItems = 800;
    public const int MaximumFilesPerGroup = 70;

    private static readonly string[] GroupNames =
    {
        "Solution", "App", "Views", "ViewModels", "Services", "Models",
        "Themes", "Extensions", "Testing", "Docs", "Sonstige Dateien"
    };

    public WorkspaceTreeItemViewModel Build(WorkspaceIndex index)
    {
        ArgumentNullException.ThrowIfNull(index);

        var root = new WorkspaceTreeItemViewModel(
            new DirectoryInfo(index.RootPath).Name,
            $"{index.Files.Count:N0} Textdateien")
        {
            IsExpanded = true
        };

        var groupedFiles = index.Files
            .Where(file => !ContainsExcludedDirectory(file.RelativePath))
            .GroupBy(file => GetGroupName(file.RelativePath), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group
                .OrderBy(file => file.RelativePath, StringComparer.OrdinalIgnoreCase)
                .ToList(), StringComparer.OrdinalIgnoreCase);

        foreach (var groupName in GroupNames)
        {
            groupedFiles.TryGetValue(groupName, out var files);
            files ??= new List<WorkspaceFile>();

            var groupNode = new WorkspaceTreeItemViewModel(groupName, $"{files.Count:N0} Dateien");
            foreach (var file in files.Take(MaximumFilesPerGroup))
            {
                groupNode.Children.Add(new WorkspaceTreeItemViewModel(
                    Path.GetFileName(file.RelativePath),
                    file.RelativePath));
            }

            var remaining = files.Count - groupNode.Children.Count;
            if (remaining > 0)
            {
                groupNode.Children.Add(new WorkspaceTreeItemViewModel($"… weitere {remaining:N0} Dateien"));
            }

            root.Children.Add(groupNode);
        }

        return root;
    }

    private static string GetGroupName(string relativePath)
    {
        var normalized = relativePath.Replace('\\', '/');
        var fileName = Path.GetFileName(normalized);
        var extension = Path.GetExtension(normalized);
        var firstDirectory = normalized.Contains('/') ? normalized[..normalized.IndexOf('/')] : string.Empty;

        if (extension.Equals(".sln", StringComparison.OrdinalIgnoreCase) ||
            extension.Equals(".slnx", StringComparison.OrdinalIgnoreCase) ||
            extension.Equals(".csproj", StringComparison.OrdinalIgnoreCase) ||
            extension.Equals(".props", StringComparison.OrdinalIgnoreCase) ||
            extension.Equals(".targets", StringComparison.OrdinalIgnoreCase)) return "Solution";

        if (firstDirectory.Equals("Views", StringComparison.OrdinalIgnoreCase)) return "Views";
        if (firstDirectory.Equals("ViewModels", StringComparison.OrdinalIgnoreCase)) return "ViewModels";
        if (firstDirectory.Equals("Services", StringComparison.OrdinalIgnoreCase)) return "Services";
        if (firstDirectory.Equals("Models", StringComparison.OrdinalIgnoreCase)) return "Models";
        if (firstDirectory.Equals("Themes", StringComparison.OrdinalIgnoreCase)) return "Themes";
        if (firstDirectory.Equals("Extensions", StringComparison.OrdinalIgnoreCase)) return "Extensions";
        if (firstDirectory.Equals("Testing", StringComparison.OrdinalIgnoreCase)) return "Testing";
        if (firstDirectory.Equals("docs", StringComparison.OrdinalIgnoreCase) || fileName.Equals("README.md", StringComparison.OrdinalIgnoreCase)) return "Docs";

        if (string.IsNullOrEmpty(firstDirectory) && fileName is
            "App.xaml" or "App.xaml.cs" or "MainWindow.xaml" or "MainWindow.xaml.cs" or
            "GlobalUsings.cs" or "AssemblyInfo.cs") return "App";

        return "Sonstige Dateien";
    }

    private static bool ContainsExcludedDirectory(string relativePath)
    {
        var parts = relativePath.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries);
        return parts.Any(part => part.Equals("bin", StringComparison.OrdinalIgnoreCase) ||
                                 part.Equals("obj", StringComparison.OrdinalIgnoreCase) ||
                                 part.Equals(".git", StringComparison.OrdinalIgnoreCase) ||
                                 part.Equals(".vs", StringComparison.OrdinalIgnoreCase) ||
                                 part.Equals("TestResults", StringComparison.OrdinalIgnoreCase) ||
                                 part.Equals("artifacts", StringComparison.OrdinalIgnoreCase));
    }
}
