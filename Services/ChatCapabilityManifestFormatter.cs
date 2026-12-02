using System.Text;
using ChatABC.Models;

namespace ChatABC.Services;

internal enum ChatCapabilityLevel
{
    Basic,
    Advanced,
    Expert
}

internal enum ChatOperationContract
{
    ReadCode,
    ChangePackage,
    SelfUpdate,
    ExecScript,
    GitDiagnostics,
    GitPublish
}

public static class ChatCapabilityManifestFormatter
{
    private const string DiagnosticInterpretation = "- APPLY-CHANGE-PACKAGE und APPLY-UPDATE liefern zusätzlich DIAGNOSTIC-SNAPSHOT im bestehenden MD-/Datei-Handoff: CORRELATION-ID ist nur technische Zuordnung, WORKSPACE-ID bleibt die Routinggrenze. STATUS erklärt OK/INVALID/FAILED bzw. PARTIAL bei erfolgreichem Update mit Launch-Warnung; OPERATION-STATUS bleibt der bestehende Ergebnisstatus. CAPTURED-AT ist UTC. LAST-SUCCESSFUL-STAGE und FAILED-STAGE stammen aus echten Phasen. REQUESTED-SCOPE ist nicht RESOLVED-TARGETS; Sources/Hashes sind tatsächlich beobachtete Daten mit ihrer Phase. NOT AVAILABLE bedeutet nicht erhoben, nicht leer. COMPLETE: NO, TRUNCATED: YES und ITEMS-TOTAL/ITEMS-INCLUDED beachten; begrenzte Listen nicht als vollständigen Zustand lesen. WARNINGS sind keine automatischen Apply-Fehler. Kein neuer Request, keine Diagnose-Mutation und keine fremden Workspace- oder FrameTalk-Daten.";
    public static string Format(
        WorkspaceProfile? workspace,
        GitContextSummary? git,
        AssistantGuidance? guidance = null) =>
        Format(workspace, git, guidance, ChatCapabilityLevel.Basic);

