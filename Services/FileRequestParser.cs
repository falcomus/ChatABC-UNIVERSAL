using System.Text.RegularExpressions;

namespace ChatABC.Services;

public sealed class FileRequestParser : IFileRequestParser
{
    private static readonly Regex BacktickRegex = new(
        "`(?<value>[^`\\r\\n]+)`",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex AbsoluteWindowsPathRegex = new(
        @"(?<path>(?:[A-Za-z]:\\|\\\\)[^\r\n""<>|?*]+?\.[A-Za-z0-9]{1,16})",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex RelativePathRegex = new(
        @"(?<path>(?:[\p{L}\p{N}_#@().\- ]+[\\/])+[\p{L}\p{N}_#@().\- ]+\.[A-Za-z0-9]{1,16})",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex BareFileNameRegex = new(
        @"(?<![\p{L}\p{N}_#@()./\\\-])(?<path>[\p{L}\p{N}_#@().\-]+\.[A-Za-z0-9]{1,16})(?![\p{L}\p{N}_#@()./\\\-])",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex UrlRegex = new(
        @"https?://[^\s`<>\""']+",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private static readonly HashSet<string> IgnoredExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".com", ".org", ".net", ".de", ".io"
    };

    public IReadOnlyList<string> Parse(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return Array.Empty<string>();
        }

        var candidates = new List<string>();
        var textWithoutUrls = UrlRegex.Replace(text, string.Empty);

        AddMatches(BacktickRegex, textWithoutUrls, candidates);
        AddMatches(AbsoluteWindowsPathRegex, textWithoutUrls, candidates);
        AddMatches(RelativePathRegex, textWithoutUrls, candidates);

        var lines = textWithoutUrls.Split(
            new[] { "\r\n", "\n" },
            StringSplitOptions.RemoveEmptyEntries);
        var linesForBareFileNameScan = new List<string>();

        foreach (var line in lines)
        {
            var cleanedLine = CleanCandidate(line);
            if (LooksLikeFileReference(cleanedLine))
            {
                candidates.Add(cleanedLine);
            }
            else
            {
                linesForBareFileNameScan.Add(line);
            }
        }

        AddMatches(
            BareFileNameRegex,
            string.Join(Environment.NewLine, linesForBareFileNameScan),
            candidates);

        var normalized = candidates
            .Select(CleanCandidate)
            .Where(LooksLikeFileReference)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var fileNamesAlreadyCoveredByPaths = normalized
            .Where(candidate => candidate.Contains('/') || candidate.Contains('\\'))
            .Select(Path.GetFileName)
            .OfType<string>()
            .Where(fileName => !string.IsNullOrWhiteSpace(fileName))
            .ToList();

        return normalized
            .Where(candidate =>
                candidate.Contains('/') ||
                candidate.Contains('\\') ||
                !fileNamesAlreadyCoveredByPaths.Any(fileName =>
                    fileName.Equals(candidate, StringComparison.OrdinalIgnoreCase) ||
                    fileName.EndsWith(" " + candidate, StringComparison.OrdinalIgnoreCase)))
            .ToList();
    }

    private static void AddMatches(Regex regex, string text, ICollection<string> candidates)
    {
        foreach (Match match in regex.Matches(text))
        {
            var value = match.Groups["path"].Success
                ? match.Groups["path"].Value
                : match.Groups["value"].Value;

            if (!string.IsNullOrWhiteSpace(value))
            {
                candidates.Add(value);
            }
        }
    }

    private static string CleanCandidate(string value)
    {
        var candidate = value.Trim();

        candidate = Regex.Replace(candidate, @"^\s*(?:[-*+•]|\d+[.)])\s*", string.Empty);
        candidate = candidate.Trim('`', '"', '\'', ' ', '\t');
        candidate = candidate.TrimEnd(',', ';', ':', '!', '?');

        while (candidate.StartsWith("./", StringComparison.Ordinal) ||
               candidate.StartsWith(@".\", StringComparison.Ordinal))
        {
            candidate = candidate[2..];
        }

        return candidate.Trim();
    }

    private static bool LooksLikeFileReference(string candidate)
    {
        if (string.IsNullOrWhiteSpace(candidate) || candidate.Length > 520)
        {
            return false;
        }

        if (Uri.TryCreate(candidate, UriKind.Absolute, out var uri) &&
            (uri.Scheme.Equals(Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase) ||
             uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        var extension = Path.GetExtension(candidate);
        if (string.IsNullOrWhiteSpace(extension) || IgnoredExtensions.Contains(extension))
        {
            return false;
        }

        if (extension.Length is < 2 or > 17)
        {
            return false;
        }

        return extension.Skip(1).All(char.IsLetterOrDigit);
    }
}
