# Chat ABC

## Priorisierter Masterplan · einzige verbindliche Markdown-Leitfassung

*As easy as One, Two, Three*

**Stand der Leitfassung:** 3. August 2026  
**Einzige aktive Planquelle:** diese Markdown-Datei  
**Historische, vollständig integrierte Basis:** `ChatABC - Priorisierter-Masterplan.docx`  
**SHA-256 der integrierten Word-Basis:** `ecba195e3e3d3dc46e97682cb76877a0b23d9e475ab636439647474fcfb4313b`

> **Single Source of Truth:** Diese Datei enthält die vollständige Word-Basis, die verbindlichen Fortschreibungen aus den Umbau-Chats, die ProjectHub-/Projektplanungsintegration, die aktuelle Umsetzungsreihenfolge, alle bekannten UX- und Sicherheitsmerker sowie das Making Of. Nach manueller Gegenprobe darf die alte DOCX-Fassung archiviert oder gelöscht werden. Neue Produkt- und Roadmap-Entscheidungen werden nur noch in dieser Markdown-Datei fortgeschrieben.

> **Technische Wahrheit:** Für den tatsächlichen Code- und Git-Stand gelten weiterhin die aktuellen Projektregeln sowie die neuesten vollständigen Dateien beziehungsweise der neueste VS2AI-/Chat-ABC-Export. Dieser Masterplan beschreibt Ziel, Priorität, Sicherheitsgrenzen und Abnahmekriterien; er ersetzt keine frische technische Bestandsaufnahme.

> **Aufbau:** Teil A bewahrt die frühere Word-Fassung vollständig in Markdown. Teil B enthält alle jüngeren, bei Widerspruch vorrangigen Entscheidungen. Tabellen und Listen wurden in Markdown übertragen; das seitengebundene Word-Layout ist naturgemäß nicht Bestandteil des Markdown-Formats.

---

# Teil A · Vollständige Word-Basis

<!-- BEGIN WORD-BASIS: Inhalt unverändert, Format nach Markdown konvertiert -->

**Chat ABC**

**Priorisierter Masterplan · Vollständige Ersatzfassung**

*As easy as One, Two, Three*

Alles aus dem Gesamt-Masterplan bleibt enthalten. Die Umsetzung wird nach täglichem Nutzwert, Risiko und Abhängigkeiten sortiert.

Ape kopiert. Banana fühlt sich gut an. Clipboard Bongo liefert. Coconut erledigt die Arbeit. 🐒🍌🥥

| **Status**            | **Bedeutung**                                                                                                        |
|-----------------------|----------------------------------------------------------------------------------------------------------------------|
| Aktives Plan-Dokument | Diese Fassung ersetzt den alten Gesamt-Masterplan als aktive Aufgaben- und Umsetzungsquelle.                         |
| Alter Masterplan      | Inhaltlich integriert. Nach manueller Gegenprobe kann er aus der aktiven Codex-Zone entfernt oder archiviert werden. |
| Mini-Masterplan       | Als Umsetzungsfilter integriert: erst täglich nützliche Kernabläufe, danach schrittweise Ausbau.                     |
| Wichtig für Codex     | Bei Widerspruch gilt dieses Dokument. Keine zusätzliche Arbeit aus alten Plänen ableiten.                            |

# 0. Warum diese Fassung existiert

Der ursprüngliche Gesamt-Masterplan enthält die vollständige Produktvision. Der Mini-Masterplan reduziert die erste Produktlinie. Diese neue Fassung löst den Widerspruch auf: Nichts wird verworfen, aber alles wird in eine Reihenfolge gebracht, bei der jeder Zwischenschritt schon echten Nutzen liefert.

Das Ergebnis ist kein kleineres Produkt, sondern ein geordneter Produktweg: erst der direkte Kontextgewinn, dann Clipboard-Automatik, dann Git-Diff-Kontext, dann Patch, Build, Test, Execution, intelligente Analyse, Integrationen und Produktreife.

- Kein Feature aus dem Gesamt-Masterplan wird gestrichen.

- Komfortfunktionen werden nicht verboten, sondern auf die richtige Stufe gesetzt.

- Sicherheitskritische Funktionen erscheinen früh genug, aber immer hinter klaren Prüftoren.

- Jede Stufe muss für sich allein nützlich sein, damit Chat ABC jeden guten Tag ein Stück besser wird.

# 1. Verbindliche Steuerungsregel

Der alte Plan fragte: Was kann Chat ABC irgendwann alles? Diese Fassung fragt zusätzlich: Was lohnt sich zuerst?

| **Regel**                                                          | **Konsequenz**                                                                                     |
|--------------------------------------------------------------------|----------------------------------------------------------------------------------------------------|
| Täglicher Nutzwert zuerst                                          | Zuerst Funktionen, die Claus und Codex sofort in echten Chats entlasten.                           |
| Risiko staffeln                                                    | Lesen und Kopieren vor Anwenden; Prüfen vor Ausführen; sichtbare Bestätigung vor jeder Änderung.   |
| Ein Workflow, ein Ergebnis                                         | Eine Aktion erzeugt genau einen klaren Kontext, Patch-Vorgang, Prüfbericht oder Execution-Vorgang. |
| Ctrl+V ist ein Befehl                                              | Eingefügter oder beobachteter Inhalt wird erkannt und in den passenden Workflow geleitet.          |
| Der Chat schlägt vor, Chat ABC validiert, der Benutzer entscheidet | Keine heimlichen Aktionen, keine automatische Freigabe sensibler oder gefährlicher Vorgänge.       |
| Vision bleibt vollständig                                          | Zurückgestellt bedeutet: später eingeordnet, nicht gestrichen.                                     |

# 2. Priorisierte Lebzeit-Roadmap

Die folgenden Stufen ersetzen die alte lineare Monster-Reihenfolge. Sie enthalten alle großen Featurebereiche, aber bauen sie nach Nutzen und Abhängigkeit auf.

| **Stufe** | **Name**                                   | **Inhalt**                                                                                 | **Warum hier?**             |
|-----------|--------------------------------------------|--------------------------------------------------------------------------------------------|-----------------------------|
| 0         | Fundament und Produktidentität             | Shell, Navigation, Workspace-Basis, Designprinzipien, Tests, Sicherheitsgrundsätze.        | Sofort stabilisieren        |
| 1         | Context Bongo                              | Dateianforderung erkennen, Dateien auswählen, Kontext in Zwischenablage, VS2AI-Ersatz.     | Höchster Alltagsnutzen      |
| 2         | Clipboard Bongo                            | Aktivierbarer Clipboard-Modus: Copy im Chat, Kontext bereit, Paste im Chat.                | Produktmagie/Killerfunktion |
| 3         | Diff Bongo / Git-Kontext                   | Aktuelle Änderungen, Branch, Commit, Status, Diff und geänderte Dateien für Chat kopieren. | Codex-Kontrolle             |
| 4         | Patch Bongo                                | Unified Diff erkennen, Vorschau, Pfad-/Baseline-Prüfung, anwenden, zurücknehmen.           | Sicherer Rückweg            |
| 5         | Build/Test Bongo                           | Build/Test starten, abbrechen, strukturierte Fehler, Bericht für Chat.                     | Verifikation                |
| 6         | Execution / AutoScript                     | Kontrollierte Aktionen und Exec Script light mit sichtbarer Freigabe.                      | Komfort mit Helm            |
| 7         | ChatABC-Protokoll und intelligente Analyse | ChatABC/1.0, JSON-Requests, Roslyn, WPF-Abhängigkeiten, Symbole.                           | Intelligenz                 |
| 8         | History, Persistenz und Performance        | OperationStore, WorkspaceStore, JSON/SQLite-Pfad, Caching, Lazy Loading.                   | Produktfestigkeit           |
| 9         | Integrationen und Komfort                  | CLI, URL-Protokoll, Explorer, VS/Rider-Bridge, Tray, Plugin-System.                        | Ökosystem                   |
| 10        | Produktreife und Vermarktung               | Installer, Dokumentation, Themes, Firmenmodus, Humor optional.                             | Freigabe                    |

# 3. Vollständigkeits-Matrix: Alter Masterplan → neue Stelle

Diese Matrix ist die zentrale Löschbremse für den alten Plan: Jedes alte Hauptkapitel ist hier einer neuen Stufe zugeordnet und im Dokument danach inhaltlich wieder enthalten.

| **Alt** | **Kapitel**                      | **Neue Stelle**                         |
|---------|----------------------------------|-----------------------------------------|
| 1       | Produktvision                    | Produktkern und Leitbild                |
| 2       | Markenidee: Ape, Banana, Coconut | Produktkern und Leitbild                |
| 3       | One-Two-Three-Prinzip            | Produktkern und Leitbild                |
| 4       | Das magische Kernerlebnis        | Stufe 1 · Context Bongo                 |
| 5       | Kernversprechen                  | Produktkern und Leitbild                |
| 6       | Funktionsbereiche                | Stufe 0 · Fundament                     |
| 7       | Dashboard                        | Stufe 0 · Fundament                     |
| 8       | Workspace-Konzept                | Stufe 1 · Context Bongo                 |
| 9       | Solution- und Repository-Analyse | Stufe 1 · Context Bongo                 |
| 10      | MSBuild-Integration              | Stufe 1 · Context Bongo                 |
| 11      | CheckTreeView                    | Stufe 1 · Context Bongo                 |
| 12      | Smart Paste mit Ctrl+V           | Stufe 1/2 · Context und Clipboard Bongo |
| 13      | Chat-Request-Protokoll           | Stufe 7 · Protokoll                     |
| 14      | Selection Studio                 | Stufe 1 · Context Bongo                 |
| 15      | Context Studio                   | Stufe 1 · Context Bongo                 |
| 16      | Export Studio                    | Stufe 1 · Context Bongo                 |
| 17      | Git Studio                       | Stufe 3 · Diff Bongo                    |
| 18      | Patch Studio                     | Stufe 4 · Patch Bongo                   |
| 19      | Build Studio                     | Stufe 5 · Build/Test Bongo              |
| 20      | Test Studio                      | Stufe 5 · Build/Test Bongo              |
| 21      | Execution Studio                 | Stufe 6 · Execution / AutoScript        |
| 22      | Intelligente Kontextanalyse      | Stufe 7 · Analyse                       |
| 23      | History Studio                   | Stufe 8 · History                       |
| 24      | Sicherheitskonzept               | Querschnitt + Stufen 0/4/6/8            |
| 25      | Benutzeroberfläche               | Stufe 0 + Produktreife                  |
| 26      | WPF und MVVM                     | Stufe 0 · technische Leitlinien         |
| 27      | Solution-Struktur                | Stufe 8 · Architekturentwicklung        |
| 28      | Persistenz                       | Stufe 8 · Persistenz                    |
| 29      | Performance                      | Stufe 8 · Produktfestigkeit             |
| 30      | Tests                            | Stufe 0 + alle Stufen                   |
| 31      | Entwicklungsphasen               | Roadmap-Übersetzung                     |
| 32      | MVP                              | Stufe 1 · Context Bongo                 |
| 33      | Abnahmekriterien 1.0             | Abnahmewellen                           |
| 34      | Produktpositionierung            | Produktkern und Vermarktung             |
| 35      | Humorvolle Markenkommunikation   | Produktreife/Marketing                  |
| 36      | Nichtziele                       | Leitplanken                             |
| 37      | Produktgrundsätze                | Leitplanken                             |
| 38      | Gesamturteil                     | Leitbild                                |
| 39      | Clipboard Bongo                  | Stufe 2 · Clipboard Bongo               |
| 40      | Trainiere Deinen Chat            | Stufe 1 · Context Bongo                 |
| 41      | Info-Seite: Kontext in den Chat  | Stufe 1/2 · Onboarding                  |
| 42      | Aktualisierte Priorisierung      | Roadmap-Logik                           |

# 4. Produktkern und Leitbild

Dieser Abschnitt enthält die Identität des Produkts: Was Chat ABC ist, welche Rolle Ape/Banana/Coconut spielen, warum One-Two-Three gilt und welche Positionierung erhalten bleibt.

### Originalkapitel 1. Produktvision · einsortiert in: Produktkern und Leitbild

Chat ABC ist eine lokale Desktop-Anwendung, die den vollständigen Arbeitskreislauf zwischen einem KI-Chat und lokalen Softwareprojekten abbildet.

Das Tool verbindet:

lokale Solutions

lokale Git-Repositories

Projekt- und Dateiauswahl

KI-Kontexterstellung

Dateianforderungen aus dem Chat

Chat-Antworten und Patches

Git-Diffs

Build

Tests

PowerShell

kontrollierte Ausführungspläne

Verlaufs- und Sicherheitsfunktionen

Chat ABC ersetzt langfristig die bisherige Visual-Studio-Erweiterung VS2AI und übernimmt deren vollständigen Funktionsumfang.

Eine separate Visual-Studio-Extension ist für den Kernbetrieb nicht erforderlich.

Die zentrale Produktidee lautet:

Der Chat beschreibt, was benötigt wird. Chat ABC erkennt die Anforderung, übersetzt sie in lokale Aktionen und führt den Benutzer sicher durch den gesamten Prozess.

### Originalkapitel 2. Markenidee: Ape, Banana, Coconut · einsortiert in: Produktkern und Leitbild

Die drei Buchstaben von Chat ABC stehen intern und optional auch im Marketing für:

A – Ape  
B – Banana  
C – Coconut

### 2.1 Ape

Ape steht für den Benutzer.

Das Tool soll so einfach bedienbar sein, dass keine tiefen Kenntnisse über:

Repository-Strukturen

Git-Befehle

MSBuild

Patchformate

PowerShell

Kontextpakete

Dateihashes

notwendig sind.

Der Benutzer soll im Idealfall nur:

etwas aus dem Chat kopieren,

es in Chat ABC einfügen,

die vorgeschlagene Aktion bestätigen.

Augenzwinkernde interne Werbeidee:

Wir haben Chat ABC einem Schimpansen aus Manila zum Testen gegeben. Er hatte keinerlei Probleme – nur die Banane wollte er nicht zurückgeben.

Diese Aussage darf öffentlich nur eindeutig als humorvolle Werbegeschichte und niemals als tatsächliche Behauptung verwendet werden. 🐒

### 2.2 Banana

Banana steht für die Benutzeroberfläche und das Bediengefühl.

Die Anwendung soll sich anfühlen wie:

weich

intuitiv

schnell

angenehm

leicht zugänglich

ohne unnötige Reibung

sofort verständlich

Die komplexe technische Arbeit bleibt weitgehend unsichtbar.

Der Benutzer erlebt:

Ctrl+C  
→ Ctrl+V  
→ Dateien ausgewählt  
→ Kontext erzeugt

Oder:

Patch kopieren  
→ Ctrl+V  
→ Änderungen angezeigt  
→ prüfen  
→ anwenden

### 2.3 Coconut

Coconut steht für den harten technischen Kern.

Unter der einfachen Oberfläche arbeiten:

Solution-Analyse

MSBuild

Repository-Scanner

Git

Dateiindex

Pfadnormalisierung

Secret-Erkennung

Kontextaufbereitung

ZIP-Erstellung

Patch-Validierung

Build

Tests

PowerShell

Sicherheitsprüfungen

Transaktions- und Rücknahmefunktionen

Der technische Kern darf komplex sein, solange die Bedienung nach außen einfach bleibt.

### 2.4 Produktphilosophie

Ape → muss möglichst wenig wissen  
Banana → erlebt einen weichen Workflow  
Coconut → erledigt intern die harte Arbeit

Oder als Produktversprechen:

Hard inside. Smooth outside. Easy to use.

### Originalkapitel 3. Das One-Two-Three-Prinzip · einsortiert in: Produktkern und Leitbild

Alle zentralen Arbeitsabläufe von Chat ABC sollen auf drei erkennbare Schritte reduziert werden.

### 3.1 Kontext bereitstellen

One

Dateianforderung aus dem Chat kopieren.

Two

Mit Ctrl+V in Chat ABC einfügen.

Three

Kontext direkt in die Zwischenablage legen und im Chat mit Ctrl+V einfügen.

One → Copy  
Two → Paste  
Three → Context

### 3.2 Änderungen übernehmen

One

Patch oder Änderung aus dem Chat kopieren.

Two

Mit Ctrl+V in Chat ABC einfügen und prüfen.

Three

Patch anwenden, bauen und testen.

One → Copy  
Two → Review  
Three → Apply

### 3.3 Fehler an den Chat zurückgeben

One

Build oder Tests starten.

Two

Chat ABC analysiert die Fehler.

Three

Fehlerkontext kopieren oder als Artefakt hochladen.

One → Run  
Two → Analyze  
Three → Return

### 3.4 Grundregel der Oberfläche

Jede wichtige Funktion soll beantworten:

Was wurde erkannt?

Was wird passieren?

Was muss der Benutzer bestätigen?

Keine Funktion darf den Benutzer mit internen technischen Details alleinlassen.

### Originalkapitel 5. Kernversprechen · einsortiert in: Produktkern und Leitbild

### 5.1 Ein Tool für den gesamten Workflow

Solution öffnen  
→ Dateien auswählen  
→ Kontext bereitstellen  
→ Chat-Antwort übernehmen  
→ Änderungen prüfen  
→ Patch anwenden  
→ bauen  
→ testen  
→ Ergebnis zurückgeben

### 5.2 Ein Vorgang, ein Artefakt

Jede Exportaktion erzeugt genau ein Artefakt.

Unabhängig davon, ob ausgewählt wurden:

eine vollständige Solution

mehrere Projekte

einzelne Ordner

einzelne Dateien

Dateien aus mehreren Projekten

Git-Änderungen

eine Chat-Dateiliste

eine strukturierte Chat-Anforderung

Ausgabe:

Kleine oder mittlere Auswahl  
→ eine .chatabc.context.md  
  
Große Auswahl  
→ eine .chatabc.context.zip

Die Auswahl bestimmt den Inhalt, nicht die Anzahl der Exportdateien.

### 5.3 Lokale Kontrolle

Der Chat erhält niemals pauschalen Zugriff auf den Rechner.

Chat ABC entscheidet lokal:

welche Dateien gelesen werden

welche Dateien exportiert werden

welche Änderungen angewendet werden

welche Prozesse gestartet werden

welche Skripte ausgeführt werden

### 5.4 KI-Anbieterunabhängigkeit

Chat ABC soll ohne eigene KI-API funktionieren.

Unterstützte Arbeitsumgebungen können sein:

ChatGPT

Claude

Gemini

Copilot

lokale Sprachmodelle

andere Web-Chats

Die Kommunikation erfolgt zunächst über:

Clipboard

Markdown

ZIP

Patch-Dateien

JSON-Anforderungen

### Originalkapitel 34. Produktpositionierung · einsortiert in: Produktkern und Leitbild

Produktname

Chat ABC

Claim

As easy as One, Two, Three

Kurzbeschreibung

Chat ABC verbindet lokale Softwareprojekte mit KI-Chats und automatisiert den Workflow von der Dateiauswahl bis zu geprüften Änderungen, Builds und Tests.

Einzeiler

Copy. Paste. Code.

Alternative Claims

Local AI development made easy.

From chat to code in three steps.

Simple outside. Powerful inside.

Context. Patch. Build.

ABC-Erklärung

Ape steht für eine Bedienung ohne unnötige Voraussetzungen.  
Banana steht für einen weichen, intuitiven und schnellen Workflow.  
Coconut steht für den robusten technischen Kern.

### Originalkapitel 35. Humorvolle Markenkommunikation · einsortiert in: Produktkern und Leitbild

Die ABC-Idee kann für Marketing, Ladebildschirme und Easter Eggs genutzt werden.

Beispiele:

Ape Mode activated.

Peeling your context package…

Cracking the Coconut Core…

No bananas were harmed during this build.

Even our Manila test ape found the right files.

Der Humor sollte optional und abschaltbar sein.

Für Firmenkunden wird eine sachliche Darstellung verwendet:

Chat ABC  
Local AI Development Bridge

### Originalkapitel 36. Nichtziele · einsortiert in: Produktkern und Leitbild

Chat ABC soll nicht:

eine vollständige IDE ersetzen

den Browser fernsteuern

Tastatureingaben in andere Programme simulieren

unkontrollierten Dateisystemzugriff erlauben

Skripte ohne Freigabe ausführen

sensible Dateien automatisch exportieren