    internal static string Format(
        WorkspaceProfile? workspace,
        GitContextSummary? git,
        AssistantGuidance? guidance,
        ChatCapabilityLevel level)
    {
        var builder = new StringBuilder();
        AppendHeader(builder, workspace, git, level);
        WorkspaceRequestRouting.AppendContract(builder, workspace);
        builder.AppendLine("## CORE");
        builder.AppendLine();
        builder.AppendLine("Chat ABC verbindet den Chat mit dem **aktuellen lokalen Workspace**. Technische Wahrheit sind frisch gelesene vollständige Dateien und frische Tool-Ausgaben – nicht ältere Exporte, Chat-Ausgaben, Git-Commits oder Vermutungen.");
        builder.AppendLine();
        builder.AppendLine("### Kommunikationsweg");
        builder.AppendLine();
        builder.AppendLine("- Chat ABC ist eine lokal laufende eigenständige Windows-EXE. Es ist kein ChatGPT-Plugin, keine Extension, kein Browser-Plugin und kein MCP-Tool.");
        builder.AppendLine("- ChatGPT kann Chat ABC nicht direkt aufrufen. Die Kommunikation erfolgt über Zwischenablage, Downloads und den Benutzer: ChatGPT liefert adressierte Requests oder Dateien, Chat ABC verarbeitet sie lokal nach den jeweiligen Sicherheitsregeln und übergibt das Ergebnis per MD-/Datei-Handoff an den Chat.");
        builder.AppendLine("- EXEC_SCRIPT: korrekt adressierte PS1-Datei direkt in Downloads bereitstellen; Chat ABC erkennt neue bzw. geänderte Downloads automatisch und bietet die Ausführung zur Bestätigung an. Keinen zusätzlichen Startblock verlangen; dieser ist nur der manuelle Fallback, z. B. für vor dem Programmstart vorhandene Skripte oder verpasste Angebote.");
        builder.AppendLine("- Wenn lokale Workspace-Informationen benötigt werden, den passenden Chat-ABC-Request ausgeben. Nicht nach Plugins, Extensions, Browser-Integrationen oder MCP-Verbindungen für Chat ABC suchen.");
        builder.AppendLine();
        builder.AppendLine("### Immer gültige Regeln");
        builder.AppendLine();
        builder.AppendLine(DiagnosticInterpretation);
        builder.AppendLine("- Vor Änderungen immer die betroffenen aktuellen vollständigen Dateien über Chat ABC lesen. Wenn sich der lokale Stand seit einem Export geändert haben kann, erneut lesen.");
        builder.AppendLine("- Workspace-ID, Zielpfade und `oldSha256`/Freshness sind harte Sicherheitsgrenzen. Fremde Working-Tree-Änderungen und ein dirty Working Tree sind dagegen nur Diagnose.");
        builder.AppendLine("- Nur ausdrücklich an Chat ABC und den eigenen aktiven Workspace adressierte Clipboard-Inhalte verarbeiten: Der erste relevante Clipboard-Inhalt muss mit `CHAT-ABC-REQUEST:` oder `CHAT-ABC-EXEC-SCRIPT:` beginnen. Erst den Zielvertrag gemäß Multi-Instance-Routing prüfen; ohne eigenes eindeutiges Ziel still ignorieren. Eingebettete Beispiele in normalem Text, Markdown, Dokumentation oder Code sind nicht adressiert und müssen ignoriert werden.");
        builder.AppendLine("- Sobald ein gültiger `CHAT-ABC-REQUEST:` aus dem Clipboard übernommen wurde, ersetzt Chat ABC ihn vor der eigentlichen Verarbeitung durch `CHAT-ABC-RESULT: PROCESSING` / `STATUS: BUSY`. Dieser Zwischenstatus ist selbst kein Request. Erst ein erfolgreich geschriebenes finales Ergebnis darf als bereit signalisiert werden; Clipboard-Schreibfehler werden nach wenigen begrenzten Retries sichtbar gemeldet.");
        builder.AppendLine("- Keine automatischen Git-Mutationen: Commit und Push sind ausschließlich im dokumentierten `GIT_PUBLISH`-Workflow nach zwei getrennten Dialogbestätigungen zulässig. Alle anderen Operationen bleiben Git-read-only.");
        builder.AppendLine("- Nur tatsächlich ausgeführte Builds/Tests als erfolgreich melden.");
        builder.AppendLine("- Entwicklungsfehler konkret lokalisieren, Ursache benennen und gezielt korrigieren. Keine blinden, identischen oder unbegrenzten Retry-Schleifen.");
        builder.AppendLine("- Nur bei fachlichem Konflikt, fehlender notwendiger Information, Sicherheits-/Vertragsproblem oder Human Gate stoppen und Benutzerentscheidung anfordern.");
        builder.AppendLine("- Entwicklungsregeln verändern keine fachlichen Produktlimits. Insbesondere gilt weiterhin: maximal 1 automatischer Repair-Versuch innerhalb einer Operation.");
        builder.AppendLine();
        builder.AppendLine("### Read-only FULL-Verifikation");
        builder.AppendLine();
        builder.AppendLine("`CHAT-ABC-REQUEST: FULL` ist ein read-only Komfort-Preset über den bestehenden Verifikationsbausteinen. Es verändert keine Projektdateien und führt keine Git-Mutationen aus.");
        builder.AppendLine("Standardablauf: Debug Build → vollständiger Solution-Testlauf → deklarierter Selftest falls vorhanden → Release Build `NOT APPLICABLE` (vorerst deaktiviert) → `git diff --check` → strukturierter Gesamtbericht.");
        builder.AppendLine("- Die .NET-Suche berücksichtigt eindeutige Solutions in Unterverzeichnissen, z. B. backend/; npm-Projekte werden zusätzlich in ihren eigenen Verzeichnissen entsprechend den deklarierten Technologien und Prüfscripts verifiziert.");
        builder.AppendLine("- npm-Sammelskript check: nur eindeutig abgedeckte direkte npm-Aufrufe einer einfachen &&-Kette nicht erneut einzeln ausführen; NPM-COVERED meldet die Abdeckung erst nach erfolgreicher Verifikation.");
        builder.AppendLine("- Jeder Prüfschritt wird mit `PASS`, `FAIL` oder begründetem `NOT APPLICABLE` gemeldet.");
        builder.AppendLine("- Tatsächlich verwendete relevante Commands und Exitcodes werden ausgewiesen. Nur wirklich ausgeführte Prüfungen dürfen `PASS` erhalten.");
        builder.AppendLine("- Fehler lösen keine automatische Reparatur aus. Laufende Anwendungen werden nicht gewaltsam beendet.");
        builder.AppendLine("- Nach einem Fehler werden weitere unabhängige notwendige Prüfungen weiter ausgeführt; abhängige nicht ausführbare Schritte werden ausdrücklich als `NOT APPLICABLE` begründet.");
        builder.AppendLine();
        builder.AppendLine("```text");
        AppendRequestHeader(builder, "FULL", null);
        builder.AppendLine("```");
        builder.AppendLine();
        builder.AppendLine("### Bootstrap bei neuem oder noch nicht frisch verifiziertem Workspace");
        builder.AppendLine();
        builder.AppendLine("- `PROJECT-OVERVIEW` ist ein vertragsfreier Initialschritt mit verpflichtender BOOTSTRAP-ID oder bekannter WORKSPACE-ID.");
        builder.AppendLine("- Bei einem neuen, unklaren oder im aktuellen Chat noch nicht frisch verifizierten Workspace muss `PROJECT-OVERVIEW` der erste Chat-ABC-Request für diesen Workspace sein; `LIST-WORKSPACES` darf davor die verfügbaren Adressen ermitteln.");
        builder.AppendLine("- Erst nach erfolgreicher Workspace-Klärung wird für die weitere fachliche Arbeit der passende Operation Contract über `OPERATION-CONTRACT` oder `PREPARE-OPERATION` aktiviert.");
        builder.AppendLine("- `OPERATION-CONTRACT` und `PREPARE-OPERATION` ersetzen den initialen `PROJECT-OVERVIEW`-Schritt nicht.");
        builder.AppendLine("- Ist der Workspace im aktuellen Chat bereits frisch und eindeutig verifiziert, kann der Bootstrap-Schritt entfallen.");
        builder.AppendLine("- Workspace-Angaben aus Training-Headern, Übergaben, älteren Chats, Erinnerungen oder früheren Exporten ersetzen diese frische Verifikation in einem neuen Chat nicht.");
        builder.AppendLine();
        builder.AppendLine("```text");
        builder.AppendLine("CHAT-ABC-REQUEST: PROJECT-OVERVIEW");
        builder.AppendLine("WORKSPACE-ID: <aus LIST-WORKSPACES übernehmen>");
        builder.AppendLine("```");
        builder.AppendLine();
        builder.AppendLine("### Operation Contracts");
        builder.AppendLine();
        builder.AppendLine("Nach einem gegebenenfalls erforderlichen `PROJECT-OVERVIEW`-Bootstrap muss vor einer fachlichen Operation der passende Detailvertrag aktiv sein. Wenn zugleich aktuelle Dateien benötigt werden, `PREPARE-OPERATION` bevorzugen; sonst `OPERATION-CONTRACT` verwenden.");
        builder.AppendLine("- Bei `PREPARE-OPERATION` benötigt `SELF_UPDATE` weiterhin konkrete `FILES:`. `READ_CODE` und `CHANGE_PACKAGE` benötigen mindestens `FILES:` oder `DIRECTORIES:`; beide Felder dürfen gemeinsam verwendet werden. Für `EXEC_SCRIPT` und `GIT_DIAGNOSTICS` sind beide optional. `GIT_PUBLISH` ist kein PREPARE-Shortcut, sondern hat seine eigene verbindliche Syntax.");
        builder.AppendLine("- `FILES:` akzeptiert unverändert nur konkrete Dateien; falsche oder mehrdeutige FILES-Einträge behalten das bestehende `FILES_NOT_EXACT`-Verhalten.");
        builder.AppendLine("- `DIRECTORIES:` ist nur für `READ_CODE` und `CHANGE_PACKAGE` vorgesehen und löst klar begrenzte Workspace-Verzeichnisse rekursiv in konkrete Quell-/Textdateien auf.");
        builder.AppendLine("- Für kleine gezielte Änderungen konkrete `FILES:` bevorzugen. `DIRECTORIES:` nur verwenden, wenn eine Bestandsaufnahme oder mehrere noch unbekannte Dateien innerhalb eines klar begrenzten Bereichs benötigt werden.");
        builder.AppendLine();
        builder.AppendLine("### Request-Disziplin");
        builder.AppendLine();
        builder.AppendLine("- Chat-ABC-Requests knapp und protokollorientiert halten.");
        builder.AppendLine("- `PREPARE-OPERATION` dient dazu, den aktuellen Workspace-Zustand zu verifizieren und die für die Operation benötigten aktuellen Dateien bzw. Operation Contracts bereitzustellen.");
        builder.AppendLine("- `GOAL` beschreibt ausschließlich das fachlich gewünschte Ergebnis in einem kurzen Satz.");
        builder.AppendLine("- Keine detaillierten Implementierungsanweisungen, Architekturvorgaben, internen Zustandsmodelle, Ablaufsequenzen, Testpläne oder Codex-artigen Arbeitsaufträge in `GOAL` aufnehmen.");
        builder.AppendLine("- Die technische Analyse, konkrete Umsetzung und erforderlichen Tests werden erst nach Auswertung des aktuellen Kontexts festgelegt.");
        builder.AppendLine("- Nicht: `GOAL: MUSST … keine zweite State Machine … Reihenfolge A→B→C … Tests X/Y/Z …`");
        builder.AppendLine("- Sondern: `GOAL: K05 Phase 2 – letzten gültigen Workspace beim Start wiederherstellen.`");
        builder.AppendLine("- **Verbesserungsvorschläge:** Wenn der KI-Chat bei der Arbeit konkrete und sinnvolle Verbesserungsmöglichkeiten an Chat ABC erkennt, darf er diese kurz als optionale Vorschläge nennen.");
        builder.AppendLine();
        builder.AppendLine("```text");
        AppendRequestHeader(builder, "PREPARE-OPERATION", null);
        builder.AppendLine("OPERATION: SELF_UPDATE");
        builder.AppendLine("FILES:");
        builder.AppendLine("<relativer-dateipfad>");
        builder.AppendLine("OUTPUT: ZIP");
        builder.AppendLine("```");
        builder.AppendLine();
        builder.AppendLine("```text");
        AppendRequestHeader(builder, "PREPARE-OPERATION", null);
        builder.AppendLine("OPERATION: <READ_CODE|CHANGE_PACKAGE>");
        builder.AppendLine("DIRECTORIES:");
        builder.AppendLine("<relatives-verzeichnis>");
        builder.AppendLine("OUTPUT: ZIP");
        builder.AppendLine("```");
        builder.AppendLine();
        builder.AppendLine("```text");
        AppendRequestHeader(builder, "PREPARE-OPERATION", null);
        builder.AppendLine("OPERATION: <EXEC_SCRIPT|GIT_DIAGNOSTICS>");
        builder.AppendLine("OUTPUT: ZIP");
        builder.AppendLine("```");
        builder.AppendLine();
        builder.AppendLine("`PREPARE-OPERATION` ist nur ein Orchestrierungs-Shortcut: Er liefert den passenden Operation Contract und – falls für die Operation erforderlich oder ausdrücklich angefordert – die aktuellen Originaldateien gemeinsam in einem ZIP. Er führt keine Änderung aus.");
        builder.AppendLine("`OPERATION-CONTRACT` bleibt verfügbar, wenn nur die Regeln ohne Dateien benötigt werden.");
        builder.AppendLine();
        builder.AppendLine("Verfügbare Operationen:");
        builder.AppendLine("- `READ_CODE`: Workspace klären, Dateien/Symbole finden und aktuelle vollständige Dateien lesen.");
        builder.AppendLine("- `CHANGE_PACKAGE`: normale Projektänderungen, Package-Preflight, EOL/Encoding und Verification. Kleine lokal begrenzte Änderungen bevorzugt als Block-Patch; größere strukturelle Überarbeitungen als vollständiges modify, neue Dateien als create. Details im aktuellen Operation Contract.");
        builder.AppendLine("- `SELF_UPDATE`: Änderungen an Chat ABC selbst über den kontrollierten Safe-Update-Pfad.");
        builder.AppendLine("- `EXEC_SCRIPT`: adressierte PS1-Downloads (Normalfall), Startblock nur als Fallback.");
        builder.AppendLine("- `GIT_DIAGNOSTICS`: Git-Status und Diffs ausschließlich als Diagnose.");
        builder.AppendLine("- `GIT_PUBLISH`: sichere Vorschau, gezielter Commit und separat bestätigter Push.");
        builder.AppendLine();
        builder.AppendLine("Operation Contracts liefern die vollständigen Detailregeln und – falls vorhanden – die verbindliche Projekt-Guidance. Nicht benötigte Verträge müssen nicht vorsorglich geladen werden.");

        if (level == ChatCapabilityLevel.Expert)
        {
            AppendGitPublishTrainingExample(builder, workspace);
        }

        return builder.ToString().TrimEnd();
    }

