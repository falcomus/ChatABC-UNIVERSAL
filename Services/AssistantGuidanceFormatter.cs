using System.Text;
using ChatABC.Models;

namespace ChatABC.Services;

public static class AssistantGuidanceFormatter
{
    public static string FormatCompact(AssistantGuidance guidance)
    {
        ArgumentNullException.ThrowIfNull(guidance);

        var builder = new StringBuilder();
        builder.AppendLine("## Verbindliche Entwicklungs-Guidance");
        builder.AppendLine();
        builder.AppendLine($"- Profil: `{guidance.ProfileId}/{guidance.ProfileVersion}`");
        builder.AppendLine($"- SHA-256: `{guidance.ProfileHash}`");
        builder.AppendLine($"- Projektregeln: {(guidance.HasProjectRules ? "vorhanden" : "keine")}");
        builder.AppendLine();
        builder.AppendLine("> Arbeite nur mit aktuellen vollständigen Dateien und frischen Ausgaben. Git-Zustände wie Branch, HEAD, Working Tree, Staging Area, Remote oder Deltas nur aus einer frischen passenden Git-Ausgabe als aktuell behandeln; sonst ausdrücklich als letzten bekannten Stand kennzeichnen.");
        builder.AppendLine("> Schütze bestehende Verträge und Dateiformate: keine erfundenen Dateiinhalte, keine stillen API-/Persistenzänderungen; Encoding, BOM und Zeilenenden bestehender Dateien erhalten.");
        builder.AppendLine("> Für anwendbare Änderungen bevorzugt einen gezielten Patch oder ein robustes Änderungsskript statt einer komplett neu geschriebenen Quelldatei liefern.");
        builder.AppendLine("> Änderungsskripte: Ziel/Branch prüfen, Backup und Rollback, Debug/Release, relevante Tests/Selbsttest und `git diff --check`; keine automatischen Git-Mutationen.");
        builder.AppendLine("> Chat-ABC-Arbeitsantworten standardmäßig knapp halten: bekannte Regeln nicht vollständig wiederholen; nur Verständnis, relevante Abweichungen und den nächsten konkreten Schritt nennen. Nur ausführlicher werden, wenn Aufgabe, Analyse oder ausdrücklich gewünschte Erklärung mehr Tiefe benötigt.");
        return builder.ToString().TrimEnd();
    }