automatisch committen oder pushen

Sicherheitswarnungen ignorieren

von einem KI-Anbieter abhängig sein

### Originalkapitel 37. Produktgrundsätze · einsortiert in: Produktkern und Leitbild

Grundsatz 1

One tool for the complete local AI workflow.

Grundsatz 2

One action, one artifact.

Grundsatz 3

Ctrl+V is an instruction, not merely an input.

Grundsatz 4

The chat proposes. Chat ABC validates. The user decides.

Grundsatz 5

Solution structure and repository structure are separate but connected.

Grundsatz 6

Local and uncommitted changes are first-class context.

Grundsatz 7

Changes are reviewed as diffs and patches.

Grundsatz 8

Builds, tests and scripts are controlled and reproducible.

Grundsatz 9

Security is part of the architecture.

Grundsatz 10

Everything important should feel as easy as One, Two, Three.

### Originalkapitel 38. Gesamturteil · einsortiert in: Produktkern und Leitbild

Chat ABC ist die konsequente Weiterentwicklung der ursprünglichen VS2AI-Idee.

VS2AI löst:

Lokale Dateien für einen Chat exportieren

Chat ABC löst:

Projekt verstehen  
→ Chat-Anforderung erkennen  
→ Dateien auswählen  
→ Kontext bereitstellen  
→ Änderungen übernehmen  
→ Build und Tests  
→ Ergebnisse zurückgeben

Die besondere Stärke ist nicht eine einzelne technische Funktion.

Die Stärke ist die Reduktion eines komplexen Entwicklungsprozesses auf drei verständliche Schritte:

One → Copy  
Two → Clipboard Bongo  
Three → Paste & Done

Die langfristige Vision lautet:

Chat ABC wird zur lokalen Schaltzentrale zwischen Entwickler, Repository und KI-Chat.

Oder in der internen Produktsprache:

Ape kopiert. Banana fühlt sich gut an. Clipboard Bongo liefert. Coconut erledigt die Arbeit. 🐒🍌🥥

# 5. Stufe 0 · Fundament und technische Leitplanken

Stufe 0 ist kein Spielplatz für Architektur-Großumbauten. Sie liefert die stabile Schale: Navigation, klare Arbeitsbereiche, WPF/MVVM-Regeln, Tests, Sicherheit und eine UI, die nicht wie eine IDE-Kopie wirkt.

- Ape/Banana/Coconut bleiben sichtbar, aber kompakt und erwachsen.

- Feature-Dschungel darf den Hauptworkflow nicht verdrängen.

- Keine Infrastruktur in ViewModels: Dateisystem, Git, MSBuild, Patch, ZIP, Secret-Prüfung und Prozesse liegen in Services.

- Jede spätere Stufe bekommt Core-Tests und mindestens einen reproduzierbaren Abnahmeweg.

### Originalkapitel 6. Funktionsbereiche · einsortiert in: Stufe 0 · Fundament

Chat ABC  
├─ Dashboard  
├─ Workspace Studio  
├─ Solution Explorer  
├─ Repository Explorer  
├─ Smart Selection  
├─ Chat Request Studio  
├─ Context Studio  
├─ Export Studio  
├─ Patch Studio  
├─ Git Studio  
├─ Build Studio  
├─ Test Studio  
├─ Execution Studio  
├─ History Studio  
└─ Security Center

### Originalkapitel 7. Dashboard · einsortiert in: Stufe 0 · Fundament

Das Dashboard zeigt:

aktiven Workspace

geöffnete Solution

Repositories

aktuellen Branch

aktuellen Commit

Git-Status

ausgewählte Dateien

letzten Kontext-Export

letzten Patch

letzten Build

letztes Testergebnis

offene Sicherheitswarnungen

Beispiel:

Workspace: VIA Development  
Solution: VIA.WPF.sln  
Branch: feature/xdatagrid-resizing  
Commit: 2a26ab7  
Working Tree: 7 geändert, 2 neu  
Ausgewählt: 18 Dateien  
Letzter Build: Erfolgreich  
Tests: 2.421 erfolgreich, 0 fehlgeschlagen

Das Dashboard soll nicht wie eine vollständige IDE wirken, sondern die nächste sinnvolle Aktion zeigen.

### Originalkapitel 25. Benutzeroberfläche · einsortiert in: Stufe 0 · Fundament

### 25.1 Layout

┌─────────────────────────────────────────────────────────────┐  
│ Workspace · Solution · Branch · Status │  
├──────────────┬──────────────────────────────┬───────────────┤  
│ Navigation │ Hauptbereich │ Details │  
│ │ │ │  
│ Dashboard │ Tree · Diff · Build · Tests │ Eigenschaften │  
│ Auswahl │ │ Warnungen │  
│ Kontext │ │ Aktionen │  
│ Änderungen │ │ │  
├──────────────┴──────────────────────────────┴───────────────┤  
│ Dateien · Größe · Tokens · Git · Fortschritt │  
└─────────────────────────────────────────────────────────────┘

### 25.2 Designprinzip

Die Oberfläche soll nicht die Komplexität einer IDE nachbilden.

Sie soll immer drei Dinge hervorheben:

Was wurde erkannt?  
Was wird passieren?  
Was muss bestätigt werden?

### 25.3 One-Two-Three-Anzeige

Optional kann jeder Workflow visuell in drei Schritten dargestellt werden:

① Erkennen  
② Prüfen  
③ Ausführen

### 25.4 Themes

Light

Dark

System

klare Statusfarben

hohe Lesbarkeit

kompakte Entwickleroberfläche

zurückhaltende ABC-Motive

Die Affen-, Bananen- und Kokosnuss-Metapher soll subtil bleiben und nicht wie eine Kinder-App wirken.

### Originalkapitel 26. WPF und MVVM · einsortiert in: Stufe 0 · Fundament

### 26.1 Technologie

.NET 10  
WPF  
CommunityToolkit.Mvvm  
Microsoft.Extensions.Hosting  
Microsoft.Extensions.DependencyInjection  
Microsoft.Extensions.Logging

### 26.2 ViewModels

ShellViewModel  
DashboardViewModel  
WorkspaceViewModel  
SolutionExplorerViewModel  
RepositoryExplorerViewModel  
SelectionViewModel  
SmartPasteViewModel  
ChatRequestViewModel  
ContextBuilderViewModel  
ExportViewModel  
PatchReviewViewModel  
GitViewModel  
BuildViewModel  
TestViewModel  
ExecutionViewModel  
HistoryViewModel  
SettingsViewModel

### 26.3 CommunityToolkit.Mvvm

Verwenden:

ObservableObject

\[ObservableProperty\]

\[RelayCommand\]

AsyncRelayCommand

ObservableValidator

WeakReferenceMessenger

### 26.4 Keine Infrastruktur in ViewModels

ViewModels enthalten keine:

Dateisystemlogik

Git-Prozesslogik

MSBuild-Auswertung

Patch-Anwendung

ZIP-Erstellung

Secret-Erkennung

Buildparser

### Originalkapitel 30. Tests · einsortiert in: Stufe 0 · Fundament

### 30.1 Pfade

relative Pfade

absolute Pfade

Slash und Backslash

..

Unicode

lange Pfade

UNC

Symlinks

Junctions

### 30.2 Smart Paste

Pfadlisten

Markdown

Backticks

Anführungszeichen

Nummerierungen

Fließtext

JSON

Glob

Unified Diff

PowerShell

gemischte Inhalte

### 30.3 Auswahl

komplette Solution

Teilprojekt

einzelne Datei

mehrere Projekte

doppelte Dateien

mehrdeutige Dateien

fehlende Dateien

Tri-State

Filter

### 30.4 Export

Markdown

ZIP

Manifest

Encoding

CRLF

LF

BOM

Binärdateien

große Dateien

Git-Änderung während Export

### 30.5 Patch

gültiger Patch

ungültiger Patch

veraltete Baseline

neue Datei

gelöschte Datei

umbenannte Datei

Konflikt

Path Traversal

Rücknahme

### 30.6 Prozesse

Erfolg

Fehler

Timeout

Abbruch

große Ausgaben

fehlendes Programm

Prozessbaum beenden

### 30.7 Sicherheit

Secrets

Pfade außerhalb Workspace

Netzwerkpfade

Symlink nach außen

gefährliches Skript

Löschoperation

Download

Registry-Zugriff

### Originalkapitel 31. Entwicklungsphasen · einsortiert in: Stufe 0 · Fundament

Phase 0 – Fundament

Solution

Hosting

Dependency Injection

Logging

Navigation

Einstellungen

Light/Dark Mode

CommunityToolkit.Mvvm

Tests

Phase 1 – VS2AI ersetzen

Solution öffnen

Repository öffnen

MSBuild-Auswertung

Solution-Baum

Repository-Baum

CheckTreeView

Tri-State

Suche

Markdown

ZIP

Aufgabenbeschreibung

Projektregeln

ein Artefakt pro Export

Phase 2 – Smart Paste

Clipboard-Analyse

Pfadnormalisierung

Markdown-Bereinigung

Fließtext

eindeutige Treffer

fehlende Treffer

mehrdeutige Treffer

Glob

automatische Auswahl

Phase 3 – Erweiterte Exporte

Dateilistenexport

Partial Export

Delta seit Commit

Working Tree

staged/unstaged

SHA-256

Encoding

Zeilenenden

Git-Status je Datei

Manifest

Phase 4 – ChatABC-Protokoll

ChatABC/1.0

Request-ID

JSON-Validierung

Optionen

Limits

Multi-Repository

Capability-Liste

Phase 5 – Patch Studio

Patch-Erkennung

Unified Diff

Baseline

Diff-Vorschau

Hunk-Auswahl

Anwendung

Rücknahme

Historie

Phase 6 – Build und Tests

Buildprofile

Testprofile

Restore

Build

Tests

Abbruch

Timeout

strukturierte Ergebnisse

Chat-Bericht

Phase 7 – Execution Studio

deklarative Aktionen

Whitelist

direkte Programme

PowerShell

Risikoanalyse

Freigabe

Protokoll

Phase 8 – Intelligenter Kontext

Roslyn

Symbole

Referenzen

Abhängigkeiten

Tests

WPF-Ressourcen

ViewModels

XAML-Code-behind

Templates

Styles

Phase 9 – Komfortintegration

Explorer-Kontextmenü

URL-Protokoll chatabc://

Command-Line Interface

optionale Visual-Studio-Bridge

Rider-Integration

lokale API

Plugin-System

# 6. Stufe 1 · Context Bongo / VS2AI ersetzen

Stufe 1 ist der erste tägliche Nutzen: Der Chat fordert Dateien an, Chat ABC erkennt sie, löst Mehrdeutigkeiten, baut ein reproduzierbares Kontextpaket und legt es direkt in die Zwischenablage. Der Dateiexport bleibt Fallback, nicht Glückspfad.

| **Muss**                                                              | **Nicht jetzt**                                         |
|-----------------------------------------------------------------------|---------------------------------------------------------|
| Workspace öffnen und erneut laden                                     | Multi-Repository-Komfort und organisationsweite Profile |
| Dateien indexieren und Standardausschlüsse beachten                   | Vollständige Roslyn-/WPF-Abhängigkeitsanalyse           |
| Pfadlisten, Markdown, Fließtext, absolute und relative Pfade erkennen | ChatABC/1.0-Protokoll als Muss                          |
| Eindeutige Treffer automatisch auswählen                              | Perfekter Tippfehler-Magier für alle Sprachen           |
| Mehrdeutige Kandidaten anklickbar auflösen                            | Hunk-Auswahl und Patch-Anwendung                        |
| Kontext direkt in die Zwischenablage kopieren                         | Tray und Hintergrundbetrieb                             |
| Markdown speichern, ZIP vorbereiten/optional                          | Komplexe Exportprofile                                  |
| Git-Basisdaten in Kontext dokumentieren                               | Automatische Commits/Pull Requests                      |

### Originalkapitel 4. Das magische Kernerlebnis · einsortiert in: Stufe 1 · Context Bongo

Der Chat schreibt beispielsweise:

Für die weitere Analyse benötige ich:  
  
- VIA.WPF/Controls/XDataGrid.cs  
- VIA.WPF/Controls/XDataGridColumn.cs  
- VIA.WPF/Themes/XDataGrid.xaml  
- VIA.WPF.Tests/Controls/XDataGridTests.cs  
- VIA.WPF/VIA.WPF.csproj

Der Benutzer kopiert diese Antwort und drückt in Chat ABC Ctrl+V.

Chat ABC erkennt automatisch:

Dateinamen

relative Pfade

absolute Pfade

Markdown-Aufzählungen

Backticks

Anführungszeichen

Projektzugehörigkeit

Repository-Zugehörigkeit

mehrdeutige Treffer

fehlende Dateien

mögliche Tippfehler

Anschließend setzt Chat ABC automatisch die passenden Haken:

◩ VIA.WPF.sln  
├─ ◩ VIA.WPF  
│ ├─ ☑ Controls  
│ │ ├─ ☑ XDataGrid.cs  
│ │ └─ ☑ XDataGridColumn.cs  
│ ├─ ☑ Themes  
│ │ └─ ☑ XDataGrid.xaml  
│ └─ ☑ VIA.WPF.csproj  
│  
└─ ◩ VIA.WPF.Tests  
└─ ☑ Controls  
└─ ☑ XDataGridTests.cs

Danach genügt ein Klick:

Für Chat kopieren

Das gewünschte Benutzergefühl lautet:

Ich kopiere, Chat ABC versteht, und die richtigen Dateien leuchten auf. ✨

### Originalkapitel 8. Workspace-Konzept · einsortiert in: Stufe 1 · Context Bongo

Ein Workspace fasst eine oder mehrere Solutions und Repositories zusammen.

### 8.1 Einzelner Workspace

VIA.WPF Workspace  
└─ D:\Development\VIA.WPF  
└─ VIA.WPF.sln

### 8.2 Multi-Repository-Workspace

VIA Development  
├─ D:\Development\VIA.WPF  
├─ D:\Development\VIA.UserFlow  
└─ D:\Development\VIA.Common

### 8.3 Gespeicherte Workspace-Daten

Name

Repository-Pfade

Solutions

bevorzugte Solution

Exportregeln

Ignore-Regeln

Buildprofile

Testprofile

Projektregeln für KI

Sicherheitsregeln

letzte Auswahl

bevorzugte Exportformate

### 8.4 Öffnen

.sln auswählen

.slnx auswählen

Repository-Ordner auswählen

Drag-and-drop

zuletzt verwendeten Workspace öffnen

Explorer-Kontextmenü

Kommandozeilenparameter

### Originalkapitel 9. Solution- und Repository-Analyse · einsortiert in: Stufe 1 · Context Bongo

Chat ABC benötigt zwei parallele Sichten.

### 9.1 Solution-Sicht

Die Solution-Sicht bildet die logische Projektstruktur ab:

Solution  
├─ Solution Folder  
├─ Projekt  
│ ├─ Projektverweise  
│ ├─ Paketverweise  
│ ├─ Compile  
│ ├─ Page  
│ ├─ Resource  
│ ├─ Content  
│ └─ None  
└─ Solution Items

### 9.2 Repository-Sicht

Die Repository-Sicht bildet den tatsächlichen Dateisystem- und Git-Zustand ab:

Repository  
├─ src  
├─ tests  
├─ docs  
├─ scripts  
├─ .github  
├─ Directory.Build.props  
├─ Directory.Packages.props  
└─ README.md

### 9.3 Warum beide Sichten notwendig sind

Nicht alle relevanten Dateien sind Bestandteil eines Projekts.

Beispiele:

Dokumentation

SQL-Skripte

Buildskripte

PowerShell

GitHub Actions

zentrale Build-Dateien

Testdaten

Architekturentscheidungen

Konfigurationsdateien

### Originalkapitel 10. MSBuild-Integration · einsortiert in: Stufe 1 · Context Bongo

Chat ABC darf Projektdateien nicht nur als XML lesen.

Für eine korrekte Projektauswertung werden verwendet:

Microsoft.Build.Locator  
Microsoft.Build  
Microsoft.Build.Framework  
Microsoft.Build.Utilities.Core

Später zusätzlich:

Microsoft.CodeAnalysis.Workspaces.MSBuild  
Microsoft.CodeAnalysis.CSharp.Workspaces

Zu ermitteln sind:

Projektname

Projektpfad

Target Frameworks

SDK

AssemblyName

RootNamespace

OutputType

Projektverweise

NuGet-Pakete

Compile-Dateien

XAML-Dateien

Ressourcen

Content

verlinkte Dateien

bedingte Includes

Directory.Build.props

Directory.Build.targets

Directory.Packages.props

### Originalkapitel 11. CheckTreeView · einsortiert in: Stufe 1 · Context Bongo

Die CheckTreeView ist das zentrale Auswahlwerkzeug.

### 11.1 Zustände

☐ Nicht ausgewählt  
☑ Vollständig ausgewählt  
◩ Teilweise ausgewählt

### 11.2 Knotentypen

Workspace

Repository

Solution

Solution Folder

Projekt

Ordner

Datei

Projektverweis

Git-Status-Gruppe

Suchergebnis

Chat-Anforderung

### 11.3 Auswahlverhalten

Elternauswahl selektiert untergeordnete Dateien.

Ein deaktiviertes Kind setzt den Elternknoten auf teilweise ausgewählt.

Filter verändern nicht ungewollt den Auswahlzustand.

Doppelte Dateien werden intern nur einmal geführt.

Auswahländerungen müssen schnell rückgängig gemacht werden können.

### 11.4 Zusatzinformationen

VIA.WPF.Controls  
184 Dateien · 2,7 MB · ca. 510.000 Tokens

Statussymbole:

M geändert  
A hinzugefügt  
D gelöscht  
U ungetrackt  
S staged  
! Sicherheitswarnung  
? mehrdeutig

### 11.5 Filter

nur ausgewählte Dateien

nur geänderte Dateien

nur Tests

nur C#

nur XAML

nur Projektdateien

nur vom Chat angeforderte Dateien

nur Dateien mit Warnungen

Dateiname

Pfad

Projekt

Dateiendung

### Originalkapitel 12. Smart Paste mit Ctrl+V · einsortiert in: Stufe 1 · Context Bongo

Ctrl+V ist in Chat ABC keine normale Einfügefunktion, sondern ein intelligenter Befehl.

### 12.1 Unterstützte Inhalte

Reine Pfadliste

src/VIA.WPF/Controls/XDataGrid.cs  
src/VIA.WPF/Themes/XDataGrid.xaml  
tests/VIA.WPF.Tests/XDataGridTests.cs

Markdown-Liste