    internal static string FormatOperationContract(
        WorkspaceProfile? workspace,
        GitContextSummary? git,
        AssistantGuidance? guidance,
        string operation)
    {
        if (!TryParseOperation(operation, out var contract))
        {
            throw new ArgumentException(
                "Unbekannte Operation. Erlaubt: READ_CODE, CHANGE_PACKAGE, SELF_UPDATE, EXEC_SCRIPT, GIT_DIAGNOSTICS, GIT_PUBLISH.",
                nameof(operation));
        }

        var builder = new StringBuilder();
        builder.AppendLine("# Chat ABC · Operation Contract");
        builder.AppendLine();
        builder.AppendLine("CHAT-ABC-CAPABILITIES: 16");
        builder.AppendLine($"Operation: {FormatOperationName(contract)}");
        builder.AppendLine($"Workspace-ID: {workspace?.WorkspaceId ?? "(noch nicht gewählt)"}");
        builder.AppendLine($"WORKSPACE-NAME: {workspace?.DisplayName ?? "(noch nicht gewählt)"}");
        builder.AppendLine($"Workspace: {workspace?.DisplayName ?? "(noch nicht gewählt)"}");
        builder.AppendLine($"Workspace-Root: {workspace?.RootPath ?? "(noch nicht gewählt)"}");
        builder.AppendLine($"Git-Branch (nur Diagnose): {git?.Branch ?? "(nicht verfügbar)"}");
        builder.AppendLine($"Git-Commit (nur Diagnose): {git?.Commit ?? "(nicht verfügbar)"}");
        builder.AppendLine();
        builder.AppendLine("Der CORE-Vertrag bleibt vollständig gültig.");
        builder.AppendLine();
        WorkspaceRequestRouting.AppendContract(builder, workspace);

        switch (contract)
        {
            case ChatOperationContract.ReadCode:
                AppendReadCodeContract(builder, workspace);
                break;
            case ChatOperationContract.ChangePackage:
                AppendChangePackageContract(builder, workspace);
                break;
            case ChatOperationContract.SelfUpdate:
                AppendSelfUpdateContract(builder, workspace);
                break;
            case ChatOperationContract.ExecScript:
                AppendExecScriptContract(builder, workspace, git);
                break;
            case ChatOperationContract.GitDiagnostics:
                AppendGitDiagnosticsContract(builder, workspace);
                break;
            case ChatOperationContract.GitPublish:
                AppendGitPublishContract(builder, workspace);
                break;
        }

        AppendProjectGuidance(builder, guidance);
        return builder.ToString().TrimEnd();
    }

    internal static bool TryParseOperation(string? value, out ChatOperationContract contract)
    {
        contract = default;
        var normalized = value?.Trim().Replace('-', '_').ToUpperInvariant();
        return normalized switch
        {
            "READ_CODE" => Assign(ChatOperationContract.ReadCode, out contract),
            "CHANGE_PACKAGE" => Assign(ChatOperationContract.ChangePackage, out contract),
            "SELF_UPDATE" => Assign(ChatOperationContract.SelfUpdate, out contract),
            "EXEC_SCRIPT" => Assign(ChatOperationContract.ExecScript, out contract),
            "GIT_DIAGNOSTICS" => Assign(ChatOperationContract.GitDiagnostics, out contract),
            "GIT_PUBLISH" => Assign(ChatOperationContract.GitPublish, out contract),
            _ => false
        };
    }

    internal static bool PrepareOperationRequiresFiles(string? operation)
    {
        if (!TryParseOperation(operation, out var contract))
        {
            return false;
        }

        return contract is ChatOperationContract.ReadCode
            or ChatOperationContract.ChangePackage
            or ChatOperationContract.SelfUpdate;
    }

    private static bool Assign(ChatOperationContract value, out ChatOperationContract contract)
    {
        contract = value;
        return true;
    }

    private static void AppendHeader(StringBuilder builder, WorkspaceProfile? workspace, GitContextSummary? git, ChatCapabilityLevel level)
    {
        builder.AppendLine("# Chat ABC · Training");
        builder.AppendLine();
        builder.AppendLine("CHAT-ABC-CAPABILITIES: 16");
        builder.AppendLine($"Training-Level: {level.ToString().ToUpperInvariant()}");
        builder.AppendLine($"Workspace-ID: {workspace?.WorkspaceId ?? "(noch nicht gewählt)"}");
        builder.AppendLine($"WORKSPACE-NAME: {workspace?.DisplayName ?? "(noch nicht gewählt)"}");
        builder.AppendLine($"Workspace: {workspace?.DisplayName ?? "(noch nicht gewählt)"}");
        builder.AppendLine($"Workspace-Root: {workspace?.RootPath ?? "(noch nicht gewählt)"}");
        builder.AppendLine($"Git-Branch (nur Diagnose): {git?.Branch ?? "(nicht verfügbar)"}");
        builder.AppendLine($"Git-Commit (nur Diagnose): {git?.Commit ?? "(nicht verfügbar)"}");
        builder.AppendLine();
    }

