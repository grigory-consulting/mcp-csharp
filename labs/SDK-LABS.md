# Werkstatt für MCP-Server und C#-Client

Führen Sie die folgenden Befehle mit dem .NET 10 SDK im Verzeichnis `labs/` aus. Die drei Beispielprodukte sind synthetisch. Beim ersten Build lädt NuGet die Pakete, falls sie im Paketcache fehlen. Die Programme verwenden das offizielle MCP C# SDK in Version 2.2.0.

## 1a · Eine Fachfunktion über stdio anbieten

**Ziel.** Ein zweiter Prozess soll den Preis eines Produkts anhand seiner ID aus dem Katalog lesen. Beginnen Sie mit ID 1. Rufen Sie die Werkzeugbeschreibung mit dem Client ohne Sprachmodell ab.

**Ausgangslage.** [Der Katalog](Server/ProductCatalog.cs) enthält die drei Produkte. In der [Arbeitsdatei](Server/Starter/ProductTools.cs) ist das Werkzeug bereits deklariert. Die Methode meldet so lange einen Fehler, bis Sie den Katalogzugriff implementieren.

1. Bauen Sie die Übungsfassung und den Client.

   ```sh
   dotnet build Server/Starter/Starter.csproj
   dotnet build Client/Client.csproj
   ```

2. Wählen Sie die Übungsfassung als Ziel des Clients. Setzen Sie die Variable in Bash oder zsh mit folgendem Befehl.

   ```sh
   export MCP_SERVER_DLL=Server/Starter/bin/Debug/net10.0/Starter.dll
   ```

   In PowerShell setzen Sie die Variable so.

   ```powershell
   $env:MCP_SERVER_DLL = "Server/Starter/bin/Debug/net10.0/Starter.dll"
   ```

3. Wenn Node.js mit npm installiert ist, starten Sie den MCP Inspector mit der gebauten `Starter.dll`. Der Pfad muss absolut sein, deshalb steht `$PWD` davor. In PowerShell schreiben Sie `"$PWD\Server\Starter\bin\Debug\net10.0\Starter.dll"`.

   ```sh
   npx --yes @modelcontextprotocol/inspector@2.16.0 --protocol-era modern dotnet "$PWD/Server/Starter/bin/Debug/net10.0/Starter.dll"
   ```

   Öffnen Sie die ausgegebene lokale Adresse mit dem Token im Browser und stellen Sie die Verbindung her. Lesen Sie die vom Server angekündigten Fähigkeiten. Öffnen Sie die Toolliste, wählen Sie `get_product` und führen Sie den Aufruf mit `id=1` aus. Notieren Sie die verwendete Protokollrevision. Beenden Sie den Inspector im Terminal mit Strg+C. Ohne Node.js verfolgen Sie diesen Teil in der Vorführung. Rufen Sie anschließend die Werkzeugliste und das Produkt mit dem C#-Client ab.

   ```sh
   dotnet run --no-build --project Client -- stdio list
   dotnet run --no-build --project Client -- stdio get 1
   ```

   Die erste Ausgabe nennt das Werkzeug `get_product` und kennzeichnet den ganzzahligen Parameter `id` als Pflichtfeld. Der zweite Aufruf endet mit Exitcode 1. Damit haben Sie bereits nachgewiesen, dass Transport und Discovery funktionieren. Der fachliche Fehler entsteht erst bei der Ausführung.

4. Öffnen Sie die Arbeitsdatei. Suchen Sie das Produkt mit `catalog.Find(id)`. Werfen Sie bei einer unbekannten ID eine `McpException` und nennen Sie die ID in der Fehlermeldung. Serialisieren Sie den gefundenen Datensatz mit `JsonSerializer.Serialize(product, JsonSerializerOptions.Web)`. Bauen Sie die Übungsfassung erneut und testen Sie die IDs 1 und 99.

   Ersetzen Sie in `Server/Starter/ProductTools.cs` den Aufgabenkommentar und die beiden Zeilen darunter. Die fertige Methode sieht so aus.

   ```csharp
       public string GetProduct([Description("Produkt-ID im Katalog")] int id)
       {
           var product = catalog.Find(id);
           if (product is null) throw new McpException($"Kein Produkt mit ID {id}.");
           return JsonSerializer.Serialize(product, JsonSerializerOptions.Web);
       }
   ```

   ```sh
   dotnet build Server/Starter/Starter.csproj
   dotnet run --no-build --project Client -- stdio get 1
   dotnet run --no-build --project Client -- stdio get 99
   ```

