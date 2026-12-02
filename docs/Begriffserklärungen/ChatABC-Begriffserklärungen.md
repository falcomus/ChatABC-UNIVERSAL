# Chat ABC · Begriffserklärungen

*Offizielle, sachliche und leicht bekloppte Bezeichnungen aus der Welt von Chat ABC.*

**Stand:** 3. August 2026

---

Chat ABC

Sachlich: Lokale Entwicklungsbrücke zwischen KI-Chat, Softwareprojekt, Repository und Entwickler.

Bedeutung der Buchstaben:

A – Ape: Der Benutzer soll möglichst wenig technische Mechanik kennen müssen. Notfalls soll er auch seinen Hausaffen einmal an die Tasten schicken können.
B – Banana: Die Bedienung soll weich, schnell und verständlich sein – und trotzdem die nötige Power liefern.
C – Coconut: Im Hintergrund arbeitet der robuste technische Kern. Für unsere Entwickler war er allerdings schon häufiger eine ziemlich harte Nuss. 🥥😂

**Kurzformel:**

> **Ape kopiert. Banana führt. Coconut liefert.**

---

## Automatischer Clipboard-Kontextmodus
### aka Clipboard Bongo

**Sachliche Erklärung:**<br>
Chat ABC beobachtet – nur nach bewusster Aktivierung – Textänderungen in der Zwischenablage. Erkennt es eine eindeutige Dateianforderung, löst es die Dateien im aktiven Workspace auf, erzeugt den Kontext und legt das Ergebnis wieder in die Zwischenablage.

**Warum „Bongo“?**

„Bongo“ beschreibt nicht nur eine Funktion, sondern den Rhythmus und das angenehme Wechselspiel zwischen Chat, Benutzer und Tool:

- Der Chat fordert etwas an.
- Der Benutzer kopiert die Anforderung: **Bong**.
- Chat ABC erkennt, prüft und verarbeitet sie: **Bing**.
- Der fertige Kontext liegt bereit: **Bong**.
- Der Benutzer fügt ihn wieder in den Chat ein.

> **Der Benutzer macht „Bong“ – Chat ABC erwidert „Bing Bong“.**

Der Begriff vermittelt Reaktion, Geschwindigkeit, Hin und Her, Einfachheit und ein kleines Erfolgserlebnis. Ein nüchterner Begriff beschreibt nur die Technik; **Clipboard Bongo beschreibt, wie sich die Funktion anfühlt.**

**Sicherheitsgrenzen:**

- kein Keylogger,
- keine Browsersteuerung,
- keine vollständige Clipboard-Historie,
- keine automatische Freigabe sensibler Dateien,
- keine automatische Skriptausführung,
- bei Unsicherheit immer Benutzerprüfung.

---

## Context Bongo

**Sachlich:** Erkennen einer Dateianforderung, Auflösen der Pfade, Auswahl der passenden Dateien und Erzeugen eines reproduzierbaren Kontextpakets.

**Gefühl:**<br>
Der Chat nennt Dateien, Chat ABC findet sie, Banana zeigt das Ergebnis, Coconut baut den Kontext.

---

## Diff Bongo

**Sachlich:** Aufbereitung des aktuellen Git-Zustands für den Chat.

Enthalten sein können:

- Branch,
- Commit,
- Working Tree,
- staged und unstaged Änderungen,
- Diff-Stat,
- vollständiger Diff,
- geänderte Dateien.

**Merksatz:**

> **Der Diff ist der Lügendetektor.**

---

## Build/Test Bongo

**Sachlich:** Kontrolliertes Starten, Überwachen und Auswerten von Builds und Tests.

Chat ABC sammelt unter anderem:

- Exitcode,
- Laufzeit,
- Fehler und Warnungen,
- bestandene und fehlgeschlagene Tests,
- strukturierten Bericht für den Chat oder die Projektverwaltung.

---

## Solution Bongo

**Sachlich:** Projektübersicht, vollständiger Solution-Snapshot und spätere Delta-Pakete.

Drei Stufen:

- **Overview:** Architektur, Projekte, Frameworks, Verweise, Struktur und Schlüsseldateien.
- **Full Snapshot:** vollständiger relevanter Quelltext mit Manifest und Sicherheitsprüfung.
- **Delta:** nur neue, geänderte und gelöschte Dateien seit einem Snapshot.

**Merksatz:**

> **Einmal das volle Gehirn laden, danach nur noch die neuen Gedanken.**

---

## Exec Script Bongo

**Sachlich:** Sicheres Erkennen, Prüfen und bewusstes Starten von Änderungsskripten.

Das Skript soll:

- Repository und Arbeitsbranch prüfen,
- auf `main` oder `master` abbrechen,
- Backups erzeugen,
- erwartete Blöcke exakt validieren,
- nur vereinbarte Dateien ändern,
- Debug und Release bauen,
- Tests und `git diff --check` ausführen,
- bei Fehlern eigene Änderungen zurücknehmen,
- anschließend die gebaute Debug-EXE direkt starten.

**Grundsatz:**

> **Der Affe darf Bongo machen, aber nicht heimlich die Kettensäge starten.**

---

## Banana

**Sachlich:** Zentrale tägliche Benutzeroberfläche für erkannte Anforderungen, Treffer, Auswahl, Warnungen und Ausgabe.

**Auswahlsymbole:**

- **✓ grün:** gefunden und ausgewählt,
- **○ grau:** gefunden, aber abgewählt,
- **? orange:** mehrdeutig,
- **× rot:** fehlt oder ist blockiert.

**Designregel:**<br>
Keine zweite Auswahlmechanik, die denselben Zustand anders darstellt.

---

## Coconut Core

**Sachlich:** Der technische Kern von Chat ABC.

Darin arbeiten unter anderem:

- Solution- und Repository-Analyse,
- Dateiindex,
- Pfadnormalisierung,
- Git,
- Sicherheitsprüfungen,
- Kontextaufbereitung,
- Patch-Validierung,
- Build und Tests,
- kontrollierte Prozessausführung.

**Merksatz:**

> **Komplexität gehört in den Coconut Core – nicht auf den Schreibtisch des Benutzers.**

---

## Ape

**Sachlich:** Der Benutzer im ABC-Modell.

Die Metapher bedeutet nicht, dass der Benutzer dumm sein muss. Er darf ruhig so intelligent wie ein Affe sein. Entscheidend ist nur, dass Chat ABC unnötige technische Voraussetzungen vom Benutzer fernhält.

**Ziel:**<br>
Kopieren, prüfen, bestätigen – statt Pfade, Git-Befehle, MSBuild, Patchformate und PowerShell auswendig zu lernen.

---

## Bingo Bongo

**Bedeutung:**<br>
Ein Ablauf funktioniert ohne unnötige Zwischenschritte, genau wie vorgesehen.

Beispiel:

- Anforderung kopieren,
- Chat ABC verarbeitet,
- Kontext liegt bereit,
- im Chat einfügen,
- fertig.

> **Wahres Bingo Bongo.**

---

## Workspace

**Sachlich:** Lokale Zuordnung aus Repository-Root, Solution, Einstellungen, Build-/Testprofilen und stabiler Workspace-ID.

In der ersten Ausbaustufe ist immer genau ein Workspace aktiv.

---

## Workspace Guard

**Sachlich:** Mehrschichtige Sicherung gegen Änderungen im falschen Projekt.

Prüfschichten:

- sichtbarer Workspace im Header,
- Workspace-ID und Root im Kontext,
- Chat-Sitzungsbindung,
- Prüfung durch Chat ABC,
- Prüfung im Skript,
- Branch- und Baseline-Abgleich.

Hey Kasperle – stell erst mal den richtigen Workspace ein. Oder soll ich dir wirklich ALF mit einem dummen Sprechblasenspruch auf die MainForm deiner Warenwirtschafts-App setzen? Ich kann das gerne machen – aber den Kunden erklären musst du das dann! 😂

---

## Workspace-ID

**Sachlich:** Stabile interne Kennung eines lokalen Workspace.

Sie ergänzt Pfad, Projektname und Branch, ersetzt deren Prüfung aber nicht.

**Bild:**<br>
Die Workspace-ID ist eine Projektplombe, kein Freifahrtschein.

---

## WorkspaceKey

**Sachlich:** Zentral verwendbarer Schlüssel, mit dem eine Projektverwaltung einen lokalen Workspace bezeichnet, ohne persönliche Entwicklerpfade zu speichern.

Beispiel:

```text
WorkspaceKey: via-userflow
```

Jeder Entwickler ordnet denselben Schlüssel seinem eigenen lokalen Pfad zu.

---

## Hierax.Projects Bridge

**Sachlich:** Versionierte Verbindung zwischen Projektverwaltung und Chat ABC.

**Arbeitsteilung:**

- Projektverwaltung: Was und warum?
- Chat ABC: Wo und wie technisch?

Übergabe zunächst über:

- `Hierax.Projects.WorkPackage/v1`
- `Hierax.Projects.ResultPackage/v1`

Keine gemeinsame Datenbank und keine automatische fachliche Entscheidung.

---

## Development Work Package

