# Chat ABC · Multi-Instance und Discovery · Akzeptanztest · Trainingsstand v15

## Status

Der sichtbare Zwei-Prozess-Test ist ein manueller Akzeptanztest und noch nicht als bestanden gemeldet. Automatisierte Routing-, Persistenz- und echte prozessübergreifende Mutex-Tests ersetzen diese UI-Abnahme nicht.

Release bleibt laut Projekt-Guidance `NOT APPLICABLE`. Keine Git-Mutationen für diesen Test durchführen.

## Vorbereitung

Die gebaute `bin\Debug\net10.0-windows\ChatABC.exe` zwei- oder dreimal direkt starten. Chat ABC startet im Tray; die Instanzen über ihre Tray-Menüs öffnen. In Instanz A Workspace A wählen, in Instanz B einen anderen Workspace B, optional in C Workspace C. Der gespeicherte letzte Workspace ist nur ein Startvorschlag; ist dieser bereits belegt, muss B einen anderen Workspace wählen.

## Discovery im selben Chat

Den folgenden vollständigen Request kopieren:

```text
CHAT-ABC-REQUEST: LIST-WORKSPACES
```

Genau eine Instanz darf PROCESSING und danach genau eine kleine `ChatABC-Workspaces.md`-Datei über den vorhandenen MD-/Datei-Handoff bereitstellen. Die Datei enthält `CHAT-ABC-RESULT: WORKSPACES`, STATUS, COUNT und alle aktiven, empfangsbereiten Workspaces jeweils mit INSTANCE-ID, WORKSPACE-ID, WORKSPACE-NAME, WORKSPACE-ROOT und PROCESS-ID. Beim Paste in ChatGPT muss der kompakte Datei-Handoff erscheinen, nicht der vollständige Discovery-Rohtext im Eingabefeld. Die MD-Datei an denselben Chat übergeben; die IDs müssen nicht einzeln manuell übertragen werden. Ein erneut kopierter Discovery-Request ist ein neuer Auftrag und darf wieder genau einmal beantwortet werden. Die globale Liste darf nicht zusätzlich als Ergebnis nur eines einzelnen Workspaces gekennzeichnet werden.

PROJECT-OVERVIEW anschließend jeweils mit der gewählten WORKSPACE-ID anfordern. LIST-WORKSPACES ermittelt Verfügbarkeit, nicht den Projektzustand. Namen und INSTANCE-ID sind keine fachlichen Routingadressen. Die so gefundenen IDs dürfen sowohl READ-Requests als auch bestehende mutierende Operationen adressieren; sämtliche Target-, Freshness-, Preflight-, Backup-/Rollback- und Verification-Prüfungen bleiben verbindlich. Kein automatisches Apply oder Script-Start durch Discovery.

Nach Workspace-Wechsel erneut Discovery kopieren: Nur die neue Bindung darf für diese Instanz erscheinen. Nach regulärem Beenden einer Instanz darf diese nicht mehr erscheinen. Ein fehlgeschlagener Wechsel behält die alte Bindung. Mit ausgeschaltetem Clipboard Bongo darf eine Instanz weder als empfangsbereit erscheinen noch die Antwort der anderen blockieren; nach Einschalten ist sie wieder verfügbar.

## Routing und Bootstrap

1. In A „Verbindung kopieren“ verwenden und den vollständigen Block an den Chat übergeben. Der Chat muss ihn unverändert als Request zurückgeben. Diesen erneut kopieren. (Die eigene direkte Clipboard-Ausgabe wird einmalig unterdrückt.) Nur A darf PROJECT-OVERVIEW ausgeben; B bleibt vollständig unverändert. Nach der Antwort für weitere Requests die Workspace-ID aus dieser Antwort verwenden.
2. Den entsprechenden Bootstrap in B wiederholen. Nun antwortet ausschließlich B. Ein unadressierter `CHAT-ABC-REQUEST: PROJECT-OVERVIEW` darf in keiner Instanz eine Antwort, einen Dialog oder eine Statusänderung erzeugen.
3. Je einen CURRENT-FILES-Request für eine tatsächlich vorhandene relative Datei aus A und B kopieren. Die adressierte Instanz liefert das Ergebnis; die andere erzeugt weder PROCESSING noch Clipboard-Ausgabe, Toast, Dialog, Pending-/Busy-Zustand oder Datei-Verarbeitung.

   ```text
   CHAT-ABC-REQUEST: CURRENT-FILES
   WORKSPACE-ID: <die tatsächliche ID von A oder B>
   <vorhandener relativer Dateipfad im adressierten Workspace>
   ```