5. Öffnen Sie [den Client](Client/Program.cs). Finden Sie die Stelle, an der er `result.IsError` auswertet. Erklären Sie anhand der beiden Aufrufe, woran der Client einen fachlichen Fehler in einer gültigen MCP-Antwort erkennt.

**Abnahme.** ID 1 liefert einen Textblock mit den JSON-Feldern `id`, `name`, `priceEur`, `currency`. ID 99 meldet einen Toolfehler. Setzen Sie einen Breakpoint in der Methode und prüfen Sie, ob der Server die Methode schon bei der Discovery ausführt.

**Typisierte Referenz.** [ProductTools.cs](Server/ProductTools.cs) gibt ein `Product` zurück. Mit `UseStructuredContent = true` leitet das SDK aus dem C#-Typ das `outputSchema` ab. Es überträgt denselben Datensatz als `structuredContent` und als JSON in einem Textblock. Bauen Sie diese Referenz und wählen Sie wieder die Standard-DLL.

```sh
dotnet build Server/Server.csproj
unset MCP_SERVER_DLL
dotnet run --no-build --project Client -- stdio list
dotnet run --no-build --project Client -- stdio get 2
dotnet run --no-build --project Client -- stdio structured 2
```

In PowerShell entspricht `Remove-Item Env:MCP_SERVER_DLL` dem Befehl `unset`. Für ID 2 sollten Sie die Maus zu 24,50 EUR erhalten. Diagnosemeldungen erscheinen auf stderr, das fachliche Ergebnis auf stdout. Bei einem Pfadfehler prüfen Sie Arbeitsverzeichnis, Build-Konfiguration (Debug) und Ziel-DLL.

## 1b · Ein Produkt über seine URI lesen und einen Vergleichsprompt abrufen

**Auftrag.** Arbeiten Sie zu zweit mit derselben DLL aus Ihrer Arbeitskopie. Eine Person liest das Produkt im Inspector über seine URI, die andere ruft die Vergleichsvorlage mit dem C#-Client ab. Tauschen Sie anschließend die Rollen.

1. Bauen Sie den [zweiten Starter](Server/Starter1b/Starter1b.csproj). Er verwendet bereits das typisierte Tool aus der Referenz. Wählen Sie die gebaute DLL wie in 1a als Ziel des Clients. In PowerShell setzen Sie `$env:MCP_SERVER_DLL = "Server/Starter1b/bin/Debug/net10.0/Starter1b.dll"`.

   ```sh
   dotnet build Server/Starter1b/Starter1b.csproj
   export MCP_SERVER_DLL=Server/Starter1b/bin/Debug/net10.0/Starter1b.dll
   dotnet run --no-build --project Client -- stdio list
   ```

2. Aktivieren Sie in [Program.cs](Server/Starter1b/Program.cs) die beiden markierten Registrierungen. `WithResources<ProductResources>()` veröffentlicht das URI-Template. `WithPrompts<ProductPrompts>()` veröffentlicht die Vorlage. Der vorbereitete Request-Filter meldet fehlende Pflichtargumente als JSON-RPC-Fehler `-32602`. Entfernen Sie in beiden Zeilen die `//` am Zeilenanfang. Danach lauten die Zeilen so.

   ```csharp
   mcp.WithResources<ProductResources>();
   mcp.WithPrompts<ProductPrompts>().WithRequestFilters(ProductPromptValidation.Configure);
   ```

3. Implementieren Sie [ReadProduct](Server/Starter1b/ProductResources.cs). Suchen Sie das Produkt mit `catalog.Find(id)`. Bei einem Treffer geben Sie `TextResourceContents` mit der konkreten URI, `application/json` und dem serialisierten Produkt zurück. Verwenden Sie `JsonSerializerOptions.Web`. Bei einer unbekannten ID werfen Sie eine `McpProtocolException` mit `McpErrorCode.InvalidParams`. Ersetzen Sie den Aufgabenkommentar und die beiden Zeilen darunter. Die fertige Methode sieht so aus.

   ```csharp
       public TextResourceContents ReadProduct(int id)
       {
           var product = catalog.Find(id) ?? throw new McpProtocolException(
               $"Kein Produkt unter catalog://products/{id}.", McpErrorCode.InvalidParams);
           return new TextResourceContents
           {
               Uri = $"catalog://products/{id}",
               MimeType = "application/json",
               Text = JsonSerializer.Serialize(product, JsonSerializerOptions.Web)
           };
       }
   ```