**Sachlich:** Versioniertes Arbeitspaket aus der Projektverwaltung.

Mögliche Inhalte:

- Projekt- und Backlog-ID,
- Anforderung,
- Entscheidungen,
- offene Fragen,
- Definition of Done,
- WorkspaceKey,
- Dokumentverweise,
- CorrelationId.

---

## Development Result Package

**Sachlich:** Strukturierter technischer Ergebnisbericht von Chat ABC an die Projektverwaltung.

Mögliche Inhalte:

- DevelopmentSessionId,
- Branch und Ausgangs-Commit,
- geänderte Dateien,
- technische Zusammenfassung,
- Build-Ergebnis,
- Testergebnis,
- vorgeschlagener nächster Status.

Der Status wird niemals automatisch geändert.

---

## Development Session

**Sachlich:** Technischer Vorgang, der Arbeitspaket, Workspace, Git-Basis, Kontext, Änderungen, Build, Tests und Ergebnisbericht miteinander verbindet.

Sie beantwortet:

- Auf welcher Basis wurde gearbeitet?
- Welche technischen Artefakte wurden verwendet?
- Was kam dabei heraus?

---

## Capability-Handshake

**Sachlich:** Trainingsblock, mit dem ein neuer KI-Chat erfährt, welche Anforderungen Chat ABC versteht und welche Sicherheitsregeln gelten.

Der Chat lernt unter anderem:

- vollständige aktuelle Dateien anzufordern,
- Solution Overview oder Snapshot anzufordern,
- Workspace-Widersprüche zu erkennen,
- keine unbekannten Dateiinhalte zu erfinden,
- Git-, Build- und Testberichte anzufordern.

---

## KI-neutrales Schweizer Taschenmesser

**Bedeutung:**<br>
Chat ABC ist nicht an ChatGPT oder einen anderen Anbieter gebunden.

Es arbeitet über offene und einfache Formate wie:

- Text,
- Markdown,
- JSON,
- ZIP,
- Diff,
- vollständige Skriptblöcke.

**Merksatz:**

> **Der Chat schlägt vor. Chat ABC validiert. Der Benutzer entscheidet.**

---

## Qualitätssicherung Manila

**Bedeutung:**<br>
Humorvolle Bezeichnung für den Anspruch, dass Chat ABC leicht verständlich sein soll, ohne Sicherheitskontrollen aufzugeben.

> **Nach drei Minuten war das erste Kontextpaket fertig. Nach fünf Minuten wurden Administratorrechte verlangt.**

Keine Tatsachenbehauptung, sondern eindeutig als Produktwitz zu verwenden.

---

## Codex-Narr / Dorf-Kasper / Entwicklungs-Kasper

**Bedeutung:**<br>
Humorvolle Bezeichnung für eine KI, die trotz guten Willens mit falschem Dateistand, falschem Workspace oder zu viel Selbstvertrauen loslegt.

**Gegenmittel:**

- aktuelle vollständige Dateien,
- frische Git-Ausgaben,
- exakte Blockvalidierung,
- Build und Tests,
- Diff-Prüfung,
- Benutzerabnahme.

---

## Stachelkeule

**Bedeutung:**<br>
Bildhafte Bezeichnung für einen besonders strengen Prüfprozess.

Keine Wut, sondern:

- harte Abbruchbedingungen,
- exakte Zielprüfung,
- keine Annahmen,
- reproduzierbare Tests,
- keine stillen Änderungen.

> **Die Stachelkeule ist ein Prozess, kein Gefühl.**

---

## Bongo-Quantenelektrodynamik

**Bedeutung:**<br>
Vollständig ernst gemeinte, selbstverständlich international anerkannte und überhaupt nicht frei erfundene Erweiterung der Quantenelektrodynamik um rhythmische Clipboard-Wechselwirkungen. 😂

**Grundgleichung in Worten:**

> **Bong hinein, Bing Bong zurück.**

Der Begriff ist eine augenzwinkernde Hommage an Richard Feynman, seine Bongos, seine Freude am Denken und die Pfadintegrale.

---

## Widmung an Richard Feynman

> **Ich widme dieses Tool dem begnadeten Bongo-Spieler und Physiker Richard Feynman – weil er mich so oft zum Lachen gebracht hat und einfach, weil er ein feiner Kerl war.**

**P. S.:** Und natürlich weil er der Begründer der Pfadintegrale der Bongo-Quantenelektrodynamik war.

😂 Hier die wichtigsten Bing-Bong Zitate und Weisheiten :

Wie man in den Wald bingt, so bongt es zurück!
Man sieht oft vor lauter Bing den Bong nicht mehr!
Ein Bing macht noch keinen Sommer … äh, Bong!

