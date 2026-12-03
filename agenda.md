# Agenda · Model Context Protocol mit C#

Beide Seminartage beginnen um 09:00 Uhr und enden um 17:00 Uhr. Davon sind jeweils sechseinhalb Stunden Unterricht. Sie arbeiten mit .NET 10, dem offiziellen MCP C#-SDK 2.2.0 und der Protokollrevision 2026-07-28. Der Trainer stellt die OpenAI-API-Schlüssel im Seminar bereit.

## Tag 1 · Vom Protokollvertrag zum Modellhost

| Zeit | Thema | Ergebnis |
|---|---|---|
| 09:00–10:30 | Rollen, Nachrichten und Discovery · Lab 1a | Sie verbinden den Inspector über stdio mit einem MCP-Server, lesen den Toolvertrag und implementieren eine Fachfunktion. Anschließend prüfen Sie den Erfolgs- und den Fehlerfall. |
| 10:30–10:45 | Pause | |
| 10:45–12:15 | Tools, Resources und Prompts · Lab 1b | Sie lesen ein typisiertes Tool-Ergebnis. In C# veröffentlichen Sie eine adressierbare Resource und einen parametrisierten Prompt. Sie testen beide mit einem zweiten Client. |
| 12:15–13:15 | Mittagspause | |
| 13:15–14:30 | OpenAI-Modellhost · Lab 2 | Sie ordnen jedes Tool-Ergebnis dem Aufruf zu, den das Modell angefordert hat. Die Ausgabe bewahren Sie für die Auswertung am zweiten Tag auf. Der Trainer zeigt Microsoft.Extensions.AI und die Einbindung in VS Code/Copilot. |
| 14:30–14:45 | Pause | |
| 14:45–16:15 | Rückfragen, Fortschritt und Abbruch | Sie verfolgen, wie der Client eine Rückfrage per Formular beantwortet oder ablehnt. An einem laufenden Aufruf beobachten Sie Fortschritt und Abbruch. Sie ordnen Sampling und Roots in die verwendete Protokollrevision ein. |
| 16:15–17:00 | Zustand zwischen Aufrufen · Lab 3 | Sie setzen eine Aufgabe mit gespeicherten Tool-Ergebnissen in einem neuen Prozess fort. Dann prüfen Sie, was bei einem zweiten Schreibversuch passiert. |

## Tag 2 · Transport, Autorisierung und Fachintegration

| Zeit | Thema | Ergebnis |
|---|---|---|
| 09:00–10:30 | Streamable HTTP und Änderungen · Lab 4 | Sie verbinden einen zweiten Client mit dem laufenden Dienst. An den Nachrichten erkennen Sie, ob sich eine abonnierte Resource geändert hat oder ein Aufruf seinen Fortschritt meldet. |
| 10:30–10:45 | Pause | |
| 10:45–12:15 | HTTP-Autorisierung und Diagnose · Lab 5 | Sie verfolgen einen erlaubten Aufruf im Log und prüfen, wann der Dienst den Zugriff verweigert. Am OAuth-Beispiel klären Sie, wer das Token ausstellt, für welchen Dienst es gilt und welche Berechtigung nötig ist. |
| 12:15–13:15 | Mittagspause | |
| 13:15–14:15 | Modellantworten beurteilen · Lab 6 | Sie prüfen die Modellantwort anhand der Katalogbelege und rechnen die Preisdifferenz nach. Aus dem gespeicherten OpenAI-Lauf lesen Sie Tokenverbrauch und Laufzeit ab. Der Trainer zeigt LM Studio auf seinem Rechner. |
| 14:15–14:30 | Pause | |
| 14:30–16:00 | Live-Integration ins Kundenframework | Sie binden mit dem Trainer eine vorhandene Lesefunktion als MCP-Tool an oder rufen ein bestehendes Tool aus Ihrem Framework auf. |
| 16:00–17:00 | Abnahme und Übertragung | Eine zweite Person wiederholt den Erfolgs- und den Fehlerfall. Sie halten fest, welche Komponente den Zugriff prüft, die Fachdaten speichert und den Modellkontext zusammenstellt. |
