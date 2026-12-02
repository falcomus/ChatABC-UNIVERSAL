# Chat ABC · Entwicklungsübergabe & aktueller Arbeitsstand

**Stand:** 7. August 2026, ca. 16:10 Uhr
**Zweck:** Robuste Fortsetzung in einem neuen Chat, falls der aktuelle Chat zu groß, langsam oder unbrauchbar wird.
**Wichtig:** Dieses Dokument ist eine **Übergabe**, keine zweite Roadmap und keine technische Wahrheit für spätere Dateistände.

---

## 1. Quellenhierarchie

Für jede weitere Arbeit gilt:

1. Projektregeln
2. diese aktuelle Übergabe
3. neuester vollständiger VS2AI-/Chat-ABC-Export oder aktuelle vollständige Dateien
4. frische Git-Ausgaben
5. Masterplan für Ziel, Prioritäten und Produktvision

Ein Export ist nur für seinen Erstellungszeitpunkt verbindlich. Lokale Änderungen danach haben Vorrang.

Keine Änderungen auf Basis rekonstruierter oder alter Dateistände.

---

## 2. Aktuelle technische Basis

Repository:

`C:\Falkenstein\#EIGENE PROJEKTE\CHAT ABC - The Mini Bong`

Erwarteter Arbeitsbranch:

`codex/05-git-context-consistency`

Bekannte Basis aus den letzten Exporten:

`8b2635810aaf16cbf9029ebd09e61454f62a0794`

Solution:

`ChatABC.slnx`

Tests:

`ChatABC.Tests\ChatABC.Tests.csproj`

Debug-EXE:

`bin\Debug\net10.0-windows\ChatABC.exe`

Self-Test:

`ChatABC.exe --self-test`

### Vor jeder neuen Änderung erneut anfordern

```powershell
git status --short --branch
git branch -vv
git branch -r
git log --oneline --decorate --graph -20
git remote -v
git diff --stat
git diff
git diff --cached --stat
git diff --cached
```

Für kleinere Folgearbeiten genügen nach Absprache mindestens:

```powershell
git status --short --branch
git diff --stat
```

---

## 3. Arbeitsmodus

Keine fachlichen Änderungen direkt auf `main` oder `master`.

Normale Änderungsskripte dürfen niemals:

- committen
- mergen
- pushen
- Branches wechseln
- Branches löschen

Ein robustes Änderungsskript soll:

- Repository-Root prüfen
- Workspace-Ziel prüfen
- erwarteten Arbeitsbranch prüfen
- auf `main`/`master` abbrechen
- Backups aller geänderten Dateien erzeugen
- erwartete Blöcke exakt validieren
- nur vereinbarte Dateien ändern
- Debug bauen
- Release bauen
- Tests/Self-Test ausführen
- `git diff --check` ausführen
- bei Fehlern die eigenen Änderungen zurücknehmen
- die gebaute Debug-EXE direkt starten
- niemals `dotnet run` verwenden
- niemals automatisch committen oder pushen

### Denkmodus-Regel

Für normale Planung, UI-Fragen, Texte und kleine Änderungen genügt **Mittel**.

Bei PowerShell, Git-Konsolidierung, sicherheitskritischen Skripten, komplexer Fehlerdiagnose oder schwer rückgängig zu machenden Änderungen nach Möglichkeit **Hoch** verwenden.

> **PowerShell-Kasper aus der Box lassen → auf Hoch stellen. 🤡**

---

## 4. Wichtige bereits erledigte Stabilisierung

Der SEARCH-INDEX wurde bereits in einer zusammenhängenden Stabilisierung verbessert.

Erledigt:

1. `Services/FileIndexService.cs`
   - exaktes `.chatabc-backup` wird ausgeschlossen
   - `.chatabc-backup-*` bleibt ebenfalls ausgeschlossen

2. `.gitignore`
   - `.chatabc-backup*/`

