# Model Context Protocol<br>mit C\#

**Teilnehmerheft · Zweitägiger Praxisworkshop**

Sie lernen, wie KI-Anwendungen über das Model Context Protocol Werkzeuge, Daten und Prompt-Vorlagen nutzen. Mit dem offiziellen C#-SDK implementieren Sie beide Seiten der Schnittstelle. Im MCP Inspector verfolgen Sie die Nachrichten zwischen Client und Server. Ein fiktiver Produktkatalog liefert die Testdaten für die Übungen.

![Ein lokaler C#-Host vermittelt zwischen Katalogserver und OpenAI API](slides/figs/lokaler-werkzeugaufruf.svg)

Am ersten Tag implementieren Sie ein Tool, eine Resource und einen Prompt. Sie verbinden den Host mit der OpenAI API, verfolgen eine Rückfrage und prüfen, welchen Zustand die Anwendung über einen Prozesswechsel hinweg benötigt. Am zweiten Tag beurteilen Sie HTTP-Zugriffe, werten den Modelllauf aus und integrieren eine Fachfunktion in Ihr Framework. Der Kurs verwendet MCP 2026-07-28 und das offizielle C#-SDK 2.2.0.

**Ihr Arbeitsmaterial** umfasst dieses Heft, die Aufgaben sowie die C#-Projekte mit Startfassungen und Musterlösungen im Ordner `labs`. Sämtliche Produktdaten sind synthetisch.

## 1 · Den Arbeitsplatz vorbereiten

Installieren Sie vor dem Kurs das **.NET 10 SDK** und einen C#-Editor, etwa VS Code mit der C#-Erweiterung. Öffnen Sie nach dem Entpacken zwei Terminals im Ordner `labs`. Der erste Build bezieht die Pakete für das offizielle MCP-SDK von NuGet oder aus Ihrem internen Paketspiegel.

```sh
dotnet --list-sdks
dotnet build Agent/Agent.csproj
dotnet build Client/Client.csproj
dotnet build Workflow/Workflow.csproj
dotnet build Server/Starter/Starter.csproj
dotnet build Server/Starter1b/Starter1b.csproj
dotnet run --no-build --project Client -- stdio get 2
```

Wenn Sie den MCP Inspector 2.16.0 selbst starten möchten, eignet sich beispielsweise Node.js 24 ab Version 24.22.1 mit npm. Sie können auch der Vorführung folgen und die Aufrufe mit dem mitgelieferten C#-Client ausführen.

Die SDK-Liste sollte eine Version `10.0.x` enthalten. Der letzte Befehl sollte die Maus mit einem Preis von 24,50 EUR liefern. Beim Bauen des Agenten wird auch der Katalogserver erstellt.

**Im Training** erhalten Sie Ihren OpenAI-API-Schlüssel vom Trainer. Für den Modelllauf in Lab 2 braucht das Agententerminal HTTPS-Zugriff auf `api.openai.com`. Geben Sie den Schlüssel mit den folgenden Befehlen verdeckt ein. Verwenden Sie für die API-Aufrufe dasselbe Terminal.

**PowerShell**

```powershell
$secret = Read-Host "OpenAI-API-Schlüssel" -AsSecureString
$env:OPENAI_API_KEY = [Net.NetworkCredential]::new('', $secret).Password
Remove-Variable secret
```

**Bash oder zsh**

```sh
printf 'OpenAI-API-Schlüssel: '
IFS= read -rs OPENAI_API_KEY
printf '\n'
export OPENAI_API_KEY
```

Der Schlüssel bleibt in der Umgebung dieses Terminals. Schließen Sie es nach dem Seminar. Der Trainer führt LM Studio auf seinem eigenen Rechner vor.

## 2 · Einen Aufruf von Anfang bis Ende lesen

Der **Host** ist unsere C#-Anwendung. Sie verwaltet den Gesprächsverlauf, verbindet sich über ihren MCP-Client mit dem Server und entscheidet, welche Werkzeuge das Modell sehen darf. Der **MCP-Server** bietet die Katalogfunktion an. Über die **OpenAI API** erhält der Host den Vorschlag des Modells für einen Werkzeugaufruf. Der Host löst den Aufruf aus. Die Fachmethode im MCP-Server liest den Katalog.

| Schritt | Was geschieht mit der Frage „Welcher Artikel ist günstiger?“ |
|---|---|
| Vertrag einlesen | Der MCP-Client ermittelt mit `tools/list` Name, Beschreibung und Eingabeschema von `get_product`. |
| Modell befragen | Der Host sendet Frage, Systemanweisung und Schema an `POST https://api.openai.com/v1/chat/completions`. |
| Argument prüfen | Das Modell schlägt beispielsweise `get_product({"id":2})` vor. Der Host prüft Werkzeugname und Argumente. |
| Daten beziehen | Der Client sendet `tools/call`. Der Server sucht die ID und liefert einen Beleg. |
| Ergebnis zurückgeben | Der Host sendet im nächsten API-Aufruf den Verlauf samt Assistant-Nachricht und `tool`-Antworten. Jede `tool_call_id` verweist auf einen Vorschlag. |
| Antwort prüfen | Die Abschlussantwort muss zu beiden Katalogbelegen passen. |

**Was wird über MCP angeboten?** Mit einem Tool ruft der Host eine Funktion auf, etwa die Produktsuche nach ID. Über die URI einer Resource liest er einen Produktdatensatz. Ein Prompt liefert vorbereitete Nachrichten. Erst der Host entscheidet, ob die Nachrichten an ein Modell gehen.

**Drei verschiedene IDs.** Die Produkt-ID 2 identifiziert den Artikel. Eine JSON-RPC-ID ordnet eine MCP-Antwort ihrer Anfrage zu. Die Aufruf-ID des Modells verknüpft den Werkzeugvorschlag im Chat mit seinem Ergebnis. Dieselbe Produkt-ID kann in mehreren unabhängigen Anfragen vorkommen.

**Kontrollfrage.** Wo würden Sie zuerst nachsehen, wenn auf dem Bildschirm ein plausibler Preis erscheint, im Serverlog aber kein Werkzeugaufruf auftaucht?

## 2b · Discovery mit dem Client und im Inspector

Prüfen Sie den Server zuerst allein, bevor ein Modell beteiligt ist. Der mitgelieferte C#-Client startet die gebaute Server-DLL als Kindprozess und spricht mit ihr über stdio. Rufen Sie im Verzeichnis `labs` die Werkzeugliste ab.

```sh
dotnet run --no-build --project Client -- stdio list
```

Nach einigen `info:`-Zeilen des Servers erscheint der Vertrag von `get_product`: das Eingabeschema mit dem Pflichtfeld `id` vom Typ `integer` und das Ausgabeschema mit `id`, `name`, `priceEur` und `currency`. Rufen Sie danach das Werkzeug einmal mit einer vorhandenen und einmal mit einer unbekannten ID auf.

```sh
dotnet run --no-build --project Client -- stdio get 2
dotnet run --no-build --project Client -- stdio get 99
```

ID 2 liefert `{"id":2,"name":"Maus","priceEur":24.50,"currency":"EUR"}`. ID 99 endet mit der Meldung `Kein Produkt mit ID 99.`

**Optional: dieselben Aufrufe im MCP Inspector.** Der Inspector ist das offizielle Prüfwerkzeug des MCP-Projekts und spielt einen neutralen Client. Falls Node.js mit npm installiert ist (siehe Abschnitt 1), können Sie die Werkzeugliste auch damit abrufen. Sonst verfolgen Sie diesen Teil in der Vorführung.

```sh
npx --yes @modelcontextprotocol/inspector@2.16.0 --cli --protocol-era modern dotnet Server/bin/Debug/net10.0/Server.dll --method tools/list
```

| Teil des Befehls | Bedeutung |
|---|---|
| `npx --yes @modelcontextprotocol/inspector@2.16.0` | lädt den MCP Inspector in Version 2.16.0 und startet ihn ohne Rückfrage |
| `--cli` | ohne Oberfläche: eine Anfrage, eine Antwort im Terminal |
| `--protocol-era modern` | verwendet die aktuelle Protokollgeneration mit der Revision 2026-07-28 |
| `dotnet Server/bin/Debug/net10.0/Server.dll` | startet den C#-Server als Kindprozess, die Verbindung läuft über stdio |
| `--method tools/list` | sendet genau diese MCP-Nachricht und fragt damit die Werkzeugliste ab |

Geben Sie den Befehl in einer einzigen Zeile ein. Zerfällt er beim Kopieren in zwei Zeilen, meldet der Inspector „Method is required“, und die Shell findet den Befehl `--method` nicht. Die Antwort enthält dasselbe Schema wie die Ausgabe des Clients, nur als JSON. Für die grafische Oberfläche starten Sie den Inspector ohne `--cli` und mit dem absoluten Pfad zur DLL.

```sh
npx --yes @modelcontextprotocol/inspector@2.16.0 --protocol-era modern dotnet "$PWD/Server/bin/Debug/net10.0/Server.dll"
```

Öffnen Sie die ausgegebene lokale Browseradresse mit dem Token. Verbinden Sie den stdio-Server und öffnen Sie **Tools**. Wählen Sie `get_product`, geben Sie bei `id` den Wert `2` ein und rufen Sie das Werkzeug auf. Wiederholen Sie den Aufruf mit `99` und vergleichen Sie die beiden Antworten.

| Nachricht der Revision 2026-07-28 | Was Sie daran erkennen |
|---|---|
| `server/discover` | Der Server muss seine unterstützten Revisionen und Fähigkeiten auf Anfrage bekanntgeben. Ein Client darf diese Auskunft einholen, bevor er Fachdaten abfragt. |
| `tools/list` | Die Beschreibung nennt die Eingabefelder. Das Tool erscheint in der Liste, sobald es registriert ist. |
| `tools/call` | Erst hier wird die Fachmethode ausgeführt. Ein Ergebnis mit `isError: true` kann in einer gültigen JSON-RPC-Antwort stehen. |

Jede Anfrage enthält die Protokollversion und die Fähigkeiten des Clients. Ältere Gegenstellen verwenden den Handshake mit `initialize`. Prüfen Sie beim Vergleich eines Mitschnitts zuerst die Revision. [Versionierung](https://modelcontextprotocol.io/specification/2026-07-28/basic/versioning) · [Inspector](https://modelcontextprotocol.io/docs/2026-07-28/tools/inspector)

## 3 · Lab 1a · Ein lesendes Werkzeug implementieren

**Ziel.** Mit dem Client rufen Sie das Schema Ihres C#-Werkzeugs ab. Sie prüfen einen Katalogtreffer und den Fehler für eine unbekannte Produkt-ID.

Arbeiten Sie in `Server/Starter/ProductTools.cs`. Das Attribut benennt das Werkzeug. Aus dem Parameter `int id` leitet das SDK das Eingabeschema ab. Suchen Sie das Produkt im Katalog. Findet der Katalog kein Produkt zu dieser ID, werfen Sie eine `McpException`. Serialisieren Sie einen Treffer mit den Web-JSON-Optionen. Die Methode im Starter für Lab 1a gibt einen `string` zurück. Der folgende Methodenrumpf liefert das JSON für den Textblock.

```csharp
var product = catalog.Find(id);
if (product is null)
    throw new McpException($"Kein Produkt mit ID {id}.");
return JsonSerializer.Serialize(product, JsonSerializerOptions.Web);
```

Bauen Sie `Server/Starter/Starter.csproj`. Setzen Sie für den direkten Client die Variable `MCP_SERVER_DLL` auf `Server/Starter/bin/Debug/net10.0/Starter.dll`. In PowerShell setzen Sie sie mit `$env:MCP_SERVER_DLL="…"`, in Bash oder zsh mit `export MCP_SERVER_DLL="…"`.

```sh
dotnet run --no-build --project Client -- stdio list
dotnet run --no-build --project Client -- stdio get 1
dotnet run --no-build --project Client -- stdio get 99
```

**Abnahme.** Die Werkzeugliste führt `id` als ganzzahligen Pflichtparameter von `get_product` auf. Für ID 1 erhalten Sie die Tastatur zu 49,90 EUR, für ID 99 einen fachlichen Fehler. Entfernen Sie die Variable nach der Übung mit `unset MCP_SERVER_DLL` oder `Remove-Item Env:MCP_SERVER_DLL` aus der Umgebung.

**Diagnose.** Bei stdio schreibt der Server Protokollnachrichten auf stdout und Diagnosemeldungen auf stderr. Ein zusätzlicher Begrüßungstext auf stdout kann bereits den ersten Nachrichtenaustausch stören.

## 3b · Strukturierte Ergebnisse, Resource und Prompt

Der Referenzserver deklariert für `get_product` einen Ausgabetyp. In der Werkzeugliste beschreibt `outputSchema` die Felder und Datentypen des Ergebnisses. Bei Erfolg steht der Wert als JSON in `structuredContent`. Für ältere Clients enthält der Textblock denselben Datensatz als JSON. Wenn `MCP_SERVER_DLL` nicht gesetzt ist, verwendet der Client den Referenzserver. Mit `dotnet run --no-build --project Client -- stdio list` sehen Sie das Ausgabeschema, mit `dotnet run --no-build --project Client -- stdio structured 2` die Produktdaten. In `Server/ProductTools.cs` gibt `GetProduct` ein `Product` zurück. Das Tool-Attribut setzt `UseStructuredContent = true`.

Aktivieren Sie für Lab 1b in `Server/Starter1b/Program.cs` die beiden Registrierungen samt Promptfilter. Ergänzen Sie die beiden Handler wie in der [Werkstatt](labs/SDK-LABS.md) beschrieben. Bauen Sie das Projekt mit `dotnet build Server/Starter1b/Starter1b.csproj`. Setzen Sie in Bash/zsh `export MCP_SERVER_DLL=Server/Starter1b/bin/Debug/net10.0/Starter1b.dll` oder in PowerShell `$env:MCP_SERVER_DLL = "Server/Starter1b/bin/Debug/net10.0/Starter1b.dll"`. Verbinden Sie auch den Inspector neu mit dieser DLL.

```sh
dotnet run --no-build --project Client -- stdio resources
dotnet run --no-build --project Client -- stdio templates
dotnet run --no-build --project Client -- stdio read catalog://products/3
dotnet run --no-build --project Client -- stdio prompts
dotnet run --no-build --project Client -- stdio prompt 1 2
dotnet run --no-build --project Client -- stdio read catalog://products/99
dotnet run --no-build --project Client -- stdio prompt 1
```

| Beobachtung | Woher stammt das Ergebnis? |
|---|---|
| Eine URI-Vorlage mit Platzhalter für die ID | `resources/templates/list` beschreibt adressierbare Produktpfade. Konkrete fest registrierte URIs stehen in `resources/list`. |
| Ein Datensatz für den Monitor | `resources/read` liefert den Inhalt der konkreten URI. Kontrollieren Sie ID und MIME-Typ. |
| Eine Nachricht mit den Produkt-IDs 1 und 2 | `prompts/get` setzt die Argumente der Vorlage `compare_products` ein. Das Abrufen allein führt keine Modellanfrage aus. |

Der Aufruf für ID 99 und der Prompt ohne `second` liefern in dieser Implementierung jeweils den JSON-RPC-Fehler `-32602`. Beim Prompt meldet der Filter mit diesem Code das fehlende Pflichtargument. Entfernen Sie nach Lab 1b die Variable `MCP_SERVER_DLL`. Die Tool-Annotations `readOnlyHint`, `destructiveHint`, `idempotentHint` und `openWorldHint` beschreiben erwartetes Verhalten. Rechte muss der Server selbst durchsetzen. [Tools](https://modelcontextprotocol.io/specification/2026-07-28/server/tools) · [Resources](https://modelcontextprotocol.io/specification/2026-07-28/server/resources) · [Prompts](https://modelcontextprotocol.io/specification/2026-07-28/server/prompts)

## 4 · Lab 2 · Das Modell mit Katalogdaten arbeiten lassen

**Ziel.** Sie lassen ein Modell über die OpenAI API zwei Artikel vergleichen und prüfen jeden genannten Preis am Katalogbeleg.

Im Projekt `Agent` liest der Host das tatsächliche MCP-Schema. Er sendet es zusammen mit der Frage als Funktionsbeschreibung an die OpenAI API. Das Modell kann beide Aufrufe in einer Antwort vorschlagen. Der Host prüft jeden Vorschlag einzeln und gibt den zugehörigen Beleg mit der Aufruf-ID zurück.

```json
{"role":"tool","tool_call_id":"call_2",
 "content":"{\"id\":2,\"name\":\"Maus\",\"priceEur\":24.50,\"currency\":\"EUR\"}"}
```

Schreiben Sie in `Agent/ToolMessages.cs` die Methode `ForResult`. Sie ist im Paket noch leer, ohne sie endet das Replay mit „The method or operation is not implemented.“ Die Anleitung steht in `labs/AGENT-LABS.md`. Führen Sie den modellfreien Replay-Lauf und danach mit Ihrem OpenAI-Schlüssel einen API-Lauf aus. Das Modell `gpt-6-luna` nutzt für Chat Completions mit Werkzeugen `reasoning_effort=none`. Falls der Trainer eine andere zugelassene Modell-ID nennt, setzen Sie diese im Aufruf ein.

```sh
dotnet run --project Agent -- replay
dotnet run --no-build --project Agent -- compare gpt-6-luna
```

**Auswertung.** Markieren Sie im Terminal die beiden Toolergebnisse und den Abschlusstext. Verfolgen Sie im Debugger, wie der Host die Argumente des Vorschlags an den MCP-Client übergibt. Im Modelllauf müssen Katalogbelege für ID 1 und 2 vorliegen. Sichern Sie Belege, Abschlusstext und Rundenzähler für Lab 6. Dort prüfen Sie anhand dieses Laufs auch den berechneten Betrag.

**Fehlerfall.** Gibt das Modell einen Preisvergleich aus, bevor es beide Katalogbelege angefordert und erhalten hat, verwirft der Host die Antwort. Prüfen Sie mit dem direkten Client, ob das Werkzeug erreichbar ist. Prüfen Sie danach Modell-ID, Werkzeugschema und erste Assistant-Nachricht. Bei HTTP 401 kontrollieren Sie den Schlüssel im Agententerminal. HTTP 429 kann ein Anfragelimit oder fehlendes Kontingent bedeuten. Die [Lab-Anleitung](labs/AGENT-LABS.md) erläutert die Gegenproben.

## 4b · Hostintegration und Rückfragen

**Microsoft.Extensions.AI.** Die Ergebnisse von `ListToolsAsync` sind im C#-SDK `McpClientTool`-Objekte, die von `AIFunction` erben. Ein `IChatClient` kann sie über `ChatOptions.Tools` erhalten. In der Vorführung ruft ein lokaler `IChatClient` die `AIFunction` für Produkt 3 auf. Das SDK-Beispiel zeigt, wie `UseFunctionInvocation()` den Aufruf automatisiert. Auch bei dieser Übergabe entscheidet der Host, welche Funktionen und Daten er freigibt. [SDK-Beispiel](https://github.com/modelcontextprotocol/csharp-sdk/blob/v2.2.0/samples/ChatWithTools/Program.cs)

**VS Code/Copilot.** Im nativen Copilot-Workspace steht die Konfiguration in `.mcp.json` mit einem Objekt `mcpServers`. Die von VS Code verwaltete Datei `.vscode/mcp.json` verwendet ein anderes Format. Prüfen Sie, welche Protokollversion die Gegenstellen verwenden und ob der Host die benötigte Funktion anzeigt. Für die Kontrolle der einzelnen Serverfunktionen steht der Inspector bereit. [Konfiguration](https://code.visualstudio.com/docs/agents/reference/mcp-configuration)

**Elicitation.** Bei einem unvollständigen Vergleich fehlt die zweite Produkt-ID. Der Server antwortet auf den laufenden Request mit `resultType: "input_required"` und einer benannten Eingabeanforderung. Ein interaktiver Host kann das Formular anzeigen. In der Vorführung gibt der lokale Client die Entscheidung vor. Bei Zustimmung wiederholt er die ursprüngliche Anfrage mit den passenden `inputResponses`. Mit `decline` lehnt die Person die Eingabe ausdrücklich ab. `cancel` bedeutet, dass die Interaktion ohne Entscheidung beendet wurde. Für sensible Eingaben sieht MCP den URL-Modus vor. [MRTR](https://modelcontextprotocol.io/specification/2026-07-28/basic/patterns/mrtr) · [Elicitation](https://modelcontextprotocol.io/specification/2026-07-28/client/elicitation)

**Progress und Cancellation.** Ein `progressToken` bindet eine Fortschrittsmeldung an ihren Request. Bei Streamable HTTP signalisiert der Client den Abbruch durch Schließen des SSE-Antwortstroms. Bei stdio verlangt die Spezifikation `notifications/cancelled` mit der Request-ID. Das automatische Senden wurde beim C#-Client nach 2.2.0 korrigiert. [Cancellation](https://modelcontextprotocol.io/specification/2026-07-28/basic/patterns/cancellation) · [SDK-Fix](https://github.com/modelcontextprotocol/csharp-sdk/releases/tag/v2.4.0)

**Versionsvergleich.** Sampling delegiert eine Modellanfrage an den Client. Über Roots teilt der Client dem Server mit, welche Arbeitsbereiche er anbietet. Beide Funktionen und MCP-Logging gelten seit der Revision 2026-07-28 als veraltet (deprecated). Für neue Integrationen nennt das Register als Alternativen den direkten Modellzugriff, explizite URIs oder Parameter sowie stderr oder Telemetrie. [Statusregister](https://modelcontextprotocol.io/specification/2026-07-28/deprecated)

## 5 · Lab 3 · Einen Vergleich wieder aufnehmen

**Ziel.** Ein Prozess speichert die Katalogbelege. Ein zweiter, später gestarteter Prozess vergleicht die Preise, sobald beide Belege vorliegen.

Der Chatverlauf hilft dem Modell, frühere Schritte zu interpretieren. Ein Workflow-Beleg hält dagegen explizit fest, welche Quelle zu welcher Zeit einen Wert geliefert hat. Wir speichern pro Produkt eine Datei im gemeinsamen Laufordner. Die Währung und die erwartete Produkt-ID werden beim Lesen erneut geprüft.

```sh
dotnet run --no-build --project Workflow -- capture lauf-a 1
dotnet run --no-build --project Workflow -- resume lauf-a
dotnet run --no-build --project Workflow -- capture lauf-a 2
dotnet run --no-build --project Workflow -- resume lauf-a
```

1. Betrachten Sie nach dem ersten Aufruf den Beleg. Weshalb fehlt dem zweiten Aufruf noch eine Eingabe?
2. Wechseln Sie vor dem dritten Befehl das Terminal. Was muss zwischen den Prozessen ausgetauscht werden, damit die Berechnung gelingt?
3. Führen Sie die erste Erfassung nochmals aus. Ein bestehender Beleg löst einen Konflikt aus. Wählen Sie einen frischen Laufordner für einen neuen Stand.
4. Implementieren Sie die Berechnung in der bereitgestellten Startfassung von `Workflow/PriceComparison.cs`. Bauen Sie das Projekt nach der Änderung erneut. Testen Sie vertauschte Preise und zwei gleiche Preise. Die genaue Arbeitsanleitung steht in der [Workflow-Anleitung](labs/WORKFLOW-LAB.md).

**Synchronisation.** Der Sammler schreibt den Beleg zunächst in eine temporäre Datei. Erst wenn der Beleg vollständig ist, benennt er die Datei im selben Verzeichnis um. Erfassen zwei Prozesse dieselbe ID, bleibt der zuerst gespeicherte Beleg erhalten. Für einen verbindlichen Gesamtpreis zum selben Stichtag müsste der Fachservice zusätzlich einen gemeinsamen Datenstand ausweisen.

## 6 · Lab 4 · Den Katalog lokal über HTTP erreichen

**Ziel.** Derselbe Fachcode läuft als eigenständiger Dienst auf Ihrem Arbeitsplatzrechner. Der Client kann neu starten und eine neue Verbindung zum laufenden Dienst aufbauen.

Bei stdio startet der Client seinen Serverprozess. Bei Streamable HTTP startet der Betreiber den Server und veröffentlicht einen Endpunkt. Im Kurs lauscht er ausschließlich auf der IPv4-Loopback-Adresse `127.0.0.1:5088`. Das HTTP-Lab testet den MCP-Katalogdienst. Den OpenAI-Schlüssel benötigt nur der Agent für seine Modellanfragen.

**Terminal A.** Wählen Sie einen eigenen Laborschlüssel für den lokalen Dienst. Setzen Sie ihn als `MCP_LAB_TOKEN` und starten Sie den Server. Öffnen Sie Terminal B im Ordner `labs` und setzen Sie dort denselben Wert. Die ausführliche Anleitung enthält Befehle für PowerShell und Bash/zsh.

```sh
dotnet run --no-build --project Server -- --http
```

**Terminal B.** Entdecken Sie das Tool und rufen Sie Produkt 2 ab.

```sh
dotnet run --no-build --project Client -- http list
dotnet run --no-build --project Client -- http get 2
```

| Beobachtung | Schlussfolgerung |
|---|---|
| Schema und Preis entsprechen dem stdio-Lauf | Der Server liefert über beide Transporte dieselben Produktdaten im selben Format. |
| Zwei Clientstarts erreichen denselben laufenden Prozess | Der Server läuft nach dem Beenden des ersten Clients weiter. |
| Bei gestopptem Server scheitert die Verbindung | Ein HTTP-Client braucht eine erreichbare Adresse und einen laufenden Dienst. |

**Ältere Clients.** Der Beispielserver verwendet `Stateless`. Für Elicitation mit älteren HTTP-Clients, die mit `initialize` beginnen, und mit aktuellen Clients am selben Endpunkt wählen Sie `StatefulForInitializeClients`. Für authentifizierte Sitzungen brauchen Sie im SDK-Zweig 2.x mindestens Version 2.3.1 von `ModelContextProtocol.AspNetCore`. [SDK · Session-Modi](https://github.com/modelcontextprotocol/csharp-sdk/blob/v2.2.0/docs/concepts/mrtr/mrtr.md) · [Sicherheitskorrektur](https://github.com/modelcontextprotocol/csharp-sdk/releases/tag/v2.3.1)

**Transferfrage.** Welche Teile des Hosts können Sie wiederverwenden, wenn Ihr Framework bereits eigene Webendpunkte anbietet? Welche Fachmethode sollte dabei in ihrem ursprünglichen Modul bleiben?

## 7 · Lab 5 · Erlaubte und abgewiesene Aufrufe erkennen

**Ziel.** Sie ordnen eine Ablehnung der richtigen Schicht zu und verfolgen einen zugelassenen HTTP-Aufruf bis zur Fachmethode.

1. Lassen Sie den Dienst aus Lab 4 laufen. Führen Sie im Client-Terminal mit gültigem Schlüssel `http get 2` aus. Suchen Sie die Trace-ID auf beiden Seiten und vergleichen Sie sie.
2. Entfernen Sie ausschließlich im Client-Terminal den Laborschlüssel. Wiederholen Sie den Abruf. Prüfen Sie den HTTP-Status mit dem Beispiel in `SDK-LABS.md`.
3. Setzen Sie den korrekten Schlüssel wieder und fragen Sie ID 99 ab. Welche Prüfung hat die Anfrage schon bestanden, wenn der Server eine unbekannte ID meldet?
4. Nutzen Sie die Origin-Probe aus der Lab-Anleitung. Die Middleware des Beispielservers prüft den Origin-Header vor `MapMcp` und weist eine fremde Origin mit HTTP 403 ab.
5. Besprechen Sie, welche Felder im Log reichen, um den Fehler zuzuordnen. Der Katalogserver erfasst Produkt-ID, Trefferstatus und Trace-ID.

| Befund | Zuständige Komponente |
|---|---|
| HTTP 401 bei fehlendem oder falschem Laborschlüssel | Zugriffskontrolle vor der Fachmethode |
| HTTP 403 bei fremder Origin | Prüfung der Herkunft im HTTP-Host |
| Fehler für unbekannte Produkt-ID | Fachmethode hinter dem MCP-Endpunkt |
| Richtiger Toolbeleg, falscher Abschlusstext | Modellantwort und fachliche Auswertung |

**Übertragung.** Am gemeinsamen Laborschlüssel sehen Sie, wo der Dienst den Zugriff prüft. Bei individuellen Berechtigungen muss er die Person identifizieren und prüfen, ob sie auf das angefragte Objekt zugreifen darf. Bei stdio begrenzen Prozessrechte, erlaubte Pfade und die Auswahl der Tools die verfügbaren Aktionen. Eine Toolbeschreibung allein setzt diese Grenzen nicht durch.

## 7b · Autorisierung über HTTP

Im lokalen Test verwenden Server und Client ein vorab vereinbartes Bearer-Token. Für einen geschützten Dienst mit Benutzeridentität sieht MCP einen OAuth-2.1-basierten Ablauf vor.

| Schritt | Beteiligte und Prüfung |
|---|---|
| Geschützten Endpunkt finden | Der MCP-Server ist der Resource Server. Der Client ermittelt über die Protected Resource Metadata den zugehörigen Authorization Server. |
| Client zuordnen | Bei einer bestehenden Vereinbarung ist die Client-ID vorregistriert. Unterstützt der Authorization Server Client ID Metadata Documents, kommen auch diese infrage. Die dynamische Registrierung ist als veraltet gekennzeichnet. |
| Zustimmung einholen | Der Nutzer autorisiert die angeforderten Scopes beim Authorization Server. Der Client bindet den Code über PKCE S256 an seinen späteren Tokenaustausch. |
| Token verwenden | Das Token gilt für den MCP-Dienst als Zielressource. Der Resource Server validiert es und prüft die für die Operation nötige Berechtigung. Der Schlüssel des OpenAI-Hosts hat einen anderen Empfänger. |
| Ablehnung einordnen | Ein fehlendes oder ungültiges Token kann 401 ergeben, ein gültiges Token ohne den nötigen Scope 403. Ein abgewiesener Origin-Header kann schon vor dieser Prüfung 403 ergeben. Die Prüfstelle erklärt den Befund. |

**Katalogänderungen.** Mit `subscriptions/listen` kann der Client Änderungen abonnieren. Fortschrittsmeldungen zu einem einzelnen Aufruf gehören zur ursprünglichen Anfrage. Listen lassen sich mit dem vom Server gelieferten Cursor fortsetzen. `completion/complete` schlägt passende Argumentwerte vor. `ttlMs` gibt an, wie lange der Client einen Wert als aktuell betrachten darf. `cacheScope` legt fest, in welchem Kontext er ihn wiederverwenden darf. Für länger laufende, wiederaufnehmbare Operationen gibt es die optionale Tasks-Erweiterung mit Task-ID und Polling. Der lokale Belegordner in Lab 3 verwaltet ausschließlich den Zustand der Übungsanwendung. [HTTP-Autorisierung](https://modelcontextprotocol.io/specification/2026-07-28/basic/authorization) · [Subscriptions](https://modelcontextprotocol.io/specification/2026-07-28/basic/patterns/subscriptions) · [Tasks](https://modelcontextprotocol.io/extensions/tasks/overview)

## 8 · Lab 6 · Einen API-Lauf messen und beurteilen

**Ziel.** Sie prüfen drei Eigenschaften desselben Preisvergleichs. Liegen beide Katalogbelege vor? Stimmt die Antwort? Wie viel Zeit und wie viele Token hat dieser Lauf benötigt?

Verwenden Sie das Ergebnis aus Lab 2 oder starten Sie einmal `dotnet run --no-build --project Agent -- compare gpt-6-luna`. Lesen Sie die Ausgabe pro Modellrunde. Bilden Sie getrennte Summen für Eingabe- und Ausgabetoken. Fehlende Messwerte kennzeichnen Sie als „unbekannt“.

| Lauf | Modell-ID / Frage | Toolversuche | Belege und Berechnung | Eingabe / Ausgabe (Token) | Gesamtzeit |
|---|---|---:|---|---|---|
| A | | | | | |
| B (optional) | | | | | |

**Rechenbeispiel mit angenommenen Werten.** Runde 1 meldet 180 Eingabe- und 36 Ausgabetoken, Runde 2 meldet 290 und 44. Der gesamte Lauf umfasst **470 Eingabe- und 80 Ausgabetoken**. Die zweite Eingabe enthält erneut Verlauf und Werkzeugschema, jetzt zusätzlich die beiden Katalogergebnisse. Zahl der Werkzeuge und Zahl der Modellrunden können verschieden sein.

**Qualität prüfen.** ID 1 ist die Tastatur (49,90 EUR), ID 2 die Maus (24,50 EUR). Die Maus ist 25,40 EUR günstiger. Nennt das Modell trotz richtiger Belege eine Differenz von 24,40 EUR, ist der Vergleich falsch. Fehlt ein Beleg, verwirft bereits der Host den Vergleich.

**Zeit beurteilen.** `Dauer_ms` misst auf Ihrem Arbeitsplatzrechner die vollständige API-Anfrage einer Runde. `Gesamt_ms` umfasst nach der Discovery die ganze Schleife einschließlich Werkzeugausführung. Aus diesen Werten lässt sich die reine Inferenzzeit beim Anbieter nicht ableiten. Für einen optionalen zweiten Lauf ändern Sie bei gleichem Modell nur den Wortlaut der Frage und vermerken sie im [Messblatt](labs/MESSUNG.md).

## 9 · Live-Integration und Abnahme

**Ausgangspunkt.** Wählen Sie eine lesende Fachfunktion oder einen vorhandenen Agenten im Kundenframework. Arbeiten Sie in einer lokalen Testinstanz. Wählen Sie je einen Fall, für den Sie das richtige Ergebnis oder den erwarteten Fehler bereits kennen. Für eine Modellanfrage verwenden Sie synthetische oder ausdrücklich für die OpenAI API freigegebene Daten. Für die erste Prüfung können Sie den direkten SDK-Client verwenden.

| Rolle des Kundenframeworks | Erster Integrationsschritt | Nachweis |
|---|---|---|
| Das Framework bietet Daten an | Einen schmalen MCP-Adapter um einen vorhandenen Fachservice legen. | Der separate SDK-Client entdeckt das Schema und liest einen Testwert. |
| Das Framework nutzt ein Werkzeug | Einen MCP-Client am vorgesehenen Erweiterungspunkt anbinden. | Ein Agenten- oder Frameworkaufruf liefert den bekannten Katalogwert. |

Legen Sie Rollen, Einstiegspunkt und Fachvertrag fest. Testen Sie den Adapter zuerst gegen die bekannte Gegenstelle und anschließend über den echten Framework-Einstieg. Ist kein Kundenprojekt verfügbar, ergänzen Sie im Katalogserver das zweite Werkzeug `get_product_currency(id)`. Die vollständige Aufgabenkarte liegt in `labs/TRANSFER.md`.

**Abnahmeprotokoll**

| Eintrag | Ergebnis der Gruppe |
|---|---|
| Fachfunktion / Einstiegspunkt | |
| Argument und erwarteter Wert | |
| Tatsächlich beobachteter Wert | |
| Kontrollierter Fehler / Trace-ID | |
| Ort der Berechtigungsprüfung | |
| Ort des dauerhaften Workflow-Zustands | |
| Offene Voraussetzung für den Einsatz | |

**Zum Nachschlagen** [Offizielles MCP C# SDK](https://github.com/modelcontextprotocol/csharp-sdk) · [OpenAI Function Calling](https://developers.openai.com/api/docs/guides/function-calling) · [Modellkarte gpt-6-luna](https://developers.openai.com/api/docs/models/gpt-6-luna) · [MCP-Spezifikation](https://modelcontextprotocol.io/specification/2026-07-28).