\- \`XDataGrid.cs\`  
- \`XDataGridColumn.cs\`  
- \`Themes/XDataGrid.xaml\`

Nummerierte Liste

1\. VIA.WPF/Controls/XDataGrid.cs  
2. VIA.WPF/Controls/XDataGridColumn.cs  
3. VIA.WPF.Tests/XDataGridTests.cs

Fließtext

Bitte stelle XDataGrid.cs, XDataGridColumn.cs und  
VIA.WPF/Themes/XDataGrid.xaml zur Verfügung.

JSON-Anforderung

{  
"action": "collect-context",  
"files": \[  
"src/\*\*/XDataGrid\*.cs",  
"src/\*\*/XDataGrid\*.xaml",  
"tests/\*\*/\*XDataGrid\*.cs"  
\]  
}

Absoluter Pfad

D:\Development\VIA.WPF\src\VIA.WPF\Controls\XDataGrid.cs

Unified Diff

--- a/src/VIA.WPF/Controls/XDataGrid.cs  
+++ b/src/VIA.WPF/Controls/XDataGrid.cs

PowerShell

dotnet build .\VIA.WPF.sln

### 12.2 Automatische Inhaltserkennung

Dateiliste  
→ Dateien auswählen  
  
JSON-Request  
→ Chat-Anforderung importieren  
  
Unified Diff  
→ Patch Studio öffnen  
  
PowerShell  
→ Execution Studio öffnen  
  
Buildlog  
→ Buildfehler analysieren  
  
Testlog  
→ Testergebnisse analysieren

### 12.3 Normalisierung

Aufzählungszeichen entfernen

Backticks entfernen

Anführungszeichen entfernen

Nummerierung entfernen

/ und \\ normalisieren

absolute Pfade in relative Pfade umwandeln

doppelte Einträge entfernen

Satzzeichen entfernen

Dateinamen aus Fließtext extrahieren

Repository-Zuordnung ermitteln

### 12.4 Trefferklassen

Gefunden

✓ VIA.WPF/Controls/XDataGrid.cs

Nicht gefunden

✗ VIA.WPF/Controls/XDataGridPresenter.cs

Zusätzlich anzeigen:

ähnliche Namen

wahrscheinliche Tippfehler

Treffer aus anderen Repositories

Mehrdeutig

! Program.cs  
  
Mögliche Treffer:  
- VIA.Server/Program.cs  
- VIA.Client/Program.cs  
- VIA.Tests/Program.cs

Glob-Muster

src/\*\*/XDataGrid\*.cs

Vor Übernahme:

12 Treffer gefunden

### Originalkapitel 14. Selection Studio · einsortiert in: Stufe 1 · Context Bongo

### 14.1 Auswahlmodi

Gesamte Solution  
Gesamtes Repository  
Manuelle Tree-Auswahl  
Dateiliste aus Clipboard  
Chat-Anforderung  
Aktuelle Git-Änderungen  
Änderungen seit Commit  
Änderungen gegenüber Branch  
Gespeichertes Auswahlprofil  
Projektabhängigkeiten  
Zugehörige Tests  
Symbolbasierte Auswahl

### 14.2 Kombinierbare Auswahl

Projekt VIA.WPF.Controls  
+  
Datei VIA.WPF.Tests/XDataGridTests.cs  
+  
Directory.Build.props  
+  
aktuelle Git-Änderungen

Doppelte Dateien werden automatisch entfernt.

### 14.3 Auswahlmanifest

{  
"scope": "PartialSelection",  
"selectedProjects": \[  
"VIA.WPF",  
"VIA.WPF.Tests"  
\],  
"explicitFiles": \[  
"VIA.WPF.Tests/Controls/XDataGridTests.cs"  
\],  
"requestedPatterns": \[  
"src/\*\*/XDataGrid\*.cs"  
\],  
"resolvedFiles": 84  
}

### Originalkapitel 15. Context Studio · einsortiert in: Stufe 1 · Context Bongo

Das Context Studio bereitet die Auswahl für den Chat auf.

### 15.1 Mögliche Inhalte

Aufgabenbeschreibung

Benutzeranweisung

Projektregeln

Architekturhinweise

Repository-Baum

Solution-Struktur

Projektverweise

Paketverweise

Git-Status

Git-Diff

Commit-Informationen

ausgewählte Dateien

Tests

Manifest

Dateihashes

Warnungen

### 15.2 Vorschau

Ausgewählte Dateien: 84  
Gesamtgröße: 3,8 MB  
Geschätzte Tokens: 712.000  
Binärdateien ausgeschlossen: 2  
Mögliche Secrets: 1  
Nicht gefunden: 2  
Mehrdeutig: 1

### 15.3 Ausgabeentscheidung

Chat ABC schlägt automatisch vor:

Markdown empfohlen

oder:

ZIP empfohlen

Die Entscheidung basiert auf:

Anzahl Dateien

Gesamtgröße

geschätzten Tokens

größter Einzeldatei

vorhandenen Binärdateien

### Originalkapitel 16. Export Studio · einsortiert in: Stufe 1 · Context Bongo

### 16.1 Exportmodi

vollständige Solution

vollständiges Repository

aktuelle Auswahl

Dateiliste

Chat-Anforderung

aktueller Working Tree

staged Änderungen

unstaged Änderungen

Änderungen seit Commit

Änderungen gegenüber Branch

Fehlerkontext

Testfehlerkontext

Architekturkontext

Demo-Paket

Source-Paket

### 16.2 Grundregel

Eine Exportaktion erzeugt genau ein Artefakt.

### 16.3 Markdown

VIA.WPF.Selection.20260731-013000.chatabc.context.md

### 16.4 ZIP

VIA.WPF.Selection.20260731-013000.chatabc.context.zip  
│  
├─ manifest.json  
├─ summary.md  
├─ task.md  
├─ repository-tree.txt  
├─ solution-tree.txt  
├─ git-status.txt  
├─ git-diff.patch  
├─ requested-files.txt  
├─ warnings.json  
└─ files/  
├─ src/  
└─ tests/

### 16.5 Originaldateien

Im ZIP bleiben erhalten:

Encoding

BOM

Zeilenenden

Dateiname

relativer Pfad

Inhalt

### 16.6 Manifest

{  
"protocol": "ChatABC.Context/1.0",  
"workspace": "VIA Development",  
"repository": "VIA.WPF",  
"solution": "VIA.WPF.sln",  
"branch": "feature/xdatagrid",  
"commit": "2a26ab773e5fd65c22c49ee0bdbe25a6abe9fd4b",  
"workingTreeClean": false,  
"exportMode": "PartialSelection",  
"createdAt": "2026-07-31T01:30:00+02:00",  
"files": \[  
{  
"path": "src/VIA.WPF/Controls/XDataGrid.cs",  
"sha256": "...",  
"encoding": "utf-8-bom",  
"lineEnding": "CRLF",  
"gitStatus": "modified",  
"size": 18420  
}  
\]  
}

### Originalkapitel 32. MVP · einsortiert in: Stufe 1 · Context Bongo

Enthalten

WPF-Anwendung

Workspace öffnen

.sln analysieren

Repository analysieren

Solution-Baum

Repository-Baum

CheckTreeView

Tri-State

Suche

Dateianforderung per Ctrl+V

Pfadnormalisierung

Trefferprüfung

Markdown-Export

ZIP-Export

Manifest

Git-Branch

Commit

Git-Status

ein Artefakt pro Export

Nicht enthalten

Patch-Anwendung

PowerShell

Build

Tests

Roslyn

automatische Clipboard-Überwachung

Visual-Studio-Integration

KI-API

MVP-Erlebnis

One → Chat-Anforderung kopieren  
Two → Chat ABC erkennt und sammelt  
Three → Im Chat einfügen

Damit besitzt bereits die erste Version ein starkes und klar erkennbares Alleinstellungsmerkmal: Kontext ohne Download-Ordner direkt zurück in den Chat.

### Originalkapitel 33. Abnahmekriterien für Version 1.0 · einsortiert in: Stufe 1 · Context Bongo

Chat ABC 1.0 gilt als fertig, wenn:

Eine Solution oder ein Repository geöffnet werden kann.

Projekte und relevante Dateien korrekt erkannt werden.

Solution- und Repository-Sicht vorhanden sind.

Dateien in einer Tri-State-CheckTreeView auswählbar sind.

Eine Chat-Dateiliste per Ctrl+V erkannt wird.

Markdown und Listenformate bereinigt werden.

absolute Pfade erkannt werden.

eindeutige Dateien automatisch ausgewählt werden.

fehlende Dateien sichtbar sind.

mehrdeutige Dateien aufgelöst werden können.

doppelte Dateien entfernt werden.

ein Exportartefakt erzeugt wird.

Markdown und ZIP unterstützt werden.

repository-relative Pfade verwendet werden.

Branch und Commit frisch ermittelt werden.

SHA-256 je Datei erzeugt wird.

Encoding und Zeilenenden erhalten bleiben.

ein Manifest erzeugt wird.

Git-Status je Datei enthalten ist.

sensible Dateien standardmäßig ausgeschlossen werden.

### Originalkapitel 40. Trainiere Deinen Chat · einsortiert in: Stufe 1 · Context Bongo

Neue Chats wissen nicht automatisch, wie sie Dateianforderungen für Chat ABC formulieren sollen. Deshalb erhält Chat ABC einen einfachen Trainingsknopf.

Button neben dem Affen: Trainiere Deinen Chat!

Beim Klick wird ein kurzer Instruktionsprompt in die Zwischenablage kopiert. Der Benutzer fügt ihn einmal in einen neuen KI-Chat ein.

### 40.1 Trainingsprompt

Ich arbeite mit Chat ABC.  
  
Wenn Du Dateien aus meinem lokalen Projekt benötigst, schreibe die Dateianforderung bitte als klare Liste mit relativen Pfaden oder eindeutigen Dateinamen.  
  
Beispiel:  
Für die Analyse benötige ich:  
- MainWindow.xaml  
- ViewModels/MainViewModel.cs  
- Services/FileRequestParser.cs  
  
Bitte keine ZIP-Datei anfordern. Bitte keine allgemeinen Ordner anfordern. Bitte frage gezielt nach den Dateien, die Du wirklich brauchst.  
  
Wenn Du mehrere Dateien benötigst, gruppiere sie als Markdown-Liste. Chat ABC erkennt diese Liste automatisch und stellt Dir den Kontext bereit.

### 40.2 Nutzen

Neue Chats lernen sofort das gewünschte Dateianforderungsformat.

Der Benutzer muss das Tool nicht jedes Mal erklären.

Die KI fordert weniger ZIPs, ganze Ordner oder unpräzise Pakete an.

Chat ABC wird zum festen Protokoll zwischen Entwickler und KI-Chat.

### Originalkapitel 41. Info-Seite: Wie kommt der Kontext in den Chat? · einsortiert in: Stufe 1 · Context Bongo

Chat ABC soll eine kurze, verständliche Info-Seite erhalten, die erklärt, warum der Clipboard-Workflow besser ist als ZIPs, manuelle Dateisuche oder Download-Ordner.

### 41.1 Vorgeschlagener Infotext

Wie stellen Sie dem Chat die Daten bereit, die er benötigt?

Per ZIP-Datei?

Vergessen Sie das lieber schnell wieder. Der Chat liest daraus oft nur Teile oder verliert den Überblick.

Durch den Visual-Studio-Solution-Tree klicken, zig Dateien suchen, markieren und in den Chat ziehen?

Geht. Ist aber eher etwas für Menschen mit sehr speziellen Freizeitinteressen.

Eine Markdown-Datei erzeugen, den Download-Ordner öffnen und die Datei in den Chat ziehen?

Schon besser. Aber es geht einfacher. Mit Chat ABC.

Kopieren Sie einfach die Dateianforderung des Chats mit Ctrl+C.

Chat ABC erkennt die gewünschten Dateien, baut daraus ein sauberes Kontextpaket und legt es direkt in die Zwischenablage.

Danach klicken Sie nur noch in die Eingabezeile Ihres Chats und drücken Ctrl+V.

Bongo, äh: Bingo. 😊

# 7. Stufe 2 · Clipboard Bongo

Clipboard Bongo wird nicht gestrichen und auch nicht in den Sankt-Nimmerleins-Ordner geschoben. Er ist Produktidentität. Aber er wird sichtbar einschaltbar, begrenzt und ohne Keylogger-Gefühl umgesetzt.

- Standardzustand: AUS.

- Beobachtet nur Clipboard-Text, keine Tastatureingaben und keinen Browser.

- Keine vollständige Clipboard-Historie.

- Bei eindeutiger Dateianforderung darf Kontext vorbereitet werden; bei Unsicherheit wird geprüft statt überschrieben.

- Keine automatische Freigabe sensibler Dateien.

- Keine automatische Script-Ausführung in dieser Stufe.

### Originalkapitel 39. Clipboard Bongo · einsortiert in: Stufe 2 · Clipboard Bongo

Clipboard Bongo ist die Komfort- und Killerfunktion von Chat ABC: Der Benutzer muss nicht mehr zuerst eine Markdown-Datei speichern, einen Download-Ordner öffnen oder Dateien per Drag-and-drop in den Chat ziehen.

Die Idee:

Ctrl+C im KI-Chat  
→ Chat ABC erkennt die Dateianforderung  
→ Chat ABC baut lokal das Kontextpaket  
→ Kontext liegt direkt in der Zwischenablage  
→ Ctrl+V in der Chat-Eingabezeile  
→ Bongo, äh: Bingo.

Das Benutzergefühl: Der Chat fordert Dateien an. Der Benutzer kopiert. Chat ABC macht den Rest. Danach wird nur noch im Chat eingefügt.

### 39.1 Benutzererlebnis

Der ideale Ablauf benötigt kein sichtbares Zwischenartefakt:

One: Der Chat schreibt eine Dateianforderung.

Two: Der Benutzer kopiert diese Anforderung mit Ctrl+C.

Three: Chat ABC legt das fertige Kontextpaket in die Zwischenablage; der Benutzer drückt im Chat Ctrl+V.

Damit wird aus dem bisherigen Exportvorgang ein direkter Clipboard-Workflow.

### 39.2 Bongo-Modus

Clipboard Bongo läuft nur, wenn der Benutzer ihn ausdrücklich aktiviert.

Der Modus beobachtet Clipboard-Änderungen, keine Tastatureingaben.

Es wird kein Browser ferngesteuert.

Es werden keine Klicks oder Tastaturfolgen in andere Programme simuliert.

Nur Textinhalte aus der Zwischenablage werden analysiert.

Wenn keine Dateianforderung erkannt wird, passiert nichts.

Wenn Dateien fehlen oder mehrdeutig sind, ersetzt Chat ABC die Zwischenablage nicht automatisch.

Sensible Dateien und ausgeschlossene Pfade bleiben weiterhin blockiert.

Eine vollständige Clipboard-Historie wird nicht gespeichert.

Der Bongo-Modus darf sich nicht wie Überwachung anfühlen. Er muss sich wie ein bewusst eingeschalteter Assistent anfühlen.

### 39.3 Verhalten bei Treffern

Bei einer klaren Dateianforderung:

Dateien werden lokal aufgelöst.

Das Kontextpaket wird im Speicher aufgebaut.

Der fertige Markdown-Text wird in die Zwischenablage geschrieben.

Der Status zeigt: Kontext liegt bereit. Jetzt im Chat Ctrl+V drücken.

Bei mehrdeutigen oder unvollständigen Treffern:

Chat ABC öffnet oder fokussiert die Prüfung.

Der Benutzer entscheidet über fehlende oder mehrdeutige Dateien.

Erst nach Bestätigung wird das Kontextpaket kopiert.

### 39.4 Tray-Integration

Langfristig kann Chat ABC minimiert oder im Windows-Tray laufen.

Tray-Icon zeigt den Zustand: inaktiv, bereit, erkannt, Prüfung nötig, Fehler.

Kurze Benachrichtigung nach erfolgreicher Kontext-Erstellung.

Doppelklick öffnet die aktuelle Prüfung.

Rechtsklick bietet: Bongo-Modus aktivieren/deaktivieren, Fenster öffnen, Chat trainieren, Einstellungen.

### 39.5 Interne Produktsprache

Clipboard Bongo ist Bananen-Kompott mit Sahne: außen maximal einfach, innen Coconut-Core-Arbeit.

Die eigentliche Triller-... äh Killer-aus-Manila-Funktion: Ein kopierter Chat-Satz wird zu einem vollständigen lokalen Kontextpaket.

Diese Formulierungen sind humorvolle interne Markensprache. Für sachliche Firmenkommunikation wird Clipboard Bongo als „automatischer Clipboard-Kontextmodus“ beschrieben.

### Originalkapitel 42. Aktualisierte Priorisierung · einsortiert in: Stufe 2 · Clipboard Bongo

Die Clipboard-Idee verschiebt die Produktpriorität: Der Dateiexport bleibt wichtig, aber er ist nicht mehr der primäre Glückspfad.

### 42.1 Neuer Glückspfad

Chat fordert Dateien an  
→ Benutzer kopiert die Anforderung  
→ Chat ABC erkennt die Dateien  
→ Kontext wird direkt in die Zwischenablage gelegt  
→ Benutzer fügt im Chat ein

### 42.2 UI-Folgen

Die primäre Kokosnuss-Aktion heißt: Für Chat kopieren.

Als Datei speichern bleibt als sekundäre Aktion erhalten.

Der Startbildschirm soll nicht wie eine Webseite vertikal scrollen müssen.

Der Feature-Dschungel darf den Hauptworkflow nicht nach unten schieben.

Der Affe-Banane-Kokosnuss-Flow bleibt sichtbar, aber kompakter und kontrastreicher.

### 42.3 Roadmap-Ergänzung

Phase 1: Kontext direkt in die Zwischenablage kopieren; Datei speichern als Fallback.

Phase 1: Trainiere-Deinen-Chat-Button einführen.

Phase 1: MainWindow desktoptypisch ohne vertikalen Pflicht-Scroll gestalten.

Phase 2: Smart Paste weiter ausbauen.

Phase 2b: Clipboard Bongo als aktivierbaren Hintergrundmodus ergänzen.

Phase 2b: Tray-Status und Benachrichtigung ergänzen.

Spätere Phasen: ChatABC-Protokoll, Patch Studio, Build, Test und Execution Studio integrieren.

### 42.4 Sicherheitsregel

Clipboard Bongo darf Komfort erhöhen, aber niemals lokale Kontrolle aufweichen.

Keine automatische Freigabe sensibler Dateien.

Keine Verarbeitung außerhalb freigegebener Workspace-Roots.

Keine vollständige Clipboard-Historie.

Kein globaler Keylogger.

Keine Browser-Fernsteuerung.

Bei Unsicherheit immer Benutzerprüfung statt Automatismus.

Damit wird das Produktversprechen präziser:

Copy im Chat.  
Clipboard Bongo im Hintergrund.  
Paste in den Chat.  
Done.

# 8. Stufe 3 · Diff Bongo / Git-Kontext

Stufe 3 macht lokale und uncommitted Änderungen zu erstklassigem Kontext. Das ist für Codex-Kontrolle und Chat-Diagnose oft wichtiger als weitere Exportknöpfe.

- Aktuelle Änderungen für Chat kopieren: status, diff-stat, diff, Branch, Commit, geänderte Dateien.

- Read-only zuerst: keine Commits, Pushes, Branchwechsel oder Pull Requests.

- Stabilität: Git-Zustand vor und nach dem Lesen erfassen und Veränderungen während des Exports erkennen.

### Originalkapitel 17. Git Studio · einsortiert in: Stufe 3 · Diff Bongo

### 17.1 Informationen

Repository-Root

Remote

Branch

Commit

Upstream

Ahead/behind

Working Tree

staged

unstaged

ungetrackt

gelöscht

umbenannt

### 17.2 Auswahlmodi

Alle Änderungen  
Nur staged  
Nur unstaged  
Nur ungetrackt  
Änderungen seit Commit  
Änderungen seit Tag  
Änderungen gegenüber main  
Dateien eines Commits

### 17.3 Stabilität beim Export

Branch erfassen.

Commit erfassen.

Git-Status erfassen.

Dateien lesen.

Branch und Commit erneut prüfen.

Veränderungen während des Exports erkennen.

Bei Änderung:

Der Repository-Zustand hat sich während des Exports verändert.

Optionen:

abbrechen

wiederholen

mit Warnung fortfahren

### 17.4 Keine automatischen Commits

Im Standardmodus nicht automatisch:

committen

pushen

Branch veröffentlichen

Pull Request erstellen

# 9. Stufe 4 · Patch Bongo / sichere Änderungen

Stufe 4 ist der erste echte Rückweg vom Chat in den Code. Deshalb gilt: erst erkennen und prüfen, dann anwenden. Rücknahmeinformationen sind Pflicht, nicht Komfort.

- Unified Diff erkennen und anzeigen.

- Pfade, Workspace-Grenzen, Baseline und Konflikte prüfen.

- Dateiweise Freigabe zuerst; Hunk-Auswahl später.

- Vor Anwendung Rücknahmepunkt erzeugen.

- Keine automatischen Commits oder Pushes.

### Originalkapitel 18. Patch Studio · einsortiert in: Stufe 4 · Patch Bongo

### 18.1 Formate

Unified Diff

Git Patch

vollständige neue Datei

Dateiänderungs-JSON

mehrere Dateien

deklarativer Änderungsplan

PowerShell-Skript

### 18.2 Ctrl+V

Patch kopieren und in Chat ABC einfügen:

Ctrl+V  
→ Patch erkannt  
→ Patch Studio geöffnet

### 18.3 Prüfung

Repository

Branch

Commit

Request-ID

Baseline-Hashes

kanonische Pfade

Path Traversal

Binäränderungen

Konflikte

git apply --check

### 18.4 Diff-Vorschau

XDataGrid.cs  
+ 12 Zeilen  
- 4 Zeilen

Möglichkeiten:

komplette Änderung genehmigen

Datei deaktivieren

Hunk deaktivieren

Änderung bearbeiten

Patch speichern

Patch ablehnen

### 18.5 Rücknahme

Vor Anwendung speichert Chat ABC:

Ausgangshashes

ursprünglichen Diff

neue Dateien

gelöschte Dateien

Patch

Zeitstempel

Aktion:

Änderung zurücknehmen

# 10. Stufe 5 · Build/Test Bongo

Stufe 5 schließt den Kreislauf: Änderung, Build, Tests, Ergebnis zurück in den Chat. Anfangs genügt je Workspace ein einfaches Build- und Testprofil.

- Restore/Build/Test starten, abbrechen und mit Timeout versehen.

- Exitcode, Laufzeit, stdout/stderr und strukturierte Fehler sammeln.

- Fehlerkontext für Chat kopieren.

- Keine komplexe Profilverwaltung vor stabilem Happy Path.

### Originalkapitel 19. Build Studio · einsortiert in: Stufe 5 · Build/Test Bongo

### 19.1 Aktionen

dotnet restore

dotnet clean

dotnet build

MSBuild

benutzerdefinierte Buildskripte

### 19.2 Profile

Name: VIA.WPF Debug  
Target: VIA.WPF.sln  
Configuration: Debug  
Restore: Ja  
Timeout: 10 Minuten

### 19.3 Ergebnis

Exitcode

Laufzeit

Fehler

Warnungen

Projekt

Datei

Zeile

Spalte

Fehlercode

Meldung

### 19.4 Fehlerkontext

Ein Klick erzeugt:

Fehlerkontext für Chat

Enthalten:

strukturierte Fehler

betroffene Dateien

Git-Diff

Projektdateien

relevanter Quellcode

### Originalkapitel 20. Test Studio · einsortiert in: Stufe 5 · Build/Test Bongo

### 20.1 Funktionen

Solution testen

Projekt testen

Testklasse

einzelner Test

Testfilter

Kategorie

Namespace

zuletzt fehlgeschlagene Tests

nur betroffene Tests

vollständiger Testlauf

### 20.2 Anzeige

### 2.421 Tests 2.421 erfolgreich 0 fehlgeschlagen 0 übersprungen Laufzeit: 2:48

### 20.3 Fehler

Testname

Testklasse

Projekt

Meldung

Stacktrace

innere Exception

betroffene Dateien

### 20.4 Chat-Rückgabe

{  
"result": "failed",  
"failedTests": \[  
{  
"name": "ResizeColumn_DoesNotChangeAdjacentWidths",  
"class": "XDataGridTests",  
"message": "Expected 120, actual 114",  
"stackTrace": "..."  
}  
\]  
}

# 11. Stufe 6 · Execution / AutoScript mit Helm

Der Gesamt-Masterplan enthält Execution Studio und PowerShell. Diese Fassung konkretisiert die frühe, sichere Form: Exec Script light für bekannte, geprüfte Startmuster. Freie PowerShell bleibt später und immer freigabepflichtig.

| **Execution-Stufe**          | **Erlaubte Idee**                                                              | **Sicherheitsgrenze**                                                                                                |
|------------------------------|--------------------------------------------------------------------------------|----------------------------------------------------------------------------------------------------------------------|
| 1 · Integrierte Aktionen     | Git-Status, Git-Diff, Patch-Prüfung, Build, Test, Formatierung                 | Chat ABC erzeugt den Prozessaufruf selbst.                                                                           |
| 2 · Parametrisierte Aktionen | Chat liefert Parameter, Chat ABC baut erlaubten Befehl                         | Kein freier Shelltext.                                                                                               |
| 2b · Exec Script light       | Erlaubter PowerShell-Startblock aus Downloads, sichtbare PowerShell nach Klick | Nur .ps1, existierend, Downloads, keine URL, kein iex, kein EncodedCommand, kein RunAs, kein Hidden.                 |
| 3 · Freies Skript            | Spätere Ausbaustufe mit Risikoanalyse                                          | Anzeige von Skript, Arbeitsverzeichnis, Dateioperationen, Netzwerk, Löschungen, Risikostufe, ausdrückliche Freigabe. |

- Der Affe darf Bongo machen, aber nicht heimlich die Kettensäge starten.

### Originalkapitel 21. Execution Studio · einsortiert in: Stufe 6 · Execution / AutoScript

### 21.1 Programme

Bevorzugt direkt starten:

git.exe  
dotnet.exe  
msbuild.exe  
pwsh.exe

### 21.2 Sicherheitsstufen

Stufe 1: Integrierte Aktionen

Git-Status

Git-Diff

Patch-Prüfung

Patch-Anwendung

Restore

Build

Test

Formatierung

Stufe 2: Parametrisierte Aktionen

Der Chat liefert Parameter:

{  
"type": "dotnet-test",  
"target": "VIA.WPF.Tests.csproj",  
"filter": "FullyQualifiedName~XDataGrid"  
}

Chat ABC erzeugt den tatsächlichen Prozessaufruf.

Stufe 3: Freies PowerShell-Skript

Vor Ausführung werden angezeigt:

Skript

Arbeitsverzeichnis

Dateioperationen

externe Programme

Löschoperationen

Netzwerkzugriffe

Risikostufe

Ausführung nur nach ausdrücklicher Freigabe.

### 21.3 PowerShell

pwsh.exe  
-NoProfile  
-NonInteractive  
-File \<temporäres Skript\>

Chat ABC erfasst:

Standardausgabe

Fehlerausgabe

Exitcode

Laufzeit

Timeout

Abbruch

# 12. Stufe 7 · ChatABC-Protokoll und intelligente Kontextanalyse

Diese Stufe macht den Clipboard-Workflow formaler und intelligenter: JSON-Protokoll, Requests, Symbol- und WPF-Analyse, Projektabhängigkeiten, zugehörige Tests.

- ChatABC/1.0 bleibt Teil der Vision, ist aber nicht Voraussetzung für den ersten Context Bongo.

- Roslyn- und WPF-Analyse kommen, wenn einfache Dateianforderungen stabil sind.

### Originalkapitel 13. Chat-Request-Protokoll · einsortiert in: Stufe 7 · Protokoll und Analyse

### 13.1 Protokollname

ChatABC/1.0

### 13.2 Kontextanforderung

{  
"protocol": "ChatABC/1.0",  
"action": "collect-context",  
"requestId": "ABC-20260731-001",  
"workspace": "VIA Development",  
"include": \[  
"VIA.WPF/src/\*\*/XDataGrid\*.cs",  
"VIA.WPF/src/\*\*/XDataGrid\*.xaml",  
"VIA.WPF/tests/\*\*/\*XDataGrid\*.cs"  
\],  
"exclude": \[  
"\*\*/bin/\*\*",  
"\*\*/obj/\*\*"  
\],  
"options": {  
"includeRepositoryTree": true,  
"includeGitStatus": true,  
"includeGitDiff": true,  
"includeProjectFiles": true,  
"includeProjectReferences": true  
},  
"limits": {  
"maxFiles": 100,  
"maxFileBytes": 500000,  
"maxTotalBytes": 10000000  
}  
}

### 13.3 Dateiauswahl

{  
"protocol": "ChatABC/1.0",  
"action": "select-files",  
"files": \[  
"VIA.WPF/Controls/XDataGrid.cs",  
"VIA.WPF/Themes/XDataGrid.xaml"  
\]  
}

### 13.4 Symbolanforderung

Spätere Version:

{  
"protocol": "ChatABC/1.0",  
"action": "collect-symbols",  
"symbols": \[  
"XDataGrid",  
"XDataGridColumn"  
\],  
"options": {  
"includeDefinitions": true,  
"includeReferences": true,  
"includeTests": true,  
"includeXamlResources": true  
}  
}

### 13.5 Ausführungsplan

{  
"protocol": "ChatABC/1.0",  
"action": "execute-plan",  
"requestId": "ABC-20260731-001",  
"steps": \[  
{  
"type": "apply-patch"  
},  
{  
"type": "dotnet-build",  
"target": "VIA.WPF.sln",  
"configuration": "Debug"  
},  
{  
"type": "dotnet-test",  
"target": "VIA.WPF.sln",  
"configuration": "Debug",  
"noBuild": true  
}  
\]  
}

### Originalkapitel 22. Intelligente Kontextanalyse · einsortiert in: Stufe 7 · Protokoll und Analyse

Spätere Ausbaustufe mit Roslyn und WPF-spezifischer Analyse.

### 22.1 C

Automatisch ermitteln:

Definitionen

partielle Klassen

Basisklassen

Interfaces

Implementierungen

Referenzen

Aufrufer

abhängige Projekte

zugehörige Tests

### 22.2 WPF

Automatisch ermitteln:

XAML

Code-behind

ViewModel

DataContext

ControlTemplate

Styles

ResourceDictionary

MergedDictionaries

StaticResource

DynamicResource

Converter

Behaviours

MarkupExtensions

DataTemplates

Themes

Demo-Views

Tests

### 22.3 Beispiel

Eingabe:

XDataGrid

Vorschlag:

☑ Controls/XDataGrid.cs  
☑ Controls/XDataGridColumn.cs  
☑ Themes/XDataGrid.xaml  
☑ Themes/Generic.xaml  
☑ Behaviours/XDataGridResizeBehavior.cs  
☑ Tests/XDataGridTests.cs  
☑ Demo/Views/XDataGridDemoView.xaml  
☑ Demo/ViewModels/XDataGridDemoViewModel.cs

# 13. Stufe 8 · History, Sicherheit, Persistenz und Performance

Ein Tool, das Änderungen anwendet und Prozesse startet, braucht nachvollziehbare Vorgänge, stabile Speicherregeln und harte Sicherheitsgrenzen. Diese Stufe ist Querschnitt und Produktfestigkeit zugleich.

- Minimaler Verlauf zuerst: aktueller und letzte Vorgänge mit Baseline, Auswahl, Export, Patch, Build/Test.

- JSON zu Beginn; SQLite erst, wenn Umfang und Suchbedarf es rechtfertigen.

- Workspace-Grenzen, Secret-Erkennung, Path-Traversal, Symlinks/Junctions und Standardausschlüsse bleiben immer aktiv.

### Originalkapitel 23. History Studio · einsortiert in: Stufe 8 · History/Sicherheit/Persistenz/Performance

Jede Arbeit wird als Vorgang gespeichert.

ABC-20260731-001  
├─ Aufgabe  
├─ Repository-Baseline  
├─ Chat-Anforderung  
├─ Dateiauswahl  
├─ Kontextartefakt  
├─ Chat-Antwort  
├─ Patch  
├─ angewandte Änderungen  
├─ Build  
├─ Tests  
└─ Ergebnis

Gespeichert werden:

Request-ID

Zeitpunkt

Workspace

Repository

Branch

Commit

Dateihashes

Exportmanifest

Patch

Freigaben

Build

Tests

Rücknahmeinformationen

### Originalkapitel 24. Sicherheitskonzept · einsortiert in: Stufe 8 · History/Sicherheit/Persistenz/Performance

### 24.1 Repository-Grenze

Dateien dürfen nur innerhalb freigegebener Workspace-Roots verarbeitet werden.

Nicht erlaubt:

..\\.\AppData  
C:\Users\Claus\\ssh  
\\Server\Freigabe

### 24.2 Symlinks und Junctions

Prüfen:

symbolische Links

Junctions

Reparse Points

Ziele außerhalb des Workspaces

### 24.3 Standardausschlüsse

.git/  
.vs/  
bin/  
obj/  
TestResults/  
packages/  
node_modules/  
artifacts/  
coverage/  
\*.pfx  
\*.p12  
\*.snk  
\*.pem  
\*.key  
\*.secrets.json  
appsettings.Production.json

### 24.4 Secret-Erkennung

Suchen nach:

API-Schlüsseln

Tokens

Passwörtern

privaten Schlüsseln

Connection Strings

GitHub Tokens

Cloud-Credentials

Datenbankzugängen

Treffer werden blockiert und müssen ausdrücklich freigegeben werden.

### 24.5 Risikoklassen

Niedrig  
Mittel  
Hoch  
Kritisch

Beispiele:

Dateien lesen Niedrig  
ZIP erzeugen Niedrig  
dotnet build Niedrig  
Patch anwenden Mittel  
Datei löschen Hoch  
PowerShell mit Netzwerkzugriff Kritisch

### Originalkapitel 27. Solution-Struktur · einsortiert in: Stufe 8 · History/Sicherheit/Persistenz/Performance

### 27.1 Langfristig

ChatABC.sln  
│  
├─ src/  
│ ├─ ChatABC.App  
│ ├─ ChatABC.Core  
│ ├─ ChatABC.Workspaces  
│ ├─ ChatABC.Solutions  
│ ├─ ChatABC.Repositories  
│ ├─ ChatABC.Selection  
│ ├─ ChatABC.Protocol  
│ ├─ ChatABC.Context  
│ ├─ ChatABC.Export  
│ ├─ ChatABC.Git  
│ ├─ ChatABC.Patching  
│ ├─ ChatABC.Build  
│ ├─ ChatABC.Testing  
│ ├─ ChatABC.Execution  
│ ├─ ChatABC.Security  
│ ├─ ChatABC.Persistence  
│ └─ ChatABC.Analysis  
│  
└─ tests/  
├─ ChatABC.Core.Tests  
├─ ChatABC.Solutions.Tests  
├─ ChatABC.Repositories.Tests  
├─ ChatABC.Selection.Tests  
├─ ChatABC.Protocol.Tests  
├─ ChatABC.Export.Tests  
├─ ChatABC.Git.Tests  
├─ ChatABC.Patching.Tests  
├─ ChatABC.Execution.Tests  
├─ ChatABC.Security.Tests  
└─ ChatABC.IntegrationTests

### 27.2 Pragmatischer Start

ChatABC.App  
ChatABC.Core  
ChatABC.Infrastructure  
ChatABC.Protocol  
ChatABC.Tests

Erst bei tatsächlichem Bedarf weiter aufteilen.

### 27.3 Coconut Core

ChatABC.Core kann intern den Spitznamen Coconut Core tragen.

In öffentlichem Code sollten Projekt- und Klassennamen dennoch fachlich und verständlich bleiben.

### Originalkapitel 28. Persistenz · einsortiert in: Stufe 8 · History/Sicherheit/Persistenz/Performance

### 28.1 Zu speichern

Workspaces

Solutions

Repository-Pfade

Einstellungen

Auswahlprofile

Buildprofile

Testprofile

Vorgangshistorie

Exportmanifeste

Patchmetadaten

### 28.2 Technologie

Anfang:

JSON

Später:

SQLite

### 28.3 Nicht speichern

Passwörter

API-Schlüssel

Tokens

private Schlüssel

vollständige Clipboard-Historie

### Originalkapitel 29. Performance · einsortiert in: Stufe 8 · History/Sicherheit/Persistenz/Performance

### 29.1 Dateisystem

Directory.EnumerateFiles

asynchrone Verarbeitung

begrenzte Parallelität

Streaming

Größenprüfung vor dem Lesen

Binärdateierkennung

Metadaten-Cache

### 29.2 TreeView

UI-Virtualisierung

Lazy Loading

inkrementelle Auswahlzustände

gefilterte Ansicht ohne Neuaufbau

asynchrone Knotenerzeugung

### 29.3 Hashing

nur bei Bedarf

Cache nach Pfad, Größe und Änderungszeit

begrenzte Parallelität

Hintergrundverarbeitung

### 29.4 MSBuild

Evaluation cachen

Cache bei Projektänderungen invalidieren

mehrere Target Frameworks berücksichtigen

Ladefehler pro Projekt isolieren

### 29.5 Git

kein permanentes Polling

FileSystemWatcher mit Debouncing

manuelle Aktualisierung

Diffs nur bei Bedarf

# 14. Stufe 9 · Integrationen, Komfort und Ökosystem

Diese Stufe enthält alles, was cool ist, aber den ersten Arbeitsfluss nicht blockieren darf: Explorer-Kontextmenü, CLI, URL-Protokoll, Visual-Studio-/Rider-Bridge, lokale API, Plugin-System, Tray und umfangreiche Dashboards.

- CLI und URL-Protokoll kommen, wenn die internen Workflows stabil genug sind, um von außen sicher aufgerufen zu werden.

- Tray gehört zu Clipboard Bongo, aber erst nach einem stabilen sichtbaren Modus.

- Visual-Studio-/Rider-Bridge ist Komfort, nicht Kernbetrieb.

- Plugin-System erst nach klaren stabilen Interfaces.

# 15. Abnahmewellen

Statt einer einzigen riesigen 1.0-Abnahme gibt es Wellen. Jede Welle ist nutzbar und testbar.

| **Welle**        | **Abnahme**                                                                                                                                 |
|------------------|---------------------------------------------------------------------------------------------------------------------------------------------|
| Context Bongo    | Workspace öffnen, Dateianforderung erkennen, Mehrdeutigkeiten lösen, Kontext direkt kopieren, Git-Basis dokumentieren, Secrets blockieren.  |
| Clipboard Bongo  | Modus sichtbar aktivieren/deaktivieren, Clipboard-Text erkennen, bei Unsicherheit prüfen, keine Historie, keine Browser-/Tastatursteuerung. |
| Diff Bongo       | Status/diff/diff-stat und geänderte Dateien reproduzierbar für Chat kopieren.                                                               |
| Patch Bongo      | Unified Diff prüfen, dateiweise freigeben, anwenden, Rücknahme durchführen.                                                                 |
| Build/Test Bongo | Build/Test starten, abbrechen, strukturierte Fehler und Chat-Bericht liefern.                                                               |
| Execution        | Nur erlaubte Aktionen, sichtbare Freigabe, Logs, Timeout, Abbruch. Exec Script light nach strengem Parser.                                  |
| Produktreife     | Performance, Installer, Dokumentation, Einstellungen, optionaler Humor-/Firmenmodus.                                                        |

# 16. Integrierte Mini-Masterplan-Regeln

Die folgenden Punkte aus dem Mini-Masterplan sind als verbindlicher Umsetzungsfilter in diese Fassung übernommen.

| **Mini-Regel**                           | **Umsetzung in dieser Fassung**                                                      |
|------------------------------------------|--------------------------------------------------------------------------------------|
| Kontext schneller bereitstellen          | Stufe 1 Context Bongo, Stufe 2 Clipboard Bongo, Stufe 3 Diff Bongo.                  |
| Änderungen sicher übernehmen             | Stufe 4 Patch Bongo mit Baseline, Pfadprüfung und Rücknahme.                         |
| Ergebnisse reproduzierbar zurückgeben    | Stufe 5 Build/Test Bongo und strukturierte Chat-Berichte.                            |
| Kein IDE-Nachbau                         | UI zeigt aktuellen Workflow; Details erscheinen in Vorschau, Details oder Warnungen. |
| Sicherheit nicht nachrüsten              | Security ist Querschnitt jeder Stufe und vor allem bei Patch/Execution verbindlich.  |
| Keine Komfortfunktion blockiert den Kern | Clipboard Bongo früh, aber begrenzt; Tray/Automatik-Komfort später.                  |

# 17. Arbeitsmodus für Codex und Mensch

Dieses Dokument darf Codex nicht als Einladung zum Big-Bang lesen. Jede Stufe wird einzeln freigegeben, umgesetzt, gebaut, getestet und manuell abgenommen.

- Vor jeder Änderung: frische Bestandsaufnahme und aktuelle vollständige Dateien.

- Keine Branch-Wechsel, Commits, Pushes oder Löschungen durch normale Patch-Skripte.

- Keine neuen Abhängigkeiten ohne Zustimmung.

- Keine Architekturspaltung nur wegen schöner Diagramme.

- An schlechten Tagen bleibt der Affe vom Werkzeugschrank weg. An guten Tagen bekommt er einen neuen Knopf.

- Der Diff ist der Lügendetektor.

# 18. Vollständiges Feature-Inventar gegen Vergessen

Diese kompakte Liste ist die Kontrollliste, damit bei späteren Codex-Aufträgen kein altes Feature verloren geht.

| **Bereich**                   | **Enthaltene Features**                                                                                                                                                                    |
|-------------------------------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Kontext                       | Dateianforderungen, Smart Paste, Auswahl, Kontextpaket, Markdown, ZIP, Manifest, SHA-256, Encoding, Zeilenenden, Git-Status je Datei, Projektregeln, Aufgabenbeschreibung.                 |
| Workspace/Solution/Repository | Workspace, Multi-Repository, Solution-Sicht, Repository-Sicht, MSBuild, Projektverweise, Paketverweise, Content/None/Resource/Page, Directory.Build.\*, bevorzugte Solution.               |
| Auswahl                       | CheckTreeView, Tri-State, Suche, Filter, nur geänderte Dateien, nur Tests, Projektabhängigkeiten, zugehörige Tests, symbolbasierte Auswahl, Duplikate entfernen.                           |
| Clipboard                     | Ctrl+V als Befehl, Clipboard Bongo, aktivierbarer Hintergrundmodus, Tray später, keine Historie, kein Keylogger, keine Browser-Fernsteuerung.                                              |
| Git                           | Root, Remote, Branch, Commit, Upstream, ahead/behind, staged/unstaged/untracked/deleted/renamed, Diffs, Stabilitätsprüfung beim Export, keine automatischen Commits.                       |
| Patch                         | Unified Diff, Git Patch, vollständige Dateien, Dateiänderungs-JSON, Baseline, Diff-Vorschau, Hunk später, Anwendung, Rücknahme, Konflikte, git apply --check.                              |
| Build/Test                    | Restore, Clean, Build, MSBuild, Profile, Exitcode, Laufzeit, Fehler/Warnungen, Testfilter, Testklasse, einzelner Test, Fehlerbericht für Chat.                                             |
| Execution                     | git/dotnet/msbuild/pwsh, integrierte Aktionen, parametrisierte Aktionen, Exec Script light, freies PowerShell später, Risikoanalyse, stdout/stderr, Timeout, Abbruch.                      |
| Analyse/Protokoll             | ChatABC/1.0, Request-ID, collect-context, select-files, collect-symbols, execute-plan, Roslyn, WPF-Ressourcen, XAML, ViewModel, Tests, Abhängigkeiten.                                     |
| History/Persistenz            | OperationRecord, Request-ID, Workspace, Branch, Commit, Dateihashes, Exportmanifest, Patch, Freigaben, Build/Test, JSON, SQLite später.                                                    |
| Security                      | Workspace-Grenzen, Path Traversal, UNC/Fremdpfade, Symlinks/Junctions, bin/obj/.git/.vs/node_modules/TestResults, Secrets, Risiko-Klassen, keine automatischen Downloads/Netzwerkzugriffe. |
| UI/Produkt                    | Dashboard, Start, Kontext, Änderungen, Build & Tests, Einstellungen, Details/Warnungen, Themes, Light/Dark/System, Humor optional, Firmenmodus sachlich.                                   |
| Integrationen                 | Explorer-Kontextmenü, CLI, URL-Protokoll, lokale API, Visual-Studio-/Rider-Bridge, Plugin-System.                                                                                          |
| Projektplanung / ProjectHub   | Persistente Workspace-IDs, WorkspaceKey-Zuordnung, versionierte Work-/Result-Packages, CLI-Import, Development Session, Planungskontext im Context Studio, Diff-/Build-/Test-Ergebnisbericht, bewusste Kanban-Übernahme, keine gemeinsame Datenbank. |
| Marketing/Marke               | Ape, Banana, Coconut, As easy as One, Two, Three, Copy. Paste. Code., Clipboard Bongo, Manila-Schimpanse als klarer Humor, keine echte Behauptung.                                         |

# 19. Schlussformel

Dieses Dokument macht den alten Gesamt-Masterplan nicht kleiner. Es sortiert ihn so, dass Chat ABC früh nützlich wird und trotzdem die vollständige Vision behält.

Ape kopiert. Banana sortiert. Clipboard Bongo liefert. Coconut knackt. Der Kraken bleibt für Shortcuts in Rufweite. 🐒🍌🥥🐙

<!-- END WORD-BASIS -->

# Teil B · Fortschreibung und Umbau-Merker

---

# 20. Fortschreibung aus dem Umbau-Chat · verbindliche Ergänzungen

Diese Fortschreibung ergänzt die vollständig integrierte Word-Basis um Entscheidungen, Erkenntnisse und Umbau-Merker aus der praktischen Entwicklung von Chat ABC am 2. und 3. August 2026. Sie ist innerhalb dieser einzigen Leitfassung der jüngere und bei Widersprüchen vorrangige Planstand.

## 20.1 Geltung und Quellenhierarchie

Die vorstehende Fassung bleibt vollständig erhalten. Für neu beschriebene Funktionen und abweichende Prioritäten gilt diese Fortschreibung als jüngerer Planstand.

| Rang | Quelle | Bedeutung |
|---:|---|---|
| 1 | Aktuelle Projektregeln | Verbindliche Arbeits-, Git-, Sicherheits- und Auslieferungsregeln. |
| 2 | Aktuelle vollständige Dateien und neuester VS2AI-/Chat-ABC-Export | Technische Wahrheit für den tatsächlich vorliegenden Stand. |
| 3 | Diese Markdown-Leitfassung | Einzige verbindliche Produkt-, UX-, Integrations- und Roadmap-Quelle. |
| 4 | Übergaben und Chatprotokolle | Beleg und Entstehungsgeschichte; neue Entscheidungen müssen in diese Leitfassung übernommen werden. |
| 5 | Alte DOCX- und frühere Masterplanfassungen | Historische Quellen; nach Gegenprobe archivieren oder löschen, nicht parallel fortschreiben. |

Diese Leitfassung ist keine Einladung zu einem Big-Bang-Umbau. Jede Phase wird einzeln geplant, auf Basis aktueller vollständiger Dateien umgesetzt, gebaut, getestet und vom Benutzer manuell bestätigt.

## 20.2 Aktueller Produktstand als Umbau-Merker

Der konkrete Dateistand ist immer aus dem neuesten Export oder den aktuell gelieferten vollständigen Dateien abzuleiten. Der folgende Status beschreibt den fachlich bestätigten Stand des Umbaus und ersetzt keine technische Bestandsaufnahme.

| Bereich | Stand | Nächster Merker |
|---|---|---|
| Context Bongo | Dateianforderungen werden erkannt, Dateien aufgelöst, Mehrdeutigkeiten können ausgewählt und Kontextpakete erstellt werden. | Weiter als stabilen Kern behandeln; keine Regression durch Komfortfunktionen. |
| Einheitlicher Banana-Ablauf | Clipboard-Anforderung öffnet automatisch Banana und verarbeitet sie ohne manuellen Wechsel zwischen Banana und Coconut. | Banana bleibt die tägliche Hauptseite. |
| Banana-UX Phase 1a | Irreführende Strg+V-Texte bereinigt, Status nach Verarbeitung verbessert, doppelte Workspace-Warnung entfernt, leere Aktionen deaktiviert, Anforderung kompakter dargestellt. | Sprachliche Kleinigkeiten wie „Anforderung(en)“ konsequent zu „Dateiverweise“ vereinheitlichen. |
| Banana-Auswahl Phase 1b | Rechte Checkbox entfernt; grüner Haken und grauer Kreis sind die eigentliche Auswahl. Fehlende Dateien bleiben rot, mehrdeutige orange. | Keine zusätzliche visuelle Auswahlmarkierung, die mit der fachlichen Exportauswahl verwechselt werden kann. |
| Clipboard Bongo | Hintergrundbeobachtung, begrenzte Wiederholungen bei vorübergehend belegter Zwischenablage und Sequenzschutz sind vorhanden. | Automatischen Kontext-Rückschreibweg und Eigenausgabe-Unterdrückung ergänzen. |
| Diff Bongo | Git-Status, Diff, Diff-Stat und betroffene Dateien können für den Chat aufbereitet werden. | Als reproduzierbaren Kontrollweg erhalten. |
| Exec Script light | Streng erkannte PowerShell-Startmuster, sichtbare Bestätigung, Ausführung, Ergebnis- und Fehlerdialoge sind vorhanden. | Ziel-Workspace und Branch künftig verbindlich mitführen und prüfen. |
| Tray | Tray-Betrieb und Menü sind vorhanden. | Einfacher Linksklick soll Chat ABC öffnen; Rechtsklick behält das Menü; Doppelklick darf keine doppelte Aktion erzeugen. |
| ProjectHub-/Projektplanungsintegration | Die fachliche Arbeitsteilung und die benötigten Übergabeverträge sind geplant: ProjectHub verwaltet Was und Warum; Chat ABC übernimmt lokalen Workspace, Kontext, Git, Build, Tests und Ergebnisbericht. | Persistente Workspace-ID, Work-/Result-Package, Development Session und kleine Bridge nach den Kern-UX-Phasen vorziehen. |
| Falsch-positive Großanforderung | Bei einem breit kopierten Chat-/Kontextinhalt wurden einmal 271 Dateiverweise erkannt. Ein sauber kopierter Dreizeiler ergab korrekt drei Treffer. | Detector gegen komplette Kontextpakete, große Chat-Auswahlen und Eigenausgaben härten; Ursache vor weiteren Automatikstufen reproduzierbar testen. |

## 20.3 Unmittelbare Reihenfolge ab diesem Stand

1. Tray-Einfachklick als kleine abgeschlossene UX-Phase umsetzen und testen.
2. Workspace-Liste, stabile Workspace-ID, Persistenz und Workspace Guard einführen.
3. Automatisches Ersetzen der Zwischenablage nur für eindeutige und sichere Treffer einführen.
4. Erfolgs-, Prüf- und Falscher-Workspace-Toasts ergänzen.
5. „Trainiere Deinen Chat“ zum echten Capability-Handshake ausbauen.
6. Solution Bongo mit Übersicht, vollständigem Snapshot und Delta-Paketen umsetzen.
7. Minimale ProjectHub Bridge vorbereiten: versionierte Verträge, CLI-Import, lokale Workspace-Zuordnung und Development Session.
8. ProjectHub-Kontext und Result Package mit Diff-/Build-/Test-Bezug ergänzen.
9. KI-neutrales Request- und Skriptformat stabilisieren.

---

# 21. One-Page Banana Workflow · täglicher Hauptweg

## 21.1 Seitenrollen

- **Ape** ist Einstieg, Erklärung und Training.
- **Banana** ist die zentrale tägliche Arbeitsseite für erkannte Anforderungen, Treffer, Auswahl, Warnungen und Ausgabe.
- **Coconut Core** bleibt der Bereich für fortgeschrittene Werkzeuge, Diagnose und technische Spezialfunktionen.

Die ABC-Marke bleibt sichtbar. Der normale Benutzer darf für den Standardablauf jedoch nicht zwischen Seiten hin- und herspringen müssen.

## 21.2 Glückspfad

1. Der Benutzer kopiert im Chat eine Dateianforderung.
2. Clipboard Bongo erkennt den Inhalt.
3. Chat ABC zeigt Banana, löst die Anforderung gegen den aktiven Workspace auf und markiert eindeutige Treffer.
4. Bei vollständig eindeutigen und sicheren Treffern erzeugt Chat ABC später automatisch das Kontextpaket und ersetzt damit die Zwischenablage.
5. Der Benutzer fügt im Chat nur noch mit Strg+V ein.

Der manuelle Button **Für Chat kopieren** bleibt als nachvollziehbarer Fallback erhalten.

## 21.3 Dateiauswahl

| Symbol | Bedeutung | Verhalten |
|---|---|---|
| ✓ grün | Gefunden und für das Kontextpaket ausgewählt | Klick entfernt die Datei aus der Auswahl. |
| ○ grau | Gefunden, aber nicht ausgewählt | Klick nimmt die Datei wieder in die Auswahl auf. |
| ? orange | Mehrdeutig | Zuerst einen Kandidaten auswählen. |
| × rot | Nicht gefunden oder blockiert | Nicht auswählbar; Prüfung erforderlich. |

Eine rote Markierung darf nicht für eine bewusst abgewählte, ansonsten gültige Datei verwendet werden. Rot bleibt Fehler, Blockade oder fehlendem Treffer vorbehalten.

## 21.4 Übererkennung verhindern

Der Request Detector muss zwischen einer echten Dateianforderung und einem bereits erzeugten Kontextpaket unterscheiden. Besondere Schutzfälle:

- komplette Chatverläufe oder sehr große Markierungen,
- Chat-ABC-Kontextpakete mit Manifest, Git-Basis und vielen Pfaden,
- eigene Clipboard-Ausgaben von Chat ABC,
- Build-/Testberichte,
- PowerShell-Skripte und Exec-Berichte,
- URLs und Domains,
- normale Prosa mit zufälligen Dateiendungen.

Für verdächtig große oder gemischte Inhalte darf Chat ABC nicht still Hunderte Treffer verarbeiten. Stattdessen erscheint eine Prüfung mit erkannter Inhaltsart und einer klaren Auswahl, welcher Workflow gemeint ist.

---

# 22. Workspace Switcher & Workspace Guard

Der aktive Workspace ist eine Sicherheitsgrenze. Ein falscher Workspace darf niemals still dazu führen, dass eine Demoänderung im Produktivprojekt oder eine Produktivänderung in einer Demo landet.

## 22.1 Sichtbarer Workspace im Header

In der freien Mitte des Hauptheaders erscheint ein deutliches, orangefarbenes Badge:

> **Aktueller Workspace: ChatABC ▾**

Orange ist bewusst gewählt: Der Workspace ist wichtig und muss beachtet werden; Grün würde fälschlich „alles sicher“ signalisieren.

Das Badge ist in allen Hauptbereichen sichtbar. Der vollständige Pfad steht im Tooltip und in Detailansichten.

## 22.2 Workspace-Liste

Der Umschalter zeigt mindestens:

- bekannte zuletzt verwendete Workspaces,
- den aktuell aktiven Workspace,
- **Workspace hinzufügen …**,
- **Liste verwalten …**,
- nicht erreichbare Einträge mit klarer Warnung.

In der ersten Ausbaustufe ist immer genau ein Workspace aktiv. Echte Multi-Workspace-/Multi-Repository-Kontexte bleiben eine spätere, eigene Architekturphase.

## 22.3 Persistenzentscheidung

Empfohlener Speicherort:

```text
%LOCALAPPDATA%\ChatABC\workspaces.json
```

Minimaler Inhalt:

- Anzeigename,
- vollständiger Root-Pfad,
- stabile interne Workspace-ID,
- zuletzt verwendet,
- optional bevorzugte Solution,
- keine Zugangsdaten,
- keine Git-Anmeldedaten,
- kein Quellcode.

Die Einführung dieser Datei ist eine Änderung an Persistenz und Dateiformat und darf erst nach ausdrücklicher Zustimmung umgesetzt werden. Ohne Zustimmung bleibt die Liste sitzungsbezogen.

## 22.4 Verbindliche Workspace-Identität

Jedes Kontextpaket erhält einen deutlich sichtbaren Zielvertrag:

```text
Verbindliches Änderungsziel