3. `Services/ChatCapabilityManifestFormatter.cs`
   - kanonisches Training für Search Index:
     `CHAT-ABC-REQUEST: SEARCH-INDEX`
     `QUERY: CoconutView`

4. `ViewModels/MainViewModel.cs`
   - leere Search-Index-Abfragen werden abgewiesen
   - kein Dump des gesamten Workspace mehr

5. `Testing/Phase1SelfTest.cs`
   - Regressionstests für Parser, Backup-Filter und Capability-Manifest

6. `Services/ChatProtocolRequestParser.cs`
   - versteht zusätzlich zum kanonischen `QUERY:` auch die frühere Form `Suche nach:`

Die gemeinsame Stabilisierung lief laut Benutzer erfolgreich durch.

---

## 5. CoconutView

**Nicht weiter anfassen, solange nicht ausdrücklich verlangt.**

Die letzte UI-Runde war funktional lesbar, aber optisch nicht weiter zu optimieren. Keine neuen CoconutView-Mikrofixes auf eigene Initiative.

---

## 6. AGW-End-to-End-Test

Für den realen Workflow wurde ein frischer Dummy-Chat mit dem Workspace

`ADVENTURE GAME WIZARD V1.0`

getestet.

AGW-Zielvertrag beim Test:

- Workspace-ID: `ABC-1A36FEA7`
- Solution: `AGW.sln`
- Branch: `feature/test-foundation`
- Basis: `1aa9cc765d9e440e04a4de34ac1bb4cdf7d5d6da`

Testaufgabe:

> Im AGW-Editor soll unten rechts in der Statusleiste statt
> `AGW Editor`
> künftig
> `AGW Editor · Bongo-Test`
> stehen.
> Sonst nichts ändern.

### Was funktionierte

Der Dummy-Chat:

1. akzeptierte das Training
2. erkannte, dass aktuelle Dateien benötigt werden
3. forderte selbstständig einen `SEARCH-INDEX` an
4. wählte aus der Trefferliste sinnvoll `src/AGW.Editor.Wpf/MainWindow.xaml`
5. forderte diese Datei mit `CURRENT-FILES` vollständig an
6. fand darin die Zielstelle
7. erzeugte danach eine Änderung

Damit funktioniert der prinzipielle End-to-End-Weg bereits:

**Training → Suche → aktuelle Datei → Änderung → Rückweg**

---

## 7. E2E-Funde / echte Produktlücken

### 7.1 SEARCH-INDEX-Semantik ist im Training zu unklar

Der Dummy fragte:

```text
CHAT-ABC-REQUEST: SEARCH-INDEX
QUERY: AGW Editor
```

Er behandelte SEARCH-INDEX sinngemäß wie eine **Inhaltssuche**.

Tatsächlich durchsucht Chat ABC derzeit **Dateipfade / Dateinamen**, nicht Dateiinhalte.

Darum lieferte `AGW Editor` praktisch den gesamten Bereich `src/AGW.Editor.Wpf/...`.

**Folgerung:** Das Training muss ausdrücklich erklären:

> SEARCH-INDEX durchsucht relative Pfade und Dateinamen, keine Dateiinhalte.

---

### 7.2 Workspace-Widerspruch wird semantisch noch nicht stark genug erkannt

Bei einem früheren Test war versehentlich der Chat-ABC-Workspace aktiv, obwohl die Aufgabe sprachlich eindeutig den AGW-Editor betraf.

Der trainierte Chat stoppte nicht, sondern suchte einfach im falschen Workspace.

**Folgerung:** Der Capability-Handshake muss nicht nur harte Workspace-ID-/Root-Widersprüche erklären, sondern auch:

> Wenn die Benutzeraufgabe offensichtlich ein anderes Projekt oder Produkt nennt als der aktive Workspace, stoppen und Workspace klären.

---

### 7.3 Der Dummy lieferte zunächst eine geänderte Quelldatei

Nach Erhalt von `MainWindow.xaml` erzeugte der Dummy eine komplette geänderte `MainWindow.xaml`.

