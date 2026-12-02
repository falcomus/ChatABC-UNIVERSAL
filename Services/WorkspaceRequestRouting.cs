using System.IO.Compression;
using System.Text.Json;
using ChatABC.Models;

namespace ChatABC.Services;

internal static class WorkspaceRequestRouting
{
    internal const string BootstrapKey = "BOOTSTRAP-ID";

    internal static string GetBootstrapId(string workspaceId) =>
        "CONNECT-" + WorkspaceInstanceLease.GetName("Bootstrap", workspaceId.Trim()).Split('.').Last()[..12];

    internal static string CreateBootstrapRequest(string workspaceId) =>
        "CHAT-ABC-REQUEST: PROJECT-OVERVIEW" + Environment.NewLine +
        BootstrapKey + ": " + GetBootstrapId(workspaceId);

    internal static bool OwnsScript(ScriptLaunchRequest request, WorkspaceProfile? workspace) =>
        workspace is not null && string.Equals(request.ExpectedWorkspaceId, workspace.WorkspaceId, StringComparison.OrdinalIgnoreCase);

    // Download events are shared by all processes too. This only selects the owner;
    // the existing package core still performs every security/preflight check.
    internal static bool OwnsPackage(string path, WorkspaceProfile workspace)
    {
        try
        {
            using var archive = ZipFile.OpenRead(path);
            var manifests = archive.Entries.Where(entry => entry.FullName == "manifest.json").ToArray();
            if (manifests.Length != 1 || manifests[0].Length > 1024 * 1024) return false;
            using var stream = manifests[0].Open();
            using var document = JsonDocument.Parse(stream);
            var ids = document.RootElement.EnumerateObject().Where(property => property.Name == "workspaceId").ToArray();
            return ids.Length == 1 && ids[0].Value.ValueKind == JsonValueKind.String &&
                   string.Equals(ids[0].Value.GetString(), workspace.WorkspaceId, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException)
        {
            return false;
        }
    }

    internal static void AppendContract(System.Text.StringBuilder builder, WorkspaceProfile? workspace)
    {
        builder.AppendLine("### Multi-Instance und Routing");
        builder.AppendLine();
        builder.AppendLine("- Ein Chat kann mehrere laufende Workspaces parallel kennen und verwenden, ohne Workspace-Wechsel in den Instanzen. Zuerst die verfügbaren Instanzen mit LIST-WORKSPACES ermitteln; danach jeden Lese- oder Schreibrequest über die gewählte WORKSPACE-ID adressieren.");
        builder.AppendLine("- LIST-WORKSPACES ist ein read-only Discovery-Request ohne Workspace-Adresse. Genau eine deterministisch gewählte lebende Instanz antwortet; eine OS-Sperre mit Clipboard-Sequenz verhindert konkurrierende oder verspätete doppelte Antworten. Nur aktive, gesperrte Workspaces mit OS-Handle und verifiziertem Prozessstart werden gemeldet; veraltete Einträge werden ignoriert.");
        builder.AppendLine("- Instanzen mit ausgeschaltetem Clipboard Bongo sind nicht als empfangsbereite Workspaces verfügbar und werden nicht zum Discovery-Antwortführer gewählt. Nach Einschalten sind sie wieder über ihre unveränderte Workspace-ID erreichbar.");
        builder.AppendLine("- Die Antwort CHAT-ABC-RESULT: WORKSPACES / STATUS: OK enthält COUNT und je WORKSPACE: die Felder INSTANCE-ID, WORKSPACE-ID, WORKSPACE-NAME, WORKSPACE-ROOT und PROCESS-ID. INSTANCE-ID identifiziert nur den laufenden Prozess technisch, niemals das fachliche Änderungsziel. Workspace-Namen sind reine Anzeigeinformation, keine Routingadresse.");
        builder.AppendLine("- LIST-WORKSPACES liefert diese vollständigen Discovery-Daten in ChatABC-Workspaces.md über denselben kompakten MD-/Datei-Handoff wie andere Chat-ABC-Ergebnisse. Nach Abschluss liegt nur die Markdown-Datei im Clipboard, nicht der vollständige Discovery-Rohtext. Im Chat die Datei einfügen und ihren Inhalt auswerten. PROCESSING bleibt ausschließlich ein vorübergehender Status.");
        builder.AppendLine("- Discovery beantwortet nur, welche Workspace-Instanzen laufen. Anschließend PROJECT-OVERVIEW mit der gewählten WORKSPACE-ID für den aktuellen Zustand dieses Workspace anfordern; Discovery ersetzt weder diese Klärung noch Operation Contracts.");
        builder.AppendLine("- Jeder discoverte Workspace darf auch Ziel bestehender mutierender Operationen sein. CHANGE_PACKAGE, SELF_UPDATE und EXEC_SCRIPT behalten sämtliche Workspace-, Freshness-, Target-, Preflight-, Backup-/Rollback- und Verification-Prüfungen. Keine Freigabe allein durch Discovery, keine Zielwahl nach Name, Reihenfolge oder zuletzt verwendetem Workspace und kein globaler Primary Workspace.");
        builder.AppendLine();
        builder.AppendLine("```text");
        builder.AppendLine("CHAT-ABC-REQUEST: LIST-WORKSPACES");
        builder.AppendLine("```");
        builder.AppendLine();
        builder.AppendLine("- Mehrere Chat-ABC-Instanzen dürfen gleichzeitig laufen. Jede verarbeitende Instanz besitzt genau einen aktiven Workspace; derselbe Workspace darf nur in einer Instanz aktiv sein.");
        builder.AppendLine("- Nach dem Bootstrap muss jeder workspacebezogene Clipboard-Request WORKSPACE-ID: <Workspace-ID> enthalten. Diese fachliche Workspace-ID bleibt die Routing- und Sicherheitsgrenze.");
        builder.AppendLine("- Mit Ausnahme des einmalig arbitrierten LIST-WORKSPACES werden fremde oder fehlend adressierte Requests vollständig still ignoriert: kein PROCESSING, keine Fehlerausgabe, kein Toast/Dialog, kein Pending- oder Busy-Zustand und keine Clipboard-Ausgabe. Routing erfolgt vor jeder Übernahme und fachlichen Verarbeitung.");
        builder.AppendLine("- Für den ersten PROJECT-OVERVIEW ohne bekannte Workspace-ID die Aktion „Verbindung kopieren“ oder den BOOTSTRAP-ID-Wert aus dem frisch kopierten Training der gewünschten Instanz verwenden. Der Wert bleibt für diese Workspace-Bindung stabil und ersetzt niemals die Workspace-ID.");
        builder.AppendLine("- Unadressierter PROJECT-OVERVIEW wird immer still ignoriert. BOOTSTRAP-ID ist ausschließlich für PROJECT-OVERVIEW zulässig; nach dessen Antwort WORKSPACE-ID verwenden. Mehrfache oder widersprüchliche Adressfelder werden ignoriert.");
        builder.AppendLine("- CHAT-ABC-EXEC-SCRIPT wird über ChatABC-WorkspaceId aus dem Skript vor Toast/Dialog geroutet; fremde Scripts bleiben still. In den ersten 80 Skriptzeilen muss jeder Zielheader genau einmal vorhanden sein. In der Zielinstanz werden Root und Branch vor dem Angebot sowie vor dem Start geprüft; beim Öffnen des Dialogs und beim Start werden die Header frisch gelesen. Ohne lesbaren eindeutigen Zielvertrag erfolgt keine Übernahme.");
        builder.AppendLine("- ActiveWorkspaceId im gemeinsamen Katalog ist nur ein Startvorschlag; der aktive Workspace und seine Sperre gehören der jeweiligen laufenden Instanz.");
        builder.AppendLine();
        builder.AppendLine("```text");
        builder.AppendLine(workspace is null
            ? "CHAT-ABC-REQUEST: PROJECT-OVERVIEW" + Environment.NewLine + BootstrapKey + ": <aus der gewünschten Instanz kopieren>"
            : CreateBootstrapRequest(workspace.WorkspaceId));
        builder.AppendLine("```");
        builder.AppendLine();
    }
}