Workspace-ID: ABC-8F42C1
Workspace: ChatABC.DemoBongo
Repository-Root: C:\...\ChatABC.DemoBongo
Solution/Projekt: ChatABC.DemoBongo.csproj
Branch: feature/demo-alf-bongo
Commit: 6c523d4...
```

Dazu gehört die Anweisung:

> Änderungen dürfen ausschließlich für dieses Ziel erstellt werden. Widerspricht die Benutzeranweisung dem Ziel-Workspace, muss der Chat stoppen und nachfragen.

Pfad und Branch allein sind nützliche Informationen, aber keine stabile Identität. Die Workspace-ID macht Wechsel und Verwechslungen eindeutig erkennbar.

## 22.5 Chat-Sitzungsbindung

Das Training oder die Projektübersicht kann zusätzlich eine Sitzung kennzeichnen:

```text
ChatABC-Session: BONGO-4711
Workspace-ID: ABC-8F42C1
```

Alle folgenden Pakete dieses Chats tragen dieselben Kennungen. Wechselt der aktive Workspace, erkennt der Chat den Bruch und stoppt vor einer fachlichen Änderung.

## 22.6 Verhalten beim Workspace-Wechsel

Beim Wechsel gilt:

- Chat ABC wechselt niemals still oder automatisch zu einem anderen Workspace.
- Der neue aktive Workspace wird sofort sichtbar bestätigt.
- Eine vorhandene harmlose Dateianforderung wird im neuen Workspace neu aufgelöst.
- Bereits erkannte Patches, Skripte, Änderungspläne und andere scharfe Aktionen werden ungültig und müssen neu geprüft werden.
- Ergebnisse des alten Workspace werden nicht als gültig für den neuen Workspace weiterverwendet.
- Ein Wechsel erzeugt einen kurzen Hinweis:

> **Workspace gewechselt**  
> Jetzt aktiv: `ChatABC.DemoBongo`

## 22.7 Falscher-Workspace-Erkennung

Bei null Treffern oder einem deutlichen Widerspruch zwischen Anfrage und Workspace:

> **Hey Kasperle – prüfe den Workspace.**  
> Im aktiven Workspace `OmasGeburtstagsApp` wurde keine angeforderte Datei gefunden.

Im Firmenmodus sachlich:

> **Keine angeforderte Datei im aktiven Workspace gefunden.**  
> Bitte Workspace und Projektziel prüfen.

Eine besonders gefährliche Richtung ist ausdrücklich abzusichern:

- Aktiver Workspace ist `ChatABC`.
- Der Benutzer glaubt, in `ChatABC.DemoBongo` zu arbeiten.
- Die Anforderung lautet sinngemäß: „Baue ALF in MainWindow ein.“

Der Chat muss bei einem solchen Widerspruch stoppen. Chat ABC muss ein für die Demo gedachtes Skript zusätzlich am Ziel-Workspace ablehnen. Das Skript selbst muss als letzte Schranke Root, Workspace-ID und Branch prüfen.

## 22.8 Mehrschichtige Schranke

1. Header zeigt den aktiven Workspace unübersehbar.
2. Toast nennt den Workspace.
3. Kontextpaket enthält den verbindlichen Zielvertrag.
4. Chat erkennt Widersprüche und fragt nach.
5. Chat ABC prüft Skriptziel gegen aktiven Workspace.
6. Das Skript prüft Repository-Root, Workspace-ID, Projekt und Branch selbst.

Kein automatischer Workspace-Wechsel, kein „wird schon passen“.

---

# 23. Clipboard Bongo · automatischer Kontext-Rückweg

## 23.1 Zielbild

Der gewünschte Standardablauf lautet:

1. Im Chat die Dateianforderung kopieren.
2. Chat ABC erkennt, löst auf und baut den Kontext.
3. Chat ABC ersetzt die Zwischenablage automatisch durch das fertige Kontextpaket.
4. Im Chat nur noch Strg+V drücken.

Der Benutzer soll nicht zusätzlich **Für Chat kopieren** anklicken müssen, wenn das Ergebnis eindeutig und sicher ist.

## 23.2 Bedingungen für automatisches Kopieren

Automatisch kopiert wird nur, wenn:

- ein aktiver Workspace geladen ist,
- eine echte Dateianforderung erkannt wurde,
- alle angeforderten Dateien eindeutig gefunden wurden,
- mindestens eine Datei ausgewählt ist,
- keine Datei fehlt oder mehrdeutig ist,
- keine Datei durch die Sicherheitsrichtlinie blockiert wird,
- der Kontext vollständig und fehlerfrei gebaut wurde,
- der aktive Workspace während der Verarbeitung unverändert blieb.

Bei fehlenden, mehrdeutigen, blockierten oder technisch nicht lesbaren Dateien wird die ursprüngliche Anforderung nicht überschrieben. Banana zeigt die Prüfung.

## 23.3 Eigenausgabe-Unterdrückung

Das erzeugte Kontextpaket enthält selbst viele Pfade und könnte ohne Schutz erneut als Dateianforderung erkannt werden. Deshalb ist eine enge Eigenausgabe-Unterdrückung verbindlich:

- Vor dem eigenen Clipboard-Schreibvorgang wird die exakte Ausgabe oder ein sicherer Fingerabdruck registriert.
- Genau der dazugehörige nächste Clipboard-Vorgang wird einmalig ignoriert.
- Die Markierung wird danach verworfen.
- Ein späteres bewusstes erneutes Kopieren desselben Textes muss wieder erkannt werden können.
- Unbeteiligte Clipboard-Inhalte dürfen nicht dauerhaft unterdrückt werden.

Keine globale Text-Blacklist und keine vollständige Clipboard-Historie.

## 23.4 Sichtbarer Modus

Empfohlene Einstellung:

> **Kontext bei eindeutigen Treffern automatisch kopieren**

Der Zustand muss sichtbar und im Tray-Menü nachvollziehbar sein. Der Button **Für Chat kopieren** bleibt als Fallback verfügbar.

---

# 24. Toast-System · Erfolg, Prüfung und Workspace-Gefahr

Toasts ergänzen die UI, weil der Benutzer nicht ständig Chat ABC beobachten soll. Sie ersetzen keine Sicherheitsanzeige und keine prüfbaren Details in Banana.

## 24.1 Erfolg

Nur nach vollständig erfolgreichem automatischem Build und Clipboard-Schreibvorgang, etwa vier Sekunden:

> **Kontext für „ChatABC“ ist bereit.**  
> Jetzt im Chat nur noch **Strg+V** drücken.

Der Workspace-Name ist Bestandteil der Meldung.

## 24.2 Prüfung nötig

Bei fehlenden, mehrdeutigen, blockierten oder nicht lesbaren Dateien, etwa sieben Sekunden:

> **Das war wohl nix.** 😅  
> `2 Dateien fehlen · 1 Datei ist mehrdeutig.`  
> Bitte in Chat ABC prüfen.

Ein Klick öffnet oder aktiviert Chat ABC direkt auf Banana mit den problematischen Einträgen.

Im Firmenmodus:

> **Prüfung erforderlich.**  
> `2 Dateien fehlen · 1 Datei ist mehrdeutig.`

## 24.3 Offensichtlich falscher Workspace

Humormodus:

> **Hey Kasperle – stell erst mal den richtigen Workspace ein.**  
> Aktiv: `OmasGeburtstagsApp`

Firmenmodus:

> **Möglicherweise ist der falsche Workspace aktiv.**  
> Aktiv: `OmasGeburtstagsApp`

## 24.4 Regeln

- Kein Toast für gewöhnlichen Clipboard-Text.
- Kein Erfolgs-Toast, bevor der Clipboard-Schreibvorgang sicher abgeschlossen ist.
- Keine Erfolgsbehauptung bei fehlenden, mehrdeutigen oder blockierten Dateien.
- Toasts schließen automatisch, dürfen aber anklickbar sein.
- Bei verborgenem Hauptfenster erscheinen sie eigenständig und sichtbar, ohne den Tray-Zustand ungewollt zu verändern.
- Eine erkannte Dateianforderung ergibt genau ein Ergebnis: Erfolg oder Prüfung, nicht beides.

---

# 25. „Trainiere Deinen Chat“ · Capability-Handshake

Der Name **Training** soll künftig mehr bedeuten als einen allgemeinen Hinweistext. Die Funktion übermittelt dem Chat die Fähigkeiten, Regeln und offenen Anforderungsformate von Chat ABC.

## 25.1 Was der Chat nach dem Training weiß

- wie vollständige aktuelle Dateien angefordert werden,
- wie eine Solution- oder Projektübersicht angefordert wird,
- wie ein vollständiger Solution-Snapshot angefordert wird,
- wie nur Änderungen seit einem Snapshot angefordert werden,
- wie Git-Änderungen und Build-/Testberichte angefordert werden,
- dass Workspace-ID, Root und Branch verbindlich sind,
- dass bei Workspace-Widersprüchen gestoppt werden muss,
- dass Chat ABC sensible Dateien blockiert,
- dass Skripte niemals automatisch ausgeführt werden,
- welche Ausgabegrößen und Paketarten unterstützt werden,
- dass Chat ABC KI-anbieterunabhängig arbeitet.

## 25.2 Capability-Block

Beispiel:

```text
CHAT-ABC-CAPABILITIES: 1
Workspace-ID: ABC-8F42C1
Session: BONGO-4711
Supports:
- FILES
- PROJECT-OVERVIEW
- SOLUTION-SNAPSHOT
- CHANGES-SINCE-SNAPSHOT
- GIT-CHANGES
- BUILD-REPORT
- TEST-REPORT
- SCRIPT-LAUNCH-REQUEST
Rules:
- Stop on workspace mismatch
- Request complete current files for code changes
- Never assume unavailable file contents
```

## 25.3 Offenes Anforderungsformat

Eine kompakte, menschenlesbare Form bleibt erlaubt. Zusätzlich kann der Chat ein stabiles Format verwenden:

```text
CHAT-ABC-REQUEST: 1
TYPE: PROJECT-OVERVIEW
DETAIL: FULL
WORKSPACE-ID: ABC-8F42C1
```

Das Protokoll ist offen dokumentiert und nicht an ChatGPT, Claude, Gemini oder einen anderen Anbieter gebunden.

## 25.4 Training als Start eines Entwicklungs-Chats

Empfohlener Start:

1. Workspace wählen.
2. **Trainiere Deinen Chat** ausführen.
3. Capability- und Workspace-Block in den Chat einfügen.
4. Der Chat fordert je nach Aufgabe Projektübersicht, Full Snapshot oder gezielte Dateien an.
5. Alle weiteren Pakete bleiben an Workspace-ID und Session gebunden.

---

# 26. Solution Bongo · Overview, Full Snapshot & Delta

Solution Bongo bringt die Stärke von VS2AI als integrierten Chat-ABC-Workflow zurück. Der Chat soll nicht nur Dateinamen sehen, sondern das Produkt und seine Architektur verstehen können.

## 26.1 Stufe A · Solution Overview

Eine kompakte, aber aussagekräftige Projektkarte enthält:

- Workspace, Root, Workspace-ID, Branch und Commit,
- Solutions und Projekte,
- Ziel-Frameworks,
- Projekt- und Paketverweise,
- vollständige relevante Verzeichnis- und Dateistruktur,
- Views, ViewModels, Services, Models, Tests und Ressourcen,
- zentrale Einstiegspunkte,
- Build- und Teststruktur,
- Git-Zustand,
- Architekturhinweise aus Projektdateien und Schlüsseldateien,
- explizite Kürzungs- und Ausschlusshinweise.

Damit kann ein Chat typischerweise erkennen, ob es sich beispielsweise um ein WPF-Mockup-Tool, eine Warenwirtschaft, eine Bibliothek oder eine Test-Solution handelt und welche Hauptfunktionen vorhanden sind.

## 26.2 Stufe B · Full Solution Snapshot

Optional und ausdrücklich bestätigt:

```text
CHAT-ABC-REQUEST: 1
TYPE: SOLUTION-SNAPSHOT
MODE: FULL
WORKSPACE-ID: ABC-8F42C1
```

Der Full Snapshot enthält den gesamten relevanten Quelltext:

- vollständige Text- und Codedateien,
- keine gekürzten Methoden oder Regionen,
- Manifest mit Pfad, Größe und SHA-256,
- Git-Basis und Erstellzeitpunkt,
- projekt- bzw. repository-relative Pfade,
- klare Liste ausgelassener Dateien,
- keine `bin`, `obj`, `.git`, `.vs`, `node_modules` oder `TestResults`,
- keine blockierten Secrets, Schlüssel oder Zertifikate,
- Binärdateien nur als Metadaten, sofern nicht ausdrücklich und sicher unterstützt.

Große Snapshots werden kontrolliert in nummerierte Teile zerlegt:

```text
Snapshot-ID: USERFLOW-2026-08-02-001
Teil: 1 von 6
Workspace-ID: ABC-8F42C1
```

Alle Teile müssen dieselbe Snapshot-ID und technische Basis tragen.

## 26.3 Stufe C · Changes Since Snapshot

Nach einem vollständigen Einstieg wird nicht ständig der gesamte Code erneut geliefert. Stattdessen:

- geänderte vollständige Dateien,
- neue und gelöschte Dateien,
- Git-Diff und Diff-Stat,
- Branch-/Commit-Änderungen,
- aktualisierte Projektkarte bei Architekturänderungen,
- Verweis auf die ursprüngliche Snapshot-ID.

Produktformel:

> **Einmal das volle Gehirn laden, danach nur noch die neuen Gedanken.**

## 26.4 Bedienung

Vorgesehene Aktionen:

- **Projektübersicht für Chat kopieren**
- **Vollständigen Solution-Snapshot erstellen …**
- **Änderungen seit Snapshot kopieren**

Ein Full Snapshot ist nie ein stiller Automatismus. Chat ABC zeigt vorher Dateianzahl, Größe, geschätzten Umfang, Ausschlüsse und Sicherheitswarnungen.

## 26.5 Verhältnis zu VS2AI

Chat ABC soll die bisherige VS2AI-Stärke vollständig abdecken:

- komplette Projektkenntnis zu Beginn eines Chats,
- verständliche Architektur- und Featureanalyse durch die KI,
- vollständige technische Wahrheit auf Wunsch,
- danach schlanke Delta-Pakete,
- zusätzlich der sichere Rückweg für Patches, Skripte, Build und Tests.

---

# 27. KI-Neutralität · das Schweizer Taschenmesser

Chat ABC ist kein ChatGPT-Zubehör, sondern eine lokale Entwicklungsbrücke für unterschiedliche KI-Chats.

## 27.1 Unterstützbares Grundprinzip

Jede KI, die Text und Code lesen und erzeugen kann, kann mit Chat ABC arbeiten:

- ChatGPT,
- Claude,
- Gemini,
- Copilot,
- lokale Modelle,
- zukünftige Web-Chats.

Nicht jede Oberfläche kann beliebige Dateien direkt als Download erzeugen. Deshalb braucht Chat ABC zwei gleichwertige Skriptwege.

## 27.2 Skriptweg A · heruntergeladene Datei

- Die KI stellt eine `.ps1` bereit.
- Der Benutzer lädt sie herunter.
- Chat ABC erkennt den sicheren Startblock.
- Chat ABC zeigt Skriptname, Ziel, Risiken und Bestätigung.
- Erst nach ausdrücklicher Freigabe wird ausgeführt.

## 27.3 Skriptweg B · vollständig kopierter Skriptblock

Eine KI ohne Datei-Download kann liefern:

```text
CHAT-ABC-SCRIPT: 1
Dateiname: ChatABC-WorkspaceGuard.ps1
Ziel-Workspace: ChatABC
Workspace-ID: ABC-8F42C1
Erwarteter Branch: feature/workspace-guard
Änderungen:
- MainWindow.xaml
- ViewModels/MainViewModel.cs
```

Danach folgt das vollständige Skript. Chat ABC erkennt den Block, zeigt ihn zur Prüfung und darf ihn erst nach ausdrücklicher Bestätigung als lokale temporäre Datei speichern und starten.

## 27.4 Sicherheitsregeln

- Niemals allein wegen eines erkannten Headers ausführen.
- Skript vollständig anzeigen oder prüfbar machen.
- Workspace-ID, Root, Branch und betroffene Dateien anzeigen.
- Keine URL, kein `iex`, kein `Invoke-Expression`, kein `EncodedCommand`, kein versteckter Start und kein `RunAs` im frühen sicheren Modus.
- Keine automatischen Commits, Merges, Pushes, Branch-Wechsel oder Branch-Löschungen in normalen Änderungsskripten.
- Fehler, Rücknahme und Ergebnis für den Chat strukturiert bereitstellen.

## 27.5 Produktpositionierung

> **Chat ABC ist das KI-neutrale Schweizer Taschenmesser zwischen Chat, Solution, Repository und Entwickler.**

Der Chat schlägt vor. Chat ABC prüft Ziel und Form. Der Benutzer entscheidet.

---

# 28. Exec Script Bongo · angenehme lokale Ausführung

Der praktische Nutzen ist bereits sichtbar: Der Benutzer muss weder eine PowerShell öffnen noch den Downloadordner durchsuchen.

## 28.1 Gewünschter Standard

Ein robustes Änderungsskript:

- prüft den Repository-Pfad,
- bricht auf `main`/`master` bei fachlichen Änderungen ab,
- prüft den erwarteten Arbeitsbranch,
- erstellt Backups aller von ihm veränderten Dateien,
- validiert erwartete Codeblöcke exakt,
- ändert nur vereinbarte Dateien,
- baut Debug,
- baut Release,
- führt relevante Selbsttests aus,
- führt `git diff --check` aus,
- stellt bei Fehlern alle eigenen Änderungen wieder her,
- startet die gebaute Debug-EXE direkt,
- verwendet nicht `dotnet run`,
- verändert Staging Area und Git-Zustand nicht heimlich.

## 28.2 Laufende App

Wenn die Debug-App noch läuft:

1. Das Skript erkennt die laufende EXE.
2. Es fordert freundlich zum Schließen auf.
3. Es wartet, ohne die App gewaltsam zu beenden.
4. Nach dem Schließen setzt es selbstständig fort.
5. Nach erfolgreichem Build und Test startet es die neue Debug-EXE.

Dieses Verhalten ist als Standard für kommende Chat-ABC-Skripte festzuhalten.

## 28.3 Tray-Einfachklick

- einfacher Linksklick: Chat ABC öffnen oder wiederherstellen,
- Rechtsklick: Tray-Menü,
- Doppelklick: darf ebenfalls öffnen, aber keine zweite Ausführung auslösen.

---

# 29. Workspace- und Skriptvertrag

Kontextpakete, Patches und Skripte müssen langfristig denselben Zielvertrag verstehen.

## 29.1 Gemeinsame Felder

```text
Workspace-ID
Workspace-Name
Repository-Root
Solution/Projekt
Branch
Commit/Baseline
ChatABC-Session
Request-ID
Erstellzeitpunkt
```

## 29.2 Abbruchbedingungen

Ein scharfer Vorgang wird abgebrochen, wenn:

- Workspace-ID nicht übereinstimmt,
- Root außerhalb des freigegebenen Workspace liegt,
- Branch nicht dem erwarteten Arbeitsbranch entspricht,
- Baseline oder erwartete Codeblöcke abweichen,
- der Vorgang für `main`/`master` fachliche Änderungen enthält,
- sensible oder fremde Pfade betroffen sind,
- der Benutzer das Ziel nicht ausdrücklich bestätigt hat.

## 29.3 Kein falsches Sicherheitsgefühl

Die Workspace-ID ersetzt keine Pfad-, Branch-, Baseline- und Inhaltsprüfung. Sie ist eine zusätzliche, leicht verständliche Projektplombe.

---

# 30. Humor-Modus, Firmenmodus und Markenplätze

Humor ist Teil der Marke, bleibt aber optional. Firmenkunden erhalten dieselben Funktionen mit sachlichen Texten und ohne Schimpansen-, Kasperle- oder Boxmotive.

## 30.1 Qualitätssicherung Manila

Geeignete Platzierung: Info-/Über-Seite oder Making Of.

> **„Wir haben Chat ABC einem Schimpansen aus Manila zum Testen gegeben. Nach drei Minuten hatte er sein erstes Kontextpaket erstellt. Nach fünf Minuten verlangte er Administratorrechte.“**  
> **Qualitätssicherung Manila.** 😂

Der Text ist klar als humorvolle Produktgeschichte zu kennzeichnen und niemals als tatsächliche Behauptung darzustellen.

## 30.2 Coconut Core

Geeignete Platzierung: Coconut-Bereich, Ladebildschirm oder Info-Seite.

> **Außen Banana, innen Coconut – und tief im Core wird härter gearbeitet als im Mannheimer Dialekt gesprochen wird.**

## 30.3 Champions- und Knockout-Motiv

Das vorhandene Boxchampion-Motiv kann als augenzwinkernde Hommage verwendet werden. Es darf nicht den Eindruck erwecken, Muhammad Ali habe Chat ABC empfohlen.

> **Chat ABC – das Tool für wahre Champions!**  
> Versetzen Sie den Problemen mit dem Chat-Datei-Handling den Knockout.  
> Für alle, die keine Token-Fressmaschine füttern wollen, während sie selbst den Gürtel enger schnallen.

Geeignete Platzierung: Info-/Über-Seite, Marketing-Karussell oder optionaler Humorbereich.

## 30.4 Weitere Claims

- As easy as One, Two, Three
- Copy. Paste. Code.
- Hard inside. Smooth outside. Easy to use.
- Ape kopiert. Banana führt. Coconut liefert.
- Komplexität gehört in den Coconut Core – nicht auf den Schreibtisch des Benutzers.

---

# 31. Making Of Specials

Making Of Specials sammeln wahre Pannen und die daraus entstandenen Produktideen. Sie verbinden Humor, technische Lehre und Produktgeschichte.

## 31.1 Produktiv aus dem Papierkorb

Ein Kollege registrierte mühsam Dutzende ActiveX-Komponenten. Zunächst funktionierte alles. Am nächsten Tag lief nichts mehr.

Ursache: Die Komponenten waren direkt aus dem Papierkorb registriert worden. Nach dem Leeren des Papierkorbs zeigten die Registrierungen ins Nichts.

**Lehre:** Technisch erfolgreich ist nicht automatisch dauerhaft, reproduzierbar oder sinnvoll verortet.

## 31.2 ALF übernimmt die Warenwirtschaft

Gefahrenszenario:

- Der Benutzer glaubt, im Demo-Workspace zu arbeiten.
- Tatsächlich ist der Produktiv-Workspace aktiv.
- Der Chat soll ALF und einen dummen Spruch in `MainWindow` einbauen.
- Beim nächsten Start begrüßt ALF den Projektleiter in der Warenwirtschaft.

**Lehre:** Der aktive Workspace muss sichtbar, transportiert, chatseitig geprüft und skriptseitig hart validiert werden.

## 31.3 Die Wand, die zurückschlägt

Bei Lindy Electronics wurde eine Lagerhalle neu verputzt. Bei der Besichtigung sagte der Chef sinngemäß: „Oh, das sieht ja super aus.“ Kurz darauf war von außen ein Klopfen zu hören. Zentimeter für Zentimeter kam ein Moniereisen aus der frisch verputzten Wand.

Grund: Verputzer und Lehrling hatten Termine verwechselt. Draußen herausstehende Eisen wurden wegen der Hitze nicht abgesägt, sondern kurzerhand in die Wand geklopft. Der nächste Arbeitsschritt beförderte sie wieder nach innen.

**Lehre:** Ein lokales Problem kann scheinbar schnell gelöst sein und im nächsten Prozessschritt mit größerer Wucht zurückkommen.

## 31.4 Gemeinsame Moral

> Der Computer – und gelegentlich auch der Bauarbeiter – macht zuverlässig genau das, was man ihm sagt. Leider hört er nicht darauf, was man eigentlich meinte.

Die Geschichten dürfen in einer optionalen Making-Of-Seite erscheinen. Der sachliche Firmenmodus blendet sie aus.

---

# 32. Persistenz, Datenschutz und lokale Kontrolle · Ergänzung

## 32.1 Workspace-Liste

Die Workspace-Liste benötigt für Neustartfestigkeit eine kleine lokale, versionierte JSON-Datei. Vor Umsetzung ist die ausdrückliche Zustimmung zu Speicherort, Feldern und Format einzuholen.

## 32.2 Keine Clipboard-Historie

Clipboard Bongo speichert keine vollständige Historie. Für Sequenzschutz und Eigenausgabe-Unterdrückung werden nur kurzlebige technische Marker verwendet.

## 32.3 Full Snapshot

Ein vollständiger Snapshot wird nur nach sichtbarer Bestätigung erzeugt. Vorher zeigt Chat ABC:

- Anzahl Dateien,
- Gesamtgröße,
- geschätzten Text-/Tokenumfang,
- Ausschlüsse,
- blockierte sensible Dateien,
- Anzahl geplanter Paketteile.

## 32.4 Keine Anbieterbindung

Capability-, Request-, Snapshot- und Skriptformate werden als einfache Text-/Markdown-/JSON-Verträge dokumentiert. Keine Funktion darf eine proprietäre ChatGPT-, Claude- oder Gemini-API voraussetzen.

---

# 33. Erweiterte Abnahmewellen

## 33.1 Banana UX abgeschlossen

- Leere Exportaktionen sind deaktiviert.
- Leeren ist nur aktiv, wenn etwas zu leeren ist.
- Eindeutige Treffer werden sichtbar ausgewählt.
- Auswahl wird über Haken/Kreis bedient, nicht über eine zweite Checkbox.
- Status und Untertext widersprechen sich nicht.
- Große oder gemischte Clipboard-Inhalte erzeugen keine unkontrollierte Massenanforderung.

## 33.2 Tray UX

- einfacher Linksklick öffnet Chat ABC,
- Rechtsklick öffnet das Menü,
- Doppelklick löst keine doppelte Aktion aus,
- verborgener oder minimierter Zustand wird korrekt behandelt.

## 33.3 Workspace Switcher

- aktueller Workspace ist im Header immer sichtbar,
- Liste zeigt bekannte Workspaces,
- kein stiller automatischer Wechsel,
- Wechsel bestätigt den neuen Workspace,
- alte scharfe Vorgänge werden ungültig,
- Dateianforderung wird im neuen Workspace neu aufgelöst.

## 33.4 Workspace Guard

- Kontextpaket enthält Workspace-ID und Zielvertrag,
- Chat-Training erklärt die Stop-Regel,
- Skripte enthalten erwartetes Ziel,
- Chat ABC lehnt falsches Ziel ab,
- Skript prüft Root und Branch zusätzlich,
- Demo-/Produktiv-Verwechslung wird in einem Integrationstest abgedeckt.

## 33.5 Automatisches Clipboard Bongo

- eindeutiger sicherer Request wird automatisch gebaut und kopiert,
- Eigenausgabe löst keine Schleife aus,
- fehlende/mehrdeutige/blockierte Dateien überschreiben die Anforderung nicht,
- Button bleibt Fallback,
- Erfolg und Prüfung erzeugen genau einen passenden Toast.

## 33.6 Training und Solution Bongo

- Training übermittelt Capabilities, Workspace-ID und Regeln,
- Chat kann Overview, Full Snapshot und Delta anfordern,
- Overview vermittelt Produktzweck und Architektur,
- Full Snapshot enthält vollständige relevante Dateien,
- große Snapshots sind reproduzierbar geteilt,
- Deltas verweisen auf Snapshot-ID und Baseline,
- sensible Dateien bleiben blockiert.

## 33.7 KI-neutrale Skripte

- Download-Datei und kopierter Vollblock werden unterstützt,
- Zielvertrag wird angezeigt,
- keine automatische Ausführung,
- gleicher Sicherheitsstandard unabhängig vom KI-Anbieter,
- Ergebnis und Fehlerbericht können wieder in den Chat zurückgegeben werden.

---

# 34. Verbindliche nächste Umsetzungsetappen

| Etappe | Inhalt | Abnahme vor nächster Etappe |
|---:|---|---|
| 1c | Tray per einfachem Linksklick öffnen | Build Debug/Release, Selbsttest, manueller Tray-Test |
| 2a | Sichtbares Workspace-Badge und sitzungsbezogene Liste | manueller Wechseltest, kein stiller Wechsel |
| 2b | Workspace Guard mit Zielvertrag und Ungültigmachen scharfer Vorgänge | Demo-/Produktiv-Widerspruchstest |
| 2c | Persistente Workspace-Liste, stabile Workspace-ID und bevorzugte Solution | nur nach ausdrücklicher Zustimmung zu Speicherort und JSON-Format |
| 2d | Solution/Repository direkt in Visual Studio, Explorer oder Terminal öffnen | korrekte lokale Pfadauflösung, kein zentral gespeicherter Benutzerpfad |
| 3a | Automatischer Clipboard-Rückweg bei eindeutigen Treffern | Happy Path plus Eigenausgabe-Schleifentest |
| 3b | Erfolgs-, Prüf- und Workspace-Toasts | sichtbarer Test normal, minimiert und Tray |
| 3c | Detector-Härtung gegen Kontextpakete und Großkopien | Drei-Pfad-Test, Kontextpaket-Test, 271-Verweise-Regressionstest |
| 4a | Training als Capability-Handshake | Chat fordert Dateien und Overview korrekt an |
| 4b | Solution Overview | KI kann Zweck, Architektur und Hauptfeatures korrekt zusammenfassen |
| 4c | Full Snapshot und Delta | vollständige Dateien, Teilung, Snapshot-ID und Secretschutz |
| 5a | ProjectHub-Verträge und minimaler Kommandozeilenimport | Schema-/Versionsprüfung und sichere Fehlerfälle |
| 5b | WorkspaceKey-Auflösung und Development Work Package | richtiger lokaler Workspace, fehlende Zuordnung verständlich behandelbar |
| 5c | ProjectHub-Planungskontext im Context Studio und Chat-Auftrag | fachlicher und technischer Kontext sichtbar getrennt |
| 5d | Development Session und Result Package | CorrelationId, Git-Basis, Ergebnisdatei und bewusste Rückgabe |
| 5e | Diff-/Build-/Test-Ergebnisse mit ProjectHub-Bezug | Vorschlag „Testing“, aber keine automatische Kanban-Änderung |
| 6 | KI-neutrales Skriptformat | Download- und Copy-Block-Weg mit gleicher Freigabe |

Nach jeder Etappe:

1. Debug bauen.
2. Release bauen.
3. automatisierte Tests/Selbsttest ausführen.
4. `git diff --check` ausführen.
5. Benutzer manuell testen lassen.
6. Ergebnis bestätigen lassen.
7. Erst danach nächste Etappe beginnen.

---

# 35. Fortschreibungs-Schlussformel

Chat ABC soll dem Benutzer nicht nur Dateien zusammensuchen. Es soll den gesamten lokalen Übergang zwischen beliebigem KI-Chat und Softwareprojekt beherrschbar machen:

> **Projekt verstehen → Ziel absichern → Kontext liefern → Änderung prüfen → bauen und testen → Ergebnis zurückgeben.**

Einmal die Solution vollständig kennenlernen, danach nur noch gezielte Dateien und Deltas. Ein Workspace ist sichtbar und verbindlich. Ein Skript wird geprüft statt blind gestartet. Eindeutige Arbeit läuft als Bingo Bongo durch; Unsicherheit landet sichtbar auf Banana.

> **Außen Banana. Innen Coconut. Dazwischen das KI-neutrale Schweizer Taschenmesser.** 🐒🍌🥥🛠️

---

# 35.1 Produktglossar und Best Of · integrierter Anhang

Die Dokumente `Begriffserklärungen/ChatABC-Begriffserklärungen.md` und `Making/ChatABC-Best-of.md` sind als Produkt- und Making-Of-Unterlagen in diese Leitfassung übernommen. Sie ergänzen Sprache, Onboarding und Markenwirkung, erzeugen aber keine zweite Roadmap oder technische Wahrheit.

## 44.1 Offizielle Begriffe

| Begriff | Sachliche Bedeutung | Merksatz / Produktregel |
|---|---|---|
| **Chat ABC** | Lokale Entwicklungsbrücke zwischen KI-Chat, Softwareprojekt, Repository und Entwickler. | Ape kopiert. Banana führt. Coconut liefert. |
| **Ape** | Benutzerperspektive: möglichst wenig technische Mechanik kennen müssen. | Kopieren, prüfen, bestätigen statt Pfade und Buildbefehle auswendig lernen. |
| **Banana** | Weiche, schnelle tägliche Bedienoberfläche für Anforderungen, Treffer, Auswahl und Warnungen. | Eine Auswahlmechanik, ein sichtbarer Zustand. |
| **Coconut Core** | Robuster technischer Kern für Index, Git, Guards, Kontext, Build/Test und kontrollierte Prozesse. | Komplexität gehört in den Core, nicht auf den Schreibtisch. |
| **Context Bongo** | Dateianforderung erkennen, Pfade auflösen, Dateien auswählen und ein reproduzierbares Kontextpaket bauen. | Der Chat nennt Dateien, Chat ABC findet sie. |
| **Clipboard Bongo** | Bewusst aktivierte Zwischenablage-Automatik ohne Historie, Keylogger oder Skript-Autostart. | Benutzer: Bong. Chat ABC: Bing Bong. |
| **Diff Bongo** | Git-Status, Commit, Diff-Stat, Diff und betroffene Dateien für den Chat aufbereiten. | Der Diff ist der Lügendetektor. |
| **Solution Bongo** | Overview, bestätigter Full Snapshot und Delta seit einer Baseline. | Einmal das volle Gehirn, danach neue Gedanken. |
| **Exec Script Bongo** | Erkennen, Ziel prüfen und bewusstes Starten von Änderungsskripten. | Der Affe darf Bongo machen, aber nicht heimlich die Kettensäge starten. |
| **Workspace Guard** | Mehrschichtige Prüfung von Workspace-ID, Root, Branch und Baseline gegen falsche Ziele. | Die Workspace-ID ist eine Projektplombe, kein Freifahrtschein. |
| **WorkspaceKey** | Zentraler, pfadfreier Schlüssel für die lokale Workspace-Auflösung. | Projektverwaltung kennt keinen persönlichen Entwicklerpfad. |
| **Capability-Handshake** | KI-neutraler Trainingsblock über verfügbare Anforderungen und Sicherheitsregeln. | Keine Dateiinhalte erfinden; bei Zielwiderspruch stoppen. |
| **Development Work/Result Package** | Versionierte Dateiübergabe zwischen Hierax.Projects und Chat ABC. | Status bleibt ein Vorschlag, keine automatische Fachentscheidung. |
| **Development Session** | Technischer Vorgang, der Arbeitspaket, Ziel, Git-Basis, Kontext, Build/Test und Ergebnis verbindet. | Ein Vorgang, ein Artefakt. |

Die aktuelle Vertragsbezeichnung lautet `Hierax.Projects.WorkPackage/v1` beziehungsweise `Hierax.Projects.ResultPackage/v1`. Frühere ProjectHub-/VIA-Namen bleiben historische Entstehungsbegriffe.

## 44.2 Rhythmus, Sicherheit und Produktgefühl

Der Bongo-Begriff beschreibt ausdrücklich den erlebbaren Wechsel zwischen Chat, Benutzer und lokalem Tool:

```text
Chat fordert an → Benutzer kopiert (Bong) → Chat ABC prüft und verarbeitet (Bing)
→ Kontext liegt bereit (Bong) → Benutzer fügt im Chat ein.
```

Die Metapher ersetzt keine Sicherheitsregel. Sie gilt nur zusammen mit diesen Grenzen:

- keine vollständige Clipboard-Historie und keine Browsersteuerung,
- keine Freigabe sensibler Dateien,
- keine automatische Skriptausführung,
- bei fehlenden, mehrdeutigen oder falschen Dateien immer sichtbare Benutzerprüfung,
- aktuelle Dateien, frische Git-Ausgaben, Build, Tests und Benutzerabnahme statt Vertrauen in Erinnerung.

## 44.3 Widmung und Making-Of-Leitlinien

> **Ich widme dieses Tool dem begnadeten Bongo-Spieler und Physiker Richard Feynman – weil er mich so oft zum Lachen gebracht hat und einfach, weil er ein feiner Kerl war.**

Die **Bongo-Quantenelektrodynamik** ist dabei ausdrücklich eine humorvolle Hommage, keine Tatsachenbehauptung. Gleiches gilt für Qualitätssicherung Manila, den Codex-Narr, Entwicklungs-Kasper und die Stachelkeule. Der Humor darf die Oberfläche wärmer machen, niemals aber eine fachliche Entscheidung, Sicherheitsprüfung oder Dokumentation ersetzen.

Verbindliche Kurzformeln:

- **Hard inside. Smooth outside. Easy to use.**
- **Copy. Paste. Code.**
- **Kein Big Bang. Eine Phase, ein Build, ein Test, eine Bestätigung.**
- **Ein Workflow, ein Ergebnis. Ein Vorgang, ein Artefakt.**
- **Technische Wahrheit kommt aus aktuellen Dateien und frischen Ausgaben, nicht aus Erinnerung oder Hoffnung.**
- **Sicherheit ist kein späteres Extra, sondern Teil des Coconut Core.**

---

# 36. Konsolidierte Roadmap mit ProjectHub Bridge

Die frühere Lebzeit-Roadmap bleibt vollständig enthalten. Für die tatsächliche Priorisierung gilt ab jetzt diese konsolidierte Einordnung:

| Stufe | Name | Kern |
|---:|---|---|
| 0 | Fundament und Produktidentität | Shell, Navigation, klare Modulgrenzen, Tests, Sicherheitsgrundsätze |
| 1 | Context Bongo und persistenter Basis-Workspace | Dateianforderungen, Auswahl, Kontext, Workspace-ID, bevorzugte Solution |
| 2 | Clipboard Bongo | automatischer Clipboard-Workflow, Eigenausgabe-Schutz, Toasts, Tray |
| 3 | Diff Bongo / Git-Kontext | Branch, Commit, Status, Diff, geänderte Dateien |
| 3b | ProjectHub Bridge | Work Package, Result Package, CorrelationId, CLI-Start, WorkspaceKey, Development Session |
| 4 | Patch Bongo | sichere Änderungen, Baseline, Vorschau, Rücknahme |
| 5 | Build/Test Bongo | reproduzierbare Builds/Tests und ProjectHub-Ergebnisbericht |
| 6 | Execution / AutoScript | kontrollierte Aktionen, Exec Script light, später freie Skripte mit Helm |
| 7 | Vollständiges ChatABC-Protokoll und intelligente Analyse | Capabilities, Roslyn, WPF, Symbol- und Abhängigkeitsanalyse |
| 8 | History, Persistenz und Performance | OperationStore, vollständige History, Caching, optional SQLite |
| 9 | Allgemeine Integrationen | lokale API, URL-Protokoll, Live-Kommunikation, VS/Rider, Plugin-System |
| 10 | Produktreife und Vermarktung | Installer, Dokumentation, Firmenmodus, Humor-Modus, Making Of |

Die Stufe **3b** ist bewusst klein und versioniert. Sie zieht nur die Teile vor, die für eine saubere Verbindung zur Projektplanung nötig sind. Allgemeine Live-APIs, Plugin-System und organisationsweite Verwaltung bleiben später.

---

# 37. ProjectHub Bridge · fachliche Planung trifft lokalen Coconut Core

## 37.1 Arbeitsteilung

```text
VIA ProjectHub / Projektverwaltung
→ Was soll umgesetzt werden?
→ Warum soll es umgesetzt werden?
→ Welche Anforderungen, Entscheidungen und Abhängigkeiten bestehen?