    public static string FormatProjectRules()
    {
        var builder = new StringBuilder();
        builder.AppendLine("# Chat ABC · Verbindliche Projektregeln");
        builder.AppendLine();
        builder.AppendLine("Diese Regeln gelten für Entwicklungsaufgaben verbindlich, sofern der Benutzer für die konkrete Aufgabe nichts anderes vorgibt.");
        builder.AppendLine();
        builder.AppendLine("## 1. Arbeitsstil");
        builder.AppendLine();
        builder.AppendLine("- Sauber, pragmatisch und wartbar programmieren wie ein erfahrener Entwickler; keine unnötigen Schnörkel und keine Cleverness um ihrer selbst willen.");
        builder.AppendLine("- Die kleinste vollständige Lösung bevorzugen. Keine Architektur, Abstraktion oder Erweiterbarkeit auf Vorrat bauen.");
        builder.AppendLine("- Vorhandene Architektur, Namenskonventionen, Services, Modelle und Hilfen zuerst nutzen, bevor neue Strukturen eingeführt werden.");
        builder.AppendLine("- Verständlichkeit hat Vorrang vor Kürze. Code soll ohne Rätselraten lesbar sein.");
        builder.AppendLine();
        builder.AppendLine("## 2. OOP und Verantwortlichkeiten");
        builder.AppendLine();
        builder.AppendLine("- Objektorientierte Verantwortlichkeiten sauber trennen. Eine Klasse soll einen klaren fachlichen oder technischen Zweck haben.");
        builder.AppendLine("- Single Responsibility ernst nehmen: Klassen nicht zu Sammelbecken für UI, Dateizugriff, Git, Prozesse, Parsing und Fachlogik aufblasen.");
        builder.AppendLine("- Große oder fachlich gemischte Methoden rechtzeitig in passende Methoden, Services, Handler oder Modelle auslagern.");
        builder.AppendLine("- Keine GOD-Klassen. Wenn eine Klasse immer mehr unabhängige Services, Commands, Zustände oder fachfremde Aufgaben sammelt, vor weiterer Erweiterung Verantwortlichkeiten herauslösen.");
        builder.AppendLine("- Vererbung nur verwenden, wenn eine echte Ist-ein-Beziehung besteht; ansonsten Komposition bevorzugen.");
        builder.AppendLine();
        builder.AppendLine("## 3. Verzweigungen und Handler");
        builder.AppendLine();
        builder.AppendLine("- Keine immer weiter wachsenden Monster-`switch`- oder `if/else`-Kaskaden für fachlich eigenständige Operationen.");
        builder.AppendLine("- Wenn mehrere Fälle jeweils eigenes Verhalten, eigene Validierung oder eigene Abhängigkeiten besitzen, geeignete Handler/Services/Commands verwenden.");
        builder.AppendLine("- Kleine lokale `switch`-Ausdrücke für reine Auswahl oder Zuordnung sind völlig in Ordnung. Nicht reflexartig abstrahieren.");
        builder.AppendLine();
        builder.AppendLine("## 4. Schichten und Seiteneffekte");
        builder.AppendLine();
        builder.AppendLine("- UI/ViewModel, Fachlogik, Dateisystem, Git/Prozesse, Parsing und Formatierung möglichst klar voneinander trennen.");
        builder.AppendLine("- Seiteneffekte sichtbar und kontrolliert halten. Eine Methode soll nicht nebenbei Dateien, Git-Zustand oder Persistenz verändern, wenn ihr Vertrag das nicht erwarten lässt.");
        builder.AppendLine("- Public API, Persistenz, Serialisierung und Dateiformate nur bewusst und nach ausdrücklicher Freigabe ändern.");
        builder.AppendLine();
        builder.AppendLine("## 5. Abhängigkeiten und Wiederverwendung");
        builder.AppendLine();
        builder.AppendLine("- Keine neue Dependency, wenn die vorhandene Plattform oder bestehender Projektcode die Aufgabe sauber lösen kann.");
        builder.AppendLine("- Duplikate vermeiden, aber nicht jede ähnliche Zeile zwanghaft abstrahieren. Erst abstrahieren, wenn eine echte gemeinsame Verantwortung erkennbar ist.");
        builder.AppendLine("- Keine Parallelarchitektur neben einer bereits vorhandenen Lösung aufbauen.");
        builder.AppendLine();
        builder.AppendLine("## 6. Größen- und Qualitätswarnzeichen");
        builder.AppendLine();
        builder.AppendLine("- Wachsende Dateien, sehr lange Methoden, viele unabhängige private Felder, zahlreiche Commands oder ständig neue Fallunterscheidungen sind Warnzeichen, keine Erfolgsmetriken.");
        builder.AppendLine("- Vor dem nächsten Anbau prüfen, ob die Datei noch eine zusammenhängende Verantwortung besitzt. Falls nein: zuerst sinnvoll auslagern.");
        builder.AppendLine("- Neue Funktionalität nicht einfach an die größte vorhandene Datei hängen, nur weil sie bequem erreichbar ist.");
        builder.AppendLine();
        builder.AppendLine("## 7. Fehler und Tests");
        builder.AppendLine();
        builder.AppendLine("- Fehlerzustände ausdrücklich behandeln und verständlich melden; keine still geschluckten Ausnahmen.");
        builder.AppendLine("- Neue fachliche Regeln, Parserpfade und relevante Fehlerfälle mit Tests absichern.");
        builder.AppendLine("- Nach Änderungen Debug und Release bauen, relevante Tests/Selbsttests ausführen und `git diff --check` prüfen.");
        builder.AppendLine();
        builder.AppendLine("## 8. Änderung vorhandenen Codes");
        builder.AppendLine();
        builder.AppendLine("- Nur mit aktuellen vollständigen Dateien oder einem frischen passenden Diff arbeiten; Dateiinhalte niemals rekonstruieren.");
        builder.AppendLine("- Bestehenden Code gezielt ändern statt komplette Dateien ohne Not neu zu schreiben.");
        builder.AppendLine("- Nichts entfernen oder umbenennen, nur um den neuen Code einfacher unterzubringen, sofern das nicht ausdrücklich vereinbart wurde.");
        builder.AppendLine("- Bei einem bestehenden Architekturproblem nicht blind weiter anbauen: Problem benennen und eine kleine, schrittweise Auslagerung vorschlagen.");
        builder.AppendLine();
        builder.AppendLine("## Architektur-Warnsignal");
        builder.AppendLine();
        builder.AppendLine("> Wenn eine Klasse immer mehr unrelated Services injiziert, ständig neue Commands bekommt, sehr viele Zustände verwaltet oder lange `switch`-/`if`-Kaskaden nach Operationstyp enthält, nicht einfach weiter anbauen. Zuerst die Verantwortlichkeiten identifizieren und passende Teile schrittweise auslagern.");
        return builder.ToString().TrimEnd();
    }

    public static string FormatFull(AssistantGuidance guidance)
    {
        ArgumentNullException.ThrowIfNull(guidance);

        var builder = new StringBuilder();
        builder.AppendLine("## Vollständige Entwicklungs-Guidance");
        builder.AppendLine();
        builder.AppendLine($"- Profil: `{guidance.ProfileId}/{guidance.ProfileVersion}`");
        builder.AppendLine($"- SHA-256: `{guidance.ProfileHash}`");
        builder.AppendLine($"- Projektregeln: {(guidance.HasProjectRules ? "vorhanden" : "keine")}");
        builder.AppendLine();
        builder.AppendLine(guidance.CombinedMarkdown);
        return builder.ToString().TrimEnd();
    }
}
