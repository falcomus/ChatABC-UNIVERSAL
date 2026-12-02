using System.Text;
using ChatABC.Models;

namespace ChatABC.Services;

public static class WorkspaceTargetFormatter
{
    internal static string SingleLine(string value) => value.Replace('\r', ' ').Replace('\n', ' ');
    internal static string FormatOrigin(WorkspaceProfile workspace) =>
        $"WORKSPACE-ID: {SingleLine(workspace.WorkspaceId)}{Environment.NewLine}" +
        $"WORKSPACE-NAME: {SingleLine(workspace.DisplayName)}{Environment.NewLine}";

    public static string FormatMarkdown(WorkspaceProfile workspace, GitContextSummary? git)
    {
        var builder = new StringBuilder();
        AppendMarkdown(builder, workspace, git);
        return builder.ToString();
    }

    public static void AppendMarkdown(
        StringBuilder builder,
        WorkspaceProfile workspace,
        GitContextSummary? git)
    {
        builder.AppendLine("## Verbindliches Änderungsziel");
        builder.AppendLine();
        builder.Append(FormatOrigin(workspace));
        builder.AppendLine();
        builder.AppendLine($"- Workspace-ID: `{workspace.WorkspaceId}`");
        builder.AppendLine($"- Bootstrap-ID: `{WorkspaceRequestRouting.GetBootstrapId(workspace.WorkspaceId)}` (nur PROJECT-OVERVIEW)");
        builder.AppendLine($"- Workspace: `{workspace.DisplayName}`");
        builder.AppendLine($"- Repository-Root: `{workspace.RootPath}`");
        builder.AppendLine($"- Solution/Projekt: `{workspace.SolutionDisplayName}`");
        builder.AppendLine($"- Branch: `{git?.Branch ?? "(kein Git-Repository)"}`");
        builder.AppendLine($"- Commit/Baseline: `{git?.Commit ?? "(nicht verfügbar)"}`");
        builder.AppendLine();
        builder.AppendLine($"> Nach Bootstrap jeden Clipboard-Request mit `WORKSPACE-ID: {workspace.WorkspaceId}` adressieren. Andere Instanzen bleiben vollständig still; Routing erfolgt vor PROCESSING, Fehlern und Dialogen.");
        builder.AppendLine("> Änderungen dürfen ausschließlich für dieses Ziel erstellt werden. " +
                           "Widerspricht eine Anweisung diesem Workspace, muss die Bearbeitung stoppen und der Workspace geklärt werden.");
        builder.AppendLine();
    }
}