Chat ABC
→ In welchem lokalen Workspace wird es umgesetzt?
→ Welche Dateien und technischen Zusammenhänge sind betroffen?
→ Was wurde im Quellcode geändert?
→ Waren Build und Tests erfolgreich?
```

ProjectHub bleibt die zentrale, mehrbenutzerfähige Quelle für:

- Projekte,
- Anforderungen,
- technische Bewertungen,
- Lösungsvarianten,
- Entscheidungen,
- offene Fragen,
- Backlog und Kanban,
- Dokumente,
- fachliche Projekthistorie.

Chat ABC bleibt die lokale Entwickleranwendung für:

- lokale Workspace- und Solution-Pfade,
- Git-Working-Tree,
- KI-Kontext,
- Patches und Skripte,
- Builds und Tests,
- technische Entwicklungsartefakte,
- technische Ergebnisberichte.

Chat ABC wird **nicht** zu einer zweiten Projektverwaltung. Die Anwendungen bleiben eigenständig und arbeiten über versionierte Übergabeverträge zusammen.

## 37.2 Zielbild

```text
VIA ProjectHub
├── Projekt
├── Anforderung
├── Entscheidungen
├── Backlog-Eintrag
├── Dokumente
└── fachlicher Kontext
          │
          │ Hierax.Projects.WorkPackage/v1
          ▼
