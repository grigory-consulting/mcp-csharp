# Lab 2 · Mit C# und der OpenAI API Katalogdaten abfragen

„Wie viel spare ich, wenn ich die Maus statt der Tastatur kaufe?“ Der lokale C#-Host ruft das Sprachmodell über die OpenAI API auf. Den Preis kennt ein lokaler MCP-Katalogserver. Ihr Host ordnet jedes Ergebnis dem passenden Werkzeugaufruf zu. Am Ende vergleichen Sie die Antwort des Modells mit den beiden Datensätzen aus dem Katalog.

## A · Zuerst die Zuordnung ohne Modell prüfen

Arbeiten Sie in einer eigenen Kopie des entpackten Pakets und öffnen Sie das Terminal im Ordner `labs`. Das Projekt benötigt das .NET 10 SDK und beim ersten Build eine erreichbare NuGet-Quelle oder einen gefüllten Paketcache. Das Agentenprojekt baut den Katalogserver mit.

```sh
dotnet build Agent/Agent.csproj
dotnet run --no-build --project Agent -- replay
```

Die Musterlösung sollte zwei Katalogbelege und eine Preisdifferenz von **25,40 EUR** ausgeben. Die Differenz richtet sich nach den Ländereinstellungen Ihres Rechners: Bei englischen Einstellungen erscheint `Differenz: 25.40 EUR`. Das ist derselbe Betrag und kein Fehler. Im Replay erzeugt ein festes Skript die Modellnachrichten. Der Client fragt die Werkzeugliste beim lokalen Katalogserver ab und ruft dort zweimal das Werkzeug auf. Den Schlüssel vom Trainer brauchen Sie erst in Teil B.

1. Öffnen Sie in Ihrer Arbeitskopie [ToolMessages.cs](Agent/ToolMessages.cs). Ersetzen Sie die Methode `ForResult` samt Rumpf durch eine leere Fassung.

   ```csharp
       public static JsonObject ForResult(string callId, string content) =>
           throw new NotImplementedException();
   ```

   Starten Sie das Replay mit `dotnet run --project Agent -- replay`. Der Befehl baut den geänderten Code. Der Lauf endet mit „The method or operation is not implemented.“
2. Verfolgen Sie in [Program.cs](Agent/Program.cs) die Schritte ab `ListToolsAsync`. Welche Komponente liefert das Schema für `get_product`? Wo wird daraus `tools[].function.parameters` für die Modellanfrage?
3. Implementieren Sie `ForResult(callId, content)`. Die Toolantwort enthält `role = "tool"`, die übergebene Aufrufkennung als `tool_call_id` sowie `content` mit dem Text des Katalogbelegs. Bei der Maus ist die **Produkt-ID 2**, im Replay lautet die **Aufrufkennung b**. Ersetzen Sie in `Agent/ToolMessages.cs` die Methode samt Rumpf. Die fertige Methode sieht so aus.

   ```csharp
       public static JsonObject ForResult(string callId, string content) => new()
       {
           ["role"] = "tool",
           ["tool_call_id"] = callId,
           ["content"] = content
       };
   ```

   Der Kommentar über der Methode kann stehen bleiben.

4. Bauen und starten Sie mit `dotnet run --project Agent -- replay` neu. Tragen Sie dann versuchsweise für beide Ergebnisse dieselbe Aufrufkennung ein. Ändern Sie dazu vorübergehend eine Zeile.

   ```csharp
           ["tool_call_id"] = "a",
   ```

   Das Replay meldet eine fehlerhafte Zuordnung. Stellen Sie Ihre korrekte Fassung mit `callId` wieder her und wiederholen Sie denselben Befehl.

   ```sh
   dotnet run --project Agent -- replay
   ```

**Abnahme.** Die erste Toolantwort gehört zu `a` (Tastatur), die zweite zu `b` (Maus). Beide Antworten enthalten Daten aus dem Katalog. Prüfen Sie die Aufrufkennungen, denn auch zwei plausible Preise können den falschen Aufrufen zugeordnet sein.

## B · Den OpenAI-Zugang einrichten

Ihr Trainer gibt Ihnen im Seminar einen Schlüssel für das OpenAI-Projekt des Seminars. Hinterlegen Sie ihn nur in der Umgebung des Agententerminals. Bei der folgenden Eingabe bleibt der Schlüssel am Bildschirm verborgen. Sie arbeiten mit den synthetischen Produktdaten.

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

Geben Sie den Schlüssel nur an der verdeckten Eingabeaufforderung ein. Er darf weder im Terminalprotokoll noch im Quellcode oder im Messblatt stehen. Nach dem Seminar schließen Sie das Terminal oder entfernen die Variable mit `Remove-Item Env:OPENAI_API_KEY` in PowerShell bzw. `unset OPENAI_API_KEY` in Bash oder zsh.

