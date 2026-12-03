---
theme: white
highlightTheme: seminar.css
transition: none
slideNumber: c/t
navigationMode: linear
center: false
width: 1280
height: 720
margin: 0.08
css: seminar.css
---

<!-- slide bg="#f4f7fb" class="title-slide" -->

<p class="kicker">Praxisseminar · .NET 10 · OpenAI API</p>

# Model Context Protocol mit C#

<p class="subtitle">Architektur, Integration und Kontextmanagement für KI-Anwendungen</p>

<p class="byline"><span class="author">Dr.-Ing. Grigory Devadze</span></p>

--

<p class="eyebrow">Model Context Protocol mit C#</p>

## Lernziele

Nach der Schulung können Sie

+ erklären, wie Host, Client und Server über MCP zusammenarbeiten, <!-- .element: class="fragment" data-fragment-index="1" -->
+ entscheiden, wann eine Anwendung ein Tool, eine Resource oder einen Prompt braucht, <!-- .element: class="fragment" data-fragment-index="2" -->
+ mit dem offiziellen C#-SDK einen MCP-Server implementieren und ihn aus einem eigenen Client aufrufen, <!-- .element: class="fragment" data-fragment-index="3" -->
+ festlegen, welche Daten ein Modell erhält und welche Zugriffe erlaubt sind, <!-- .element: class="fragment" data-fragment-index="4" -->
+ einen Aufruf über Prozessgrenzen hinweg verfolgen und die Ursache eines Fehlers eingrenzen. <!-- .element: class="fragment" data-fragment-index="5" -->

--

<p class="eyebrow">Model Context Protocol mit C#</p>

## Ein Protokoll für unterschiedliche Fachsysteme

Über MCP erfährt eine Anwendung, welche Werkzeuge, Daten und Prompt-Vorlagen ein Server anbietet und wie sie diese nutzen kann.

| Einsatzgebiet | Was die Anwendung über MCP tun kann |
|---|---|
| Wissensportal | Eine freigegebene Richtlinie als Resource lesen und mit Quellenangabe im Gespräch verwenden. |
| IT-Service | Eine Vorlage für die Störungsanalyse abrufen und den Status eines Dienstes mit einem Tool prüfen. |
| Einkauf | Mit einem Tool aktuelle Produktdaten aus der Warenwirtschaft abfragen. |

<div class="fragment" data-fragment-index="1">

Die Fachanwendung verwaltet die Daten und prüft die Geschäftsregeln. Über MCP stellt sie ausgewählte Funktionen und Inhalte bereit.

</div>

---

<!-- slide bg="#183b66" class="section-slide" -->

<p class="kicker">Teil I</p>

# Rollen, Nachrichten und Discovery

MCP legt fest, wie ein Client die Fähigkeiten eines Servers erfragt, einen Toolvertrag liest und eine Funktion aufruft. Die Anwendung entscheidet, wann sie welche Funktion nutzt.

--

<p class="eyebrow">Rollen, Nachrichten und Discovery</p>

## Fachmethode, Web-API und MCP-Adapter

| Integrationsweg | Wie findet der Aufrufer die Funktion? | Vertrag |
|---|---|---|
| Direkter Methodenaufruf | Der C#-Code kennt die Methode, etwa `catalog.Find(2)`. | Typisierte Signatur, beim Build geprüft |
| Vorhandene Web-API | Der Client verwendet einen vereinbarten Endpunkt. | Route, Parameter und Antwort der API |
| MCP-Tool | Jeder kompatible Client kann die Werkzeugliste zur Laufzeit abfragen. | Toolname, Beschreibung und JSON-Schema |

