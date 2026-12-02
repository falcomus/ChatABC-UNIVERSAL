using ChatABC.Models;

namespace ChatABC.Services;

internal enum FileTruthProtocolRequestKind
{
    ReadFile,
    WorktreeFiles
}

internal sealed record FileTruthProtocolRequest(
    FileTruthProtocolRequestKind Kind,
    string? Path,
    string? WorkspaceId,
    ChatProtocolOutputMode Output,
    string? ValidationError)
{
    public bool IsValid => string.IsNullOrWhiteSpace(ValidationError);
}

internal enum ChangePackageProtocolRequestKind
{
    PatchStatus,
    ApplyChangePackage
}

internal enum ChangePackageVerifyMode
{
    Fast,
    Full
}

internal sealed record ChangePackageProtocolRequest(
    ChangePackageProtocolRequestKind Kind,
    string? PackagePath,
    string? WorkspaceId,
    ChangePackageVerifyMode VerifyMode,
    string? ValidationError)
{
    public bool IsValid => string.IsNullOrWhiteSpace(ValidationError);
}

internal enum UpdatePackageProtocolRequestKind
{
    UpdateStatus,
    ApplyUpdate
}

internal sealed record UpdatePackageProtocolRequest(
    UpdatePackageProtocolRequestKind Kind,
    string? PackagePath,
    string? WorkspaceId,
    ChangePackageVerifyMode VerifyMode,
    string? ValidationError)
{
    public bool IsValid => string.IsNullOrWhiteSpace(ValidationError);
}

public sealed class ChatProtocolRequestParser
{
    internal static bool IsDiscoveryRequest(string text) =>
        ClipboardRequestDetector.IsExplicitChatAbcRequest(text) &&
        text.Trim().Equals("CHAT-ABC-REQUEST: LIST-WORKSPACES", StringComparison.OrdinalIgnoreCase);

    internal bool IsAddressedToWorkspace(string text, string workspaceId)
    {
        if (!ClipboardRequestDetector.IsExplicitChatAbcRequest(text)) return false;
        var lines = text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (lines.Count(line => line.StartsWith("CHAT-ABC-REQUEST:", StringComparison.OrdinalIgnoreCase)) != 1) return false;
        var workspaceValues = lines.Where(line => line.StartsWith("WORKSPACE-ID:", StringComparison.OrdinalIgnoreCase)).ToArray();
        var bootstrapValues = lines.Where(line => line.StartsWith(WorkspaceRequestRouting.BootstrapKey + ":", StringComparison.OrdinalIgnoreCase)).ToArray();
        var typeValues = lines.Where(line => line.StartsWith("TYPE:", StringComparison.OrdinalIgnoreCase)).ToArray();
        if (workspaceValues.Length > 1 || bootstrapValues.Length > 1 || typeValues.Length > 1) return false;
        var type = FindValue(lines, "TYPE") ?? lines[0]["CHAT-ABC-REQUEST:".Length..].Trim();
        if (bootstrapValues.Length == 1 &&
            (!type.Equals("PROJECT-OVERVIEW", StringComparison.OrdinalIgnoreCase) ||
             !string.Equals(FindValue(lines, WorkspaceRequestRouting.BootstrapKey), WorkspaceRequestRouting.GetBootstrapId(workspaceId), StringComparison.OrdinalIgnoreCase))) return false;
        if (workspaceValues.Length == 1)
            return string.Equals(FindValue(lines, "WORKSPACE-ID"), workspaceId, StringComparison.OrdinalIgnoreCase);
        return bootstrapValues.Length == 1;
    }