4. Implementieren Sie [CompareProducts](Server/Starter1b/ProductPrompts.cs). Beide Pflichtargumente sind Zeichenfolgen. Prüfen Sie, ob sich beide als positive ganze Zahlen lesen lassen. Formulieren Sie mit den IDs eine Anweisung, die Produkte zu lesen und zu vergleichen. Der SDK-Prompthandler gibt den Text als User-Nachricht zurück. Der Host entscheidet anschließend über den Modellaufruf. Ersetzen Sie den Aufgabenkommentar und die Zeile darunter. Die fertige Methode sieht so aus.

   ```csharp
       public static string CompareProducts(
           [Description("Erste Produkt-ID, z. B. 1")] string first,
           [Description("Zweite Produkt-ID, z. B. 2")] string second)
       {
           if (!int.TryParse(first, NumberStyles.None, CultureInfo.InvariantCulture, out var a) || a < 1 ||
               !int.TryParse(second, NumberStyles.None, CultureInfo.InvariantCulture, out var b) || b < 1)
               throw new McpProtocolException("first und second müssen positive Produkt-IDs sein.", McpErrorCode.InvalidParams);

           return $"Lies die Katalogprodukte mit den IDs {a} und {b}. " +
               "Vergleiche ihre Preise in EUR und nenne für jeden Preis die zugehörige Produkt-ID.";
       }
   ```

5. Bauen Sie den Starter erneut. Wenn Sie den Inspector verwenden, starten Sie ihn wie in 1a, diesmal mit dem absoluten Pfad zur gebauten `Starter1b.dll`. Starten Sie ihn nach jedem Build neu.

   ```sh
   npx --yes @modelcontextprotocol/inspector@2.16.0 --protocol-era modern dotnet "$PWD/Server/Starter1b/bin/Debug/net10.0/Starter1b.dll"
   ```

   Lassen Sie das URI-Template anzeigen, setzen Sie `id=3` ein und lesen Sie die konkrete URI. Rufen Sie unter Prompts die Vorlage für `first=1` und `second=2` ab. Wiederholen Sie dieselben Aufrufe zur Kontrolle mit dem C#-Client.

   ```sh
   dotnet build Server/Starter1b/Starter1b.csproj
   dotnet run --no-build --project Client -- stdio resources
   dotnet run --no-build --project Client -- stdio templates
   dotnet run --no-build --project Client -- stdio read catalog://products/3
   dotnet run --no-build --project Client -- stdio prompts
   dotnet run --no-build --project Client -- stdio prompt 1 2
   dotnet run --no-build --project Client -- stdio read catalog://products/99
   dotnet run --no-build --project Client -- stdio prompt 1
   ```

**Abnahme.** `resources/list` liefert hier eine leere Liste. `resources/templates/list` nennt `catalog://products/{id}`. Die URI für ID 3 liefert `application/json` mit `{"id":3,"name":"Monitor","priceEur":199.00,"currency":"EUR"}`. Der Prompt führt beide IDs in einer User-Nachricht auf und fordert den Preisvergleich an. Prüfen Sie in `prompts/list`, ob beide Argumente als Pflichtfelder markiert sind. Die unbekannte Produkt-URI und der Prompt ohne `second` liefern jeweils einen JSON-RPC-Fehler mit Code `-32602` und Exitcode 1. Vergleichen Sie damit den fachlichen Toolfehler aus 1a.

**Hilfen.** Fehlt das Template in der Liste, prüfen Sie zuerst den DLL-Pfad und die Registrierung. Steht das Template in der Liste und das Lesen schlägt fehl, prüfen Sie den Methodenrumpf und die eingesetzte ID. Orientieren Sie sich bei Bedarf an der [Resource](Server/ProductResources.cs), der [Prompt-Vorlage](Server/ProductPrompts.cs) und dem [Filter für Pflichtargumente](Server/ProductPromptValidation.cs).

Wechseln Sie für die folgenden Labs zurück zur Referenz. Verwenden Sie in Bash oder zsh `unset MCP_SERVER_DLL` und in PowerShell `Remove-Item Env:MCP_SERVER_DLL`.

## 4 · Den Katalog über lokales HTTP anbinden

**Ziel.** Der Server läuft unabhängig vom Client. Mehrere Clientprozesse sollen über denselben lokalen HTTP-Endpunkt auf den Katalog zugreifen können.