Ein MCP-Adapter macht die vorhandene Funktion für andere Hosts auffindbar. Die Fachlogik bleibt im Dienst. [MCP-Architektur](https://modelcontextprotocol.io/specification/2026-07-28/architecture)

--

<p class="eyebrow">Rollen, Nachrichten und Discovery</p>

## Host, Client und Server

Der Host verwaltet Kontext und Freigaben und hält je Server einen MCP-Client. Das Tool führt der Server aus. [Architektur](https://modelcontextprotocol.io/specification/2026-07-28/architecture)

![Beispiel für das Zusammenspiel der Rollen beim Aufruf eines Katalogtools](figs/rollen-im-aufruf.svg)

--

<p class="eyebrow">Rollen, Nachrichten und Discovery</p>

## ReAct-Schleife als Grundlage jedes Agenten

Ein Agent wiederholt Reason, Act und Observe, bis das Modell ohne Werkzeugaufruf antwortet. MCP regelt den Act-Schritt: wie der Host Werkzeuge findet und aufruft. [ReAct](https://arxiv.org/abs/2210.03629)

![ReAct-Schleife: Das Modell wählt ein Werkzeug, der Host ruft es über MCP auf, das Ergebnis geht zurück an das Modell](figs/react-schleife.svg)

--

<p class="eyebrow">Rollen, Nachrichten und Discovery</p>

## stdio über die Prozessgrenze

Bei **stdio** startet der Client den Server als Kindprozess. Der Server liest JSON-RPC zeilenweise von **stdin** und schreibt Protokollnachrichten auf **stdout**. Diagnosen gehören auf **stderr**. [stdio](https://modelcontextprotocol.io/specification/2026-07-28/basic/transports/stdio) · [C#-Client](https://github.com/modelcontextprotocol/csharp-sdk/blob/v2.2.0/samples/QuickstartClient/Program.cs)

```csharp
var transport = new StdioClientTransport(new()
{
    Command = "dotnet", Arguments = [dll], Name = "Katalog",
    StandardErrorLines = line => Console.Error.WriteLine(line)
});
await using var client = await McpClient.CreateAsync(transport);
```

--

<p class="eyebrow">Rollen, Nachrichten und Discovery</p>

## JSON-RPC-Nachrichten und ihre Kennungen

| Nachricht | Felder der Nachricht | Bedeutung für den Empfänger |
|---|---|---|
| Request | `jsonrpc: "2.0"`, `id: 17`, `method`, `params` | Die Methode nennt die Operation. Die `id` kennzeichnet den Aufruf. |
| Result | Dieselbe `id: 17` und `result` | Der Client ordnet die Antwort dem offenen Aufruf 17 zu. |
| Error | Dieselbe `id: 17` und `error` mit Code und Meldung | Der Server weist z. B. eine unbekannte Methode zurück. |
| Notification | `method`, gegebenenfalls `params`, ohne `id` | Eine Fortschrittsmeldung erwartet keine Antwort. |

<div class="fragment" data-fragment-index="1">

Request 17 liest Produkt 2. Bei einem weiteren Aufruf für dasselbe Produkt bleibt `arguments.id = 2`, während die JSON-RPC-Kennung den jeweiligen Aufruf bezeichnet. [Basisprotokoll](https://modelcontextprotocol.io/specification/2026-07-28/basic)

</div>

--

<p class="eyebrow">Rollen, Nachrichten und Discovery</p>

## Protokollversion und Fähigkeiten pro Request

In Revision 2026-07-28 übermittelt der Client in jedem Request Version und eigene Fähigkeiten unter `params._meta`. Das leere Objekt im Beispiel kündigt keine optionalen Fähigkeiten an. [Request-Metadaten](https://modelcontextprotocol.io/specification/2026-07-28/basic#_meta)

```json
{
  "jsonrpc": "2.0", "id": 17, "method": "tools/call",
  "params": {
    "name": "get_product", "arguments": {"id": 2},
    "_meta": {
      "io.modelcontextprotocol/protocolVersion": "2026-07-28",
      "io.modelcontextprotocol/clientCapabilities": {}
    }
  }
}
```

--

<p class="eyebrow">Rollen, Nachrichten und Discovery</p>

## Discovery, Listing und Aufruf

In der Revision **2026-07-28** muss der Server `server/discover` unterstützen (**MUST**). Der Client darf diese Methode vorab aufrufen (**MAY**). Kennt er den Vertrag, kann er direkt einen Request senden. [Discovery](https://modelcontextprotocol.io/specification/2026-07-28/server/discover)

| Methode | Was der Client erfährt |
|---|---|
| `server/discover` | Unterstützte Versionen und Fähigkeiten, etwa `tools: {}` |
| `tools/list` | Toolnamen, Beschreibungen und Eingabeschemata, hier etwa für `get_product` |
| `tools/call` | Ergebnis der gewählten Funktion, hier die Daten zu Produkt-ID 2 |

Bei einem Versionsfehler `-32022` nennt der Server die Revisionen, die er unterstützt. [Versionierung](https://modelcontextprotocol.io/specification/2026-07-28/basic/versioning)

--

<p class="eyebrow">Rollen, Nachrichten und Discovery</p>

## Protokollgeneration im MCP Inspector

| Startoption `--protocol-era` im Inspector 2.16 | Verhalten beim Verbinden |
|---|---|
| `legacy` · Vorgabe | Beginnt mit `initialize`. Nach der Antwort bestätigt der Client mit `notifications/initialized`. |
| `modern` | Verwendet gezielt 2026-07-28 und zeigt den Discovery-Austausch. |
| `auto` | Prüft mit `server/discover` und kann bei älteren Servern auf `initialize` zurückfallen. |

Den Modus legen Sie beim Start fest, etwa mit `--protocol-era modern`. In **Protocol** und **Connection Info** sehen Sie, welche Protokollgeneration die Verbindung tatsächlich verwendet. [Inspector-Protokollgenerationen](https://modelcontextprotocol.io/docs/2026-07-28/tools/inspector/protocol-eras) · [Lifecycle 2025](https://modelcontextprotocol.io/specification/2025-11-25/basic/lifecycle)

--

<p class="eyebrow">Rollen, Nachrichten und Discovery</p>

## Veröffentlichung des C#-Werkzeugs

`WithTools<T>()` registriert eine Toolklasse am MCP-Server. Das SDK veröffentlicht die mit `[McpServerTool]` markierte Methode. Im Beispiel erhält `ProductTools` den Katalog per Dependency Injection und bietet `get_product` mit ganzzahliger `id` an. [C#-Toolregistrierung](https://github.com/modelcontextprotocol/csharp-sdk/blob/v2.2.0/docs/concepts/tools/tools.md)

```csharp
builder.Services.AddSingleton<ProductCatalog>();
builder.Services.AddMcpServer()
    .WithStdioServerTransport()
    .WithTools<ProductTools>();
```

--

<p class="eyebrow">Rollen, Nachrichten und Discovery</p>

## Eingabeschema und fachliche Prüfung

Das Schema beschreibt die Argumente. `{}` lässt das Pflichtfeld aus, `{"id":"2"}` enthält Text. Ob die formal gültige ID 99 existiert, prüft die Fachfunktion. [Toolvertrag](https://modelcontextprotocol.io/specification/2026-07-28/server/tools)

![Beispiel für Schema- und Fachprüfung einer Produkt-ID](figs/vertrag-und-wert.svg)

--

<p class="eyebrow">Rollen, Nachrichten und Discovery</p>

## Toolvertrag und Ausführung im Inspector prüfen

| Beobachtung | Welcher Schritt ist belegt? | Nächste Gegenprobe |
|---|---|---|
| Der Prozess startet nicht. | Noch kein Protokollaustausch | Ausführbares Programm und Pfad zur Server-DLL prüfen. |
| **Tools** listet `get_product` und `id`. | Registrierung und Listing | Mit ID 2 aufrufen. Erwartet wird die Maus zu 24,50 EUR. |
| ID 2 liefert die Maus, ID 99 ergibt `isError: true`. | Die Fachmethode beantwortet beide Fälle. | Im Tab **Protocol** Antwort-ID und Fehlermeldung zuordnen. |

<div class="fragment" data-fragment-index="1">

`tools/list` belegt, dass der Server das Tool anbietet. Ob die Implementierung funktioniert, prüfen Sie mit einem bekannten Erfolgs- und einem Fehlerfall. [MCP Inspector](https://modelcontextprotocol.io/docs/2026-07-28/tools/inspector)

</div>

---

<!-- slide bg="#183b66" class="section-slide" -->

<p class="kicker">Teil II</p>

# Tools, Resources und Prompts

Ein MCP-Server kann Operationen, adressierbare Inhalte und Gesprächsvorlagen anbieten. Ob der Client ein Tool aufruft, eine Resource liest oder einen Prompt abruft, hängt vom Zweck ab.

--

<p class="eyebrow">Tools, Resources und Prompts</p>

## Tools, Resources und Prompts im Vergleich

| Schnittstelle | Was der Host anfordert | MCP-Methoden |
|---|---|---|
| **Tool** | Eine benannte Funktion ausführen, etwa ein Ticket anlegen | `tools/list` → `tools/call` mit Name und Argumenten |
| **Resource** | Inhalte über eine URI lesen, etwa eine Betriebsanleitung | `resources/list` oder `resources/templates/list` → `resources/read` |
| **Prompt** | Vorbereitete Nachrichten abrufen, etwa zur Störungsanalyse | `prompts/list` → `prompts/get` mit Name und Argumenten |

Das Modell kann ein Tool vorschlagen, die Anwendung eine Resource als Kontext laden und der Nutzer einen Prompt auswählen. [Tools](https://modelcontextprotocol.io/specification/2026-07-28/server/tools) · [Resources](https://modelcontextprotocol.io/specification/2026-07-28/server/resources) · [Prompts](https://modelcontextprotocol.io/specification/2026-07-28/server/prompts)

--

<p class="eyebrow">Tools, Resources und Prompts</p>

## Ein- und Ausgabeschema eines Tools

`inputSchema` beschreibt die Argumente, mit denen ein Client das Tool aufrufen kann. Bei `get_product` ist `id` eine erforderliche Ganzzahl.

```json
{
  "name": "get_product",
  "inputSchema": {
    "type": "object", "properties": {"id": {"type": "integer"}},
    "required": ["id"]
  }
}
```

Das optionale `outputSchema` beschreibt die Daten, die das Tool bei Erfolg liefert. Hier ist das ein Produkt mit ID, Name, Preis und Währung. Ohne explizites `$schema` gilt JSON Schema **2020-12**. [Tooldefinition](https://modelcontextprotocol.io/specification/2026-07-28/server/tools#tool) · [Schema-Dialekt](https://modelcontextprotocol.io/specification/2026-07-28/basic#json-schema-usage)

--

<p class="eyebrow">Tools, Resources und Prompts</p>

## Typisierte Toolrückgabe in C#

Mit `UseStructuredContent = true` leitet das SDK das `outputSchema` aus dem C#-Rückgabetyp ab. Den tatsächlichen Wert, hier ein `Product`, liefert es in `structuredContent`. [C#-SDK 2.2.0](https://github.com/modelcontextprotocol/csharp-sdk/blob/v2.2.0/docs/concepts/tools/tools.md#structured-content)

```csharp
[McpServerTool(Name = "get_product", ReadOnly = true,
    Destructive = false, Idempotent = true, OpenWorld = false,
    UseStructuredContent = true)]
public Product GetProduct(int id)
{
    var product = catalog.Find(id);
    if (product is null)
        throw new McpException($"Kein Produkt mit ID {id}.");
    return product;
}
```

--

<p class="eyebrow">Tools, Resources und Prompts</p>

## Strukturierter Wert und Textblock

Mit `result.structuredContent` kann der Client den JSON-Wert direkt auslesen. Der Beispielserver liefert ein Objekt.

```json
{"id":2,"name":"Maus","priceEur":24.50,"currency":"EUR"}
```

| Vertrag | Verarbeitung |
|---|---|
| `outputSchema` ist deklariert. | Der Server **muss** passende strukturierte Ergebnisse liefern. Der Client **sollte** sie gegen das Schema validieren. |
| Textkompatibilität | Der Server sollte zusätzlich serialisiertes JSON in einem Textblock liefern. Der Client kann `TextContentBlock.Text` lesen. |

Je nach Schema sind auch Arrays oder einfache JSON-Werte zulässig, etwa eine Zahl. [Strukturierte Ergebnisse](https://modelcontextprotocol.io/specification/2026-07-28/server/tools#structured-content)

--

<p class="eyebrow">Tools, Resources und Prompts</p>

## Toolfehler und Protokollfehler

Ein Fehler bei der Ausführung steht im Toolergebnis (`result.IsError == true`). Weist der Server den Request auf Protokollebene ab, löst das C#-SDK eine `McpProtocolException` aus. [MCP-Fehlermodell](https://modelcontextprotocol.io/specification/2026-07-28/server/tools#error-handling) · [C#-SDK](https://github.com/modelcontextprotocol/csharp-sdk/blob/v2.2.0/docs/concepts/tools/tools.md#error-handling)

| Versuch am Beispielserver | Antwort des Servers | Reaktion des Hosts |
|---|---|---|
| `get_product` mit unbekannter ID 99 | `result.isError: true`, Fehlermeldung in `content` | Den fachlichen Fehler der Anforderung zuordnen. |
| `tools/call` mit unbekanntem Toolnamen | JSON-RPC-`error`, z. B. `-32602` | Werkzeugliste und Namen abgleichen. |
| Erfolgreicher Abruf mit ID 2 | `result` mit Produktdaten | Rückgabe und angeforderte ID prüfen. |

--

<p class="eyebrow">Tools, Resources und Prompts</p>

## Verhaltenshinweise eines Tools

Ob der Host den Angaben zum erwarteten Verhalten vertraut, hängt vom Anbieter ab. Ob ein Aufruf erlaubt ist, prüft der Server bei der Ausführung. [ToolAnnotations](https://modelcontextprotocol.io/specification/2026-07-28/schema#toolannotations)

| Annotation | Bedeutung |
|---|---|
| `readOnlyHint` | `true` kennzeichnet einen Zugriff, der seine Umgebung unverändert lässt. |
| `destructiveHint` | Bei schreibenden Tools signalisiert `true` mögliche zerstörende Änderungen. |
| `idempotentHint` | Bei schreibenden Tools bedeutet `true`, dass ein erneuter Aufruf mit denselben Argumenten keine zusätzliche Wirkung hat. |
| `openWorldHint` | `true` kennzeichnet eine mögliche Interaktion mit externen, offenen Systemen. |

--

<p class="eyebrow">Tools, Resources und Prompts</p>

## Resource-Template und konkrete URI

| MCP-Methode | Was der Client damit tun kann |
|---|---|
| `resources/list` | Einzeln angebotene URIs finden. Der Beispielserver bietet ausschließlich ein Template an, daher bleibt seine Liste leer. |
| `resources/templates/list` | Adressmuster entdecken, etwa `catalog://products/{id}`. |
| `resources/read` | Den Inhalt einer konkreten URI lesen. `catalog://products/3` liefert den Datensatz für den Monitor. |

Die Antwort enthält `contents`. Hier umfasst sie einen Texteintrag mit URI, `mimeType: "application/json"` und Produktdaten. [Resources und Templates](https://modelcontextprotocol.io/specification/2026-07-28/server/resources)

--

<p class="eyebrow">Tools, Resources und Prompts</p>

## Resource-Handler in C#

Das SDK bindet den URI-Parameter an `id`. Der Handler liefert URI, Medientyp und Inhalt der Resource.

```csharp
[McpServerResource(UriTemplate = "catalog://products/{id}",
    Name = "product", MimeType = "application/json")]
public TextResourceContents ReadProduct(int id)
```

```csharp
return new TextResourceContents {
    Uri = $"catalog://products/{id}", MimeType = "application/json",
    Text = JsonSerializer.Serialize(product, JsonSerializerOptions.Web)
};
```

`.WithResources<ProductResources>()` registriert die Klasse am Server. [C#-Resource-API](https://github.com/modelcontextprotocol/csharp-sdk/blob/v2.2.0/docs/concepts/resources/resources.md)

--

<p class="eyebrow">Tools, Resources und Prompts</p>

## Prompt-Vorlage in C#

Der Handler liest aus `first` und `second` zwei positive Ganzzahlen. Als `a` und `b` setzt er die beiden Produkt-IDs in den Prompt ein.

```csharp
[McpServerPrompt(Name = "compare_products")]
public static string CompareProducts(string first, string second)
```

```csharp
return $"Lies die Katalogprodukte mit den IDs {a} und {b}. " +
    "Vergleiche ihre Preise in EUR und nenne für jeden Preis die zugehörige Produkt-ID.";
```

`.WithPrompts<ProductPrompts>()` veröffentlicht die Vorlage. Das SDK verpackt den zurückgegebenen String in eine Nachricht mit der Rolle `user`. [C#-Prompt-API](https://github.com/modelcontextprotocol/csharp-sdk/blob/v2.2.0/docs/concepts/prompts/prompts.md)

--

<p class="eyebrow">Tools, Resources und Prompts</p>

## Resource und Prompt im Inspector prüfen

| Aktion im Inspector | Erwarteter Befund |
|---|---|
| **Resources** · Template wählen, ID 3 einsetzen, URI lesen | `catalog://products/3`, `application/json`, Monitor, 199,00 EUR |
| **Prompts** · `compare_products` in der Liste suchen | Zwei Pflichtargumente, `first` und `second` |
| **Prompts** · `first="1"`, `second="2"` abrufen | Eine Nachricht mit der Rolle `user` fordert zum Vergleich der beiden Preise auf. |
| `prompts/get` ohne `second` senden | JSON-RPC-Fehler `-32602` für fehlende Pflichtargumente |

<div class="fragment" data-fragment-index="1">

Mit `resources/read` erhält der Client Daten. Mit `prompts/get` erhält er vorbereitete Nachrichten, die der Host in ein Gespräch übernehmen kann. [Inspector](https://modelcontextprotocol.io/docs/2026-07-28/tools/inspector) · [Prompts](https://modelcontextprotocol.io/specification/2026-07-28/server/prompts#error-handling)

</div>

--

<p class="eyebrow">Tools, Resources und Prompts</p>

## Resources und Prompts mit dem C#-Client abrufen

```csharp
var read = await client.ReadResourceAsync("catalog://products/3",
    cancellationToken: cancel);
var item = read.Contents.OfType<TextResourceContents>().Single();
Console.WriteLine(item.Text);
```

```csharp
var arguments = new Dictionary<string, object?> {
    ["first"] = "1", ["second"] = "2" };
var prompt = await client.GetPromptAsync("compare_products", arguments,
    cancellationToken: cancel);
```

Bei einer Text-Resource liest der Client den Inhalt aus `item.Text`. Beim Prompt verarbeitet er die Nachrichten in `prompt.Messages` mit ihren jeweiligen Rollen. [Resource-Client](https://github.com/modelcontextprotocol/csharp-sdk/blob/v2.2.0/docs/concepts/resources/resources.md) · [Prompt-Client](https://github.com/modelcontextprotocol/csharp-sdk/blob/v2.2.0/docs/concepts/prompts/prompts.md)

--

<p class="eyebrow">Tools, Resources und Prompts</p>

## Pagination mit einem Cursor

| Schritt | Ausschnitt aus der Nachricht |
|---|---|
| Der Client fragt `tools/list` ohne Cursor ab. | Der Server liefert Werkzeuge und `nextCursor: "p7"`. |
| Der Client fordert die nächste Seite an. | `tools/list` mit `params.cursor: "p7"` und neuer Request-ID |
| Die letzte Seite kommt zurück. | Das Feld `nextCursor` fehlt. Die Liste ist vollständig. |

Der Server bestimmt die Seitengröße. Liefert er einen Cursor, sendet der Client ihn unverändert zurück, auch wenn er ein leerer String ist. [Pagination](https://modelcontextprotocol.io/specification/2026-07-28/server/utilities/pagination)

--

<p class="eyebrow">Tools, Resources und Prompts</p>

## Eingabevorschläge und Cache-Hinweise

| Situation | Verhalten des Clients |
|---|---|
| Beim Ausfüllen eines Prompts oder URI-Templates werden Werte vorgeschlagen. | Kündigt der Server `completions` an, kann der Client mit `completion/complete` passende Werte abfragen. |
| Ein Ergebnis zu `resources/read` meldet `ttlMs: 0`. | Der Client sollte das Ergebnis sofort als veraltet behandeln. |
| Der Lesezugriff meldet `cacheScope: "private"`. | Der Client darf den Eintrag nur im selben Autorisierungskontext wiederverwenden. |

Ein positiver Wert für `ttlMs` gibt an, wie lange der Server das Ergebnis voraussichtlich für aktuell hält. Die Daten können sich früher ändern. [Completion](https://modelcontextprotocol.io/specification/2026-07-28/server/utilities/completion) · [Caching](https://modelcontextprotocol.io/specification/2026-07-28/server/utilities/caching)

---

<!-- slide bg="#183b66" class="section-slide" -->

<p class="kicker">Teil III</p>

# Modell und Host

Ein Modell kann ein Werkzeug vorschlagen. Der Host prüft den Vorschlag und ruft das Tool über seinen MCP-Client auf. Er entscheidet, welche Felder des Ergebnisses das Modell erhält.

--

<p class="eyebrow">Modell und Host</p>

## Modell-API und MCP-Verbindung

![Die OpenAI API ist per HTTPS erreichbar, der lokale MCP-Server per stdio](figs/lokaler-werkzeugaufruf.svg)

Der Host spricht über HTTPS mit der Modell-API. Die Produktdaten liest er über seinen MCP-Client vom lokalen Katalogserver. [Function Calling](https://developers.openai.com/api/docs/guides/function-calling)

--

<p class="eyebrow">Modell und Host</p>

## ReAct-Schleife im C#-Host

Die OpenAI API liefert `tool_calls`. Der C#-Host ruft `get_product` mit `CallToolAsync` auf und schickt die Toolnachricht mit `tool_call_id` in die nächste Runde.

![ReAct-Schleife im C#-Host mit tool_calls, CallToolAsync und Toolnachricht](figs/react-im-host.svg)

--

<p class="eyebrow">Modell und Host</p>

## Freigabe der Daten im Modellrequest

Der Host entscheidet, welche MCP-Daten er in den Modellkontext übernimmt.

| Zeitpunkt | Daten an OpenAI Chat Completions |
|---|---|
| Vor dem Toolaufruf | Modell-ID, Systemnachricht, Nutzerfrage und ausgewählter Toolvertrag mit Namen und Eingabeschema |
| Nach dem Toolaufruf | Der Host sendet den bisherigen Verlauf und die Assistant-Nachricht mit `tool_calls`. Für jeden Aufruf folgt eine eigene Toolnachricht mit `tool_call_id` und den Produktdaten. |
| Authentisierung | Der Host sendet den OpenAI-Schlüssel im `Authorization`-Header der HTTPS-Anfrage. |

Im Beispiel gehen ID, Name, Preis und Währung an OpenAI. Auch interne Notizen würden übertragen, wenn der Host sie in die Toolnachricht einfügt. [Chat Completions](https://developers.openai.com/api/reference/resources/chat/subresources/completions/methods/create)

--

<p class="eyebrow">Modell und Host</p>

## Vom MCP-Vertrag zum OpenAI-Funktionsangebot

Der Host wählt aus den per MCP entdeckten Tools, welche er dem Modell anbietet. Hier übernimmt er `get_product` aus `ListToolsAsync()` in `POST /v1/chat/completions`.

| Aus dem entdeckten MCP-Tool | Feld im OpenAI-Request |
|---|---|
| `tool.Name` | `tools[0].function.name` |
| `tool.Description` | `tools[0].function.description` |
| `tool.JsonSchema` | `tools[0].function.parameters` |

`type: "function"` kennzeichnet das Angebot. Bei jedem Aufruf desselben Tools können sich die Argumente ändern. [Chat Completions](https://developers.openai.com/api/reference/resources/chat/subresources/completions/methods/create)

--

<p class="eyebrow">Modell und Host</p>

## Zwei Anforderungen in einer Assistant-Nachricht

Eine Assistant-Nachricht kann mehrere Aufrufe desselben MCP-Tools vorschlagen. Hier fordert sie zwei verschiedene Artikel an und kennzeichnet jeden Aufruf mit einer eigenen ID.

```json
[
  {"id":"a","type":"function","function":{
    "name":"get_product","arguments":"{\"id\":1}"}},
  {"id":"b","type":"function","function":{
    "name":"get_product","arguments":"{\"id\":2}"}}
]
```

<div class="fragment" data-fragment-index="1">

`arguments` enthält die Argumente als JSON-Text. Der Host liest **2** als Produktschlüssel und behält **b** als Kennung dieser Modellanforderung. [Chat Completions](https://developers.openai.com/api/reference/resources/chat/subresources/completions/methods/create)

</div>

--

<p class="eyebrow">Modell und Host</p>

## Prüfung des Modellvorschlags im Host

Vor dem MCP-Aufruf prüft der Host den Toolnamen und die Argumente. Die Fachprüfung übernimmt der Server.

| Vorschlag an den Host | Was den Server erreicht |
|---|---|
| Fremder Funktionsname oder `{"id":"2"}` | Der Host weist den Vorschlag vor dem Serveraufruf zurück. Er erlaubt nur `get_product` mit genau einer positiven Ganzzahl. |
| `get_product` mit `{"id":99}` | Die Anfrage erreicht den Server. Der Katalog meldet ein Toolergebnis mit `isError: true`. |
| `get_product` mit `{"id":2}` | Der Host prüft ID, Name, Preis und Währung des Treffers und speichert das geprüfte Toolergebnis als Beleg. |

Das geprüfte Toolergebnis fügt der Host als Daten in den Gesprächsverlauf ein. [Function Calling](https://developers.openai.com/api/docs/guides/function-calling) · [MCP Tools](https://modelcontextprotocol.io/specification/2026-07-28/server/tools#security-considerations)

--

<p class="eyebrow">Modell und Host</p>

## Vom MCP-Ergebnis zur Toolnachricht

Der Client ordnet die MCP-Antwort über die JSON-RPC-ID zu. Der Host verwendet im Modellgespräch die Aufrufkennung des Modells.

```csharp
var result = await client.CallToolAsync("get_product",
    new Dictionary<string, object?> { ["id"] = 2 },
    cancellationToken: cancel);
```

Der Host prüft `IsError` und die Produktdaten. `content` enthält das freigegebene Ergebnis, `callId` die Kennung `"b"`. [MCP-C#-Client](https://github.com/modelcontextprotocol/csharp-sdk/blob/v2.2.0/docs/concepts/tools/tools.md#consuming-tools-on-the-client) · [OpenAI-Toolnachricht](https://developers.openai.com/api/reference/resources/chat/subresources/completions/methods/create)

```csharp
var reply = new JsonObject {
    ["role"] = "tool", ["tool_call_id"] = callId, ["content"] = content
};
```

--

<p class="eyebrow">Modell und Host</p>

## Zuordnung in der zweiten Modellrunde

Die zweite Modellrunde braucht den Gesprächsverlauf. Der Host sendet System- und Nutzernachricht, die Assistant-Nachricht mit `tool_calls` und je eine Toolnachricht pro Aufruf.

| Vom Modell angefordert | Korrekte Toolnachricht | Vertauschte Kennung |
|---|---|---|
| `a` · Produkt 1 | `tool_call_id="a"` · Beleg für 1 | `tool_call_id="b"` · Beleg für 1 |
| `b` · Produkt 2 | `tool_call_id="b"` · Beleg für 2 | `tool_call_id="a"` · Beleg für 2 |

<div class="fragment" data-fragment-index="1">

Erst die passende Aufrufkennung macht im Gespräch erkennbar, welches Ergebnis zu welcher Anforderung gehört. [Chat Completions](https://developers.openai.com/api/reference/resources/chat/subresources/completions/methods/create)

</div>

--

<p class="eyebrow">Modell und Host</p>

## Modellrunden und Abbruchbedingungen

Der Host steuert die Modellschleife. Ein Modell kann mehrere Toolaufrufe zusammen oder nacheinander anfordern.

| Modellrunde | Zwei Tool Calls in derselben Runde | Je ein Tool Call pro Runde |
|---|---|---|
| 1 | Modell fordert Produkt 1 und 2 an. | Modell fordert Produkt 1 an. |
| 2 | Modell sieht beide Belege und antwortet. | Modell sieht Beleg 1 und fordert Produkt 2 an. |
| 3 | Vergleich abgeschlossen. | Modell sieht beide Belege und antwortet. |

Der C#-Host erlaubt sechs Modellrunden und acht Toolversuche. Die Ausgabe erfordert beide Belege und einen Antworttext. [Function Calling](https://developers.openai.com/api/docs/guides/function-calling)

--

<p class="eyebrow">Modell und Host</p>

## Referenzclient, Replay und Modellantwort

MCP-Server, Aufrufzuordnung im Host und Modellverhalten lassen sich getrennt prüfen.

| Prüfung | Was sie zeigt |
|---|---|
| Inspector oder SDK-Client liest ID 2. | Der Katalog liefert den erwarteten Datensatz. |
| Das Replay gibt die Assistant-Nachrichten vor. | Der Host führt die realen MCP-Aufrufe aus und ordnet die Ergebnisse den festgelegten Anforderungen zu. |
| OpenAI beantwortet die Nutzerfrage. | Der Modellverlauf zeigt, ob das verwendete Modell Tool Calls angefordert und beide Ergebnisse erhalten hat. |

`tools/list` zeigt die angebotenen Tools. Welche Tools das Modell anfordert, zeigt seine Antwort auf die Nutzerfrage. [MCP Inspector](https://modelcontextprotocol.io/docs/2026-07-28/tools/inspector) · [Function Calling](https://developers.openai.com/api/docs/guides/function-calling)

--

<p class="eyebrow">Modell und Host</p>

## Diagnose zwischen Modell und Fachservice

Der antwortende Dienst und die letzte erfolgreiche Nachricht grenzen den Fehler ein.

| Beobachtung | Nächster Prüfpunkt |
|---|---|
| Chattext nennt Preise, im Host fehlen die Belege. | Enthielt die Assistant-Nachricht strukturierte `tool_calls`? |
| Das Replay liest richtige Produkte, meldet aber eine falsche Zuordnung. | `tool_call_id` und Inhalt mit dem ursprünglichen Aufruf vergleichen. |
| OpenAI meldet 401 oder 429. | Bei 401 den Modellzugang prüfen. Bei 429 zwischen Anfragelimit und erschöpftem Kontingent unterscheiden. |
| Der lokale MCP-Endpunkt meldet 401. | Zugangsdaten für den Katalog an seinem HTTP-Eingang prüfen. |

[Chat Completions](https://developers.openai.com/api/reference/resources/chat/subresources/completions/methods/create) · [MCP-Autorisierung](https://modelcontextprotocol.io/specification/2026-07-28/basic/authorization)

--

<p class="eyebrow">Modell und Host</p>

## Platz für Werkzeugantworten im Kontext

Ein MCP-Ergebnis belegt erst dann Platz im Modellkontext, wenn der Host es mitsendet. Angenommen, von **4 096 Token** entfallen 2 500 auf Verlauf und Toolverträge. Der Host reserviert 1 024 für die Ausgabe.

| Verfügbar für weitere Toolnachrichten | Benötigt für zwei angenommene Belege |
|---:|---:|
| 4 096 − 2 500 − 1 024 = **572 Token** | 2 × 350 = **700 Token** |

<div class="fragment" data-fragment-index="1">

Es fehlen **128 Token**. Der Host kann lange Produktbeschreibungen kürzen und dabei ID, Preis, Währung und Aufrufkennung beibehalten. [Tokenverbrauch von Funktionen](https://developers.openai.com/api/docs/guides/function-calling#token-usage)

</div>

--

<p class="eyebrow">Modell und Host</p>

## Werkzeugaufruf mit oder ohne Modell

Stehen die Eingaben fest, ruft Ihr Code das Tool direkt auf, ohne ReAct-Schleife. Ein Modell lohnt sich erst, wenn jemand den Auftrag in eigenen Worten formuliert.

| Auftrag | Weg |
|---|---|
| Ein Nachtlauf vergleicht Artikel 1 und 2. | Der Code ruft `get_product` zweimal direkt auf. Ein Modell ist nicht nötig. |
| „Was spare ich mit der Maus statt der Tastatur?“ | Das Modell wählt die Artikel. Der Host prüft, ob die gelieferten IDs zur Frage passen. |
| „Was kostet die Maus?“ bei mehreren Mausmodellen im Katalog | Der Host sucht oder fragt nach. Erst danach ruft er das Tool auf. |

--

<p class="eyebrow">Modell und Host</p>

## MCP-Tools an IChatClient übergeben

Im C#-SDK erbt `McpClientTool` von `AIFunction`. Damit kann der Host ein entdecktes MCP-Tool direkt in `ChatOptions.Tools` anbieten.

```csharp
var tools = await client.ListToolsAsync(cancellationToken: cancel);
var product = tools.Single(tool => tool.Name == "get_product");
var response = await chat.GetResponseAsync(
    [new ChatMessage(ChatRole.User, "Lies Produkt 3.")],
    new ChatOptions { Tools = [product] }, cancel);
```

Der lokale `IChatClient` ruft die Funktion mit der festgelegten ID 3 auf und erhält den Datensatz für den Monitor. [McpClientTool](https://github.com/modelcontextprotocol/csharp-sdk/blob/v2.2.0/src/ModelContextProtocol.Core/Client/McpClientTool.cs) · [IChatClient](https://learn.microsoft.com/en-us/dotnet/ai/ichatclient)

--

<p class="eyebrow">Modell und Host</p>

## Automatische Funktionsausführung in .NET

`UseFunctionInvocation()` kann die Aufrufschleife für die vom Host freigegebenen Funktionen übernehmen.

```csharp
using IChatClient chat = openAIClient.AsIChatClient()
    .AsBuilder()
    .UseFunctionInvocation()
    .Build();
var options = new ChatOptions { Tools = [product] };
var answer = await chat.GetResponseAsync(messages, options, cancel);
```

Fordert das Modell die angebotene `AIFunction` an, ruft die Middleware sie auf und gibt das Ergebnis an den Chatclient zurück. Der Host verantwortet die Datenfreigabe. [SDK-Beispiel ChatWithTools](https://github.com/modelcontextprotocol/csharp-sdk/blob/v2.2.0/samples/ChatWithTools/Program.cs) · [Microsoft.Extensions.AI](https://learn.microsoft.com/en-us/dotnet/ai/microsoft-extensions-ai)

--

<p class="eyebrow">Modell und Host</p>

## VS Code und Copilot als MCP-Host

Ein Editor kann selbst als MCP-Host einen stdio-Server starten. Für eine native Copilot-Sitzung stehen Startbefehl, Server-DLL und freigegebene Tools in der Workspace-Datei `.mcp.json`.

```json
{"mcpServers": {"katalog": {
  "type": "stdio", "command": "dotnet",
  "args": ["/absoluter/pfad/Server.dll"],
  "tools": ["get_product"]
}}}
```

Prüfen Sie Startbefehl und DLL-Pfad auf dem ausführenden Rechner. Bestätigen Sie einen vertrauenswürdigen Server, falls Copilot danach fragt. Rufen Sie anschließend `get_product` mit ID 2 auf. Ob ein Toolaufruf eine Freigabe verlangt, hängt von Sitzung und Richtlinien ab. [Copilot-Konfiguration](https://code.visualstudio.com/docs/agents/reference/mcp-configuration) · [MCP in VS Code](https://code.visualstudio.com/docs/agent-customization/mcp-servers)

--

<p class="eyebrow">Modell und Host</p>

## Fähigkeiten und Sichtbarkeit im Editor

Ob eine MCP-Funktion im Editor nutzbar ist, hängt auch von dessen Client und Oberfläche ab.

| Prüfpunkt | Beobachtung |
|---|---|
| Aktive Protokollrevision | Die erste Protokollnachricht und ihre Version zeigen, welche Generation der konkrete Client verwendet. |
| Fähigkeiten | Discovery oder ältere Initialisierung zeigen die angekündigten Funktionen. Auch der Host muss die benötigte Funktion unterstützen. |
| Oberfläche | Copilot kann freigegebene Tools ausführen. Native Resources erscheinen im Editor nicht automatisch im Browser. Der frühere Prompt-Picker gehört zur editorverwalteten Oberfläche. |

Rufen Sie dieselbe Resource oder denselben Prompt im Inspector und im vorgesehenen Host ab. So prüfen Sie Server und Host getrennt. [VS-Code-Hostmatrix](https://code.visualstudio.com/api/extension-guides/ai/mcp) · [Inspector](https://modelcontextprotocol.io/docs/2026-07-28/tools/inspector/protocol-eras)

---

<!-- slide bg="#183b66" class="section-slide" -->
<p class="kicker">Teil IV</p>

# Rückfragen und Zustand

Fehlen Eingaben, kann ein MCP-Server über den Client nachfragen. Während ein Aufruf läuft, kann er Fortschritt melden. Soll die Anwendung einen Auftrag nach einem Neustart fortsetzen, braucht sie einen dauerhaften Zustand.

--

<p class="eyebrow">Rückfragen und Zustand</p>

## Eine Rückfrage über zwei Requests

Bei einer Rückfrage wiederholt der Client den Aufruf mit der Antwort (Multi Round-Trip Request, MRTR).

| Nachricht | Beispiel `prepare_comparison(first: 1)` |
|---|---|
| Request 41 | `tools/call` mit der Client-Fähigkeit `elicitation.form`. |
| Antwort auf 41 | `resultType: "input_required"`. Der Server erfragt die zweite ID unter `inputRequests.second`. |
| Request 42 | Erneuter Aufruf mit denselben Argumenten und der Eingabe unter `inputResponses.second`. |
| Antwort auf 42 | Für die Auswahl 2 bestätigt der Server Tastatur und Maus. |

MCP 2026-07-28 erlaubt diesen Ablauf bei `tools/call`, `resources/read` und `prompts/get`. [MCP · Multi Round-Trip Requests](https://modelcontextprotocol.io/specification/2026-07-28/basic/patterns/mrtr)

--

<p class="eyebrow">Rückfragen und Zustand</p>

## Nutzereingaben mit Form-Elicitation

Der Host bittet die Person um die Angaben, die der Server in seinem Formularschema anfordert. Hier steht die gekürzte Rückfrage unter `result.inputRequests.second`.

```json
{"method": "elicitation/create", "params": {
  "mode": "form", "message": "Welche zweite Produkt-ID?",
  "requestedSchema": {"type": "object", "properties": {
    "id": {"type": "integer"}}, "required": ["id"]}
}}
```

Bei Zustimmung steht im nächsten `tools/call` unter `params.inputResponses.second` der Wert `{"action":"accept","content":{"id":2}}`. Der Server prüft die ID erneut im Katalog. [MCP · Elicitation](https://modelcontextprotocol.io/specification/2026-07-28/client/elicitation)

--

<p class="eyebrow">Rückfragen und Zustand</p>

## Entscheidungen im Eingabedialog

Die Person entscheidet, welche Formulardaten der Host an den Server sendet.

| Antwort der Person | Bedeutung für den aufrufenden Client |
|---|---|
| `accept` im Form-Modus | Der Host sendet die freigegebenen Felder, hier `id: 2` für den Vergleich. |
| `decline` | Die Person lehnt ausdrücklich ab. Der Server meldet „Vergleich abgelehnt.“ |
| `cancel` | Die Person schließt den Dialog. Der Host meldet dies ohne Formulardaten. |

Für Zugangsdaten gilt der URL-Modus. Der Host zeigt die vollständige URL und öffnet sie nach ausdrücklicher Zustimmung. Die Eingabe erfolgt auf der Zielseite. Der MCP-Client hat einen eigenen OAuth-Ablauf. [MCP · Form und URL](https://modelcontextprotocol.io/specification/2026-07-28/client/elicitation)

--

<p class="eyebrow">Rückfragen und Zustand</p>

## Integrität von requestState

Mit `requestState` kann der Server Zustand über zwei Requests hinweg mitgeben. Der Client behandelt den Inhalt als undurchsichtig und muss ihn unverändert zurücksenden. Bei `prepare_comparison` genügt das erneut übergebene Argument `first`.

| Angenommener Inhalt | Prüfung beim erneuten Aufruf |
|---|---|
| Auftragsreferenz und erlaubter Mandant beeinflussen die Auswahl. | Der Server muss den Wert vor Manipulation schützen, etwa mit einem HMAC, und ungültige Werte zurückweisen. |
| Derselbe Zustand wird in einem anderen Auftrag vorgelegt. | Der Server soll auch die Identität, den Ablaufzeitpunkt und den Bezug zum ursprünglichen Request absichern und prüfen. |

[MCP · Anforderungen an Server und Client](https://modelcontextprotocol.io/specification/2026-07-28/basic/patterns/mrtr#server-requirements-basic-workflow)

--

<p class="eyebrow">Rückfragen und Zustand</p>

## Fortschritt eines laufenden Requests

Mit `_meta.progressToken` ermöglicht der Client dem Server, Fortschritt für einen bestimmten Aufruf zu melden. Hier erhält Request `51` für `scan_catalog` das Token `"scan-a"`. [MCP · Progress](https://modelcontextprotocol.io/specification/2026-07-28/basic/patterns/progress)

```json
{"jsonrpc":"2.0", "method":"notifications/progress",
 "params":{"progressToken":"scan-a", "progress":1, "total":3}}
```

Gleichzeitig laufende Requests brauchen unterschiedliche Fortschrittstoken. Mit jeder Meldung muss der Fortschrittswert steigen. `total` ist optional. Im regulären Ablauf endet der Aufruf mit der Antwort auf `51`.

--

<p class="eyebrow">Rückfragen und Zustand</p>

## Abbruch des laufenden Requests

| Transport | Signal des Clients für Request `51` |
|---|---|
| stdio · Protokoll 2026-07-28 | `notifications/cancelled` mit `params.requestId: 51`. Andere Requests laufen auf demselben Kanal weiter. |
| Streamable HTTP · Protokoll 2026-07-28 | Der Client schließt den Antwortstrom mit Server-Sent Events (SSE) für diesen Request. Der Server muss das als Abbruch behandeln. |
| C#-SDK 2.2.0 | Der stdio-Client sendet die Abbruchnachricht in diesem Stand nicht. Die Korrektur ist in 2.4.0 veröffentlicht. |

Im zustandslosen HTTP-Beispiel schließt der Client den Strom nach der ersten Fortschrittsmeldung. Prüfen Sie im Handler, wann er den Abbruch über seinen `CancellationToken` erkennt. [MCP · Cancellation](https://modelcontextprotocol.io/specification/2026-07-28/basic/patterns/cancellation) · [SDK 2.4.0](https://github.com/modelcontextprotocol/csharp-sdk/releases/tag/v2.4.0)

--

<p class="eyebrow">Rückfragen und Zustand</p>

## Sampling, Roots und Logging

| Seit 2026-07-28 veraltet | Empfehlung für neue Implementierungen |
|---|---|
| `sampling/createMessage` fordert einen Modellaufruf beim Client an. | Der Host wählt den Kontext und ruft das Modell selbst auf. |
| `roots/list` nennt die Arbeitsbereiche des Clients. | Toolargument, Resource-URI oder Serverkonfiguration legen den Datenbereich fest. Prozessrechte begrenzen den Dateizugriff. |
| MCP-Logging übermittelt Diagnosen. | Bei stdio gehen Diagnosen an stderr. Logeinträge und Telemetrie verbinden die Stationen eines Aufrufs. |

Was MCP bisher über das Protokoll erledigte, übernehmen jetzt Host, Server und Anwendung selbst. Das betrifft auch Zustand, der einen Neustart überdauern soll. [Migration](https://modelcontextprotocol.io/specification/2026-07-28/deprecated) · [Revision 2026](https://modelcontextprotocol.io/specification/2026-07-28/changelog)

--

<p class="eyebrow">Rückfragen und Zustand</p>

## Zustand über Prozessgrenzen

| Zustand | Wer hält ihn? | Nach Ende des Clients |
|---|---|---|
| MCP-Verbindung und laufende Request-ID | SDK-Client | Der nächste Client baut eine eigene Verbindung auf. |
| Modellnachrichten | C#-Host in `messages` | Der Verlauf liegt nur im Speicher dieses Prozesses. |
| Produktbeleg | Der erfassende Prozess (Sammler) speichert ihn im Verzeichnis für diesen Auftrag (Laufordner). | Der Auswertungsprozess kann denselben Datensatz prüfen und lesen. |

Welche Daten nach einem Neustart verfügbar sein müssen, bestimmt die Anwendung. Für die Preisermittlung speichert sie ID, Name, Betrag, Währung, Herkunft und Erfassungszeit.

--

<p class="eyebrow">Rückfragen und Zustand</p>

## Ein MCP-Ergebnis dauerhaft speichern

Für den Wiederanlauf speichert die Anwendung neben dem Toolergebnis dessen Herkunft und Erfassungszeit. Das Dateiformat legt sie selbst fest.

```json
{"schema": 1, "source": "get_product",
 "at": "2026-11-22T09:00:00+00:00",
 "product": {"id": 1, "name": "Tastatur",
             "priceEur": 49.90, "currency": "EUR"}}
```

Der Zeitstempel ist fiktiv. Der Leser prüft Schema, Quelle, Erfassungszeit und Produktfelder. Ein Beleg mit `id: 2` in `produkt-1.json` wird zurückgewiesen.

--

<p class="eyebrow">Rückfragen und Zustand</p>

## Eine Belegdatei mit File.Move veröffentlichen

Der erfolgreiche MCP-Aufruf liefert Daten. Erst die Anwendung sorgt dafür, dass ein zweiter Prozess einen vollständigen Datensatz lesen kann.

```csharp
await File.WriteAllTextAsync(temporary,
    JsonSerializer.Serialize(evidence, json));
File.Move(temporary, target, overwrite: false);
```

Der Sammler schreibt im Zielverzeichnis in eine temporäre Datei, damit der Leser `produkt-1.json` erst nach dem Umbenennen öffnen kann. Von zwei konkurrierenden Sammlern kann nur einer die Zieldatei anlegen. [Microsoft · File.Move](https://learn.microsoft.com/dotnet/api/system.io.file.move)

--

<p class="eyebrow">Rückfragen und Zustand</p>

## Prozessabbruch vor und nach der Veröffentlichung

![Sammler, temporäre Datei und sichtbarer Beleg vor und nach dem Umbenennen](figs/belegpublikation.svg)

<div class="fragment" data-fragment-index="1">

Bricht der Prozess nach `File.Move` ab, liegt der Beleg vor. Nach einem Abbruch prüft der nächste Prozess die Zieldatei und ihren Inhalt.

</div>
--

<p class="eyebrow">Rückfragen und Zustand</p>

## Wiederaufnahme aus dem Laufordner

Der nächste Prozess liest die gespeicherten Toolergebnisse. So kann er den Auftrag ohne erneuten MCP-Aufruf fortsetzen, sobald alle benötigten Belege vorliegen.

| Neuer Prozess | Was der nächste Leser vorfindet |
|---|---|
| `capture lauf-a 1` | Beleg für die Tastatur unter `produkt-1.json`. |
| `resume lauf-a` | Die Auswertung meldet den fehlenden Beleg für ID 2. |
| `capture lauf-a 2` | Als zweite Datei kommt der Beleg für die Maus hinzu. |
| `resume lauf-a` | Beide IDs und Währungen sind gültig. Die Auswertung berechnet die Preisdifferenz. |

Der Leser braucht keinen Modellzugang. Eine andere Währung als EUR beendet die Auswertung mit einem Fehler.

--

<p class="eyebrow">Rückfragen und Zustand</p>

## Schreibkonflikte und gemeinsame Datenstände

Zwei erfolgreiche Toolaufrufe können unterschiedliche Datenstände liefern. Weil im Laufordner pro Produkt-ID der erste Beleg erhalten bleibt, braucht eine erneute Erfassung einen neuen Lauf oder eine Versionsregel.

| Gedankenexperiment | Aussage der vorhandenen Felder |
|---|---|
| Nach dem Erfassen der Tastatur ändert sich ihr Preis. Erst dann liest der Sammler die Maus. | `at` zeigt für jeden Beleg den Erfassungszeitpunkt. Beide Belege können einzeln korrekt sein. |
| Der Einkauf verlangt die Preise aus demselben Katalogstand. | Dazu braucht der Leser eine gemeinsame Version, einen Snapshot oder eine Abfrage zum selben Stichtag. |

--

<p class="eyebrow">Rückfragen und Zustand</p>

## Dauerhafte Aufträge mit der Tasks-Erweiterung

Mit der optionalen Tasks-Erweiterung läuft der Auftrag nach der ersten Antwort auf dem Server weiter.

| Aufruf | Beispiel für einen langen Katalogexport |
|---|---|
| `tools/call` | Unterstützen beide Seiten `io.modelcontextprotocol/tasks`, kann der Server `resultType: "task"` und `taskId` liefern. |
| `tasks/get` | Status per Task-ID abrufen. `input_required` nennt die offenen Eingaben. |
| `tasks/update` | Eingaben mit dem Schlüssel der jeweiligen Rückfrage senden. |
| `tasks/get` | Bei `completed` das Ergebnis lesen, solange die Task-ID gültig ist (Task-TTL). |

Der Server verwaltet die Task. Für den Neustart speichert die Anwendung Task-ID und Workflowdaten. [Tasks-Erweiterung](https://modelcontextprotocol.io/extensions/tasks/overview) · [Experimenteller Stand 2025](https://modelcontextprotocol.io/specification/2025-11-25/basic/utilities/tasks)

---

<!-- slide bg="#183b66" class="section-slide" -->
<p class="kicker">Teil V</p>

# Streamable HTTP und Autorisierung

Ein MCP-Server kann als eigenständiger HTTP-Dienst mehrere Clients bedienen. Während der Transport den Nachrichtenaustausch regelt, bestimmt die Autorisierung, wer eine geschützte Funktion nutzen darf.

--

<p class="eyebrow">Streamable HTTP und Autorisierung</p>

## Prozessgrenzen bei stdio und Streamable HTTP

| Merkmal | stdio | Streamable HTTP |
|---|---|---|
| Serverstart | Jeder Client startet eine eigene Server-DLL. | Ein Webhost lauscht auf `127.0.0.1:5088`. |
| Ziel des Aufrufs | stdin und stdout des Kindprozesses | `http://127.0.0.1:5088/mcp` |
| Der erste Client endet. | Der nächste Client startet seinen eigenen Server. | Der zweite Client erreicht den laufenden Webhost. |

Der Produktdatensatz ist bei beiden Transporten gleich. Stoppen Sie im Beispiel den Webhost. Jetzt scheitert der HTTP-Aufruf, während der stdio-Client seinen eigenen Server starten kann. [MCP · Transports](https://modelcontextprotocol.io/specification/2026-07-28/basic/transports)

--

<p class="eyebrow">Streamable HTTP und Autorisierung</p>

## Transportwechsel im C#-Client

```csharp
var transport = new HttpClientTransport(new HttpClientTransportOptions
{
    Endpoint = new Uri("http://127.0.0.1:5088/mcp"),
    TransportMode = HttpTransportMode.StreamableHttp,
    AdditionalHeaders = headers
});
```

Der MCP-Aufruf bleibt gleich: `ListToolsAsync()` fragt auch über HTTP die Werkzeuge ab. Für den Transport braucht der Client eine Serveradresse. Der Client liest das Token aus einer Umgebungsvariablen und setzt in `headers` den Eintrag `Authorization: Bearer …`.

--

<p class="eyebrow">Streamable HTTP und Autorisierung</p>

## HTTP-Transport im C#-Webhost

```csharp
web.WebHost.ConfigureKestrel(o => o.Listen(IPAddress.Loopback, 5088));
web.Services.AddSingleton<ProductCatalog>();
web.Services.AddMcpServer()
    .WithHttpTransport(o => o.SessionMode = HttpServerSessionMode.Stateless)
    .WithTools<ProductTools>();
```

`app.MapMcp("/mcp")` veröffentlicht den MCP-Endpunkt. Bei zustandslosem Transport enthält jeder Request seine eigenen MCP-Metadaten. Ein per DI registrierter Singleton bleibt dennoch für die Lebensdauer des Webhosts verfügbar. [C#-SDK 2.2.0 · Session-Modi](https://github.com/modelcontextprotocol/csharp-sdk/blob/v2.2.0/docs/concepts/stateless/stateless.md)

--

<p class="eyebrow">Streamable HTTP und Autorisierung</p>

## Ein Toolaufruf als HTTP-POST

```http
POST /mcp HTTP/1.1
Host: 127.0.0.1:5088
Content-Type: application/json
Accept: application/json, text/event-stream
MCP-Protocol-Version: 2026-07-28
Mcp-Method: tools/call
Mcp-Name: get_product
```

Der Header benennt die MCP-Methode. Im JSON-RPC-Body stehen `method: "tools/call"`, `params.name: "get_product"`, Argumente und `_meta`. Die Angaben in Header und Body müssen übereinstimmen. Der Server kann eine JSON-Antwort oder einen Ereignisstrom (Server-Sent Events, SSE) liefern. [MCP · Streamable HTTP](https://modelcontextprotocol.io/specification/2026-07-28/basic/transports/streamable-http)

--

<p class="eyebrow">Streamable HTTP und Autorisierung</p>

## Session-Modi für verschiedene Clients

| C#-SDK 2.2.0 · `HttpServerSessionMode` | Request mit 2026-07-28 | Client mit älterem `initialize` |
|---|---|---|
| `Stateless` | Eigenständiger Request, bei Bedarf mit Rückfrage (MRTR). | Einfache Aufrufe gelingen. Elicitation scheitert. |
| `Stateful` | Server lehnt diese Revision ab. | Server kann eine Session eröffnen. |
| `StatefulForInitializeClients` | Request bleibt zustandslos. | Session mit Elicitation, falls vom Client unterstützt. |

2025 musste der Client eine zugeteilte `Mcp-Session-Id` bei Folgeaufrufen mitsenden. Seit 2026-07-28 entfallen dieser Header und `ping`. HTTP+SSE ist veraltet. Für authentifizierte HTTP-Sessions ist im SDK-Zweig 2.x mindestens 2.3.1 erforderlich. [Lifecycle 2025](https://modelcontextprotocol.io/specification/2025-11-25/basic/lifecycle) · [Änderungen 2026](https://modelcontextprotocol.io/specification/2026-07-28/changelog) · [SDK-Modi](https://github.com/modelcontextprotocol/csharp-sdk/blob/v2.2.0/docs/concepts/stateless/stateless.md)

--

<p class="eyebrow">Streamable HTTP und Autorisierung</p>

## Änderungen an Tools und Resources abonnieren

Der Client abonniert mit `subscriptions/listen` (ID `61`) die Toolliste und eine Resource. Seine Filter sind `toolsListChanged: true` und `resourceSubscriptions` für `catalog://products/3`. [MCP · Subscriptions](https://modelcontextprotocol.io/specification/2026-07-28/basic/patterns/subscriptions)

| Nachricht auf diesem Strom | Zuordnung und Folge |
|---|---|
| `notifications/subscriptions/acknowledged` | Bestätigt die Filter und nennt die Abo-ID `61` in `_meta["io.modelcontextprotocol/subscriptionId"]`. |
| `notifications/tools/list_changed` | Der Client kann die Toolliste neu laden. |
| `notifications/resources/updated` | `params.uri` zeigt, welche Resource sich geändert hat. |

<div class="fragment" data-fragment-index="1">

Änderungen tragen die Abo-ID, Fortschrittsmeldungen den `progressToken` des Aufrufs.

</div>
--

<p class="eyebrow">Streamable HTTP und Autorisierung</p>

## Gültigkeit eines Resource-Caches

Beispiel für `resources/read` auf `catalog://products/3`: `resultType: "complete"`, `ttlMs: 30000`, `cacheScope: "private"`. [MCP · Caching](https://modelcontextprotocol.io/specification/2026-07-28/server/utilities/caching)

Solange die TTL läuft, darf der Client einen privaten Eintrag bei gleicher URI und Berechtigung wiederverwenden. Trifft für diese URI `notifications/resources/updated` ein, ist der Eintrag sofort veraltet und der Client liest die Resource beim nächsten Zugriff neu. Ändert sich die URI oder der Autorisierungskontext, darf er den privaten Eintrag dafür nicht verwenden.

Bei paginierten Listen gehört auch der Cursor zum Cache-Schlüssel. Antworten auf wiederholte MRTR-Requests dürfen nicht in den Cache.

--

<p class="eyebrow">Streamable HTTP und Autorisierung</p>

## Zugriffskontrollen vor dem Toolaufruf

![Lokaler Endpunkt mit Origin-Prüfung, Bearer-Prüfung und Produktsuche](figs/http-pruefpfad.svg)

Im C#-SDK 2.2.0 prüft der Beispielserver die Origin selbst und weist eine unzulässige Origin vor `MapMcp` mit HTTP 403 ab. Nur wenn diese Prüfung den Request durchlässt, prüft er das Token. Für lokale Dienste empfiehlt MCP eine Loopback-Adresse. [MCP · HTTP-Sicherheitsanforderungen](https://modelcontextprotocol.io/specification/2026-07-28/basic/transports/streamable-http#security-endpoint)

--

<p class="eyebrow">Streamable HTTP und Autorisierung</p>

## HTTP-Status und fachlicher Fehler

| Versuch | Antwort des Servers | Letzte erreichte Stelle |
|---|---|---|
| GET ohne Bearer und ohne Origin | HTTP 401, `WWW-Authenticate: Bearer` | Schlüsselprüfung |
| GET mit fremder Origin | HTTP 403 | Origin-Prüfung |
| SDK-Client mit Schlüssel, ID 99 | Toolergebnis mit `isError: true` | Katalogsuche ohne Treffer |
| SDK-Client mit Schlüssel, ID 3 | Monitor, 199,00 EUR | Katalogsuche mit Treffer |

HTTP 401 und 403 entstehen hier vor der Ausführung. Ein Tool kann nach erfolgreichem Zugriff einen fachlichen Fehler liefern. Verwenden alle Clients denselben Schlüssel, kann der Dienst daran keine einzelne Person erkennen.

--

<p class="eyebrow">Streamable HTTP und Autorisierung</p>

## OAuth-Discovery und Client-ID

| Schritt | Was der MCP-Client erfährt |
|---|---|
| Geschützten MCP-Endpunkt aufrufen | Ohne Token antwortet der Resource Server mit `401`. Die Bearer-Challenge verweist mit `resource_metadata` auf seine Metadaten. |
| Metadaten lesen | Die Ressourcenmetadaten nennen `resource` und `authorization_servers`. Beim Authorization Server findet er Issuer, Endpunkte und die unterstützten PKCE-Verfahren. |
| Client-ID bestimmen | Zuerst eine für diesen Issuer registrierte `client_id` nutzen. Unterstützt der Server Client ID Metadata Documents, kann eine HTTPS-Adresse mit den Client-Metadaten als ID dienen. |

Dynamische Registrierung über `registration_endpoint` ist ein veralteter Ausweichweg. Greift keiner dieser Wege, braucht der Client bereitgestellte Registrierungsdaten. [Discovery](https://modelcontextprotocol.io/specification/2026-07-28/basic/authorization/authorization-server-discovery) · [Client-Registrierung](https://modelcontextprotocol.io/specification/2026-07-28/basic/authorization/client-registration)

--

<p class="eyebrow">Streamable HTTP und Autorisierung</p>

## Vom Browser zum Zugriffstoken

![Die Person gibt den Zugriff im Browser frei. Der MCP-Client erhält den Code über den Browser und tauscht ihn mit seinem Verifier beim Authorization Server gegen ein Zugriffstoken für den MCP-Server.](figs/oauth-code-pkce.svg)

Bei PKCE (Proof Key for Code Exchange) prüft der Authorization Server, ob der Verifier zur ursprünglichen Challenge passt. Dann gibt er das Token aus. [OAuth-Ablauf und PKCE](https://modelcontextprotocol.io/specification/2026-07-28/basic/authorization/security-considerations)

--

<p class="eyebrow">Streamable HTTP und Autorisierung</p>

## Authorization Code mit PKCE

| Station im Diagramm | Parameter und Prüfung am Beispiel eines Lesezugriffs |
|---|---|
| Browser zum Authorization-Endpunkt | `response_type=code`, `client_id`, registrierte `redirect_uri`, `scope=catalog:read`, `resource=https://katalog.example/mcp` |
| Challenge beim Start | Der Client leitet die `code_challenge` aus seinem geheimen `code_verifier` ab und sendet `code_challenge_method=S256`. |
| Rückleitung und Tokenanfrage | Der Client prüft die Issuer-Angabe gemäß den angekündigten Metadaten. Am Token-Endpunkt sendet er `code`, `code_verifier`, `redirect_uri` und dieselbe `resource`. |
| Aufruf des MCP-Servers | Der Client sendet `Authorization: Bearer <access_token>` bei jedem geschützten Request. |

Der Client muss die PKCE-Unterstützung vorab prüfen und S256 verwenden, sofern das technisch möglich ist. [MCP-Autorisierung](https://modelcontextprotocol.io/specification/2026-07-28/basic/authorization) · [PKCE-Anforderungen](https://modelcontextprotocol.io/specification/2026-07-28/basic/authorization/security-considerations)

--

<p class="eyebrow">Streamable HTTP und Autorisierung</p>

## Tokenprüfung und fachlicher Scope

Das Beispiel `ProtectedMcpServer` aus dem C#-SDK 2.2.0 zeigt die Prüfung eines JWT. Der Endpunkt verlangt einen authentifizierten Principal. [SDK · ProtectedMcpServer](https://github.com/modelcontextprotocol/csharp-sdk/blob/v2.2.0/samples/ProtectedMcpServer/Program.cs)

```csharp
ValidateIssuer = true, ValidateAudience = true,
ValidateLifetime = true, ValidateIssuerSigningKey = true,
ValidAudience = serverUrl, ValidIssuer = inMemoryOAuthServerUrl,
```

```csharp
app.MapMcp().RequireAuthorization().RequireCors("McpBrowserClient");
```

`ScopesSupported = ["mcp:tools"]` veröffentlicht Metadaten. Die Anwendung muss prüfen, ob das Token den erforderlichen Scope enthält und der Zugriff auf das konkrete Objekt erlaubt ist. [MCP · Scope Challenge](https://modelcontextprotocol.io/specification/2026-07-28/basic/authorization#scope-challenge-handling)

--

<p class="eyebrow">Streamable HTTP und Autorisierung</p>

## Fehler an Origin, Audience und Scope

| Eingang | Erwartete Entscheidung |
|---|---|
| Vorhandene, ungültige Origin | HTTP 403 an der Origin-Prüfung. |
| Zugriffstoken abgelaufen oder für einen anderen Empfänger | Der OAuth Resource Server weist das Token mit HTTP 401 zurück. |
| Gültiges Token für diesen Dienst, Scope unzureichend | Die Spezifikation empfiehlt HTTP 403 mit `WWW-Authenticate: Bearer`, `error="insufficient_scope"`, erforderlichem `scope` und `resource_metadata`. |
| Berechtigter Leseaufruf, angefordertes Objekt fehlt | Fachlicher Fehler in `tools/call` nach der Zugangskontrolle. |

Der Client sendet das Bearer-Token an den MCP Resource Server. Den Modellschlüssel verwendet der Host beim Modellanbieter. [MCP · Authorization](https://modelcontextprotocol.io/specification/2026-07-28/basic/authorization) · [Token-Audience](https://modelcontextprotocol.io/specification/2026-07-28/basic/authorization/security-considerations)

--

<p class="eyebrow">Streamable HTTP und Autorisierung</p>

## Zuordnung eines Aufrufs im Trace

Client B fragt ID 3 mit der hier gekürzten Kennung `trace=…781c` ab. Der Server meldet `id=3 treffer=True` für zwei Aufrufe. Der Treffer mit `trace=…781c` gehört zu Client B, der mit `trace=…42d1` zu einem anderen Aufruf.

<div class="fragment" data-fragment-index="1">

Die vollständige Trace-ID verbindet die Stationen eines Aufrufs. Vergleichen Sie die Rückgabe mit dem Quelldatensatz desselben Stands. [W3C · Trace Context](https://www.w3.org/TR/trace-context/)

</div>
--

<p class="eyebrow">Streamable HTTP und Autorisierung</p>

## Prozessrechte, Objektzugriff und Modellkontext

| Entscheidung | Zuständige Stelle |
|---|---|
| Welche ausführbare Datei startet der stdio-Host? | Der Betreiber gibt Pfad und Prozessidentität frei. Betriebssystemrechte begrenzen Zugriffe auf Dateien und Dienste. |
| Darf die Person auf dieses Objekt zugreifen? | Der Fachservice prüft Identität, Mandant und Berechtigung für das angeforderte Objekt. |
| Was erreicht das Modell? | Der Host legt zulässige Tools und Argumente fest. Er prüft die Ergebnisfelder und behandelt Toolbeschreibungen und -ausgaben als externe Daten. |

Eine Registry veröffentlicht Servermetadaten. Vor dem Start muss der Betreiber das konkrete Paket und seine Berechtigungen prüfen. [OWASP · MCP Security Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/MCP_Security_Cheat_Sheet.html) · [MCP Registry](https://github.com/modelcontextprotocol/registry/blob/main/docs/modelcontextprotocol-io/registry-aggregators.mdx)

---

<!-- slide bg="#183b66" class="section-slide" -->
<p class="kicker">Teil VI</p>

# Modellantworten beurteilen

Wenn der Host Tool-Ergebnisse an ein Modell weitergibt, lassen sich drei Dinge getrennt prüfen. Liegen alle benötigten Ergebnisse vor? Gehören sie zur Anfrage? Folgt die Antwort des Modells aus diesen Daten?

--

<p class="eyebrow">Modellantworten beurteilen</p>

## Modellantwort und Tool-Ergebnisse vergleichen

| Beispiel Preisvergleich | Rückgaben des MCP-Tools | Abschlusstext des Modells |
|---|---|---|
| A | Der Beleg für ID 2 fehlt. | „Die Maus ist günstiger.“ |
| B | Tastatur 49,90 EUR, Maus 24,50 EUR. Beide IDs stimmen. | „Die Maus ist um 24,40 EUR günstiger.“ |

<div class="fragment" data-fragment-index="1">

**A** · Eine erforderliche Rückgabe fehlt. Der C#-Host verwirft die Antwort. Prüfen Sie die angeforderten Toolaufrufe.

</div>
<div class="fragment" data-fragment-index="2">

**B** · Beide Rückgaben liegen vor. Der Host gibt den Text aus. Die unabhängige Berechnung mit `decimal` ergibt **49,90 − 24,50 = 25,40 EUR**.

</div>
--

<p class="eyebrow">Modellantworten beurteilen</p>

## Modellrunden, Laufzeit und Tokenverbrauch messen

| Feld des C#-Hosts | Aussage |
|---|---|
| `Runden` und `Toolversuche` | Das Modell kann in einer Antwort mehrere Toolaufrufe anfordern. Auch Aufrufe mit fachlichem Fehler zählen als Versuch. |
| `Dauer_ms` je Modellrunde | Der Client misst die Zeit bis zur Modellantwort. Bei der OpenAI API umfasst sie die Übertragung und die Verarbeitung beim Anbieter. |
| `Gesamt_ms` | Umfasst die Agentenschleife nach der MCP-Discovery einschließlich Toolaufrufen und lokaler Verarbeitung bis zur Abschlussausgabe. |
| `Eingabetokens`, `Ausgabetokens` | Über alle Runden getrennt addieren. Fehlt die Nutzungsangabe, bleibt der Wert unbekannt. |

Wenn Sie die Dauer aller Modellrunden von `Gesamt_ms` abziehen, enthält die Differenz auch lokale Verarbeitung. Messen Sie deshalb die Dauer eines einzelnen MCP-Aufrufs direkt am Aufruf.

--

<p class="eyebrow">Modellantworten beurteilen</p>

## Tokenkosten über zwei Modellrunden

Die Tabelle verwendet Beispielwerte und angenommene Preise in USD je Million Token. In der zweiten Runde zählt der bisherige Verlauf erneut zur Eingabe.

| Kategorie | Runde 1 | Runde 2 | Tarif | Anteil |
|---|---:|---:|---:|---:|
| Eingabe | 600 | 900 | 1 USD | 0,0015 USD |
| Ausgabe | 60 | 90 | 2 USD | 0,0003 USD |

<div class="fragment" data-fragment-index="1">

Die beiden Runden kosten im Beispiel **0,0018 USD**. Für Ihren Lauf verwenden Sie die gemeldeten Tokenzahlen und den Projekttarif des Modells. Rechnen Sie Cache-Token gesondert ab, wenn dafür ein eigener Preis gilt. [OpenAI · API-Preise](https://openai.com/api/pricing/)

</div>
--

<p class="eyebrow">Modellantworten beurteilen</p>

## Lokale Modellinferenz mit LM Studio

Wenn der Trainer im C#-Host den Modellendpunkt wechselt, nutzt der Host weiter denselben MCP-Client und denselben Toolvertrag. Für Ihre eigene Auswertung verwenden Sie den gespeicherten OpenAI-Lauf.

| Schnittstelle | Beobachtung während der Vorführung |
|---|---|
| Host → LM Studio | Die Modellanfrage geht an den Loopback-Endpunkt `/v1/chat/completions`. Der lokale Modus verwendet eigene Zugangsdaten, wenn der Endpunkt sie verlangt. |
| Host → MCP-Server | Der C#-Host ruft `get_product` auf und ordnet jede Rückgabe der passenden Modellanforderung zu. |
| Bewertung | Fordert das Modell alle benötigten Daten an? Stützen die Tool-Ergebnisse die Aussage im Abschlusstext? |

[LM Studio · Tool Use](https://lmstudio.ai/docs/developer/openai-compat/tools)

--

<p class="eyebrow">Modellantworten beurteilen</p>

## Einen Modelllauf anhand seiner Daten bewerten

| Festhalten | Begründung |
|---|---|
| Modell-ID, Frage, Datenstand des Fachsystems | Diese Angaben legen fest, unter welchen Bedingungen der Befund gilt. |
| Tool-Ergebnisse, Antworttext, fachliches Urteil | Mit den Originaldaten lässt sich prüfen, ob die Antwort die gestellte Frage richtig beantwortet. |
| Anzahl aller Versuche und Erfolge, Runden, Token, Laufzeit | Zur Gesamtzahl der Versuche zählen auch abgebrochene Läufe. Kennzeichnen Sie fehlende Messwerte als unbekannt. |

Zählen Sie bei zwei Läufen mit derselben Frage, wie oft die Antwort fachlich stimmt. Ein Replay zeigt, wie der Host vorgegebene Nachrichten verarbeitet.

---

<!-- slide bg="#183b66" class="section-slide" -->
<p class="kicker">Teil VII</p>

# Integration in das Kundenframework

Im Kundenframework können Sie eine vorhandene Fachfunktion als MCP-Tool anbieten oder ein bestehendes Tool aufrufen. Wählen Sie einen der beiden Wege. Eine zweite Person prüft den Aufruf am vereinbarten Einstiegspunkt.

--

<p class="eyebrow">Integration in das Kundenframework</p>

## Rollen des Frameworks

![Zwei Integrationswege für Fachservice und aufrufendes Kundenframework](figs/framework-rolle.svg)

Stellt das Framework den Fachservice bereit, kann es die Lesefunktion als MCP-Tool anbieten. Ruft es ein bestehendes Tool auf, übernimmt es die Clientrolle. Prüfen Sie zunächst einen der beiden Wege mit einer bekannten Gegenstelle.

--

<p class="eyebrow">Integration in das Kundenframework</p>

## Vertrag eines lesenden Adapters

| Festlegung | Entscheidung im Kundenframework | Beispiel Produktkatalog |
|---|---|---|
| Operation und Parameter | Welche Fachfunktion und welchen Schlüssel verwenden Sie? | `get_product_currency(id)` mit ganzzahliger ID |
| Erfolgsfall | Welchen Wert erwarten Sie laut Fachsystem? | `id: 1` liefert `EUR`. |
| Fachlicher Fehler | Wie meldet das Tool ein unbekanntes Objekt? | `id: 99` liefert einen Toolfehler. |
| Berechtigung | Wer darf das Objekt im jeweiligen Mandanten lesen? | Der gemeinsame Schlüssel schützt den Endpunkt. Die Berechtigung je Objekt und Mandant bleibt im Beispiel offen. |

--

<p class="eyebrow">Integration in das Kundenframework</p>

## Eine Fachfunktion als Tool anbieten

```csharp
[McpServerTool(Name = "get_product_currency", ReadOnly = true)]
[Description("Liest die Währung des Produkts mit der angegebenen ID.")]
public string GetCurrency(int id)
{
    var product = catalog.Find(id);
    if (product is null) throw new McpException($"Kein Produkt mit ID {id}.");
    return product.Currency;
}
```

Der Serveradapter übersetzt den MCP-Aufruf in einen Aufruf des Fachservices, im Beispiel `catalog.Find`. Im Kundensystem prüft der Fachservice die Objektberechtigung. Rufen Sie das veröffentlichte Tool mit einem bekannten und einem unbekannten Schlüssel auf. [C#-SDK · Tools](https://github.com/modelcontextprotocol/csharp-sdk/blob/v2.2.0/docs/concepts/tools/tools.md)

--

<p class="eyebrow">Integration in das Kundenframework</p>

## Ein vorhandenes Tool aufrufen

```csharp
await using var client = await McpClient.CreateAsync(
    transport, cancellationToken: cancellationToken);
var result = await client.CallToolAsync("get_product",
    new Dictionary<string, object?> { ["id"] = id },
    cancellationToken: cancellationToken);
```

Der Host reicht das Abbruchsignal an den MCP-Client weiter und prüft `result.IsError`. Bei Erfolg validiert er die fachlichen Felder. Im Katalogbeispiel vergleicht eine zweite Person für ID 2 den Betrag und die Währung mit dem Originaldatensatz. [C#-SDK · Client-Quickstart](https://learn.microsoft.com/en-us/dotnet/ai/quickstarts/build-mcp-client)

--

<p class="eyebrow">Integration in das Kundenframework</p>

## Identität und Diagnose im Handler

| Im Streamable-HTTP-Adapter | Zugriff im C#-SDK |
|---|---|
| HTTP-Anfrage und Identität der angemeldeten Person ermitteln | `AddHttpContextAccessor()` registrieren, `IHttpContextAccessor` injizieren und den aktuellen `HttpContext.User` auswerten. |
| Bestimmte Methoden beobachten | `WithRequestFilters(...)` und `AddCallToolFilter(...)` umschließen den `tools/call`-Handler. `context.User` liefert den Principal. |
| Aufruf weitergeben | `await next(context, cancellationToken)` reicht Request und Abbruchsignal weiter. Der Fachservice prüft, ob diese Identität das Objekt im Mandanten lesen darf. |

Der Host übernimmt nur freigegebene Ergebnisfelder in den Modellkontext. Der Authentifizierungsheader bleibt beim HTTP-Aufruf. [SDK · HttpContext](https://github.com/modelcontextprotocol/csharp-sdk/blob/v2.2.0/docs/concepts/httpcontext/httpcontext.md) · [SDK · Filter](https://github.com/modelcontextprotocol/csharp-sdk/blob/v2.2.0/docs/concepts/filters.md)

--

<p class="eyebrow">Integration in das Kundenframework</p>

## Unabhängige Abnahme am Einstiegspunkt

Die zweite Person liest ein bekanntes Objekt direkt im Fachsystem und über MCP und hält Eingabe, Sollwert, gelieferten Wert und Trace fest. Für einen unbekannten Schlüssel dokumentiert sie, welche Komponente die Anfrage erreicht und wie diese den Fehler meldet. Bei einem abgewiesenen HTTP-Zugriff nennt sie Prüfstelle und Status und belegt, ob die Anfrage bis zum Fachservice kam.

Zum Ergebnis gehören Einstiegspunkt, getestete Versionen und Zuständigkeiten für Identität, Autorisierung, Modellkontext, Abbruch und Datenstand. Halten Sie für jeden offenen Fall fest, wer welchen Versuch als Nächstes ausführt und wie sich der Versuch wiederholen lässt.

--

<p class="eyebrow">Integration in das Kundenframework</p>

## Toolaufrufe, Fehler und Wiederaufnahme prüfen

| Beobachtung | Zeigen Sie den passenden Nachweis |
|---|---|
| Zwei Tool-Ergebnisse sind plausibel. Gehören sie zum richtigen Aufruf? | Aufrufkennungen und Argumente mit den Originaldatensätzen vergleichen. Im Preisbeispiel identifiziert die Produkt-ID den Artikel. |
| Der Aufrufer meldet ein fehlendes Fachobjekt. | Den Fachservice einmal mit einem bekannten und einmal mit einem unbekannten Schlüssel aufrufen. Der Trace zeigt, welche Abfrage den Service erreicht hat. |
| Ein neuer Prozess soll denselben Auftrag fortsetzen. | Den veröffentlichten Datenstand öffnen und die noch fehlenden Belege benennen. |

Welche dieser Gegenproben würde im Kundensystem zuerst scheitern? Halten Sie den betreffenden Prüfpunkt mit der verantwortlichen Person fest.

---

<!-- slide bg="#183b66" class="section-slide" -->
<p class="kicker">Anhang</p>

# Protokoll- und SDK-Referenzen

Wenn ein MCP-Aufruf anders verläuft als erwartet, ermitteln Sie die Protokollrevision des Clients, die installierte SDK-Version und den verwendeten Host. Mit diesen Angaben wählen Sie die passende Referenz.

--

<p class="eyebrow">Referenzen</p>

## Verträge und Versionsstände

| Frage für die Übergabe | Primärquelle |
|---|---|
| Welche Revision gilt für diesen Aufruf und wie muss die Nachricht aussehen? | [MCP 2026-07-28](https://modelcontextprotocol.io/specification/2026-07-28) · [Schema](https://modelcontextprotocol.io/specification/2026-07-28/schema) · [Lifecycle 2025](https://modelcontextprotocol.io/specification/2025-11-25/basic/lifecycle) |
| Welche APIs und Transportmodi verwendet das Projekt? | Projektdatei und [C#-SDK v2.2.0](https://github.com/modelcontextprotocol/csharp-sdk/tree/v2.2.0) · [NuGet Core 2.2.0](https://www.nuget.org/packages/ModelContextProtocol.Core/2.2.0) |
| Wie ordnet der OpenAI-Host ein MCP-Ergebnis dem angeforderten Toolaufruf zu? | [OpenAI · Function Calling](https://developers.openai.com/api/docs/guides/function-calling) · [Chat Completions](https://developers.openai.com/api/reference/resources/chat/subresources/completions/methods/create) |

Dokumentieren Sie den Einstiegspunkt und einen reproduzierbaren Aufruf. Wenn ein Modell beteiligt ist, halten Sie auch dessen Modell-ID fest.

--

<p class="eyebrow">Referenzen</p>

## Optionale Protokollerweiterungen

| Erweiterung | Was Client und Server damit ermöglichen |
|---|---|
| [Tasks](https://modelcontextprotocol.io/extensions/tasks/overview) | Der Client kann den Stand eines dauerhaften Auftrags über dessen Kennung abfragen und bei Bedarf Rückfragen beantworten. |
| [MCP Apps](https://modelcontextprotocol.io/extensions/apps/overview) | Eine Benutzeroberfläche, etwa eine interaktive Produktansicht, kann im Host erscheinen. |
| [Skills over MCP](https://modelcontextprotocol.io/extensions/skills/overview) | Der Host kann Arbeitsanweisungen entdecken und begleitende Dateien als Resources lesen. |

Prüfen Sie, welche Erweiterung der Kundenhost unterstützt. Client und Server müssen dieselbe Erweiterung angeben. [MCP · Extensions](https://modelcontextprotocol.io/extensions/overview)