Die sichtbare Änderung war korrekt, aber die Datei unterschied sich technisch auch durch Zeilenenden.

Damit war die Aussage „sonst keine Änderung“ nicht zuverlässig.

**Folgerung:** Der trainierte Chat soll für Änderungen bevorzugt einen von Chat ABC kontrollierbaren Rückweg liefern:

- Unified Diff / Patch
- oder robustes PowerShell-Änderungsskript

Und er muss Encoding, BOM und Zeilenenden erhalten.

---

### 7.4 Das nachträglich angeforderte PowerShell-Skript war nur teilweise sicher

Der Dummy erzeugte danach ein `.ps1`, das:

- den bekannten SHA-256 der Ausgangsdatei nutzte
- genau einen Treffer erwartete
- bytebasiert nur die Zielstelle ersetzte
- dadurch Encoding/BOM/Zeilenenden grundsätzlich besser schützte

Aber es fehlten zentrale Chat-ABC-Sicherheitsregeln:

- kein vollständiger Repository-/Root-Check
- kein erwarteter Branch-Check
- keine Workspace-ID-Prüfung
- kein Backup
- kein vollständiges Rollback bei späterem Fehler
- kein Debug-Build
- kein Release-Build
- keine Tests
- kein `git diff --check`
- kein Start der gebauten Debug-EXE

**Folgerung:** Diese Regeln müssen Teil des Trainings bzw. der erweiterten Capability-Schicht werden.

---

## 8. Umgesetzte Trainingsarchitektur

Das Training ist jetzt **gestuft** aufgebaut, nicht mehr als ein riesiger Universalprompt.

Die Capability-Schule wurde mit dem MASTER-Skript `ChatABC-Capability-Schule-MASTER.ps1` umgesetzt und laut Skript vollständig mit Debug, Release, Tests/Self-Test und `git diff --check` verifiziert.

Manuell geprüft wurden anschließend alle drei Stufen mit dem AGW-Workspace.

### Stufe 1 · BASIC / Ape School 🐒

Für jeden neuen Chat.

Der Chat lernt nur das notwendige Fundament:

- aktiven Workspace respektieren
- Workspace-ID, Root, Branch, Commit ernst nehmen
- bei Widerspruch stoppen
- keine fehlenden Dateiinhalte erfinden
- aktuelle vollständige Dateien anfordern
- `SEARCH-INDEX`
- `CURRENT-FILES`
- möglichst kleine notwendige Dateimenge anfordern
- SEARCH-INDEX sucht **Pfade/Dateinamen**, nicht Dateiinhalte
- Advanced- und Expert-Capabilities existieren

Ziel:

> Ein frisch gestarteter Chat fällt nicht vom Baum.

---

### Stufe 2 · ADVANCED / Banana Academy 🍌

Nur bei Bedarf anfordern.

Im manuellen Test wurde `CHAT-ABC-REQUEST: ADVANCED-CAPABILITIES` korrekt erkannt und als ADVANCED-Capability-Block ausgegeben.

Themen:

- Solution / Project Overview
- Git Changes
- Full Snapshot
- Changes Since Snapshot / Delta
- Build-Berichte
- Test-Berichte
- Patch-Rückweg
- Exec-Script-Rückweg
- Output-Größen und Artefaktarten
- wann welche Capability sinnvoll ist

---

### Stufe 3 · EXPERT / Coconut Black Belt 🥥🥷

Für ausgebuffte Chats.

Im manuellen Test wurde `CHAT-ABC-REQUEST: EXPERT-CAPABILITIES` korrekt erkannt. EXPERT benennt ausdrücklich die aktuelle Grenze: Typ-, Klassen-, Methoden- und Symbolindex sind in Capability-Version 3 noch **nicht** verfügbar und dürfen nicht erfunden werden.

Spätere Themen:

- Typindex
- Klassenindex
- Methodenindex
- gezielte Navigation nach Symbolen
- Snapshot-Baselines
- Abhängigkeits-/Referenzhinweise
- Kontextplanung statt Dateiraten
- Sessions / Request-IDs / Zielverträge
- vollständige robuste Skriptregeln
- tieferer Workspace-/Baseline-Schutz

Beispiel-Ziel:

> „Dort gibt es `CopySearchIndexAsync`, also fordere gezielt die Datei an, die dieses Symbol enthält.“

---

## 9. Grundprinzip des Capability-Handshakes

Nicht jedem Chat sofort die komplette Bibel geben.

Umgesetztes Prinzip:

```text
CHAT-ABC-CAPABILITIES: 3
Training-Level: BASIC
Advanced-Capabilities: available
Expert-Capabilities: available
```

Der BASIC-Block erklärt dem Chat, dass er bei Bedarf weitere Fähigkeiten anfordern kann.

Produktregel:

> **So wenig Training wie nötig, so viel Capability wie die Aufgabe verlangt.**

---

## 10. Capability-Schule · Umsetzung und manuelle Abnahme

Die Capability-Handshake-Phase ist umgesetzt.

Erreicht:

1. BASIC / ADVANCED / EXPERT sind als echte Capability-Stufen vorhanden.
2. SEARCH-INDEX wird ausdrücklich als Pfad-/Dateinamensuche erklärt.
3. Offensichtliche semantische Workspace-/Projektwidersprüche werden zur Stop-Regel.
4. Vor Patch oder Änderungsskript soll der Chat ADVANCED anfordern.
5. Kleine Änderungen sollen bevorzugt als gezielter Patch zurückkommen.
6. Encoding, BOM und Zeilenenden werden als bestehender Vertrag geschützt.
7. ADVANCED enthält den vollständigen Sicherheitsvertrag für robuste Änderungsskripte.
8. EXPERT behauptet keine noch nicht vorhandene Symbol-/Methodensuche.
9. Regressionstests/Self-Test wurden im MASTER-Lauf verifiziert.

Bekannter kleiner Schönheitsfehler für eine spätere Sammelpolitur:

- `PROJECT-OVERVIEW` ist im BASIC-Ablauf sinnvoll nutzbar, wird in der Capability-Kurzbeschreibung aber zugleich ADVANCED zugeordnet. Kein Funktionsfehler und kein Anlass für einen Mikrofix.

---

## 11. Zweiter AGW-End-to-End-Test · erfolgreich abgeschlossen

Nach Umsetzung der Capability-Schule wurde ein **komplett neuer Dummy-Chat** mit AGW erneut von Null trainiert.

Testaufgabe blieb absichtlich dieselbe:

> `AGW Editor` → `AGW Editor · Bongo-Test`

Der Ablauf funktionierte diesmal weitgehend selbstständig:

1. Neuer Chat erhielt nur BASIC.
2. Der Chat erkannte die Änderungsaufgabe und forderte selbstständig `ADVANCED-CAPABILITIES` an.
3. Nach ADVANCED forderte er selbstständig `PROJECT-OVERVIEW` an.
4. Aus der Projektübersicht identifizierte er `src/AGW.Editor.Wpf/MainWindow.xaml` als plausiblen Kandidaten.
5. Er forderte exakt diese Datei mit `CURRENT-FILES` und `OUTPUT: MARKDOWN` an.
6. Chat ABC lieferte die aktuelle vollständige Datei mit Workspace-Zielvertrag und SHA-256.
7. Der Dummy erzeugte einen minimalen Unified Diff statt einer komplett neu geschriebenen Quelldatei.
8. Der **erste Patch war syntaktisch fehlerhaft** (`@@ -412,7 +412,7 @@` bei tatsächlich 6 Zeilen).
9. Patch Bongo lehnte ihn korrekt mit `error: corrupt patch at line 11` ab.
10. Der Patch-Bericht wurde unverändert an den Dummy zurückgegeben.
11. Der Dummy diagnostizierte seinen falschen Hunk-Count selbst und erzeugte `@@ -412,6 +412,6 @@`.
12. Chat ABC prüfte den korrigierten Patch erfolgreich: 1 Datei, +1/-1, bereit zum Anwenden.
13. Der Benutzer bestätigte die Anwendung.
14. Patch Bongo änderte exakt `MainWindow.xaml`.
15. AGW wurde manuell gestartet; die Statusleiste zeigte sichtbar `AGW Editor · Bongo-Test`.
16. Anschließend wurde `Letzten Patch zurücknehmen` getestet.
17. Patch Bongo nahm die Änderung mit `git apply -R` sauber zurück.
18. AGW zeigte wieder `AGW Editor`.