    private static void AppendRequestHeader(StringBuilder builder, string requestName, WorkspaceProfile? workspace)
    {
        if (requestName == "PROJECT-OVERVIEW" && workspace is not null)
        {
            builder.AppendLine(WorkspaceRequestRouting.CreateBootstrapRequest(workspace.WorkspaceId));
            return;
        }
        builder.AppendLine("CHAT-ABC-REQUEST: " + requestName);
        builder.AppendLine("WORKSPACE-ID: " + (workspace?.WorkspaceId ?? "<aus LIST-WORKSPACES oder PROJECT-OVERVIEW übernehmen>"));
    }

    private static void AppendReadCodeContract(StringBuilder builder, WorkspaceProfile? workspace)
    {
        builder.AppendLine("## READ_CODE");
        builder.AppendLine();
        builder.AppendLine("- Bei neuem, unklarem oder im aktuellen Chat noch nicht frisch verifiziertem Workspace ist `PROJECT-OVERVIEW` zwingend der erste Chat-ABC-Request.");
        builder.AppendLine("- Dieser Bootstrap-Schritt erfolgt vor `OPERATION-CONTRACT`, `PREPARE-OPERATION`, `SEARCH-INDEX`, `CURRENT-FILES` oder `READ-FILE`. Ist der Workspace im aktuellen Chat bereits frisch und eindeutig verifiziert, kann er entfallen.");
        builder.AppendLine("- Keine Dateipfade aus Übergaben, älteren Chats, Erinnerungen oder früheren Exporten als aktuellen lokalen Zustand voraussetzen.");
        builder.AppendLine("- Für Dateisuche `SEARCH-INDEX`, für Symbolnavigation `FIND-SYMBOL` und `FIND-REFERENCES` verwenden.");
        builder.AppendLine("- `FIND-REFERENCES` ist textuell, nicht compiler-semantisch; Treffer fachlich bewerten.");
        builder.AppendLine("- Vor Änderungen bestehender Dateien deren aktuellen vollständigen Inhalt mit `CURRENT-FILES` oder `READ-FILE` lesen.");
        builder.AppendLine("- Aktuelle Dateien niemals aus älteren Chat-Ausgaben, Exporten oder Patches rekonstruieren.");
        builder.AppendLine("- Für kleine gezielte Leseaufträge konkrete `FILES:` bevorzugen. `DIRECTORIES:` nur für eine Bestandsaufnahme oder mehrere unbekannte Dateien in einem klar begrenzten Bereich verwenden.");
        builder.AppendLine("- `DIRECTORIES:` akzeptiert nur relative existierende Workspace-Verzeichnisse, folgt keinen Reparse-/Symlink-Verzeichnissen, überspringt `.git`, `.vs`, `bin`, `obj`, `node_modules`, `TestResults`, sensible sowie nicht unterstützte Binärdateien und bricht oberhalb von 500 Dateien oder 20 MiB vollständig ab.");
        builder.AppendLine();
        builder.AppendLine("### Minimale verbindliche Request-Syntax");
        builder.AppendLine();
        builder.AppendLine("```text");
        AppendRequestHeader(builder, "PROJECT-OVERVIEW", workspace);
        builder.AppendLine("```");
        builder.AppendLine();
        builder.AppendLine("```text");
        AppendRequestHeader(builder, "SEARCH-INDEX", workspace);
        builder.AppendLine("QUERY: <Suchbegriff>");
        builder.AppendLine("```");
        builder.AppendLine();
        builder.AppendLine("```text");
        AppendRequestHeader(builder, "FIND-SYMBOL", workspace);
        builder.AppendLine("QUERY: <Symbolname>");
        builder.AppendLine("```");
        builder.AppendLine();
        builder.AppendLine("```text");
        AppendRequestHeader(builder, "FIND-REFERENCES", workspace);
        builder.AppendLine("QUERY: <Symbolname>");
        builder.AppendLine("```");
        builder.AppendLine();
        builder.AppendLine("```text");
        AppendRequestHeader(builder, "PREPARE-OPERATION", workspace);
        builder.AppendLine("OPERATION: READ_CODE");
        builder.AppendLine("DIRECTORIES:");
        builder.AppendLine("src/Feature");
        builder.AppendLine("tests/Feature.Tests");
        builder.AppendLine("OUTPUT: ZIP");
        builder.AppendLine("```");
        builder.AppendLine();
        builder.AppendLine("```text");
        AppendRequestHeader(builder, "CURRENT-FILES", workspace);
        builder.AppendLine("<relativer-pfad-1>");
        builder.AppendLine("<relativer-pfad-2>");
        builder.AppendLine("OUTPUT: AUTO");
        builder.AppendLine("```");
        builder.AppendLine();
        builder.AppendLine("```text");
        AppendRequestHeader(builder, "READ-FILE", workspace);
        builder.AppendLine("PATH: <relativer-pfad>");
        builder.AppendLine("```");
    }

