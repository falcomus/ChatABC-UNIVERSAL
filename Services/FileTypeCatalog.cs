namespace ChatABC.Services;

public static class FileTypeCatalog
{
    private static readonly HashSet<string> TextExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".cs", ".csproj", ".sln", ".slnx", ".xaml", ".xml", ".json", ".jsonc",
        ".md", ".txt", ".props", ".targets", ".config", ".editorconfig", ".gitignore",
        ".gitattributes", ".ps1", ".psm1", ".psd1", ".cmd", ".bat", ".sh", ".sql",
        ".razor", ".cshtml", ".html", ".htm", ".css", ".scss", ".js", ".mjs", ".cjs",
        ".ts", ".tsx", ".jsx", ".yaml", ".yml", ".toml", ".ini", ".resx", ".svg",
        ".proto", ".http", ".rest", ".ruleset", ".runsettings", ".nuspec", ".lock",
        ".c", ".cc", ".cpp", ".cxx", ".h", ".hh", ".hpp", ".hxx", ".inl", ".ipp",
        ".vcproj", ".vcxproj", ".rc", ".rc2", ".def", ".idl"
    };

    public static bool IsSupportedTextFile(string path)
    {
        var fileName = Path.GetFileName(path);

        if (string.Equals(fileName, "Dockerfile", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(fileName, "Makefile", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(fileName, "LICENSE", StringComparison.OrdinalIgnoreCase) ||
            fileName.EndsWith(".vcxproj.filters", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return TextExtensions.Contains(Path.GetExtension(path));
    }

    public static string GetMarkdownLanguage(string path)
    {
        if (Path.GetFileName(path).EndsWith(
            ".vcxproj.filters",
            StringComparison.OrdinalIgnoreCase))
        {
            return "xml";
        }

        return Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".cs" => "csharp",
            ".c" or ".cc" or ".cpp" or ".cxx" or ".h" or ".hh" or ".hpp" or ".hxx" or ".inl" or ".ipp" => "cpp",
            ".csproj" or ".vcproj" or ".vcxproj" or ".props" or ".targets" or ".xaml" or ".xml" or ".resx" => "xml",
            ".json" or ".jsonc" => "json",
            ".ps1" or ".psm1" or ".psd1" => "powershell",
            ".sql" => "sql",
            ".razor" or ".cshtml" => "razor",
            ".html" or ".htm" => "html",
            ".css" or ".scss" => "css",
            ".js" or ".mjs" or ".cjs" => "javascript",
            ".ts" or ".tsx" => "typescript",
            ".yaml" or ".yml" => "yaml",
            ".md" => "markdown",
            ".sh" => "bash",
            ".cmd" or ".bat" => "batch",
            _ => "text"
        };
    }
}
