using System.Text;
using System.Text.RegularExpressions;
using ChatABC.Models;

namespace ChatABC.Services;

public sealed record CodeSymbolEntry(
    string Name,
    string Kind,
    string RelativePath,
    int Line,
    string Declaration);

public sealed record CodeReferenceEntry(
    string RelativePath,
    int Line,
    string Text);

public static class CodeNavigationService
{
    private const int MaximumSymbolResults = 500;
    private const int MaximumReferenceResults = 300;

    private static readonly Regex TypeDeclarationRegex = new(
        @"^\s*(?:(?:public|internal|private|protected|static|sealed|abstract|partial|readonly|ref|file)\s+)*(?<kind>record\s+(?:class|struct)|class|interface|struct|record|enum)\s+(?<name>[A-Za-z_][A-Za-z0-9_]*)",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex MethodDeclarationRegex = new(
        @"^\s*(?:(?:public|internal|private|protected|static|virtual|override|abstract|sealed|async|extern|unsafe|new|partial)\s+)+(?<return>[A-Za-z_][A-Za-z0-9_<>,.?\[\]:]*)\s+(?<name>[A-Za-z_][A-Za-z0-9_]*)\s*\(",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex ConstructorDeclarationRegex = new(
        @"^\s*(?:(?:public|internal|private|protected|static|extern|unsafe)\s+)+(?<name>[A-Za-z_][A-Za-z0-9_]*)\s*\(",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex PropertyDeclarationRegex = new(
        @"^\s*(?:(?:public|internal|private|protected|static|virtual|override|abstract|sealed|new|required|readonly)\s+)+(?<type>[A-Za-z_][A-Za-z0-9_<>,.?\[\]:]*)\s+(?<name>[A-Za-z_][A-Za-z0-9_]*)\s*\{",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex TypeScriptDeclarationRegex = new(
        @"^\s*(?:(?:export|default|declare|abstract|async)\s+)*(?<kind>function|interface|type|class|enum)\s+(?<name>[A-Za-z_$][A-Za-z0-9_$]*)(?![A-Za-z0-9_$])",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex TypeScriptConstantRegex = new(
        @"^\s*(?<export>export\s+)?(?:(?:declare)\s+)?const\s+(?<name>[A-Za-z_$][A-Za-z0-9_$]*)\s*(?::[^=]+)?=\s*(?<value>.*)$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public static IReadOnlyList<CodeSymbolEntry> BuildSymbolIndex(WorkspaceIndex index)
    {
        ArgumentNullException.ThrowIfNull(index);

        var result = new List<CodeSymbolEntry>();
        foreach (var file in index.Files.Where(file => IsCSharpFile(file) || IsTypeScriptFile(file)))
        {
            string[] lines;
            try
            {
                lines = File.ReadAllLines(file.AbsolutePath);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                continue;
            }

            if (IsTypeScriptFile(file))
            {
                AppendTypeScriptSymbols(result, file, lines);
                continue;
            }

            for (var lineIndex = 0; lineIndex < lines.Length; lineIndex++)
            {
                var line = lines[lineIndex];

                var typeMatch = TypeDeclarationRegex.Match(line);
                if (typeMatch.Success)
                {
                    result.Add(new CodeSymbolEntry(
                        typeMatch.Groups["name"].Value,
                        NormalizeTypeKind(typeMatch.Groups["kind"].Value),
                        file.RelativePath,
                        lineIndex + 1,
                        line.Trim()));
                    continue;
                }

                var methodMatch = MethodDeclarationRegex.Match(line);
                if (methodMatch.Success)
                {
                    result.Add(new CodeSymbolEntry(
                        methodMatch.Groups["name"].Value,
                        "method",
                        file.RelativePath,
                        lineIndex + 1,
                        line.Trim()));
                    continue;
                }

                var constructorMatch = ConstructorDeclarationRegex.Match(line);
                if (constructorMatch.Success)
                {
                    result.Add(new CodeSymbolEntry(
                        constructorMatch.Groups["name"].Value,
                        "constructor",
                        file.RelativePath,
                        lineIndex + 1,
                        line.Trim()));
                    continue;
                }

                var propertyMatch = PropertyDeclarationRegex.Match(line);
                if (propertyMatch.Success)
                {
                    result.Add(new CodeSymbolEntry(
                        propertyMatch.Groups["name"].Value,
                        "property",
                        file.RelativePath,
                        lineIndex + 1,
                        line.Trim()));
                }
            }
        }

        return result
            .OrderBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(entry => entry.RelativePath, StringComparer.OrdinalIgnoreCase)
            .ThenBy(entry => entry.Line)
            .ToList();
    }

    public static IReadOnlyList<CodeSymbolEntry> FindSymbols(
        WorkspaceIndex index,
        string query)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(query);

        var all = BuildSymbolIndex(index);
        var exact = all
            .Where(entry => string.Equals(entry.Name, query, StringComparison.OrdinalIgnoreCase))
            .Take(MaximumSymbolResults)
            .ToList();

        return exact.Count > 0
            ? exact
            : all.Where(entry => entry.Name.Contains(query, StringComparison.OrdinalIgnoreCase))
                .Take(MaximumSymbolResults)
                .ToList();
    }

    public static IReadOnlyList<CodeReferenceEntry> FindReferences(
        WorkspaceIndex index,
        string symbolName)
    {
        ArgumentNullException.ThrowIfNull(index);
        ArgumentException.ThrowIfNullOrWhiteSpace(symbolName);

        var identifier = new Regex(
            $@"(?<![A-Za-z0-9_$]){Regex.Escape(symbolName)}(?![A-Za-z0-9_$])",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        var result = new List<CodeReferenceEntry>();
        foreach (var file in index.Files.Where(IsReferenceSearchFile))
        {
            string[] lines;
            try
            {
                lines = File.ReadAllLines(file.AbsolutePath);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                continue;
            }

            for (var lineIndex = 0; lineIndex < lines.Length; lineIndex++)
            {
                if (!identifier.IsMatch(lines[lineIndex]))
                {
                    continue;
                }

                result.Add(new CodeReferenceEntry(
                    file.RelativePath,
                    lineIndex + 1,
                    lines[lineIndex].Trim()));

                if (result.Count >= MaximumReferenceResults)
                {
                    return result;
                }
            }
        }

        return result;
    }

    public static string FormatSymbolIndex(
        WorkspaceProfile workspace,
        WorkspaceIndex index,
        GitContextSummary? git,
        string? query = null)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        ArgumentNullException.ThrowIfNull(index);

        var symbols = BuildSymbolIndex(index);
        if (!string.IsNullOrWhiteSpace(query))
        {
            symbols = symbols
                .Where(entry =>
                    entry.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                    entry.RelativePath.Contains(query, StringComparison.OrdinalIgnoreCase))
                .Take(MaximumSymbolResults)
                .ToList();
        }

        var builder = CreateHeader(
            "SYMBOL-INDEX",
            workspace,
            git,
            "SOURCE-DECLARATION-INDEX");
        builder.AppendLine($"C-SHARP-FILES: {index.Files.Count(IsCSharpFile)}");
        builder.AppendLine($"TYPESCRIPT-FILES: {index.Files.Count(IsTypeScriptFile)}");
        builder.AppendLine("NOTE: TypeScript-Deklarationen sind heuristisch; keine Compiler-Semantik.");
        builder.AppendLine($"SYMBOLS: {symbols.Count}");
        if (!string.IsNullOrWhiteSpace(query))
        {
            builder.AppendLine($"QUERY: {query}");
        }
        builder.AppendLine();
        AppendSymbols(builder, symbols);
        return builder.ToString().TrimEnd();
    }

    public static string FormatFindSymbol(
        WorkspaceProfile workspace,
        WorkspaceIndex index,
        GitContextSummary? git,
        string query)
    {
        var symbols = FindSymbols(index, query);
        var builder = CreateHeader(
            "FIND-SYMBOL",
            workspace,
            git,
            "SOURCE-DECLARATION-INDEX");
        builder.AppendLine($"QUERY: {query}");
        builder.AppendLine($"MATCHES: {symbols.Count}");
        builder.AppendLine();
        AppendSymbols(builder, symbols);
        return builder.ToString().TrimEnd();
    }

    public static string FormatReferences(
        WorkspaceProfile workspace,
        WorkspaceIndex index,
        GitContextSummary? git,
        string query)
    {
        var references = FindReferences(index, query);
        var builder = CreateHeader(
            "FIND-REFERENCES",
            workspace,
            git,
            "TEXTUAL-IDENTIFIER-OCCURRENCES");
        builder.AppendLine($"QUERY: {query}");
        builder.AppendLine($"MATCHES: {references.Count}");
        builder.AppendLine("NOTE: Treffer sind textuelle Identifier-Vorkommen in .cs/.xaml/.ts/.tsx; keine compiler-semantische Referenzauflösung.");
        builder.AppendLine();

        if (references.Count == 0)
        {
            builder.AppendLine("Keine Vorkommen gefunden.");
            return builder.ToString().TrimEnd();
        }

        foreach (var reference in references)
        {
            builder.AppendLine($"- `{reference.RelativePath}:{reference.Line}` — `{EscapeInline(reference.Text)}`");
        }

        return builder.ToString().TrimEnd();
    }

    private static StringBuilder CreateHeader(
        string requestName,
        WorkspaceProfile workspace,
        GitContextSummary? git,
        string semantics)
    {
        var builder = new StringBuilder();
        builder.AppendLine($"CHAT-ABC-RESULT: {requestName}");
        builder.AppendLine("STATUS: OK");
        builder.AppendLine($"SEMANTICS: {semantics}");
        builder.AppendLine($"WORKSPACE-ID: {workspace.WorkspaceId}");
        builder.AppendLine($"WORKSPACE: {workspace.DisplayName}");
        builder.AppendLine($"BRANCH: {git?.Branch ?? "(nicht verfügbar)"}");
        builder.AppendLine($"COMMIT: {git?.Commit ?? "(nicht verfügbar)"}");
        return builder;
    }

    private static void AppendSymbols(
        StringBuilder builder,
        IReadOnlyList<CodeSymbolEntry> symbols)
    {
        if (symbols.Count == 0)
        {
            builder.AppendLine("Keine Symbole gefunden.");
            return;
        }

        foreach (var symbol in symbols.Take(MaximumSymbolResults))
        {
            builder.AppendLine(
                $"- {symbol.Kind} `{symbol.Name}` — `{symbol.RelativePath}:{symbol.Line}` — `{EscapeInline(symbol.Declaration)}`");
        }
    }

    private static bool IsCSharpFile(WorkspaceFile file) =>
        file.RelativePath.EndsWith(".cs", StringComparison.OrdinalIgnoreCase);

    private static void AppendTypeScriptSymbols(List<CodeSymbolEntry> result, WorkspaceFile file, string[] lines)
    {
        var masked = MaskTypeScriptLiterals(lines);
        for (var i = 0; i < lines.Length; i++)
        {
            var declaration = TypeScriptDeclarationRegex.Match(masked[i]);
            if (declaration.Success)
            {
                var name = declaration.Groups["name"].Value;
                var kind = declaration.Groups["kind"].Value;
                if (kind == "function") kind = TypeScriptFunctionKind(name, file);
                result.Add(new CodeSymbolEntry(name, kind, file.RelativePath, i + 1, lines[i].Trim()));
                continue;
            }

            var constant = TypeScriptConstantRegex.Match(masked[i]);
            if (!constant.Success) continue;
            var value = constant.Groups["value"].Value;
            var arrow = value.Contains("=>", StringComparison.Ordinal);
            if (!arrow && !constant.Groups["export"].Success) continue;
            var constantName = constant.Groups["name"].Value;
            var constantKind = arrow ? TypeScriptFunctionKind(constantName, file) : "constant";
            result.Add(new CodeSymbolEntry(constantName, constantKind, file.RelativePath, i + 1, lines[i].Trim()));
        }
    }

    private static string TypeScriptFunctionKind(string name, WorkspaceFile file) =>
        name.StartsWith("use", StringComparison.Ordinal) && name.Length > 3 && char.IsUpper(name[3])
            ? "hook"
            : file.RelativePath.EndsWith(".tsx", StringComparison.OrdinalIgnoreCase) && char.IsUpper(name[0])
                ? "component"
                : "function";

    // Preserve columns and lines while hiding comments and quoted/template text.
    // This is a declaration heuristic, not a TypeScript or JSX parser.
    private static string[] MaskTypeScriptLiterals(string[] lines)
    {
        var result = new string[lines.Length];
        var blockComment = false;
        char quote = '\0';
        var escaped = false;
        for (var line = 0; line < lines.Length; line++)
        {
            var chars = lines[line].ToCharArray();
            for (var i = 0; i < chars.Length; i++)
            {
                var current = chars[i];
                var next = i + 1 < chars.Length ? chars[i + 1] : '\0';
                if (blockComment)
                {
                    chars[i] = ' ';
                    if (current == '*' && next == '/') { chars[++i] = ' '; blockComment = false; }
                }
                else if (quote != '\0')
                {
                    chars[i] = ' ';
                    if (escaped) escaped = false;
                    else if (current == '\\') escaped = true;
                    else if (current == quote) quote = '\0';
                }
                else if (current == '/' && next == '/')
                {
                    Array.Fill(chars, ' ', i, chars.Length - i);
                    break;
                }
                else if (current == '/' && next == '*')
                {
                    chars[i] = ' '; chars[++i] = ' '; blockComment = true;
                }
                else if (current is '\'' or '"' or '`')
                {
                    quote = current; chars[i] = ' ';
                }
            }
            if (quote != '`' && !escaped) quote = '\0';
            escaped = false;
            result[line] = new string(chars);
        }
        return result;
    }

    private static bool IsTypeScriptFile(WorkspaceFile file) =>
        file.RelativePath.EndsWith(".ts", StringComparison.OrdinalIgnoreCase) ||
        file.RelativePath.EndsWith(".tsx", StringComparison.OrdinalIgnoreCase);

    private static bool IsReferenceSearchFile(WorkspaceFile file) =>
        file.RelativePath.EndsWith(".cs", StringComparison.OrdinalIgnoreCase) ||
        file.RelativePath.EndsWith(".xaml", StringComparison.OrdinalIgnoreCase) ||
        IsTypeScriptFile(file);

    private static string NormalizeTypeKind(string kind) =>
        kind.Replace(" ", "-", StringComparison.Ordinal).ToLowerInvariant();

    private static string EscapeInline(string value) =>
        value.Replace("`", "'", StringComparison.Ordinal);
}
