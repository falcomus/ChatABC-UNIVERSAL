using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using ChatABC.Models;

namespace ChatABC.Services;

public sealed class AssistantGuidanceService
{
    public const string ProfileId = "general-development-quality";
    public const string ProfileVersion = "v1";
    public const string ProjectRulesRelativePath = ".chatabc/assistant-rules.md";
    public const int MaximumProjectRulesBytes = 128 * 1024;

    private const string ProjectRulesSeparator = "\n\n--- CHAT-ABC-PROJECT-RULES ---\n\n";
    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    public async Task<AssistantGuidance> LoadAsync(
        string? workspaceRoot,
        CancellationToken cancellationToken = default)
    {
        var builtInMarkdown = Normalize(ReadBuiltInProfile());
        string? projectMarkdown = null;
        string? projectRulesPath = null;

        if (!string.IsNullOrWhiteSpace(workspaceRoot))
        {
            var root = Path.GetFullPath(workspaceRoot);
            projectRulesPath = Path.GetFullPath(Path.Combine(root, ProjectRulesRelativePath));

            EnsurePathWithinRoot(root, projectRulesPath);
            EnsureNoReparsePoints(root, projectRulesPath);

            if (File.Exists(projectRulesPath))
            {
                var fileInfo = new FileInfo(projectRulesPath);
                if (fileInfo.Length > MaximumProjectRulesBytes)
                {
                    throw new InvalidDataException(
                        $"Projektregeln sind zu groß. Erlaubt sind höchstens {MaximumProjectRulesBytes:N0} Bytes.");
                }

                var bytes = await File.ReadAllBytesAsync(projectRulesPath, cancellationToken);
                projectMarkdown = Normalize(StrictUtf8.GetString(bytes));
                if (string.IsNullOrWhiteSpace(projectMarkdown))
                {
                    projectMarkdown = null;
                }
            }
        }

        var combinedMarkdown = projectMarkdown is null
            ? builtInMarkdown
            : builtInMarkdown + ProjectRulesSeparator + projectMarkdown;

        var hashInput = $"{ProfileId}\n{ProfileVersion}\n{combinedMarkdown}";
        var profileHash = Convert.ToHexString(
            SHA256.HashData(StrictUtf8.GetBytes(hashInput))).ToLowerInvariant();

        return new AssistantGuidance(
            ProfileId,
            ProfileVersion,
            profileHash,
            builtInMarkdown,
            projectMarkdown,
            combinedMarkdown,
            projectRulesPath);
    }

    internal static string Normalize(string text) =>
        text.Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n')
            .TrimEnd();

    private static string ReadBuiltInProfile()
    {
        var assembly = typeof(AssistantGuidanceService).Assembly;
        var resourceName = assembly.GetManifestResourceNames().SingleOrDefault(name =>
            name.EndsWith("Guidance.general-development-quality.v1.md", StringComparison.Ordinal));

        if (resourceName is null)
        {
            throw new InvalidOperationException(
                "Das eingebaute Guidance-Profil general-development-quality/v1 wurde nicht gefunden.");
        }

        using var stream = assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"Guidance-Ressource '{resourceName}' konnte nicht geöffnet werden.");
        using var reader = new StreamReader(stream, StrictUtf8, detectEncodingFromByteOrderMarks: true);
        return reader.ReadToEnd();
    }

    private static void EnsurePathWithinRoot(string root, string path)
    {
        var normalizedRoot = Path.TrimEndingDirectorySeparator(root) + Path.DirectorySeparatorChar;
        if (!path.StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException("Projektregeln liegen außerhalb des aktiven Workspace.");
        }
    }

    private static void EnsureNoReparsePoints(string root, string targetPath)
    {
        var rootFullPath = Path.GetFullPath(root);
        var targetFullPath = Path.GetFullPath(targetPath);
        var relativePath = Path.GetRelativePath(rootFullPath, targetFullPath);

        var current = rootFullPath;
        EnsureNotReparsePoint(current);

        foreach (var segment in relativePath.Split(
                     new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar },
                     StringSplitOptions.RemoveEmptyEntries))
        {
            current = Path.Combine(current, segment);
            if (Directory.Exists(current) || File.Exists(current))
            {
                EnsureNotReparsePoint(current);
            }
        }
    }

    private static void EnsureNotReparsePoint(string path)
    {
        var attributes = File.GetAttributes(path);
        if ((attributes & FileAttributes.ReparsePoint) != 0)
        {
            throw new InvalidDataException(
                $"Projektregeln werden nicht über Symlink, Junction oder anderen Reparse Point gelesen: '{path}'.");
        }
    }
}