1. Lesen Sie [Program.cs des Servers](Server/Program.cs). Vergleichen Sie die Registrierung für stdio und HTTP. In beiden Fällen registriert der Server dieselben Tools, Resources und Prompts. Über HTTP verwendet das SDK den zustandslosen Sitzungsmodus. Den Zwischenstand eines mehrstufigen Vergleichs speichert der Workflow.
2. Öffnen Sie zwei Terminals in `labs/`. Wählen Sie einen temporären Schlüssel für den lokalen Dienst. Ersetzen Sie den Platzhalter in **beiden** Terminals durch diesen Wert. Der OpenAI-Schlüssel aus Lab 2 bleibt im Agententerminal.

   ```sh
   export MCP_LAB_TOKEN='Ihr-lokaler-Uebungsschluessel'
   ```

   ```powershell
   $env:MCP_LAB_TOKEN = "Ihr-lokaler-Uebungsschluessel"
   ```

3. Starten Sie in Terminal A den HTTP-Server. Er lauscht auf `127.0.0.1:5088`.

   ```sh
   dotnet run --no-build --project Server -- --http
   ```

4. Rufen Sie in Terminal B die Werkzeugliste und anschließend die Produkte mit den IDs 1 und 99 ab.

   ```sh
   dotnet run --no-build --project Client -- http list
   dotnet run --no-build --project Client -- http get 1
   dotnet run --no-build --project Client -- http get 99
   ```

**Abnahme.** Vergleichen Sie die drei Antworten mit den Ergebnissen über stdio. Für ID 1 liefert der Katalog über beide Transporte denselben Preis. Bei ID 99 erreicht die Anfrage den Server, die Produktsuche meldet einen fachlichen Fehler.

**Musterlösung.** [HTTP-Registrierung, Zugriffskontrolle und Endpunkt](Server/Program.cs) sowie [HTTP-Transport des Clients](Client/Program.cs). Bei einer Verbindungsablehnung prüfen Sie den laufenden Server und die Adresse. Bei belegtem Port beenden Sie den zuvor gestarteten Server mit Strg+C.

## 5 · Zugriffe prüfen und einen Aufruf im Trace verfolgen

**Ziel.** Unterscheiden Sie die HTTP-Zugriffsprüfung vom Tool-Ergebnis. Sie vergleichen dazu die Ausgaben im Client- und im Serverterminal.

1. Lassen Sie im Serverterminal die Meldungen sichtbar. Senden Sie eine Anfrage ohne Authorization-Header.

   ```sh
   curl -i http://127.0.0.1:5088/mcp
   ```

   In Windows PowerShell können Sie `curl.exe` verwenden. Erwartet werden HTTP 401 und `WWW-Authenticate: Bearer`. In der Fachfunktion erscheint kein Eintrag für diesen Request.
2. Senden Sie eine GET-Anfrage mit dem Header `Origin: https://fremd.invalid`.

   ```sh
   curl -i -H "Origin: https://fremd.invalid" http://127.0.0.1:5088/mcp
   ```

   Die Middleware prüft die Origin vor dem Schlüssel. Erwartet wird HTTP 403. Die Origin-Prüfung ergänzt die Schlüsselprüfung bei lokalen Anfragen aus einem Browser.
3. Rufen Sie im Client mit gültigem Laborschlüssel `http get 3` auf. Notieren Sie die Trace-ID und suchen Sie im Serverterminal den Eintrag mit derselben ID, der `get_product id=3 treffer=True` enthält. Der Client zeigt den Monitor zu 199,00 EUR an. Die Trace-ID genügt, um den Aufruf über beide Prozesse zu verfolgen. Token und vollständige Anfrage müssen dafür nicht ins Log.
4. Rufen Sie die ID 99 mit gültigem Schlüssel ab und vergleichen Sie die Fachmeldung `treffer=False` mit den HTTP-Ablehnungen. Welche Komponente hat bei jedem Versuch die Antwort gegeben?

**Abnahme.** Halten Sie zu jedem Test fest, welchen Status oder welches Tool-Ergebnis der Client sieht und ob die Fachfunktion ausgeführt wurde. Fehlt der Authorization-Header, weist der Dienst die Anfrage vor dem Werkzeugaufruf ab. Bei einer unbekannten ID erreicht die Anfrage den Katalog.

**Transfer.** Der lokale Übungsschlüssel gilt für alle Werkzeuge, Resources und Prompts des Servers. Wo würde Ihr Kundenframework eine vorhandene Benutzeridentität prüfen, eine Berechtigung für den ausgewählten Lesezugriff durchsetzen und die Trace-ID weiterreichen? Entscheiden Sie, welche Produktfelder der Agent tatsächlich erhalten soll.

**Aufräumen.** Stoppen Sie die eigene HTTP-Instanz mit Strg+C. Entfernen Sie den Schlüssel in beiden Shells mit `unset MCP_LAB_TOKEN` oder `Remove-Item Env:MCP_LAB_TOKEN`.
