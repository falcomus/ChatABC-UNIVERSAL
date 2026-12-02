using System.Text;

namespace ChatABC.Services;

public static class GitChangeContextFormatter
{
    public static string Format(
        string branch,
        string commit,
        string status,
        string diffStat,
        string diff,
        string stagedDiff,
        IReadOnlyCollection<string> affectedFiles)
    {
        var builder = new StringBuilder();
        builder.AppendLine("# Chat ABC · Git-Änderungen");
        builder.AppendLine();
        builder.AppendLine($"- Branch: `{branch}`");
        builder.AppendLine($"- Commit: `{commit}`");
        builder.AppendLine($"- Betroffene Dateien: {affectedFiles.Count}");
        builder.AppendLine();
        AppendSection(builder, "git status --short --branch", "text", status);
        AppendSection(builder, "git diff --stat", "text", diffStat);

        builder.AppendLine("## Betroffene Dateien");
        builder.AppendLine();
        if (affectedFiles.Count == 0)
        {
            builder.AppendLine("Keine geänderten Dateien.");
        }
        else
        {
            foreach (var file in affectedFiles.Order(StringComparer.OrdinalIgnoreCase))
            {
                builder.AppendLine($"- `{file}`");
            }
        }

        builder.AppendLine();
        AppendSection(builder, "git diff", "diff", diff);
        AppendSection(builder, "git diff --cached", "diff", stagedDiff);
        return builder.ToString();
    }

    private static void AppendSection(StringBuilder builder, string heading, string language, string content)
    {
        builder.AppendLine($"## {heading}");
        builder.AppendLine();
        AppendFencedBlock(builder, language, string.IsNullOrWhiteSpace(content) ? "Keine Änderungen." : content.Trim());
        builder.AppendLine();
    }

    private static void AppendFencedBlock(StringBuilder builder, string language, string content)
    {
        var longestRun = 0;
        var currentRun = 0;
        foreach (var character in content)
        {
            currentRun = character == '`' ? currentRun + 1 : 0;
            longestRun = Math.Max(longestRun, currentRun);
        }

        var fence = new string('`', Math.Max(3, longestRun + 1));
        builder.Append(fence).AppendLine(language);
        builder.AppendLine(content);
        builder.AppendLine(fence);
    }
}