4. Einen ungültigen READ-FILE-Request ohne PATH mit der tatsächlichen ID von A kopieren. Nur A meldet den Vertragsfehler. B bleibt vollständig still. Requests ohne Workspace-ID sowie mit doppelten oder widersprüchlichen Adressfeldern bleiben still.

   ```text
   CHAT-ABC-REQUEST: READ-FILE
   WORKSPACE-ID: <die tatsächliche ID von A>
   ```

5. Training/Spezial-Training frisch aus jeder Instanz kopieren. Alle Dateien müssen `CHAT-ABC-CAPABILITIES: 15`, Discovery-Regeln und den jeweiligen Laufzeitkontext enthalten. CORE ist workspace-unabhängig; normale Request-Beispiele verwenden die Workspace-ID aus Discovery/Overview. Der `GIT_PUBLISH`-Contract dokumentiert ausschließlich die separate Commit- und Push-Freigabe; er löst durch das Kopieren eines Requests keine Mutation aus. Nur LIST-WORKSPACES wird ohne Workspace-Adresse arbitriert; der gezielte BOOTSTRAP-ID-Weg bleibt verfügbar. Nach der Klärung wird weiterhin Workspace-ID verwendet. Alle workspacebezogenen Ergebnisse, Contracts und ZIP-Manifeste müssen ihren Ursprung mit ID und Namen eindeutig angeben; unveränderte fachliche JSON-Artefakte tragen diese Herkunft in der gemeinsam ins Clipboard gelegten `.Begleittext.md`-Datei.

## Exec Script, Sperre und Persistenz

6. Ein harmloses lokales Testskript in Downloads mit je genau einem vollständigen `ChatABC-WorkspaceId`-, `ChatABC-WorkspaceRoot`- und `ChatABC-Branch`-Kommentar in den ersten 80 Zeilen versehen. ID, Root und aktueller Branch müssen A entsprechen; ohne Git exakt `(kein Git-Repository)` verwenden. Den bisherigen freigegebenen Startblock kopieren: Nur A darf den Bestätigungsweg anbieten; B bleibt still. Keine neue Startsyntax verwenden.
7. Für A falschen Root bzw. falschen Branch testen: A lehnt vor dem Angebot ab; B reagiert nicht. Einen bereits angebotenen Start nach einer Änderung der Skriptheader erneut versuchen: Vor Dialog/Start werden die aktuellen Header geprüft; kein Start mit fremdem oder unzulässigem Ziel.
8. In B den bereits in A aktiven Workspace A wählen. Die Auswahl muss verständlich verweigert werden; B muss weiterhin Workspace B besitzen. Optional eine dritte Instanz starten: Der Prozessstart ist erlaubt, die doppelte Workspace-Aktivierung nicht.
9. A zu einem dritten Workspace wechseln oder A regulär über sein Tray beenden. B muss den jetzt freigegebenen Workspace A aktivieren können. Nur eigens gestartete Testinstanzen dürfen für einen separaten Crash-Test beendet werden; nach Prozessende darf keine verwaiste Sperre verbleiben.
10. In beiden Instanzen verschiedene Workspaces zur Liste hinzufügen. Nach erneutem Laden/Neustart müssen beide Änderungen erhalten sein; `workspaces.v1.json` behält Schema v1. Keine Profile durch manuelles Überschreiben der JSON-Datei verändern.

## Abnahme

Pro Schritt tatsächliches Ergebnis und verwendete Workspace-IDs festhalten. Erst nach erfolgreichem sichtbarem Zwei-Prozess-Test die UI-Abnahme als PASS melden. Bis dahin keine nächste Phase und kein Commit/Merge/Push.