Chat ABC
├── lokaler Workspace
├── Solution und Repository
├── Chat-/KI-Kontext
├── Git-Diff
├── Build und Tests
└── technischer Ergebnisbericht
          │
          │ Hierax.Projects.ResultPackage/v1
          ▼
VIA ProjectHub
└── bewusste Übernahme → Testing → Done
```

ProjectHub plant und dokumentiert. Chat ABC liefert den lokalen technischen Kontext. Der KI-Chat unterstützt die Umsetzung. Chat ABC prüft Änderungen, Build und Tests. ProjectHub dokumentiert den fachlichen Fortschritt.

---

# 38. ProjectHub-Priorität A · Integrationsgrundlage

## 38.1 Persistente Workspace-Profile

Ein Workspace benötigt mindestens:

- stabile interne `WorkspaceId`,
- frei wählbaren Namen,
- Repository-Root,
- Solution- oder SolutionX-Pfad,
- bevorzugte Solution,
- lokale Arbeitsverzeichnisse,
- Buildprofil,
- Testprofil,
- Ignore-Regeln,
- Sicherheitsregeln,
- zuletzt verwendeten Branch,
- optionale Zuordnung zu einer zentralen Projekt-ID beziehungsweise einem `WorkspaceKey`.

Beispiel:

```json
{
  "workspaceId": "via-userflow",
  "displayName": "VIA UserFlow",
  "repositoryPath": "D:\\Development\\VIA.UserFlow",
  "solutionPath": "D:\\Development\\VIA.UserFlow\\VIA.UserFlow.sln",
  "projectHubProjectId": "42"
}
```

ProjectHub speichert keine persönlichen Entwicklerpfade. Es übergibt nur:

```text
WorkspaceKey: via-userflow
```

Chat ABC löst diesen Schlüssel auf jedem Entwicklerrechner zum lokalen Workspace auf.

Eine kleine robuste JSON-Persistenz wird deshalb vor der vollständigen History-Stufe benötigt. SQLite bleibt eine spätere Option.

## 38.2 Fest abgegrenzte Bridge

Zielmodul:

```text
ChatABC.Integration.ProjectHub
```

Verantwortlichkeiten:

- Work Packages lesen,
- Schema und Version prüfen,
- Workspace lokal auflösen,
- Projekt- und Backlog-Kontext anzeigen,
- Korrelation zwischen fachlichem und technischem Vorgang herstellen,
- technische Result Packages erzeugen,
- Ergebnisdateien für ProjectHub bereitstellen.

Keine direkte Datenbankverbindung zu ProjectHub.

Das Modul ist eine Zielgrenze, keine Erlaubnis zum sofortigen Aufspalten der aktuellen Solution. Neue Projekte oder Abhängigkeiten werden erst nach ausdrücklicher Zustimmung eingeführt.

## 38.3 Minimaler externer Start

MVP:

```text
ChatABC.exe --open-work-package "C:\Temp\PH-184.chatabc-work.json"
```

Benötigte Startfälle:

- normaler Start,
- Start mit Workspace,
- Start mit ProjectHub-Arbeitspaket,
- Start mit bestehender Development Session.

Später optional:

```text
chatabc://work-item/184
```

CLI und Übergabedatei haben Vorrang vor Named Pipes, lokaler HTTP-API, WebSockets oder Live-Abgleich.

## 38.4 Kleine versionierte Verträge

Früh benötigte Schemas:

```text
Hierax.Projects.WorkPackage/v1
Hierax.Projects.ResultPackage/v1
```

Gemeinsame IDs:

- `ProjectId`,
- `BacklogItemId`,
- `DevelopmentSessionId`,
- `CorrelationId`,
- `WorkspaceKey`,
- `SchemaVersion`.

### Beispiel Work Package

```json
{
  "schema": "Hierax.Projects.WorkPackage/v1",
  "correlationId": "9ce9c643-8119-469f-92c5-bde387cd35a2",
  "projectId": "42",
  "backlogItemId": "184",
  "workspaceKey": "via-userflow",
  "projectName": "VIA UserFlow",
  "area": "Mockup Designer",
  "title": "Grid aus dem Designer entfernen",
  "requirement": "Der Designer soll künftig ohne festes Raster arbeiten.",
  "decisions": [
    "Align Guidelines bleiben erhalten.",
    "Snap-to-Grid wird entfernt."
  ],
  "definitionOfDone": "Controls springen bei Auswahl nicht mehr auf ein Raster.",
  "openQuestions": [],
  "documentReferences": []
}
```

### Beispiel Result Package

```json
{
  "schema": "Hierax.Projects.ResultPackage/v1",
  "correlationId": "9ce9c643-8119-469f-92c5-bde387cd35a2",
  "projectId": "42",
  "backlogItemId": "184",
  "developmentSessionId": "ABC-20260802-001",
  "workspaceKey": "via-userflow",
  "branch": "feature/remove-grid",
  "baseCommit": "783fb8b",
  "changedFileCount": 12,
  "buildResult": "Succeeded",
  "testsPassed": 84,
  "testsFailed": 0,
  "suggestedTransition": "Testing",
  "summary": "Grid und Snap-to-Grid wurden entfernt. Align Guidelines bleiben aktiv."
}
```

## 38.5 Planungskontext im Context Studio

Das Context Studio kombiniert zwei klar getrennte Quellen:

```text
fachlicher Kontext aus ProjectHub
+
technischer Kontext aus dem lokalen Workspace
```

Fachlicher Kontext:

- ursprüngliche Anforderung,
- chronologische Entstehung,
- technische Bewertung,
- Lösungsvarianten,
- getroffene Entscheidungen,
- offene Fragen,
- Definition of Done,
- Dokumentverweise,
- Backlog-Status.

Technischer Kontext:

- Workspace, Workspace-ID und WorkspaceKey,
- Solution und Repository,
- Branch und Commit,
- Git-Status,
- Projektstruktur,
- Projekt- und Paketverweise,
- angeforderte Dateien,
- Quellcode,
- Tests.

Neue Exportart:

```text
ProjectHub Development Context
```

Beispielstruktur:

```markdown
# Development Context