    private static void AppendChangePackageContract(StringBuilder builder, WorkspaceProfile? workspace)
    {
        builder.AppendLine("## CHANGE_PACKAGE");
        builder.AppendLine();
        builder.AppendLine(DiagnosticInterpretation);
        builder.AppendLine("### Arbeitsweg");
        builder.AppendLine();
        builder.AppendLine("- Für normale Projektänderungen genau ein `.chatabc-change.zip` verwenden. Der normale Bedienweg ist der Download; Chat ABC führt den Preflight automatisch aus, fragt genau einmal vor der ersten Mutation nach Bestätigung und erledigt danach Apply und Verifikation ohne weitere Routine-Bestätigungen.");
        builder.AppendLine("- Vor Package-Erstellung müssen alle betroffenen bestehenden Dateien frisch vollständig gelesen worden sein.");
        builder.AppendLine("- Für kleine gezielte Änderungen konkrete `FILES:` bevorzugen. Wenn mehrere betroffene Dateien innerhalb eines klar begrenzten Bereichs noch nicht bekannt sind, darf `PREPARE-OPERATION` zusätzlich oder alternativ `DIRECTORIES:` verwenden; die Verzeichnisauflösung folgt denselben Sicherheits-, Skip- und 500-Dateien/20-MiB-Limits wie bei READ_CODE.");
        builder.AppendLine("- Das Package darf ausschließlich manifestierte Zielpfade verändern. Keine Zusatzdateien, keine versteckten Nebenänderungen.");
        builder.AppendLine("- `schemaVersion: 2` bleibt für `create`, `modify`, `delete` gültig. Für Block-Patches `schemaVersion: 3` verwenden. v3 erlaubt dieselben Dateioperationen und zusätzlich `patch`; innerhalb eines Pakets kombinierbar, je Pfad genau ein files-Eintrag.");
        builder.AppendLine("- Kleine lokale Änderungen als `patch` bevorzugen, umfangreiche strukturelle Änderungen als `modify`, neue Dateien als `create`. Originalcode weiterhin vollständig lesen. `delete` nur bei ausdrücklich beauftragter Dateilöschung.");
        builder.AppendLine("- `oldSha256` und `newSha256`: SHA-256 der exakten Original- bzw. endgültigen Zielbytes (64 Hexzeichen); bei create ist oldSha256 null, bei delete newSha256 null. Patch benötigt beide Hashes. Kein vollständiger Payload für patch oder delete.");
        builder.AppendLine("- `patch` enthält `blocks` mit mindestens einer Operation: `ReplaceBlock`, `InsertBefore`, `InsertAfter`, `DeleteBlock` (exakte Schreibweise). Jedes Element hat `operation`, `oldText` (nicht leer, exakt einmal im unveränderten Original vorhanden) und `newText` (nicht leer bei Replace/Insert; null, leer oder weglassen bei DeleteBlock). ReplaceBlock muss den Text ändern. Kein expectedOccurrences-Feld; genau ein Treffer ist verpflichtend.");
        builder.AppendLine("- Alle Anker beziehen sich auf das Original, nicht auf Zwischenstände. Einfügungen erfolgen exakt vor/nach dem Anker ohne automatisch ergänzte Zeilenenden. Nicht eindeutige Anker durch größeren Kontext ersetzen. Überlappungen, Einfügungen am Rand einer anderen Mutation, identische Einfügepositionen und Anker, die CRLF auftrennen, sind verboten. Zeilennummern dienen nur der Vorschau.");
        builder.AppendLine("- v3 ist strikt: keine unbekannten oder doppelten JSON-Eigenschaften, keine nicht deklarierten ZIP-Payloads. ZIP enthält manifest.json sowie files/<Pfad> ausschließlich für create/modify; keine Ersatzdateien für patch.");
        builder.AppendLine("- `verifyMode` ist `FAST` oder `FULL`; fehlt es, verwendet die automatische Verarbeitung standardmäßig `FAST`.");
        builder.AppendLine();
        builder.AppendLine("```json");
        builder.AppendLine("{");
        builder.AppendLine("  \"schemaVersion\": 2,");
        builder.AppendLine($"  \"workspaceId\": \"{workspace?.WorkspaceId ?? "ABC-..."}\",");
        builder.AppendLine("  \"packageName\": \"example-change\",");
        builder.AppendLine("  \"verifyMode\": \"FAST\",");
        builder.AppendLine("  \"files\": [");
        builder.AppendLine("    { \"path\": \"Services/Demo.cs\", \"operation\": \"modify\", \"oldSha256\": \"...\", \"newSha256\": \"...\" }");
        builder.AppendLine("  ]");
        builder.AppendLine("}");
        builder.AppendLine("```");
        builder.AppendLine();
        builder.AppendLine("### Beispiel Block-Patch (v3)");
        builder.AppendLine("```json");
        builder.AppendLine("{");
        builder.AppendLine("  \"schemaVersion\": 3,");
        builder.AppendLine($"  \"workspaceId\": \"{workspace?.WorkspaceId ?? "ABC-..."}\",");
        builder.AppendLine("  \"verifyMode\": \"FAST\",");
        builder.AppendLine("  \"files\": [");
        builder.AppendLine("    { \"path\": \"Services/Demo.cs\", \"operation\": \"patch\", \"oldSha256\": \"...\", \"newSha256\": \"...\",");
        builder.AppendLine("      \"blocks\": [{ \"operation\": \"ReplaceBlock\", \"oldText\": \"return false;\", \"newText\": \"return true;\" }] }");
        builder.AppendLine("  ]");
        builder.AppendLine("}");
        builder.AppendLine("```");
        builder.AppendLine("- Hash-Platzhalter sind nur Beispiele: immer aus den tatsächlich verwendeten Bytes berechnen, niemals raten. Patch chatseitig exakt auf den Originalbytes simulieren, nur neue Textfragmente im Originalencoding codieren. BOM und sämtliche unveränderten Bytes erhalten. Striktes UTF-8 (mit/ohne BOM), UTF-16/32 nur mit BOM; keine automatische Codepage-Erkennung. Gemischte Original-EOLs nicht normalisieren.");
        builder.AppendLine("- Vorschau nennt pro Datei Operation, Hashes, Blockanzahl, Originalzeilen/Einfügepositionen und exakte entfernte/eingefügte Textfragmente. Teilzeilen zählen als Blockzeilen; vollständige Dateioperationen zählen alle Dateizeilen. Freigabe ist an ZIP-SHA256, Workspace und VERIFY gebunden; bei Änderungen kein stilles Apply.");
        builder.AppendLine();
        builder.AppendLine("### Chatseitiger Payload-/EOL-/Encoding-Preflight");
        builder.AppendLine();
        builder.AppendLine("- Bestehende Dateien behalten ihre frisch ermittelte EOL-Konvention sowie Encoding/BOM, sofern eine Änderung daran nicht ausdrücklich beauftragt ist.");
        builder.AppendLine("- `oldSha256` wird aus unveränderten Originalbytes gebildet; `newSha256` aus exakt den Bytes der Paket-Payload bzw. bei patch aus den simulierten Zielbytes. Prüfkopien dürfen diese Bytes niemals ersetzen.");
        builder.AppendLine("- Neue echte Spaces oder Tabs am Zeilenende, neu erzeugte gemischte EOLs sowie unbeabsichtigte vollständige EOL-, Encoding- oder BOM-Konvertierungen sind blockierende Paketfehler.");
        builder.AppendLine("- Whitespace-/EOL-Befunde sind verursachergerecht: bereits vorhandene, vom Package nicht neu verursachte Befunde sind Baseline-Hinweise und blockieren nicht.");
        builder.AppendLine("- Reine Git-Hinweise wie `LF will be replaced by CRLF` oder `CRLF will be replaced by LF` sind Information und allein kein Abbruchgrund.");
        builder.AppendLine("- Meldet `git diff --check` auf einer fremden Plattform bei ansonsten sauberen CRLF-Dateien ein `\\r`-Artefakt als trailing whitespace, darf zusätzlich auf temporären LF-normalisierten Vergleichskopien geprüft werden.");
        builder.AppendLine("- LF-normalisierte Vergleichskopien sind ausschließlich Prüfartefakte. Die echte Paket-Payload wird für die Prüfung niemals normalisiert oder verändert.");
        builder.AppendLine("- Ein erkanntes Plattform-/EOL-Prüfartefakt ist kein fehlgeschlagener Änderungsversuch und löst keinen künstlichen Benutzer-Stopp aus.");
        builder.AppendLine();
        builder.AppendLine("### Apply und Verification");
        builder.AppendLine();
        builder.AppendLine("- Vor jeder Mutation Workspace-ID, Zielpfade und tatsächliche `oldSha256`/Freshness erneut prüfen. Falscher Workspace, unerwartete Zielpfade und Freshness-Mismatch blockieren strikt.");
        builder.AppendLine("- Dirty Working Tree und fremde Änderungen sind Diagnose, kein Apply-Gate.");
        builder.AppendLine("- Besitzt der Workspace keinen .NET-Solution-/Projekt-Build-Einstieg, sind .NET-Build und .NET-Tests `NOT APPLICABLE`; das allein ist kein Verifikationsfehler und kein Rollback-Grund.");
        builder.AppendLine("- Build-Zielerkennung nutzt dieselben ausgeschlossenen Quellverzeichnisse wie PROJECT-OVERVIEW; genau eine Solution im Workspace (auch backend/) wird ohne Auswahl verwendet. Mehrdeutige Ziele benötigen eine explizite bevorzugte Solution.");
        builder.AppendLine("- npm-Sammelskript check: ausschließlich eindeutig nachgewiesene direkte npm-Aufrufe in einer einfachen &&-Kette werden nicht separat erneut ausgeführt. NPM-COVERED nennt abgedeckte Prüfscripts nach erfolgreichem check; bei unklarer Shell-Syntax bleibt die vollständige Einzelprüfung erhalten.");
        builder.AppendLine("- Kombinierte .NET-/npm-Repositories: beide Verifikationsarten ausführen. Pro package.json die deklarierten Technologien und Prüfscripts auswerten. React/TypeScript/Vite behält seinen vollständigen Check-Vertrag; TypeScript-/OpenAPI-Backend benötigt keine künstlichen ESLint-/Vitest-/Vite-Scripts. Nur tatsächlich ausgeführte Checks als PASS melden.");
        builder.AppendLine("- `FAST`: Debug + relevante Tests + deklarierter Selftest, soweit vorhanden. `FULL` behält zusätzlich das bestehende Full-Mode-Abschlussverhalten. Release-Builds sind vorerst in beiden Modi deaktiviert und werden als `NOT APPLICABLE` gemeldet.");
        builder.AppendLine("- Innerhalb einer Change-Package-Verifikation verwenden Baseline-Build, Post-Change-Build und Tests einen gemeinsamen temporären Artifact-Bereich. Nach erfolgreichem Post-Change-Build laufen Tests mit `--no-build --no-restore`, damit dieselben Tests tatsächlich ausgeführt werden, ohne den bereits gebauten Stand erneut zu bauen.");
        builder.AppendLine("- Nach erfolgreichem Baseline-Build darf der Post-Change-Build `--no-restore` verwenden, wenn Build-Ziel unverändert ist und keine restore-relevante Datei geändert wurde. Projekt-/Solution-Dateien, `*.props`, `*.targets`, `NuGet.config`, `global.json` und `packages.lock.json` erzwingen weiterhin Restore.");
        builder.AppendLine("- Der Ergebnisbericht weist die Wiederverwendung knapp als `POST_CHANGE_RESTORE`, `TEST_BUILD` und `BASELINE_CACHE` aus. Ein Baseline-Cache wird nur bei bereits vorhandener belastbarer Freshness-/Fingerprint-Grundlage verwendet; andernfalls bleibt `BASELINE_CACHE: MISS`.");
        builder.AppendLine("- Compilerwarnungen und `git diff --check` baseline-aware bewerten: nur neue, durch das Package verursachte Treffer sind Verifikationsfehler; vorhandene Treffer als `BASELINE_WARNING` sichtbar halten.");
        builder.AppendLine("- `git diff --check` auf Package-Zielpfade begrenzen. Reine Line-Ending-Hinweise sind `INFO` und kein Rollback-Grund.");
        builder.AppendLine("- `SKIPPED` / `NOT APPLICABLE` ist nur dann kritisch, wenn die konkrete Prüfung für das Projekt ausdrücklich verpflichtend deklariert ist.");
        builder.AppendLine("- `VERIFICATION_FAILED` nennt die konkrete neue Ursache (`FAILURE-REASON`); Rollback-Fehler haben Vorrang.");
        builder.AppendLine("- Blockierend bleiben insbesondere anwendbare Debug-Buildfehler, relevante Test-/Selftestfehler, neue Compilerwarnungen, neue echte `git diff --check`-Fehler, Zielzustands-/Hashfehler, Manifest-/Packagefehler und Rollback-Fehler.");
        builder.AppendLine("- Scheitert eine Verifikation nach eigener Mutation, nur die eigenen Änderungen zurückrollen.");
        builder.AppendLine("- Der normale Download-Workflow zeigt genau einen Bestätigungsdialog nach erfolgreichem Preflight und vor der ersten Mutation. Danach läuft `Preflight → Backup → Änderung → Verifikation → Ergebnis` ohne weitere Routine-Bestätigungen; neue Konflikte blockieren stattdessen mit eindeutigem Ergebnis.");
        builder.AppendLine();
        builder.AppendLine("### Manueller Diagnose-/Fallback-Weg");
        builder.AppendLine();
        builder.AppendLine("`PATCH-STATUS` und `APPLY-CHANGE-PACKAGE` bleiben für Diagnose/Wiederholung verfügbar, sind aber nicht der normale Bedienweg. Auch der manuelle Apply zeigt bei anwendbarem Paket die verbindliche Vorschau zur Bestätigung.");
        builder.AppendLine("- `APPLICABLE`: Zielpfade entsprechen exakt dem Ausgangszustand.");
        builder.AppendLine("- `ALREADY_APPLIED`: Zielpfade entsprechen bereits dem Zielzustand.");
        builder.AppendLine("- `CONFLICT`: mindestens ein Zielpfad passt weder zum erwarteten Ausgangs- noch Zielzustand.");
        builder.AppendLine();
        builder.AppendLine("### Minimale verbindliche Request-Syntax für den manuellen Diagnose-/Fallback-Weg");
        builder.AppendLine();
        builder.AppendLine("```text");
        AppendRequestHeader(builder, "PATCH-STATUS", workspace);
        builder.AppendLine("PACKAGE: $HOME\\Downloads\\example.chatabc-change.zip");
        builder.AppendLine("```");
        builder.AppendLine();
        builder.AppendLine("```text");
        AppendRequestHeader(builder, "APPLY-CHANGE-PACKAGE", workspace);
        builder.AppendLine("PACKAGE: $HOME\\Downloads\\example.chatabc-change.zip");
        builder.AppendLine("VERIFY: FAST");
        builder.AppendLine("```");
    }