### Ergebnis

Der zentrale Roundtrip ist damit real manuell bewiesen:

```text
BASIC
→ ADVANCED
→ PROJECT-OVERVIEW
→ CURRENT-FILES
→ gezielter Unified Diff
→ fehlerhaften Patch sicher ablehnen
→ Chat korrigiert sich selbst
→ Patch prüfen
→ Benutzer bestätigt
→ anwenden
→ sichtbares Ergebnis
→ rückgängig machen
```

Das ist der bisher stärkste praktische Nachweis, dass Chat ABC als lokale Brücke zwischen Chat und realem Repository funktioniert.

### Wichtiges Sicherheitsdetail

Der AGW-Working-Tree war beim zweiten Test bereits **unrein** durch andere laufende AGW-/SKIA-Arbeiten. Chat ABC prüfte und wendete trotzdem nur den einen Patch auf `MainWindow.xaml` an; die fremden Änderungen blieben außerhalb des Tests.

### Neue UX-Erkenntnis

Der technische Ablauf funktioniert, ist für einen Menschen aber noch deutlich zu fenster- und chatlastig. Im realen Test waren gleichzeitig mehrere Chats, zwei Visual Studios, zwei PowerShells und Chat ABC im Spiel.

Langfristiges UX-Ziel:

> **Ein Arbeitschat. Ein aktiver Workspace. Chat ABC regelt Transport, Sicherheitskontrollen und Rückweg, ohne dass der Benutzer geistig zwischen mehreren Bongos jonglieren muss.**

---

## 12. Nächste große Etappe: Solution Bongo als VS2AI-Nachfolger

Der bestehende Plan sieht bereits vor:

1. Solution Overview
2. Full Solution Snapshot
3. Changes Since Snapshot / Delta

Diese Richtung bleibt.

Neue Erkenntnisse aus den großen VS2AI-Exporten:

- Ein starker Index am Anfang macht selbst sehr große Exporte für einen Chat deutlich navigierbarer.
- Der frische VS2AI-Export vom 7. August 2026 enthält weiterhin `.chatabc-backup/...` im Export. Chat ABCs eigener `FileIndexService` schließt diese Backup-Verzeichnisse bereits aus. Für den späteren eigenen Full Snapshot soll dieses bessere Verhalten beibehalten werden.

Ein Full Snapshot soll möglichst oben starke Navigation enthalten:

```text
PROJECT MAP
FILE INDEX
TYPE / CLASS / METHOD INDEX
FULL FILES
```

Dadurch darf der Snapshot groß sein, bleibt aber für einen Chat navigierbar.

---

## 13. VS2AI mit VS2AI untersuchen 🤪

Geplante spätere Aktion:

Den **VS2AI-Quellcode selbst als VS2AI-Export** bereitstellen.

Ziel:

Nicht VS2AI blind kopieren, sondern analysieren:

- Wie erkennt es Solution/Projekt?
- Welche Filter/Ausschlüsse verwendet es?
- Wie baut es Exportstruktur und Dateigrenzen?
- Welche Projektmetadaten extrahiert es?
- Welche Teile sind gut?
- Welche Teile sind historischer Ballast?
- Was lässt sich sauber in Chat ABC integrieren?

Danach soll Chat ABC die nützliche VS2AI-Funktionalität selbst übernehmen.