## C · Einen Preisvergleich mit der API ausführen

Der C#-Host sendet HTTPS-Anfragen an `https://api.openai.com/v1/chat/completions`. Als Modell verwendet das Beispiel `gpt-6-luna` mit `reasoning_effort: "none"` für Function Calling über Chat Completions. Halten Sie sich an das für die Gruppe freigegebene Modell. [Modellkarte](https://developers.openai.com/api/docs/models/gpt-6-luna)

```sh
dotnet run --no-build --project Agent -- compare gpt-6-luna
```

`compare` ohne Modellangabe wählt ebenfalls `gpt-6-luna`. Optional listet `dotnet run --no-build --project Agent -- models` die für den Schlüssel sichtbaren Modell-IDs auf. Ein eingeschränkter Schlüssel kann den Preisvergleich erlauben, obwohl er keinen Zugriff auf die Modellliste hat. Für die Abnahme zählt der erfolgreiche Aufruf mit Werkzeugen.

1. Lesen Sie im C#-Code des Hosts nach, was er mit der ersten Anfrage sendet. Die Frage, die Systemanweisung und der aus MCP übernommene Werkzeugvertrag gehen an OpenAI. Die Preise stehen zu diesem Zeitpunkt noch im lokalen Katalog.
2. Halten Sie beide Ergebnisse fest. Der Host prüft Name und Argumente jedes Werkzeugvorschlags und führt `get_product` lokal aus. Im nächsten API-Aufruf sendet er die ursprüngliche Assistant-Nachricht und die zugehörigen Toolantworten samt Produktdaten. Ein Modell kann beide Artikel gemeinsam anfordern oder sie auf mehrere Runden verteilen. [OpenAI Function Calling](https://developers.openai.com/api/docs/guides/function-calling)
3. Vergleichen Sie den Abschlusstext mit den Belegen. Die Tastatur (1) kostet **49,90 EUR**, die Maus (2) **24,50 EUR**. Die Maus ist **25,40 EUR** günstiger. Der Host prüft, ob beide Katalogbelege vorliegen, und gibt dann den Text des Modells aus. Rechnen Sie selbst nach, ob die angegebene Ersparnis stimmt.
4. Übernehmen Sie Modell-ID, Zahl der Modellrunden und Toolversuche, Laufzeit und Tokenzahlen in das [Messblatt](MESSUNG.md). Dieser Aufruf kann zugleich als erster Versuch für Lab 6 dienen.

**Code zum Nachvollziehen.** [ChatModel.cs](Agent/ChatModel.cs) bildet die HTTPS-Anfrage und liest die Assistant-Nachricht und den Tokenverbrauch aus der Antwort. [CatalogCall.cs](Agent/CatalogCall.cs) prüft die vorgeschlagene Funktion und die Produktdaten. [ToolMessages.cs](Agent/ToolMessages.cs) baut die Rückmeldung. [Program.cs](Agent/Program.cs) ergänzt den Verlauf und begrenzt die Schleife auf sechs Modellrunden und insgesamt acht Toolversuche.

## Eine Störung eingrenzen

| Beobachtung | Erster aussagekräftiger Test |
|---|---|
| `OPENAI_API_KEY` fehlt oder die API antwortet mit HTTP 401 | Im selben Agententerminal den ausgegebenen Schlüssel erneut verdeckt eingeben. Bei einem abgelaufenen Schlüssel den Trainer ansprechen. |
| HTTP 403 oder Hinweis auf fehlende Modellberechtigung, teils HTTP 404 | Modell-ID mit der Vorgabe des Trainers abgleichen. Der Trainer prüft den Modellzugriff und die Berechtigung für Chat Completions im OpenAI-Projekt. |
| HTTP 429 | Bei einem vorübergehenden Anfragelimit warten und die Anfrage einmal wiederholen. Bei ausgeschöpftem Kontingent das OpenAI-Projekt mit dem Trainer prüfen. |
| Der Host hat beide Belege und der Abschlusstext stimmt dennoch nicht | Nachrechnen, welcher Artikel günstiger ist und um welchen Betrag. Der HTTP-Status zeigt nur, ob die Anfrage technisch erfolgreich war. |
| Kein Katalogbeleg oder falsche Zuordnung | Erneut `replay` verwenden. Scheitert bereits das Replay, den C#-Host, die Aufrufkennungen und den lokalen Server prüfen. |

Die API-Dokumentation erläutert die möglichen Ursachen zu den HTTP-Statuscodes. Der separate Schlüssel `MCP_LAB_TOKEN` ist nur für den lokalen HTTP-Katalog in den späteren Labs bestimmt. [OpenAI-Fehlercodes](https://developers.openai.com/api/docs/guides/error-codes)
