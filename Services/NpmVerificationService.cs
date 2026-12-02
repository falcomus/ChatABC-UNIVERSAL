using System.Text.Json;
using System.Text.RegularExpressions;

namespace ChatABC.Services;

// Verification is based on declared project scripts, not a universal React contract.
// npm scripts are project code, not a sandbox.
internal static class NpmVerificationService
{
    internal sealed record Result(bool Success, bool Applicable, string Details);
    internal sealed record Project(string PackagePath, string Directory, IReadOnlyDictionary<string, string> Scripts, bool React, bool TypeScript, bool Vite, bool Eslint, bool Vitest);

    internal static async Task<Result> VerifyAsync(string root, IProgress<string>? progress, CancellationToken token,
        Func<string, string, string, CancellationToken, Task<ChangePackageService.CommandResult>>? run = null)
    {
        var lines = new List<string> { "Hinweis: npm-Skripte sind Projektcode; Nebeneffekte außerhalb der Package-Zieldateien werden nicht automatisch zurückgerollt." };
        IReadOnlyList<Project> projects;
        try { projects = await DiscoverAsync(root, token); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
        { return new(false, true, "npm-Projekterkennung fehlgeschlagen: " + ex.Message); }
        if (projects.Count == 0) return new(true, false, "npm: NOT APPLICABLE – kein npm-Projekt mit erkennbarer Verifikationsaufgabe.");
        foreach (var project in projects)
        {
            var relative = Path.GetRelativePath(root, project.PackagePath).Replace('\\', '/');
            lines.Add("NPM-PROJEKT: " + relative);
            var scripts = SelectScripts(project);
            if (scripts is null)
            {
                lines.Add("INCOMPLETE: Für die deklarierten Technologien fehlen geeignete Verifikationsskripte.");
                return new(false, true, string.Join(Environment.NewLine, lines));
            }
            foreach (var script in scripts)
            {
                token.ThrowIfCancellationRequested();
                progress?.Report($"npm · {relative} · {script} läuft …");
                var result = await (run ?? RunNpmAsync)(root, project.Directory, script, token);
                lines.Add($"NPM-SCRIPT: {script}; COMMAND: npm run {script}; EXITCODE: {result.ExitCode?.ToString() ?? "nicht verfügbar"}; TIMEOUT: {result.TimedOut}; {(result.IsSuccess && result.ExitCode == 0 ? "PASS" : "FAIL")}");
                lines.Add(result.Message);
                if (!result.IsSuccess || result.ExitCode != 0)
                {
                    lines.Add("Unvollständige Verifikation; nachfolgende Schritte wurden nicht als bestanden bewertet.");
                    return new(false, true, string.Join(Environment.NewLine, lines));
                }
            }
            if (scripts.Contains("check"))
            {
                var covered = GetAggregateCoverage(project.Scripts);
                if (covered.Count > 0)
                    lines.Add("NPM-COVERED: " + string.Join(", ", covered) + " (über npm run check; nicht separat gestartet).");
            }
            if (HasKnownReactContract(project.Scripts))
                lines.Add("TypeScript: PASS; ESLint: PASS; Vitest: PASS; Vite-Build: PASS (deklarierte Skriptfolge erfolgreich).");
            else
                lines.Add("Deklarierte npm-Verifikationsskripte: PASS; nicht deklarierte Prüfschritte werden nicht als bestanden gemeldet.");
        }
        return new(true, true, string.Join(Environment.NewLine, lines));
    }

    private static string Normalize(string value) => Regex.Replace(value.Trim(), @"\s+", " ");

    private static bool HasKnownReactContract(IReadOnlyDictionary<string, string> scripts) =>
        scripts.TryGetValue("typecheck", out var typecheck) && Normalize(typecheck) == "tsc --noEmit" &&
        scripts.TryGetValue("lint", out var lint) && (Normalize(lint) is "eslint src" or "eslint .") &&
        scripts.TryGetValue("test", out var test) && Normalize(test) == "vitest run" &&
        scripts.TryGetValue("build", out var build) && (Normalize(build) is "vite build" or "tsc --noEmit && vite build");

    private static bool IsVerificationScript(string name) =>
        Regex.IsMatch(name, @"\A[a-zA-Z0-9][a-zA-Z0-9:_-]{0,79}\z", RegexOptions.CultureInvariant) &&
        (name is "check" or "validate" or "verify" or "typecheck" or "lint" or "test" or "build" ||
         name.StartsWith("check:", StringComparison.Ordinal) || name.EndsWith(":check", StringComparison.Ordinal) ||
         name.StartsWith("validate:", StringComparison.Ordinal) || name.EndsWith(":validate", StringComparison.Ordinal) ||
         name.StartsWith("verify:", StringComparison.Ordinal) || name.EndsWith(":verify", StringComparison.Ordinal));

    internal static IReadOnlyList<string>? SelectScripts(Project project)
    {
        var scripts = project.Scripts;
        // Do not weaken the existing complete React/TypeScript/Vite contract.
        if (project.React && project.TypeScript && project.Vite && !HasKnownReactContract(scripts)) return null;
        if ((project.React || project.Vite) && !scripts.ContainsKey("build") ||
            project.Eslint && !scripts.ContainsKey("lint") ||
            project.Vitest && (!scripts.TryGetValue("test", out var test) ||
                !Regex.IsMatch(Normalize(test), @"\bvitest\s+run\b|\bvitest\b[^&|;]*\s--run\b")))
            return null;
        var ordered = new[] { "typecheck", "lint", "test", "build", "check", "validate", "verify" };
        var selected = ordered.Where(name => scripts.ContainsKey(name))
            .Concat(scripts.Keys.Where(name => IsVerificationScript(name) && !ordered.Contains(name))
                .OrderBy(name => name, StringComparer.Ordinal)).ToArray();
        if (selected.Length == 0) return null;
        var covered = GetAggregateCoverage(scripts);
        return covered.Count == 0 ? selected :
            new[] { "check" }.Concat(selected.Where(name => name != "check" && !covered.Contains(name))).ToArray();
    }

    // Only a plain && chain of exact npm invocations proves that the called
    // scripts must succeed before the aggregate can succeed. No shell guessing.
    private static IReadOnlyList<string> GetAggregateCoverage(IReadOnlyDictionary<string, string> scripts)
    {
        if (!scripts.TryGetValue("check", out var aggregate)) return Array.Empty<string>();
        var covered = new List<string>();
        foreach (var command in aggregate.Split("&&", StringSplitOptions.None))
        {
            var match = Regex.Match(command.Trim(), @"\Anpm[ \t]+(?:run[ \t]+(?<name>[a-zA-Z0-9][a-zA-Z0-9:_-]{0,79})|(?<name>test))\z", RegexOptions.CultureInvariant);
            if (!match.Success) return Array.Empty<string>();
            var name = match.Groups["name"].Value;
            if (name == "check" || !scripts.ContainsKey(name) || covered.Contains(name))
                return Array.Empty<string>();
            covered.Add(name);
        }
        return covered.Where(IsVerificationScript).ToArray();
    }

    internal static async Task<IReadOnlyList<Project>> DiscoverAsync(string root, CancellationToken token)
    {
        var canonicalRoot = Path.GetFullPath(root);
        for (var ancestor = new DirectoryInfo(canonicalRoot); ancestor is not null; ancestor = ancestor.Parent)
            if ((ancestor.Attributes & FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException("Reparse Point im Workspace-Pfad: " + ancestor.FullName);
        var projects = new List<Project>();
        var pending = new Stack<string>();
        pending.Push(canonicalRoot);
        while (pending.Count > 0)
        {
            token.ThrowIfCancellationRequested();
            var dir = pending.Pop();
            if ((File.GetAttributes(dir) & FileAttributes.ReparsePoint) != 0) throw new InvalidDataException("Reparse Point im Projektpfad: " + dir);
            foreach (var entry in Directory.EnumerateFileSystemEntries(dir))
            {
                token.ThrowIfCancellationRequested();
                var attr = File.GetAttributes(entry);
                if ((attr & FileAttributes.ReparsePoint) != 0) continue;
                if ((attr & FileAttributes.Directory) != 0)
                {
                    var name = Path.GetFileName(entry);
                    // "packages" is a common npm monorepo source directory, even though
                    // the general index excludes it for NuGet package artifacts.
                    if ((FileIndexService.IsExcludedDirectoryName(name) && !name.Equals("packages", StringComparison.OrdinalIgnoreCase)) || name.Equals("dist", StringComparison.OrdinalIgnoreCase)) continue;
                    pending.Push(entry);
                }
                else if (Path.GetFileName(entry).Equals("package.json", StringComparison.OrdinalIgnoreCase))
                {
                    using var stream = File.OpenRead(entry);
                    using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: token);
                    var element = doc.RootElement;
                    if (element.ValueKind != JsonValueKind.Object) throw new InvalidDataException("Ungültige package.json: " + entry);
                    bool Has(string name) => SolutionOverviewFormatter.HasDependency(element, "dependencies", name) ||
                        SolutionOverviewFormatter.HasDependency(element, "devDependencies", name);
                    var scripts = new Dictionary<string, string>(StringComparer.Ordinal);
                    if (element.TryGetProperty("scripts", out var values) && values.ValueKind == JsonValueKind.Object)
                        foreach (var item in values.EnumerateObject()) if (item.Value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(item.Value.GetString())) scripts[item.Name] = item.Value.GetString()!;
                    var project = new Project(entry, dir, scripts, Has("react"), Has("typescript"), Has("vite"), Has("eslint"), Has("vitest"));
                    if (project.React || project.TypeScript || project.Vite || project.Eslint || project.Vitest || scripts.Keys.Any(IsVerificationScript))
                        projects.Add(project);
                }
            }
        }
        return projects.OrderBy(p => p.PackagePath, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    internal static async Task<ChangePackageService.CommandResult> RunNpmAsync(string root, string directory, string script, CancellationToken token)
    {
        // Recheck every component immediately before execution, including a changed package directory.
        var relative = Path.GetRelativePath(Path.GetFullPath(root), Path.GetFullPath(directory));
        if (Path.IsPathRooted(relative) || relative == ".." || relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            return new(false, "npm-Arbeitsverzeichnis liegt außerhalb des Workspace.", false, null);
        var current = Path.GetFullPath(root);
        foreach (var part in relative.Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries))
        {
            if (part == ".") continue;
            current = Path.Combine(current, part);
            if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0) return new(false, "Reparse Point im npm-Arbeitsverzeichnis.", false, null);
        }
        foreach (var path in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            var node = Path.Combine(path.Trim(' ', '"'), OperatingSystem.IsWindows() ? "node.exe" : "node");
            var npm = Path.Combine(Path.GetDirectoryName(node)!, "node_modules", "npm", "bin", "npm-cli.js");
            if (File.Exists(node) && File.Exists(npm))
                return await ChangePackageService.RunProcessAsync(node, new[] { npm, "run", script }, directory, token, TimeSpan.FromMinutes(10), npmOutput: true);
        }
        return new(false, "Node/npm-CLI nicht gefunden; Verifikation unvollständig.", false, null);
    }
}