---

## 14. Danach: intelligente Code-Navigation

Nach stabilem Full Snapshot und Capability-System:

- Typindex
- Klassenindex
- Methodenindex
- Symbolsuche
- später Referenzen / Abhängigkeiten / Tests / WPF-Beziehungen

Dann soll ein Chat nicht nur Dateien finden, sondern gezielt Code-Strukturen navigieren können.

---

## 15. Danach: Rückweg komplett glätten

Langfristiger Glückspfad:

> Chat schlägt Änderung vor
> → Chat ABC erkennt Ziel und Format
> → zeigt Risiken und Zielvertrag
> → Benutzer bestätigt
> → Änderung wird angewendet
> → Debug/Release
> → Tests
> → `git diff --check`
> → Debug-App startet
> → Ergebnis kann wieder in den Chat zurückgegeben werden

Der Benutzer soll PowerShell nicht mehr lesen **müssen**, sondern nur noch lesen **können**.

---

## 16. Größere spätere Bereiche bleiben erhalten

Nicht vergessen, aber derzeit nicht vorziehen:

- ProjectHub / Hierax Bridge
- Work Package / Result Package
- Development Session
- WorkspaceKey
- tiefere Roslyn-/WPF-Analyse
- History
- Integrationen
- CLI / URL-Protokoll
- Produktreife

Erst den Kernweg zuverlässig machen.

---

## 17. Umgang mit dem Masterplan

Der Masterplan bleibt die langfristige Produkt- und Roadmap-Quelle.

Diese Übergabe enthält dagegen:

- aktuellen Entwicklungsstand
- jüngste Testergebnisse
- konkrete E2E-Funde
- unmittelbare nächste Phase
- offene technische Risiken
- Fortsetzungswissen für einen neuen Chat

Empfehlung:

**Nicht den kompletten Inhalt dieser Übergabe in den Masterplan kippen.**

Stattdessen später im Masterplan nur die stabilen Produktentscheidungen nachziehen:

- gestuftes Capability-Training BASIC / ADVANCED / EXPERT
- klarer SEARCH-INDEX-Vertrag
- navigierbarer Full Snapshot mit Datei-/Typ-/Methodenindex
- bevorzugter kontrollierter Änderungsrückweg

Die volatilen Testdetails bleiben in dieser Übergabe.

---

## 18. Was ein neuer Chat als Erstes tun soll

1. Diese Übergabe lesen.
2. Projektregeln lesen.
3. neuesten vollständigen VS2AI-/Chat-ABC-Export lesen.
4. frische Git-Bestandsaufnahme anfordern bzw. prüfen.
5. keine Änderung auf Basis alter rekonstruierten Dateien.
6. Die Capability-Schule als **erledigt und manuell E2E-geprüft** behandeln.
7. Als nächste große Phase **Solution Bongo / navigierbarer Full Snapshot / VS2AI-Nachfolger** analysieren und planen.
8. Typ-/Klassen-/Methodenindex zunächst als geplante EXPERT-Erweiterung behandeln, nicht als bereits vorhandene Fähigkeit.
9. Erst nach Benutzerbestätigung ändern.

---

## 19. Kurzformel

Aktueller Stand:

> **Der komplette Bongo-Roundtrip ist praktisch bewiesen: Chat trainieren, Kontext anfordern, Patch prüfen, anwenden, sichtbar testen und wieder zurücknehmen.**

Expeditionsstand:

> **Kairo und der Nil liegen hinter uns; der Tanganjikasee wurde erfolgreich überquert und die Fähre fährt auch rückwärts.**

Nächster Entwicklungsschritt:

> **Solution Bongo zum navigierbaren VS2AI-Nachfolger ausbauen.**

Danach:

> **Typ-/Klassen-/Methodenindex und intelligentere Code-Navigation.**

Langfristiges Ziel:

> **Weniger Zweistein-Gehirnakrobatik, mehr echtes Bingo Bongo.** 🐒🍌🥥😂