Und als würdige Ergänzungen:

Viele Bings verderben den Bong.
Was sich bingt, das bongt sich.
Wer anderen einen Bing gräbt, bongt selbst hinein.
Morgenstund hat Bong im Mund.
Wo ein Bing ist, ist auch ein Bong.
Du sollst den Bing nicht vor dem Bong loben.
Der frühe Bing fängt den Bong. 🐒
Ich bin der Herr, dein Bong. Du sollst keinen Bong neben mir haben.
Wer den Bing nicht ehrt, ist des Bongs nicht wert.
Jeder ist seines Bonges Schmied!
Jeder ist seines Bonges Schmied.
Es ist noch kein Bong vom Himmel gefallen! 😂
Was Bing nicht lernt, das lernt Bong nimmermehr.
Manche sehen nur den Bing vor dem Kopf
Wer ohne fehlerhaften Bing ist, der werfe den ersten Bong. 😂
„Was siehst du aber den Bing in deines Bruders Auge und nimmst nicht wahr den Bong in deinem eigenen Auge?“
Wer ohne fehlerhaften Bing ist, der werfe den ersten Bong.




Denn:

War der Bing Mist, ist es auch der Bong.

Und als feierlicher Abschluss:

Am Anfang war der Bing. Und der Bing war beim Bong. Und der Bing war Bong. Und siehe, es war herrlich! 😂🥁🥥


Das Bongo-Evangelium

Leitspruch:  Wie man in den Chat bingt, so bongt es zurück!

Denn: Wer beim Tool Mist anfordert, darf sich nicht wundern, wenn im Bong-Clipboard plötzlich
die Geburtsdaten der Kaiser des Heiligen Römischen Reichs Deutscher Nationen stehen.

Die heilige Dreifaltigkeit: Affe, Banane und Kokosnuss

Am Anfang war der Bing. Und der Bing war beim Bong. Und der Bing war Bong. Und siehe, es war herrlich!

Die Dreifaltigkeit wäre dabei:

Der Affe kopiert und bestätigt.
Die Banane macht die Bedienung angenehm und liefert Kraft.
Die Kokosnuss verbirgt den harten technischen Kern.

Und dann folgen die gesammelten Lehrsätze:

Wie man in den Wald bingt, so bongt es zurück.

Wer den Bing nicht ehrt, ist des Bongs nicht wert.

Jeder ist seines Bonges Schmied.

Der frühe Bing fängt den Bong.


Morgenbing hat Bong im Mund.

Du sollst den Bing nicht vor dem Bong loben.

Es ist noch kein Bong vom Himmel gefallen.

Was Bing nicht lernt, das lernt Bong nimmermehr.

Was siehst du den Bing in deines Bruders Auge und nimmst nicht wahr den Bong in deinem eigenen Auge?

Wer ohne fehlerhaften Bing ist, der werfe den ersten Bong.

Ich bin der Herr, dein Bong. Du sollst keinen Bong neben mir haben.

Als Schlusswort:

Und der Affe sah den erzeugten Kontext.
Und er sah: Es war gut. Der Workspace war richtig, der Branch war sauber, und der Build war grün.
Da ruhte er bis zum nächsten Bing. Und es ertönte ein Frohlocken – kein Zähneklappern und Knirschen wie bei manch anderem Tool. 🐒🍌🥥

Siehe, es waren nicht zwei Bongs, und auch nicht drei. Sieben Bongs waren es an der Zahl. Und als der siebte Bong erscholl, ward der Kontext vollständig, der Build grün und das Frohlocken groß. 🐒🍌🥥

Und selbstverständlich:

Wer aber einen achten Bong hinzufügte, der hatte die Spezifikation nicht gelesen. 😂

Nachdem Chat ABC aus der Krippe gekrochen war, half es bereits dabei, seinen eigenen Erfolgsweg zu bahnen.

Noch etwas wackelig auf den Beinen, aber bereits mit Clipboard Bongo, Workspace Guard und Coconut Core bewaffnet, untersuchte es den eigenen Quellcode, lieferte seinem Entwicklungs-Chat die richtigen Dateien und meldete zuverlässig, wenn der Affe wieder einmal im falschen Workspace herumturnte.

So wurde Chat ABC zugleich Werkzeug, Testobjekt und strengster Qualitätsprüfer seiner selbst.

Und der Affe sah den erzeugten Kontext.
Und er sah: Der Workspace war richtig, der Branch war sauber und der Diff war ehrlich.

Da sprach er:

„Wer den Marker nicht ehrt, ist des Bongos nicht wert.“ 🐒🍌🥥