    public bool TryParse(string text, out ChatProtocolRequest? request)
    {
        request = null;
        if (string.IsNullOrWhiteSpace(text)) return false;

        var lines = text.Split(
            new[] { '\r', '\n' },
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var header = lines.FirstOrDefault(line =>
            line.StartsWith("CHAT-ABC-REQUEST:", StringComparison.OrdinalIgnoreCase));
        if (header is null) return false;

        var type = header[(header.IndexOf(':') + 1)..].Trim();
        type = FindValue(lines, "TYPE") ?? type;

        request = type.ToUpperInvariant() switch
        {
            "LIST-WORKSPACES" => new ChatProtocolRequest(ChatProtocolRequestKind.ListWorkspaces, null, FindValue(lines, "WORKSPACE-ID")),
            "CURRENT-FILES" => new ChatProtocolRequest(
                ChatProtocolRequestKind.CurrentFiles,
                ExtractCurrentFiles(lines, header),
                FindValue(lines, "WORKSPACE-ID")),
            "PROJECT-OVERVIEW" => new ChatProtocolRequest(
                ChatProtocolRequestKind.ProjectOverview,
                null,
                FindValue(lines, "WORKSPACE-ID")),
            "SEARCH-INDEX" => new ChatProtocolRequest(
                ChatProtocolRequestKind.SearchIndex,
                ExtractSearchQuery(lines),
                FindValue(lines, "WORKSPACE-ID")),
            "SYMBOL-INDEX" => new ChatProtocolRequest(
                ChatProtocolRequestKind.SymbolIndex,
                FindValue(lines, "QUERY"),
                FindValue(lines, "WORKSPACE-ID")),
            "FIND-SYMBOL" => new ChatProtocolRequest(
                ChatProtocolRequestKind.FindSymbol,
                FindValue(lines, "QUERY"),
                FindValue(lines, "WORKSPACE-ID")),
            "FIND-REFERENCES" => new ChatProtocolRequest(
                ChatProtocolRequestKind.FindReferences,
                FindValue(lines, "QUERY"),
                FindValue(lines, "WORKSPACE-ID")),
            "GIT-CHANGES" => new ChatProtocolRequest(
                ChatProtocolRequestKind.GitChanges,
                null,
                FindValue(lines, "WORKSPACE-ID")),
            "CHANGES-SINCE-SYNC" => new ChatProtocolRequest(
                ChatProtocolRequestKind.ChangesSinceSync,
                null,
                FindValue(lines, "WORKSPACE-ID")),
            "VS2AI-CONTEXT" => new ChatProtocolRequest(
                ChatProtocolRequestKind.Vs2AiContext,
                null,
                FindValue(lines, "WORKSPACE-ID")),
            "ADVANCED-CAPABILITIES" => new ChatProtocolRequest(
                ChatProtocolRequestKind.AdvancedCapabilities,
                null,
                FindValue(lines, "WORKSPACE-ID")),
            "EXPERT-CAPABILITIES" => new ChatProtocolRequest(
                ChatProtocolRequestKind.ExpertCapabilities,
                null,
                FindValue(lines, "WORKSPACE-ID")),
            "FULL" => new ChatProtocolRequest(
                ChatProtocolRequestKind.FullVerification,
                null,
                FindValue(lines, "WORKSPACE-ID")),
            "OPERATION-CONTRACT" => new ChatProtocolRequest(
                ChatProtocolRequestKind.OperationContract,
                FindValue(lines, "OPERATION"),
                FindValue(lines, "WORKSPACE-ID")),
            "PREPARE-OPERATION" => new ChatProtocolRequest(
                ChatProtocolRequestKind.PrepareOperation,
                ExtractPrepareSection(lines, "FILES"),
                FindValue(lines, "WORKSPACE-ID"))
            {
                Operation = FindValue(lines, "OPERATION"),
                Directories = ExtractPrepareSection(lines, "DIRECTORIES")
            },
            "GIT_PUBLISH" => new ChatProtocolRequest(
                ChatProtocolRequestKind.GitPublish,
                ExtractPrepareSection(lines, "FILES"),
                FindValue(lines, "WORKSPACE-ID"))
            {
                CommitMessage = FindValue(lines, "COMMIT-MESSAGE"),
                RemoteName = FindValue(lines, "REMOTE"),
                TargetBranch = FindValue(lines, "TARGET-BRANCH")
            },
            _ => null
        };

        if (request is null) return false;

        var outputValue = FindValue(lines, "OUTPUT");
        var (output, validationError) = ParseOutput(outputValue);
        if (request.Kind == ChatProtocolRequestKind.ListWorkspaces && !IsDiscoveryRequest(text))
            validationError = "LIST-WORKSPACES verwendet ausschließlich CHAT-ABC-REQUEST: LIST-WORKSPACES ohne weitere Felder.";

        if (request.Kind == ChatProtocolRequestKind.CurrentFiles &&
            string.IsNullOrWhiteSpace(request.Query))
        {
            validationError ??= "CURRENT-FILES benötigt mindestens einen Dateipfad.";
        }

        if (request.Kind == ChatProtocolRequestKind.SearchIndex &&
            string.IsNullOrWhiteSpace(request.Query))
        {
            validationError ??= "SEARCH-INDEX benötigt QUERY: <Suchbegriff>.";
        }

        if (request.Kind is ChatProtocolRequestKind.FindSymbol or ChatProtocolRequestKind.FindReferences &&
            string.IsNullOrWhiteSpace(request.Query))
        {
            validationError ??= request.Kind == ChatProtocolRequestKind.FindSymbol
                ? "FIND-SYMBOL benötigt QUERY: <Symbolname>."
                : "FIND-REFERENCES benötigt QUERY: <Symbolname>.";
        }

        if (request.Kind == ChatProtocolRequestKind.OperationContract &&
            string.IsNullOrWhiteSpace(request.Query))
        {
            validationError ??= "OPERATION-CONTRACT benötigt OPERATION: <Name>.";
        }

        if (request.Kind == ChatProtocolRequestKind.PrepareOperation)
        {
            if (string.IsNullOrWhiteSpace(request.Operation))
            {
                validationError ??= "PREPARE-OPERATION benötigt OPERATION: <Name>.";
            }

            var normalizedOperation = request.Operation?.Trim().Replace('-', '_').ToUpperInvariant();
            var hasFiles = !string.IsNullOrWhiteSpace(request.Query);
            var hasDirectories = !string.IsNullOrWhiteSpace(request.Directories);

            if (hasDirectories && normalizedOperation is not ("READ_CODE" or "CHANGE_PACKAGE"))
            {
                validationError ??= "DIRECTORIES: ist bei PREPARE-OPERATION nur für READ_CODE und CHANGE_PACKAGE zulässig.";
            }

            if (normalizedOperation == "SELF_UPDATE" && !hasFiles)
            {
                validationError ??= "PREPARE-OPERATION für SELF_UPDATE benötigt unter FILES: mindestens einen Dateipfad.";
            }
            else if (normalizedOperation is "READ_CODE" or "CHANGE_PACKAGE" && !hasFiles && !hasDirectories)
            {
                validationError ??=
                    $"PREPARE-OPERATION für {normalizedOperation} benötigt mindestens einen Eintrag unter FILES: oder DIRECTORIES:.";
            }

            if (output == ChatProtocolOutputMode.Markdown)
            {
                validationError ??= "PREPARE-OPERATION unterstützt nur OUTPUT: AUTO oder OUTPUT: ZIP.";
            }
        }

        if (request.Kind == ChatProtocolRequestKind.GitPublish)
        {
            if (string.IsNullOrWhiteSpace(request.WorkspaceId))
                validationError ??= "GIT_PUBLISH benötigt WORKSPACE-ID: <ID>.";
            if (string.IsNullOrWhiteSpace(request.Query))
                validationError ??= "GIT_PUBLISH benötigt unter FILES: mindestens einen relativen Dateipfad.";
            if (string.IsNullOrWhiteSpace(request.CommitMessage))
                validationError ??= "GIT_PUBLISH benötigt COMMIT-MESSAGE: <Text>.";
            if (string.IsNullOrWhiteSpace(request.RemoteName))
                validationError ??= "GIT_PUBLISH benötigt REMOTE: <Remote-Name>.";
            if (string.IsNullOrWhiteSpace(request.TargetBranch))
                validationError ??= "GIT_PUBLISH benötigt TARGET-BRANCH: <Branch>.";
            if (output != ChatProtocolOutputMode.Auto)
                validationError ??= "GIT_PUBLISH unterstützt nur OUTPUT: AUTO.";
        }

        request = request with
        {
            Output = output,
            ValidationError = validationError
        };

        return true;
    }

    internal bool TryParseFileTruth(
        string text,
        out FileTruthProtocolRequest? request)
    {
        request = null;
        if (string.IsNullOrWhiteSpace(text)) return false;

        var lines = text.Split(
            new[] { '\r', '\n' },
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var header = lines.FirstOrDefault(line =>
            line.StartsWith("CHAT-ABC-REQUEST:", StringComparison.OrdinalIgnoreCase));
        if (header is null) return false;

        var type = header[(header.IndexOf(':') + 1)..].Trim();
        type = FindValue(lines, "TYPE") ?? type;

        var kind = type.ToUpperInvariant() switch
        {
            "READ-FILE" => FileTruthProtocolRequestKind.ReadFile,
            "WORKTREE-FILES" => FileTruthProtocolRequestKind.WorktreeFiles,
            _ => (FileTruthProtocolRequestKind?)null
        };

        if (kind is null) return false;

        var (output, outputError) = ParseOutput(FindValue(lines, "OUTPUT"));
        var path = FindValue(lines, "PATH");
        var validationError = outputError;

        if (kind == FileTruthProtocolRequestKind.ReadFile &&
            string.IsNullOrWhiteSpace(path))
        {
            validationError ??= "READ-FILE benötigt PATH: <relativer oder absoluter Dateipfad>.";
        }

        request = new FileTruthProtocolRequest(
            kind.Value,
            path,
            FindValue(lines, "WORKSPACE-ID"),
            output,
            validationError);
        return true;
    }

    internal bool TryParseChangePackage(
        string text,
        out ChangePackageProtocolRequest? request)
    {
        request = null;
        if (string.IsNullOrWhiteSpace(text)) return false;

        var lines = text.Split(
            new[] { '\r', '\n' },
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var header = lines.FirstOrDefault(line =>
            line.StartsWith("CHAT-ABC-REQUEST:", StringComparison.OrdinalIgnoreCase));
        if (header is null) return false;

        var type = header[(header.IndexOf(':') + 1)..].Trim();
        type = FindValue(lines, "TYPE") ?? type;

        var kind = type.ToUpperInvariant() switch
        {
            "PATCH-STATUS" => ChangePackageProtocolRequestKind.PatchStatus,
            "APPLY-CHANGE-PACKAGE" => ChangePackageProtocolRequestKind.ApplyChangePackage,
            _ => (ChangePackageProtocolRequestKind?)null
        };
        if (kind is null) return false;

        var packagePath = FindValue(lines, "PACKAGE");
        var verifyText = FindValue(lines, "VERIFY");
        var verifyMode = ChangePackageVerifyMode.Fast;
        string? validationError = null;

        if (string.IsNullOrWhiteSpace(packagePath))
        {
            validationError = $"{(kind == ChangePackageProtocolRequestKind.PatchStatus ? "PATCH-STATUS" : "APPLY-CHANGE-PACKAGE")} benötigt PACKAGE: <Dateipfad>.";
        }

        if (kind == ChangePackageProtocolRequestKind.ApplyChangePackage &&
            !string.IsNullOrWhiteSpace(verifyText))
        {
            verifyMode = verifyText.Trim().ToUpperInvariant() switch
            {
                "FAST" => ChangePackageVerifyMode.Fast,
                "FULL" => ChangePackageVerifyMode.Full,
                _ => ChangePackageVerifyMode.Fast
            };

            if (!verifyText.Equals("FAST", StringComparison.OrdinalIgnoreCase) &&
                !verifyText.Equals("FULL", StringComparison.OrdinalIgnoreCase))
            {
                validationError ??= "VERIFY muss FAST oder FULL sein.";
            }
        }

        request = new ChangePackageProtocolRequest(
            kind.Value,
            packagePath,
            FindValue(lines, "WORKSPACE-ID"),
            verifyMode,
            validationError);
        return true;
    }

    internal bool TryParseUpdatePackage(
        string text,
        out UpdatePackageProtocolRequest? request)
    {
        request = null;
        if (string.IsNullOrWhiteSpace(text)) return false;

        var lines = text.Split(
            new[] { '\r', '\n' },
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var header = lines.FirstOrDefault(line =>
            line.StartsWith("CHAT-ABC-REQUEST:", StringComparison.OrdinalIgnoreCase));
        if (header is null) return false;

        var name = header[(header.IndexOf(':') + 1)..].Trim();
        var kind = name.ToUpperInvariant() switch
        {
            "UPDATE-STATUS" => UpdatePackageProtocolRequestKind.UpdateStatus,
            "APPLY-UPDATE" => UpdatePackageProtocolRequestKind.ApplyUpdate,
            _ => (UpdatePackageProtocolRequestKind?)null
        };
        if (kind is null) return false;

        var packagePath = FindValue(lines, "PACKAGE");
        var validationError = string.IsNullOrWhiteSpace(packagePath)
            ? $"{name.ToUpperInvariant()} benötigt PACKAGE: <Dateipfad>."
            : null;

        var verifyMode = ChangePackageVerifyMode.Fast;
        var verifyText = FindValue(lines, "VERIFY");
        if (kind == UpdatePackageProtocolRequestKind.ApplyUpdate &&
            !string.IsNullOrWhiteSpace(verifyText))
        {
            verifyMode = verifyText.ToUpperInvariant() switch
            {
                "FAST" => ChangePackageVerifyMode.Fast,
                "FULL" => ChangePackageVerifyMode.Full,
                _ => ChangePackageVerifyMode.Fast
            };
            if (verifyMode == ChangePackageVerifyMode.Fast &&
                !verifyText.Equals("FAST", StringComparison.OrdinalIgnoreCase))
            {
                validationError ??= "VERIFY muss FAST oder FULL sein.";
            }
        }

        request = new UpdatePackageProtocolRequest(
            kind.Value,
            packagePath,
            FindValue(lines, "WORKSPACE-ID"),
            verifyMode,
            validationError);
        return true;
    }

    private static (ChatProtocolOutputMode Output, string? ValidationError) ParseOutput(
        string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return (ChatProtocolOutputMode.Auto, null);
        }

        return value.ToUpperInvariant() switch
        {
            "AUTO" => (ChatProtocolOutputMode.Auto, null),
            "MARKDOWN" => (ChatProtocolOutputMode.Markdown, null),
            "ZIP" => (ChatProtocolOutputMode.Zip, null),
            _ => (
                ChatProtocolOutputMode.Auto,
                $"Ungültiger OUTPUT-Wert '{value}'. Erlaubt sind AUTO, MARKDOWN und ZIP.")
        };
    }

    private static string? ExtractCurrentFiles(IEnumerable<string> lines, string header)
    {
        var files = lines
            .Where(line =>
                !string.Equals(line, header, StringComparison.OrdinalIgnoreCase) &&
                !line.StartsWith("TYPE:", StringComparison.OrdinalIgnoreCase) &&
                !line.StartsWith("WORKSPACE-ID:", StringComparison.OrdinalIgnoreCase) &&
                !line.StartsWith("OUTPUT:", StringComparison.OrdinalIgnoreCase))
            .ToArray();

        return files.Length == 0
            ? null
            : string.Join(Environment.NewLine, files);
    }


    private static string? ExtractPrepareSection(IReadOnlyList<string> lines, string sectionName)
    {
        var marker = sectionName + ":";
        var markerIndex = Array.FindIndex(lines.ToArray(), line =>
            string.Equals(line, marker, StringComparison.OrdinalIgnoreCase));
        if (markerIndex < 0) return null;

        var values = lines
            .Skip(markerIndex + 1)
            .TakeWhile(line => !IsPrepareSectionBoundary(line))
            .ToArray();

        return values.Length == 0 ? null : string.Join(Environment.NewLine, values);
    }

    private static bool IsPrepareSectionBoundary(string line) =>
        string.Equals(line, "FILES:", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(line, "DIRECTORIES:", StringComparison.OrdinalIgnoreCase) ||
        line.StartsWith("TYPE:", StringComparison.OrdinalIgnoreCase) ||
        line.StartsWith("OPERATION:", StringComparison.OrdinalIgnoreCase) ||
        line.StartsWith("WORKSPACE-ID:", StringComparison.OrdinalIgnoreCase) ||
        line.StartsWith("GOAL:", StringComparison.OrdinalIgnoreCase) ||
        line.StartsWith("COMMIT-MESSAGE:", StringComparison.OrdinalIgnoreCase) ||
        line.StartsWith("REMOTE:", StringComparison.OrdinalIgnoreCase) ||
        line.StartsWith("TARGET-BRANCH:", StringComparison.OrdinalIgnoreCase) ||
        line.StartsWith("OUTPUT:", StringComparison.OrdinalIgnoreCase);

    private static string? ExtractSearchQuery(IReadOnlyList<string> lines)
    {
        var explicitQuery = FindValue(lines, "QUERY");
        if (!string.IsNullOrWhiteSpace(explicitQuery))
        {
            return explicitQuery;
        }

        const string searchMarker = "Suche nach:";
        var markerIndex = -1;
        for (var index = 0; index < lines.Count; index++)
        {
            if (lines[index].StartsWith(searchMarker, StringComparison.OrdinalIgnoreCase))
            {
                markerIndex = index;
                break;
            }
        }

        if (markerIndex < 0)
        {
            return null;
        }

        var terms = new List<string>();

        var inlineTerm = lines[markerIndex][searchMarker.Length..].Trim();
        if (!string.IsNullOrWhiteSpace(inlineTerm))
        {
            terms.Add(inlineTerm);
        }

        for (var index = markerIndex + 1; index < lines.Count; index++)
        {
            var line = lines[index];
            if (!line.StartsWith("-", StringComparison.Ordinal))
            {
                break;
            }

            var term = line[1..].Trim();
            if (!string.IsNullOrWhiteSpace(term))
            {
                terms.Add(term);
            }
        }

        return terms.Count == 0
            ? null
            : string.Join(' ', terms);
    }

    private static string? FindValue(IEnumerable<string> lines, string key) => lines
        .FirstOrDefault(line => line.StartsWith(key + ":", StringComparison.OrdinalIgnoreCase))?
        [(key.Length + 1)..].Trim();
}