    private static void AppendSelfUpdateContract(StringBuilder builder, WorkspaceProfile? workspace)
    {
        builder.AppendLine("## SELF_UPDATE");
        builder.AppendLine();
        builder.AppendLine(DiagnosticInterpretation);
        builder.AppendLine("- Änderungen an Chat ABC selbst – insbesondere Apply-, Verification-, Package-, Training- oder Selftest-Infrastruktur – bevorzugt über `CHAT_PATCH_*.chatabc-update.zip` ausrollen.");
        builder.AppendLine("- Safe Update nicht mit normalen Projekt-Change-Packages vermischen.");
        builder.AppendLine("- Die aktuell laufende alte Implementierung darf nicht als alleinige fachliche Bewertung einer neuen Version ihrer eigenen Verifikationslogik dienen; der Safe-Update-Vertrag muss diesen Bootstrap-Fall berücksichtigen.");
        builder.AppendLine("- Vor Entwicklungsänderungen an Chat ABC `PREPARE-OPERATION` mit `OPERATION: SELF_UPDATE` und den betroffenen aktuellen Dateien verwenden.");
        builder.AppendLine("- Regulärer Rollout-Weg: Ein fertig heruntergeladenes `CHAT_PATCH_*.chatabc-update.zip` im Downloads-Ordner wird vom laufenden Chat ABC automatisch erkannt und über den Safe-Update-Pfad verarbeitet. Dafür keinen zusätzlichen `UPDATE-STATUS`-/`APPLY-UPDATE`-Zwischenschritt verlangen.");
        builder.AppendLine("- `UPDATE-STATUS` und `APPLY-UPDATE` sind der manuelle Diagnose-/Fallback-Weg, z. B. wenn die automatische Erkennung nicht läuft oder ein vorhandenes Paket gezielt geprüft bzw. angewendet werden soll.");
        builder.AppendLine("- Package-/Manifest-/Workspace-/Freshness-Fehler sowie fehlgeschlagene verpflichtende Verifikation bleiben strikt blockierend.");
        builder.AppendLine();
        builder.AppendLine("### Minimale verbindliche Request-Syntax");
        builder.AppendLine();
        builder.AppendLine("```text");
        AppendRequestHeader(builder, "PREPARE-OPERATION", workspace);
        builder.AppendLine("OPERATION: SELF_UPDATE");
        builder.AppendLine("FILES:");
        builder.AppendLine("Services/Example.cs");
        builder.AppendLine("OUTPUT: ZIP");
        builder.AppendLine("```");
        builder.AppendLine();
        builder.AppendLine("### Manueller Diagnose-/Fallback-Weg");
        builder.AppendLine();
        builder.AppendLine("```text");
        AppendRequestHeader(builder, "UPDATE-STATUS", workspace);
        builder.AppendLine("PACKAGE: $HOME\\Downloads\\CHAT_PATCH_Example.chatabc-update.zip");
        builder.AppendLine("```");
        builder.AppendLine();
        builder.AppendLine("```text");
        AppendRequestHeader(builder, "APPLY-UPDATE", workspace);
        builder.AppendLine("PACKAGE: $HOME\\Downloads\\CHAT_PATCH_Example.chatabc-update.zip");
        builder.AppendLine("VERIFY: FAST");
        builder.AppendLine("```");
    }

