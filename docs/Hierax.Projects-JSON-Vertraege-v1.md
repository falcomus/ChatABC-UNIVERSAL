# Hierax.Projects · JSON-Verträge v1

Stand: Integrationsreife von Chat ABC. Diese Verträge sind Datei-Übergaben, keine Live-API und keine Datenbankkopplung.

Chat ABC akzeptiert ein Work Package zunächst über den Startparameter `--work-package <datei.json>`. Die Datei wird lokal validiert; danach wird ausschließlich über `workspaceKey` ein vorhandenes lokales Workspace-Profil aktiviert.

## Gemeinsame Regeln

- UTF-8 JSON, camelCase.
- `correlationId` ist eine GUID und verbindet Work Package, spätere Development Session und Result Package.
- `workspaceKey` ist ein stabiler fachlicher Schlüssel. Lokale Pfade bleiben ausschließlich in Chat ABC.
- Schema und Pflichtfelder werden vor Verarbeitung geprüft.
- Chat ABC verschiebt keinen Hierax.Projects-Status automatisch; `suggestedTransition` bleibt ein Vorschlag.

## WorkPackage v1

Schema: `Hierax.Projects.WorkPackage/v1`

Pflichtfelder: `schema`, `correlationId`, `projectId`, `backlogItemId`, `workspaceKey`, `title`, `requirement`.

Optionale Felder: `decisions`, `definitionOfDone`, `openQuestions`, `documentReferences`.

```json
{
  "schema": "Hierax.Projects.WorkPackage/v1",
  "correlationId": "9ce9c643-8119-469f-92c5-bde387cd35a2",
  "projectId": "42",
  "backlogItemId": "184",
  "workspaceKey": "chat-abc",
  "title": "Beispielauftrag",
  "requirement": "Die Funktion soll verständlich und testbar sein.",
  "decisions": ["Keine Live-API."],
  "definitionOfDone": "Build und Selbsttest sind grün.",
  "openQuestions": [],
  "documentReferences": []
}
```

## ResultPackage v1

Schema: `Hierax.Projects.ResultPackage/v1`

Pflichtfelder: `schema`, `correlationId`, `projectId`, `backlogItemId`, `developmentSessionId`, `workspaceKey`, `branch`, `baseCommit`, `changedFileCount`, `buildResult`, `testsPassed`, `testsFailed`, `suggestedTransition`, `summary`.

```json
{
  "schema": "Hierax.Projects.ResultPackage/v1",
  "correlationId": "9ce9c643-8119-469f-92c5-bde387cd35a2",
  "projectId": "42",
  "backlogItemId": "184",
  "developmentSessionId": "ABC-20260803-001",
  "workspaceKey": "chat-abc",
  "branch": "codex/03-integrationsreife",
  "baseCommit": "444c6c4",
  "changedFileCount": 5,
  "buildResult": "Succeeded",
  "testsPassed": 1,
  "testsFailed": 0,
  "suggestedTransition": "Testing",
  "summary": "Die Änderung ist umgesetzt und lokal geprüft."
}
```