## Projekt
## Backlog-Eintrag
## Anforderung
## Chronologische Entscheidungen
## Definition of Done
## Offene Fragen
## Technischer Workspace
## Git-Basis
## Angeforderte Dateien
## Dateiinhalte
```

Der von ProjectHub gelieferte fachliche Kontext wird niemals still verändert. Technische Ergänzungen von Chat ABC bleiben sichtbar getrennt.

## 38.6 Development Session

Früh benötigte technische Vorgangseinheit:

```text
DevelopmentSession
├── Id
├── CorrelationId
├── ProjectId
├── BacklogItemId
├── WorkspaceId
├── StartedAt
├── CompletedAt
├── BaseBranch
├── BaseCommit
├── ContextArtifact
├── BuildResult
├── TestResult
└── ResultPackage
```

Die minimale Session verbindet Arbeitspaket, Workspace, technische Ausgangslage, verwendeten Kontext, Git-Änderungen, Build, Tests und Abschlussbericht. Der umfassende OperationStore folgt später.

---

# 39. ProjectHub-Priorität B · täglicher Entwicklungsworkflow

## 39.1 Lokale Entwicklungsumgebung öffnen

Chat ABC soll früh anbieten:

- Solution in Visual Studio öffnen,
- Projektordner im Explorer öffnen,
- Terminal im Repository-Root öffnen,
- Repository-Webseite öffnen,
- Solution- und Repository-Pfad kopieren.

ProjectHub startet Visual Studio nicht selbst über zentral gespeicherte lokale Pfade. Die lokale Auflösung gehört ausschließlich in Chat ABC.

## 39.2 Diff Bongo mit Backlog-Bezug

Zusätzliche Metadaten:

- ProjectId,
- BacklogItemId,
- DevelopmentSessionId,
- Ausgangsbranch,
- Ausgangscommit,
- Zeitpunkt,
- betroffene Dateien.

ProjectHub benötigt zunächst nicht den vollständigen Diff. Das Result Package enthält:

- Branch,
- Commit-Basis,
- Anzahl und Liste geänderter Dateien,
- kurze technische Zusammenfassung,
- Verweis auf den lokalen Chat-ABC-Vorgang.

Der vollständige Diff bleibt lokal in Chat ABC und kann gezielt für den KI-Chat exportiert werden.

## 39.3 Build/Test Bongo mit Ergebnisübergabe

Mindestens zu erfassen:

- Build gestartet und beendet,
- Exitcode,
- Dauer,
- Fehler und Warnungen,
- Tests gestartet,
- bestandene, fehlgeschlagene und übersprungene Tests,
- Testdauer.

Chat ABC darf vorschlagen:

```text
SuggestedTransition: Testing
```

Chat ABC darf den Backlog-Eintrag nicht automatisch verschieben. Die Statusänderung bleibt eine bewusste Benutzeraktion in ProjectHub.

## 39.4 Fertiger Arbeitsauftrag für den KI-Chat

Aktion:

```text
Planungs- und Entwicklungsauftrag für Chat kopieren
```

Enthalten:

- Projekt,
- Anforderung,
- Entscheidungshistorie,
- Definition of Done,
- offene Fragen,
- technische Regeln,
- Workspace-Zielvertrag,
- gewünschter Arbeitsauftrag.

Danach:

```text
Prompt in KI-Chat einfügen
→ Chat fordert Dateien oder Solution Overview an
→ Clipboard Bongo erkennt die Anforderung
→ Chat ABC erzeugt den technischen Kontext
→ Kontext in den Chat einfügen
```

Kein API-Key, keine zusätzlichen Tokenkosten durch eine eigene API, keine Anbieterbindung und kein zentraler Zugriff auf lokale Repositories.

---

# 40. ProjectHub-Priorität C · späterer Ausbau

Nicht integrationskritisch:

- Patch Bongo mit Zuordnung zur Development Session,
- vollständige Roslyn- und WPF-Kontextanalyse,
- lokale API und Live-Kommunikation,
- Named Pipes oder WebSockets,
- Fortschrittsanzeige in ProjectHub,
- gegenseitiges Fokussieren,
- allgemeines Plugin-System,
- organisationsweite Workspace-Verwaltung,
- komplexe Multi-Repository-Workspaces.

Die ProjectHub Bridge wird zunächst als festes, kleines Integrationsmodul umgesetzt. Sie darf nicht auf einer unfertigen allgemeinen Plugin-Infrastruktur aufgebaut werden.

---

# 41. ProjectHub-Architekturgrenzen, Umsetzung und Abnahme

## 41.1 Keine gemeinsame Datenbank

Chat ABC greift nicht direkt auf SQL Server oder PostgreSQL von ProjectHub zu.

Vorteile:

- lose Kopplung,
- getrennte Versionierung,
- keine zentralen Zugangsdaten in Chat ABC,
- kein direkter Datenbankzugriff vom Entwicklerrechner,
- ProjectHub kann später auch andere Entwicklerwerkzeuge anbinden.

## 41.2 Zentrale und lokale Daten trennen

**Zentral in ProjectHub**

- Projekte,
- Anforderungen,
- Entscheidungen,
- Backlog,
- Dokumente,
- Benutzer und Rechte,
- fachliche Historie,
- Workflow-Status.

**Lokal in Chat ABC**

- Repository- und Solution-Pfade,
- lokale Tools,
- Visual-Studio-Zuordnung,
- Git-Working-Tree,
- Builds und Tests,
- Skripte und Patches,
- technische Entwicklungsartefakte.

## 41.3 Historien verknüpfen, nicht duplizieren

ProjectHub beantwortet:

```text
Warum wurde etwas umgesetzt?
Wer hat was entschieden?
Welche Anforderung führte zum Backlog-Eintrag?
```

Chat ABC beantwortet:

```text
Welche Dateien wurden verwendet?
Welcher Branch und Commit waren die Basis?
Was wurde geändert?
Waren Build und Tests erfolgreich?
```

Die Verbindung erfolgt über IDs, nicht durch vollständige Kopien beider Historien.

## 41.4 Keine automatische fachliche Entscheidung

Chat ABC darf:

- Kontext erzeugen,
- technische Vorschläge liefern,
- Statusübergänge empfehlen,
- Build und Tests auswerten,
- Berichte erzeugen.

Chat ABC darf nicht automatisch:

- Anforderungen verändern,
- Entscheidungen treffen,
- Backlog-Einträge abschließen,
- `Work → Testing` ausführen,
- `Testing → Done` ausführen,
- Prioritäten ändern.

## 41.5 Gemeinsame Vertragsbibliothek

Mögliche spätere Bibliothek:

```text
VIA.Development.Contracts
```

Nur:

- DTOs,
- Schema-Konstanten,
- Enums,
- JSON-Konventionen,
- Versionsvalidierung.

Keine WPF-, Datenbank- oder Geschäftslogik. Die Einführung ist eine Architektur- und Abhängigkeitsentscheidung und benötigt ausdrückliche Zustimmung.

## 41.6 Implementierungsreihenfolge

1. Persistente Workspace-Profile und stabile Workspace-ID.
2. Vertragsmodelle und Versionierung festlegen.
3. Work-Package-Import per Kommandozeile.
4. WorkspaceKey lokal auflösen.
5. ProjectHub-Kontext im Context Studio anzeigen.
6. Chat-Auftrag und technisches Kontextpaket erzeugen.
7. Development Session speichern.
8. Result Package erzeugen.
9. Ergebnisdatei bewusst an ProjectHub zurückgeben.
10. Diff-/Build-/Test-Berichte schrittweise ergänzen.

## 41.7 Abnahmekriterien

Die erste Bridge-Version ist abgeschlossen, wenn:

1. ProjectHub ein JSON-Arbeitspaket exportieren kann.
2. Chat ABC mit dieser Datei gestartet werden kann.
3. Schema und Version validiert werden.
4. der lokale Workspace über `WorkspaceKey` gefunden wird.
5. eine fehlende Zuordnung verständlich hergestellt werden kann.
6. Projekt, Anforderung, Entscheidungen und Definition of Done angezeigt werden.
7. fachlicher Kontext in ein Chat-Kontextpaket übernommen werden kann.
8. die richtige Solution in Visual Studio geöffnet werden kann.
9. eine CorrelationId mit einer Development Session verbunden wird.
10. Git-, Build- und Testergebnisse zugeordnet werden können.
11. ein versioniertes Result Package erzeugt wird.
12. ProjectHub das Result Package importieren kann.
13. kein Kanban-Status automatisch verändert wird.
14. keine direkte Datenbankkopplung besteht.
15. der gesamte Ablauf ohne KI-API-Key funktioniert.

## 41.8 Implementierungsstand · Integrationsreife 2026-08-03

Der erste kleine End-to-End-Schnitt ist in Chat ABC umgesetzt und lokal geprüft:

- Tray-Einfachklick, persistente Workspace-Profile, Workspace-ID und Workspace Guard sind aktiv.
- Clipboard Bongo erstellt bei eindeutigen, sicheren Anforderungen automatisch Kontext; Eigenausgaben, Kontextpakete, Großkopien und Anforderungen mit mehr als 64 Dateiverweisen werden nicht erneut verarbeitet.
- Das Capability-Manifest beschreibt und das Clipboard-Protokoll beantwortet aktuelle Dateien, Suchindex, VS2AI-kompatiblen Kontext, Solution Overview, Git-Änderungen und Änderungen seit einer bewusst gesetzten Sync-Baseline.
- WorkPackage-v1 und ResultPackage-v1 verwenden die verbindlichen Schemas `Hierax.Projects.WorkPackage/v1` und `Hierax.Projects.ResultPackage/v1`.
- `--work-package <datei.json>` validiert das Arbeitspaket und löst den lokalen Workspace ausschließlich über `workspaceKey` auf.
- Ein Work Package bleibt unverändert und sichtbar vom technischen Kontext getrennt; CorrelationId und DevelopmentSessionId fließen in das Result Package ein.
- Build und Tests sind bewusste Coconut-Aktionen. Ihre tatsächlich gelesenen Status- und Testzähler werden im Result Package verwendet; ohne Lauf bleibt der Stand ausdrücklich `NotRun`.
- Alle bisherigen Schnitte sind mit Debug-/Release-Build und Phase-1-Selbsttest geprüft.

Bewusst außerhalb dieses ersten Schnitts bleiben: Full-Snapshot mit sichtbarer Größenbestätigung, dauerhafte Development-Session-Historie, ResultPackage-Import auf Hierax.Projects-Seite, automatische Kanban-Übergänge, gemeinsame Datenbank und Live-API.

---

# 42. Pflege dieser einzigen Leitfassung

## 42.1 Keine parallelen Masterpläne

Nach manueller Gegenprobe gilt:

- Die alte DOCX-Fassung ist vollständig integriert.
- Das Dokument `Geplanter ABC Einsatz.md` ist vollständig in die ProjectHub-Kapitel dieser Leitfassung eingearbeitet.
- Chatnotizen bleiben Entstehungsbelege, sind aber keine parallele Aufgabenquelle.
- Neue Entscheidungen werden unmittelbar in diese Datei übernommen.
- Veraltete Einzelpläne dürfen archiviert oder gelöscht werden, sobald ihre Integration geprüft wurde.

## 42.2 Änderungsregel

Jede künftige Fortschreibung nennt:

- Datum,
- betroffene Roadmap-Stufe,
- neue oder geänderte Entscheidung,
- Sicherheitsauswirkung,
- Abnahmekriterium,
- gegebenenfalls ersetzte ältere Aussage.

Keine stille Umpriorisierung und kein Löschen alter Funktionen ohne ausdrückliche Entscheidung.

---

# 43. Making Of

Das Making Of sammelt die Essenz der Produktentstehung: echte Pannen, absurde Bilder, brauchbare Lehren und die Sätze, die zu gut waren, um sie in einem Chat versickern zu lassen.

## 43.1 Qualitätssicherung Manila

> **„Wir haben Chat ABC einem Schimpansen aus Manila zum Testen gegeben. Nach drei Minuten hatte er sein erstes Kontextpaket erstellt. Nach fünf Minuten verlangte er Administratorrechte.“**  
> **Qualitätssicherung Manila.**

Lehre: Bedienung darf affeneinfach sein. Sicherheitsfreigaben müssen trotzdem im Coconut Core bleiben.

## 43.2 Wahres Bingo Bongo

Früher:

```text
Downloadordner öffnen
→ Skript suchen
→ PowerShell starten
→ Pfade eintippen
→ hoffen
→ App neu starten
```

Heute:

```text
Skript laden
→ Chat ABC erkennt es
→ wartet auf das Schließen der laufenden App
→ baut und testet
→ startet die neue Debug-EXE
```

> **Keine PowerShell mehr öffnen. Keinen Downloadordner mehr ansehen. Wahres Bingo Bongo.**

Lehre: Das Tool frisst die nervige Mechanik auf. Der Benutzer soll nicht zum Hilfsadministrator seiner eigenen Entwicklungsumgebung werden.

## 43.3 Außen Banana, innen Coconut

> **Außen Banana, innen Coconut – und tief im Core wird härter gearbeitet, als im Mannheimer Dialekt gesprochen wird.**

Lehre: Komplexität gehört in den Coconut Core, nicht auf den Schreibtisch des Benutzers.

## 43.4 Das Schweizer Taschenmesser

> **Chat ABC ist das KI-neutrale Schweizer Taschenmesser zwischen Chat, Solution, Repository und Entwickler.**

Es funktioniert mit ChatGPT, Claude, Gemini, Copilot und lokalen Modellen, solange Text, Markdown, JSON und vollständiger Code ausgetauscht werden können.

## 43.5 Einmal das volle Gehirn

> **Einmal das volle Gehirn laden, danach nur noch die neuen Gedanken.**

Solution Bongo liefert zu Beginn Overview oder Full Snapshot. Danach folgen nur gezielte Dateien und Deltas.

## 43.6 Der Diff ist der Lügendetektor

> **Der Affe mit dem Stock liest den Diff.**

> **Der Diff ist der Lügendetektor.**

Lehre: Gute Laune ersetzt keine technische Gegenprobe.

## 43.7 Der Codex-Narr und die Stachelkeule

Codex trat im Making Of wiederholt als Dorf-Kasper, Narr oder Kasperkopf auf. Für besonders widerspenstige Aufträge wurde sinnbildlich die Stachelkeule hervorgeholt.

Lehre: Nicht die KI beleidigen, sondern ihre Ergebnisse durch aktuelle Dateien, exakte Blockprüfung, Build, Tests und Benutzerabnahme bändigen. Die Stachelkeule ist ein Prozess, kein Gefühl.

## 43.8 Produktiv aus dem Papierkorb

Ein Kollege registrierte mühsam Dutzende ActiveX-Komponenten. Alles lief. Am nächsten Tag nichts mehr.

Grund: Die Komponenten waren im Papierkorb registriert worden. Nach dem Leeren zeigten die Registrierungen ins Nichts.

> **Technisch korrekt registriert – strategisch eher mutig.**

Lehre: Ein erfolgreicher Moment ist noch kein reproduzierbarer Zustand.

## 43.9 ALF übernimmt die Warenwirtschaft

Gefahr:

```text
Aktiver Workspace: Produktivsystem
Gedachter Workspace: Demo
Auftrag: „Bau ALF mit einem dummen Spruch in MainWindow ein.“
```

Ergebnis ohne Guard: Beim nächsten Start begrüßt ALF den Projektleiter in der Warenwirtschaft.

Varianten der Warnung:

> **Hey Kasperle – stell erst mal den richtigen Workspace ein.**

> **Copy. Paste. ALF in SAP.**

Lehre: Workspace muss im Header sichtbar, im Kontext transportiert, vom Chat geprüft, von Chat ABC validiert und vom Skript hart abgeglichen werden.

## 43.10 Omas Geburtstags-App

> **Aktueller Workspace: OmasGeburtstagsApp**

Wenn dort Dateien für Chat ABC erwartet werden, ist kein zusätzlicher Exportknopf nötig, sondern eine deutliche Workspace-Warnung.

Lehre: Ein Benutzer kann gleichzeitig sehr klug über Architektur nachdenken und trotzdem den falschen Ordner offen haben. Das Produkt muss für beides gebaut sein.

## 43.11 Die Wand, die zurückschlägt

Bei Lindy Electronics wurde eine Lagerhalle frisch verputzt. Der Chef sagte: „Oh, das sieht ja super aus.“ Dann kam Zentimeter für Zentimeter ein Moniereisen aus der Wand.

Der Lehrling hatte die außen herausstehenden Eisen wegen der Hitze nicht abgesägt, sondern in die Wand geklopft. Der nächste Arbeitsschritt beförderte sie wieder hinein.

Lehre:

> **Das unmittelbare Problem wurde perfekt gelöst. Die Existenz von morgen wurde dabei nicht berücksichtigt.**

Softwareübersetzung: Keine kurzfristige Reparatur, die beim nächsten Build, Workspace-Wechsel oder Prozessschritt mit größerer Wucht zurückkommt.

## 43.12 Wahre Champions

> **Chat ABC – das Tool für wahre Champions!**  
> **Versetzen Sie den Problemen mit dem Chat-Datei-Handling den Knockout.**  
> **Für alle, die keine Token-Fressmaschine füttern wollen, während sie selbst den Gürtel enger schnallen.**

Das vorhandene Boxchampion-Motiv bleibt eine augenzwinkernde Hommage. Es darf nie wie eine echte Empfehlung oder Unterstützung durch Muhammad Ali wirken.

## 43.13 Weitere Klassiker

- **Bongo, äh: Bingo.**
- **Clipboard Bongo ist Bananen-Kompott mit Sahne.**
- **Die Triller-… äh Killer-aus-Manila-Funktion.**
- **Der Affe darf Bongo machen, aber nicht heimlich die Kettensäge starten.**
- **An schlechten Tagen bleibt der Affe vom Werkzeugschrank weg. An guten Tagen bekommt er einen neuen Knopf.**
- **No bananas were harmed during this build.**
- **Peeling your context package…**
- **Cracking the Coconut Core…**
- **Ape kopiert. Banana sortiert. Clipboard Bongo liefert. Coconut knackt.**
- **Copy. Paste. Code.**
- **Hard inside. Smooth outside. Easy to use.**
- **Der Computer – und gelegentlich auch der Bauarbeiter – macht zuverlässig genau das, was man ihm sagt. Leider hört er nicht darauf, was man eigentlich meinte.**

## 43.14 Schlussbild des Making Of

Chat ABC entstand nicht aus dem Wunsch nach noch einem technischen Werkzeugfenster. Es entstand aus einer Serie ganz einfacher Fragen:

- Warum soll ein Mensch Dateien zusammensuchen, die ein Tool finden kann?
- Warum soll er einen Downloadordner öffnen, wenn das Ergebnis direkt im Clipboard liegen kann?
- Warum soll ein Chat raten, in welchem Projekt gearbeitet wird?
- Warum soll ProjectHub lokale Pfade kennen?
- Warum soll ein Script blind laufen, wenn Ziel, Branch und Diff geprüft werden können?
- Warum soll man aus einer Warenwirtschaft eine ALF-Demo machen, nur weil der Workspace falsch war?

Die Antwort ist die Produktformel:

> **ProjectHub plant. Der Chat schlägt vor. Chat ABC validiert. Der Benutzer entscheidet. Coconut erledigt die Arbeit.**

> **Außen Banana. Innen Coconut. Dazwischen das KI-neutrale Schweizer Taschenmesser.** 🐒🍌🥥🛠️