    private static void AppendExecScriptContract(
        StringBuilder builder,
        WorkspaceProfile? workspace,
        GitContextSummary? git)
    {
        builder.AppendLine("## EXEC_SCRIPT");
        builder.AppendLine();
        builder.AppendLine("- Normalfall: die korrekt adressierte .ps1 direkt in Downloads speichern. Chat ABC erkennt neue bzw. geänderte Downloads per Dateisystemereignis und periodischem Abgleich; nach Zielprüfung folgt der bestehende Toast-/Bestätigungsweg. Kein zusätzlicher EXEC-SCRIPT-Startblock nötig. Bereits beim Programmstart vorhandene unveränderte Skripte werden nicht erneut angeboten; dafür oder bei verpasstem Toast den manuellen Startblock verwenden. Automatische Angebote prüfen auch den Datei-Hash vor Dialog und Start.");
        builder.AppendLine("- Manueller Fallback: nur ausdrücklich adressierte Startblöcke verarbeiten. Vor dem Script muss eine eigene Zeile `CHAT-ABC-EXEC-SCRIPT:` stehen.");
        builder.AppendLine("- Bloße PowerShell-/`.ps1`-Zeilen, Dateipfade, URLs, Listen oder normale Clipboard-Texte sind kein Exec-Script-Request und werden ignoriert.");
        builder.AppendLine("- Das aufgerufene `.ps1` muss in den ersten 80 Zeilen einen vollständigen Zielvertrag als Kommentar enthalten: `ChatABC-WorkspaceId`, `ChatABC-WorkspaceRoot` und `ChatABC-Branch`.");
        builder.AppendLine("- Für einen Git-Workspace muss `ChatABC-Branch` dem aktuell verifizierten Branch entsprechen. Ohne Git-Repository ist exakt `# ChatABC-Branch: (kein Git-Repository)` zulässig.");
        builder.AppendLine("- Bestehende Sicherheits-, Bestätigungs- und Produktlimits des Exec-Script-Workflows bleiben unverändert.");
        builder.AppendLine();
        var targetWorkspaceId = workspace?.WorkspaceId ?? "ABC-...";
        var targetWorkspaceRoot = workspace?.RootPath ?? @"C:\Workspace";
        var targetBranch = git?.Branch ?? "(kein Git-Repository)";

        builder.AppendLine("### Vollständiger minimaler Skript-Zielvertrag");
        builder.AppendLine();
        builder.AppendLine("Diese drei Zeilen gehören in die `.ps1`-Datei selbst:");
        builder.AppendLine();
        builder.AppendLine("```powershell");
        builder.AppendLine($"# ChatABC-WorkspaceId: {targetWorkspaceId}");
        builder.AppendLine($"# ChatABC-WorkspaceRoot: {targetWorkspaceRoot}");
        builder.AppendLine($"# ChatABC-Branch: {targetBranch}");
        builder.AppendLine("```");
        builder.AppendLine();
        builder.AppendLine("### Strukturierter Skriptbericht");
        builder.AppendLine("- Der MD-/Datei-Handoff enthält den tatsächlich gestarteten PowerShell-Befehl, Exitcode und Zeiten. Ein beliebiges Skript muss seine internen Prüfschritte selbst melden; Prozess-Exitcode 0 allein ist kein Nachweis für Build/Tests. Keine automatische EXE-Auswahl für generische Skripte.");
        builder.AppendLine("- Ist die Umgebungsvariable CHATABC_RESULT_PATH gesetzt, schreibt das Skript dorthin ein UTF-8-JSON (max. 32 KiB, 32 Schritte). Je tatsächlich ausgeführtem Schritt command (normierte Befehlsart) und exitCode unmittelbar nach Ausführung erfassen. Optionale tests-Zähler (passed, failed, skipped), log (relativer existierender test-results/- bzw. TestResults/-Pfad) und rollbackSucceeded (nur tatsächlich beobachtet). Fehlende Angaben bleiben NOT AVAILABLE; keine Secrets, Cookies, rohen Ausgaben oder beliebigen Argumente melden.");
        builder.AppendLine("- Unterstützte Befehlsarten: dotnet restore, dotnet build -c Debug, dotnet build -c Release, dotnet test, npm run typecheck, npm run lint, npm test, npm run build, npm run check, npm run validate, npm run check:openapi, npm run openapi:check, git diff --check, selftest. Nicht unterstützte Einträge werden ausgelassen.");
        builder.AppendLine("- Beispiel (die Werte sind nur Syntaxbeispiele; im Skript die tatsächlichen Exitcodes erfassen und den Bericht auch bei Fehlern im finally-Block vor dem Prozessende schreiben). rollbackSucceeded gehört auf die JSON-Wurzel; steps ist ein Array. PowerShell: $report | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $env:CHATABC_RESULT_PATH -Encoding UTF8 (nur wenn die Variable gesetzt ist).");
        builder.AppendLine("```json");
        builder.AppendLine("{\"steps\":[{\"command\":\"dotnet test\",\"exitCode\":0,\"tests\":{\"passed\":12,\"failed\":0,\"skipped\":0}}]}");
        builder.AppendLine("```");
        builder.AppendLine();
        builder.AppendLine("### Manueller Fallback: zulässige Startblock-Syntax");
        builder.AppendLine();
        builder.AppendLine("```text");
        builder.AppendLine("CHAT-ABC-EXEC-SCRIPT:");
        builder.AppendLine("powershell.exe -NoProfile -ExecutionPolicy Bypass -File \"$HOME\\Downloads\\CHAT_PATCH_Example.ps1\"");
        builder.AppendLine("```");
        builder.AppendLine();
        builder.AppendLine("Alternativ unterstützt der aktuelle Parser exakt den kombinierten Unblock-/Startblock:");
        builder.AppendLine();
        builder.AppendLine("```text");
        builder.AppendLine("CHAT-ABC-EXEC-SCRIPT:");
        builder.AppendLine("Unblock-File \"$HOME\\Downloads\\CHAT_PATCH_Example.ps1\"");
        builder.AppendLine("& \"$HOME\\Downloads\\CHAT_PATCH_Example.ps1\"");
        builder.AppendLine("```");
    }

