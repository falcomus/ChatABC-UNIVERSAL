using System.Text;
using ChatABC.Models;

namespace ChatABC.Services;

public static class WorkPackageContextFormatter
{
    public static string Format(WorkPackageV1 package, string? developmentSessionId)
    {
        var builder = new StringBuilder();
        builder.AppendLine("# Hierax.Projects · Development Work Package");
        builder.AppendLine();
        builder.AppendLine($"- CorrelationId: `{package.CorrelationId}`");
        builder.AppendLine($"- Projekt / Backlog: `{package.ProjectId}` / `{package.BacklogItemId}`");
        builder.AppendLine($"- WorkspaceKey: `{package.WorkspaceKey}`");
        builder.AppendLine($"- DevelopmentSessionId: `{developmentSessionId ?? "(noch nicht verfügbar)"}`");
        builder.AppendLine();
        builder.AppendLine($"## {package.Title}");
        builder.AppendLine();
        builder.AppendLine(package.Requirement);
        AppendList(builder, "Entscheidungen", package.Decisions);
        if (!string.IsNullOrWhiteSpace(package.DefinitionOfDone))
        {
            builder.AppendLine();
            builder.AppendLine("## Definition of Done");
            builder.AppendLine();
            builder.AppendLine(package.DefinitionOfDone);
        }
        AppendList(builder, "Offene Fragen", package.OpenQuestions);
        builder.AppendLine();
        builder.AppendLine("> Dieser fachliche Auftrag stammt unverändert aus Hierax.Projects. Der folgende technische Kontext ist davon getrennt.");
        return builder.ToString().TrimEnd();
    }

    private static void AppendList(StringBuilder builder, string heading, IReadOnlyList<string>? values)
    {
        if (values is not { Count: > 0 }) return;
        builder.AppendLine();
        builder.AppendLine($"## {heading}");
        builder.AppendLine();
        foreach (var value in values) builder.AppendLine($"- {value}");
    }
}
