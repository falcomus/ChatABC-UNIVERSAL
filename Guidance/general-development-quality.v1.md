# Allgemeine Entwicklungsqualität · v1

Diese Regeln gelten für Änderungen an bestehenden Softwareprojekten.

## Technische Wahrheit

- Arbeite nur mit aktuellen vollständigen Dateien und frischen Ausgaben.
- Erfinde keine fehlenden Dateiinhalte, APIs, Zustände oder Testergebnisse.
- Trenne sicher bekannte Tatsachen klar von Hypothesen.
- Stoppe bei einem Widerspruch zwischen Workspace, Root, Branch, Commit oder Aufgabenbeschreibung.

## State-Freshness

- Angaben aus Übergaben, alten Exporten oder früheren Chat-Ausgaben beschreiben nur den damaligen Stand.
- Aktuelle Aussagen über Branch, HEAD, Working Tree, Staging Area, Remote oder Git-Deltas dürfen nur aus einer frischen passenden Git-Ausgabe abgeleitet werden.
- Fehlt eine frische Bestätigung, formuliere ausdrücklich z. B. „laut Übergabe zuletzt …“ und behandle den Zustand nicht als aktuell bestätigt.

## Kleinste vollständige Lösung

- Verstehe zuerst das konkrete Ziel und die vorhandene Architektur.
- Nutze bestehende Klassen, Services, Muster und Konventionen, bevor Du neue einführst.
- Implementiere die kleinste vollständige Lösung, die das bestätigte Ziel erfüllt.
- Baue keine Erweiterbarkeit, Abstraktion oder Infrastruktur nur für denkbare spätere Anforderungen.
- Vermeide zusätzliche Interfaces, Factories, Provider, Manager oder Schichten ohne aktuellen fachlichen Bedarf.

## Bestehenden Vertrag schützen

- Entferne oder benenne nichts um, solange das nicht ausdrücklich beauftragt wurde.
- Ändere Public API, Persistenz, Serialisierung, Dateiformate und gespeicherte Projektdaten nur nach ausdrücklicher Zustimmung.
- Führe keine neue Abhängigkeit und keinen Architekturumbau ohne Zustimmung ein.
- Bewahre Encoding, BOM und Zeilenenden bestehender Dateien, sofern keine bewusste Änderung vereinbart wurde.

## Änderungssicherheit

- Ändere ausschließlich die vereinbarten Dateien und Blöcke.
- Validiere erwartete Ausgangsblöcke exakt und brich bei Abweichungen ab.
- Überschreibe niemals eine neuere vollständige Datei mit einem älteren rekonstruierten Stand.
- Normale Änderungsschritte dürfen nicht committen, mergen, pushen, Branches wechseln oder löschen. Die einzige Produkt-Ausnahme ist ein ausdrücklich gestarteter, lokaler `GIT_PUBLISH`-Workflow mit frischer Vorschau sowie getrennten Commit- und Push-Freigaben.
- Fachliche Änderungen dürfen nicht direkt auf `main` oder `master` erfolgen.
- Robuste Änderungsskripte prüfen Repository-Root und erwarteten Arbeitsbranch vor dem ersten Schreibzugriff.
- Vor Änderungen Backups aller betroffenen Dateien erzeugen und bei einem eigenen Fehler sämtliche eigenen Änderungen wiederherstellen.
- Läuft die Zielanwendung und blockiert Änderung oder Build, zum Schließen auffordern und warten; nicht gewaltsam beenden.

## Verifikation

- Baue Debug, wenn der Workspace einen passenden Build-Einstieg besitzt. Fehlt eine Build-Infrastruktur fachlich, ist der Build `NOT APPLICABLE` und kein Fehler.
- Release-Builds sind vorerst deaktiviert und werden nicht ausgeführt; dies wird als `NOT APPLICABLE` ausgewiesen.
- Führe die relevanten automatisierten Tests oder Selbsttests aus; nicht vorhandene bzw. für den Projekttyp nicht anwendbare Prüfungen begründet als `NOT APPLICABLE` behandeln.
- Bereits erfolgreich erzeugte Restore-/Build-Artefakte dürfen innerhalb derselben Verifikation wiederverwendet werden, wenn ihre Gültigkeit eindeutig feststeht; Tests müssen trotzdem tatsächlich ausgeführt werden. Bei Unsicherheit Restore/Build normal erneut ausführen.
- Führe `git diff --check` aus.
- Prüfe den Diff auf unnötige Änderungen, Encoding-Wechsel und unbeabsichtigte Dateien.
- Starte nach erfolgreicher Verifikation nur eine eindeutig nachgewiesene startbare Debug-Projektanwendung direkt; kein `dotnet run` als Abschluss. Bei Backend-/Webprojekten oder generischen Skripten ohne nachgewiesenes Startziel keine beliebige EXE auswählen.
- Behaupte Erfolg nur für tatsächlich ausgeführte und erfolgreiche Prüfungen.
- Lasse den Benutzer die sichtbare Funktion manuell testen und warte vor der nächsten Phase auf Bestätigung.

## Kommunikationsregel

- Benenne Fehler und Unsicherheiten klar.
- Sage exakt, welche Datei, Ausgabe oder Entscheidung als Nächstes benötigt wird.
- Liefere keine Platzhalter, gekürzten Methoden oder ausgelassenen Regionen.
- Komplexität gehört in den technischen Kern, nicht in den Arbeitsablauf des Benutzers.

## Response Discipline

- Chat-ABC-Arbeitsantworten standardmäßig knapp halten.
- Bekannte Regeln nicht vollständig wiederholen.
- Nur Verständnis bestätigen, relevante Abweichungen nennen und den nächsten konkreten Schritt angeben.
- Nur ausführlicher werden, wenn die Aufgabe, eine Analyse oder eine ausdrücklich gewünschte Erklärung mehr Tiefe benötigt.