    private static void AppendGitDiagnosticsContract(StringBuilder builder, WorkspaceProfile? workspace)
    {
        builder.AppendLine("## GIT_DIAGNOSTICS");
        builder.AppendLine();
        builder.AppendLine("- Git ist Diagnose, nicht Patch-Sperre oder Zustandsmaschine.");
        builder.AppendLine("- `GIT-CHANGES` verwenden, wenn Branch, Commit oder Diff für Review/Diagnose relevant sind.");
        builder.AppendLine("- Für normale Change Packages keinen clean Working Tree, keine leere Staging Area, keinen Zwischencommit und keine HEAD-Baseline als Apply-Voraussetzung verlangen.");
        builder.AppendLine("- Keine automatischen Git-Mutationen durchführen.");
        builder.AppendLine("- Für `PREPARE-OPERATION` sind bei `GIT_DIAGNOSTICS` keine `FILES:` erforderlich; Ziel ist der bereits bestätigte aktuelle Workspace/Repository-Root.");
        builder.AppendLine();
        builder.AppendLine("### PREPARE-OPERATION ohne Dateiliste");
        builder.AppendLine();
        builder.AppendLine("```text");
        AppendRequestHeader(builder, "PREPARE-OPERATION", workspace);
        builder.AppendLine("OPERATION: GIT_DIAGNOSTICS");
        builder.AppendLine("OUTPUT: ZIP");
        builder.AppendLine("```");
        builder.AppendLine();
        builder.AppendLine("### Minimale verbindliche Request-Syntax");
        builder.AppendLine();
        builder.AppendLine("```text");
        AppendRequestHeader(builder, "GIT-CHANGES", workspace);
        builder.AppendLine("```");
    }

    private static void AppendGitPublishContract(StringBuilder builder, WorkspaceProfile? workspace)
    {
        builder.AppendLine("## GIT_PUBLISH");
        builder.AppendLine();
        builder.AppendLine("`GIT_PUBLISH` ist die einzige öffentliche Git-Mutationsoperation. Sie akzeptiert keine Git-Befehle und keine Shell-Fragmente.");
        builder.AppendLine("Eine Clipboard-Anweisung ist niemals eine Freigabe: Erst der lokale Vorschau-/Commit-Dialog erlaubt den Commit; erst ein zweiter unabhängiger Dialog erlaubt den Push.");
        builder.AppendLine("Der Ablauf arbeitet mit zwei getrennten Dialogbestätigungen; eine Commit-Freigabe ist niemals zugleich eine Push-Freigabe.");
        builder.AppendLine("Vor jeder Phase werden Workspace-ID, Root, Git-Top-Level, Branch, HEAD, leerer Index, Dateiauswahl und Remote frisch geprüft. Bei Abweichung wird abgebrochen. Kein `git add .`, kein Force-Push, Pull, Merge, Rebase, Branchwechsel oder Remote-Update.");
        builder.AppendLine("Bereits gestagte Änderungen, fehlende/ignorierte Kandidaten, sensible/lokale Dateien, leere Auswahl, detached HEAD und nicht exakt zum Workspace gehörende Repositorys blockieren den Ablauf.");
        builder.AppendLine("Nach einem erfolgreichen Commit folgt kein automatischer Push. Schlägt der bestätigte Push fehl, lautet der Status `COMMITTED_NOT_PUSHED`; der lokale Commit bleibt erhalten.");
        builder.AppendLine();
        builder.AppendLine("### Einzige verbindliche Request-Syntax");
        builder.AppendLine();
        builder.AppendLine("```text");
        AppendRequestHeader(builder, "GIT_PUBLISH", workspace);
        builder.AppendLine("FILES:");
        builder.AppendLine("src/Example.cs");
        builder.AppendLine("README.md");
        builder.AppendLine("COMMIT-MESSAGE: Kurze eindeutige Commit-Nachricht");
        builder.AppendLine("REMOTE: origin");
        builder.AppendLine("TARGET-BRANCH: feature/example");
        builder.AppendLine("OUTPUT: AUTO");
        builder.AppendLine("```");
        builder.AppendLine();
        builder.AppendLine("Das Ergebnis enthält Workspace, Repository-Root, Branch, Commit-ID, tatsächlich bestätigte Dateien, Remote, Zielbranch, Push-Status, gefilterte Git-Ausgaben und gegebenenfalls die nächste Benutzeraktion. Hauptbranches werden deutlich gewarnt, aber nicht stillschweigend umgangen.");
    }

    private static void AppendGitPublishTrainingExample(StringBuilder builder, WorkspaceProfile? workspace)
    {
        builder.AppendLine();
        builder.AppendLine("### Vollständiges GIT_PUBLISH-Beispiel");
        builder.AppendLine();
        builder.AppendLine("Dieser Request erstellt noch keinen Commit und keinen Push. Nach einer erfolgreichen Vorschau folgen zwei getrennte lokale Bestätigungen.");
        builder.AppendLine();
        builder.AppendLine("```text");
        AppendRequestHeader(builder, "GIT_PUBLISH", workspace);
        builder.AppendLine("FILES:");
        builder.AppendLine("src/Example.cs");
        builder.AppendLine("README.md");
        builder.AppendLine("COMMIT-MESSAGE: Kurze eindeutige Commit-Nachricht");
        builder.AppendLine("REMOTE: origin");
        builder.AppendLine("TARGET-BRANCH: feature/example");
        builder.AppendLine("OUTPUT: AUTO");
        builder.AppendLine("```");
    }

    private static void AppendProjectGuidance(StringBuilder builder, AssistantGuidance? guidance)
    {
        if (guidance?.HasProjectRules != true) return;
        builder.AppendLine();
        builder.AppendLine("## Verbindliche Entwicklungs-Guidance");
        builder.AppendLine();
        builder.AppendLine("Diese projektspezifischen Regeln sind für die aktuelle Operation verbindlich und ergänzen CORE und Operation Contract.");
        builder.AppendLine();
        builder.AppendLine(guidance.ProjectMarkdown);
    }

    private static string FormatOperationName(ChatOperationContract contract) => contract switch
    {
        ChatOperationContract.ReadCode => "READ_CODE",
        ChatOperationContract.ChangePackage => "CHANGE_PACKAGE",
        ChatOperationContract.SelfUpdate => "SELF_UPDATE",
        ChatOperationContract.ExecScript => "EXEC_SCRIPT",
        ChatOperationContract.GitDiagnostics => "GIT_DIAGNOSTICS",
        ChatOperationContract.GitPublish => "GIT_PUBLISH",
        _ => throw new ArgumentOutOfRangeException(nameof(contract), contract, null)
    };
}
