# Live-Block · Eine Fachfunktion im Kundenframework

**Ziel und Zeit.** In 90 Minuten führen Sie einen echten Lesezugriff vom aufrufenden System bis zum Fachservice vor. Wählen Sie einen der beiden Wege. Verwenden Sie je nach Integrationsrichtung den vorbereiteten Server oder Client als Gegenstelle. So lässt sich ein Fehler dem Adapter oder dem Framework zuordnen.

| Schritt | Ergebnis |
|---|---|
| Einstiegspunkt zeigen | Das Kundenteam zeigt, wie es die Anwendung lokal startet und mit welchen Testdaten es die Fachfunktion prüft. |
| Vertrag festlegen | Eingabetyp, erwarteter Wert, fachlicher Fehler und benötigte Berechtigung stehen fest. |
| Einen Adapter umsetzen | Die Gruppe prüft den Adapter zunächst mit dem bekannten Server oder Client. |
| Über das Framework abnehmen | Eine zweite Person prüft einen bekannten Treffer und den erwarteten Fehler. Bei HTTP prüft sie zusätzlich einen abgewiesenen Zugriff. |
| Zuständigkeiten festhalten | Das Team benennt Verantwortliche für Autorisierung, Modellkontext, Datenstand und Diagnose. |

Für den ersten Nachweis genügen lokale Aufrufe mit dem SDK-Client. Soll das Framework anschließend die OpenAI API aufrufen, legen Sie vorher fest, welche Eingaben und Ergebnisfelder Sie übertragen dürfen. Verwenden Sie synthetische oder ausdrücklich freigegebene Daten. Über den Host gelangen die ausgewählten Werkzeugbeschreibungen, die Gesprächshistorie und die Ergebnisse an die API.

## Weg A · Das Framework bietet Daten an

Wählen Sie eine bestehende, lesende Methode aus einer Domänenklasse. Lassen Sie die Fachlogik hinter der bisherigen Schnittstelle. Schreiben Sie eine C#-Adaptermethode, die die Fachmethode aufruft, und kennzeichnen Sie sie mit `[McpServerTool]`. Richten Sie Beschreibung und Eingabeschema des Werkzeugs an der Fachmethode aus. Registrieren Sie Fachservice und Adapter im Host. Bei ASP.NET Core können Sie den MCP-Endpunkt im vorhandenen Webhost abbilden. Bei abweichender Laufzeit kann ein eigener lokaler .NET-Prozess die vom Kunden freigegebene Schnittstelle aufrufen.

**Kontrolle.** Starten Sie mit einem bekannten Testobjekt und einem alten oder unbekannten Schlüssel. Testen Sie beide Fälle mit dem SDK-Client. Der Beispielclient unterstützt `get_product` mit dem Argument `id`. Für ein anderes Tool passen Sie Name, Argumente und bei Bedarf die Adresse in einer Kopie an.

## Weg B · Das Framework nutzt ein Werkzeug

Starten Sie den Katalogserver über HTTP. Rufen Sie mit dem C#-Client die Werkzeugbeschreibung ab. Übernehmen Sie aus `Client/Program.cs` den Code, der Transport und MCP-Client erstellt. Fügen Sie ihn am vorgesehenen Erweiterungspunkt ein. Leiten Sie Abbruchsignale weiter. Konfigurieren Sie Endpunkt und Laborschlüssel außerhalb des Prompts. Lassen Sie zuerst den Host die bekannte ID 2 aufrufen. Wenn das Framework ein Modell anbindet, geben Sie anschließend das entdeckte Schema frei und führen Sie einen vom Modell angeforderten Aufruf aus.

**Kontrolle.** Die Antwort für ID 2 enthält Maus und 24,50 EUR. Für ID 99 gibt es keinen Katalogeintrag. Hier liefert das Werkzeug `isError: true`. Ein ungültiges Bearer-Token weist der HTTP-Server schon vor dem Werkzeugaufruf mit HTTP 401 ab. Zeigen Sie, an welcher Zeile der Host die Toolantwort dem richtigen Modellaufruf zuordnet.

## Variante ohne Kundenprojekt

Arbeiten Sie in der Startfassung des Servers aus Lab 1a. Ergänzen Sie eine lesende Methode `get_product_currency(id)`, die bei bekanntem Produkt dessen Währung liefert. Verwenden Sie dieselbe Katalogklasse und registrieren Sie die Methode als zweites Tool. Prüfen Sie mit `list`, dass beide Verträge erscheinen. Passen Sie eine Kopie des direkten Clients für den Aufruf des zweiten Tools an. Bitten Sie eine zweite Person, den Treffer für ID 1 und den Fehler für ID 99 zu prüfen. Besprechen Sie, ob der Modellhost für den ursprünglichen Preisvergleich auch das neue Werkzeug freigeben sollte.

### Musterlösung für diese Variante

Ergänzen Sie in der Klasse `ProductTools` des Starters folgende Methode. Der Tooltyp ist bereits registriert. Er stellt beide öffentlichen Methoden bereit, sobald sie das Tool-Attribut tragen.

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

Bauen Sie `Server/Starter/Starter.csproj` und setzen Sie `MCP_SERVER_DLL` auf die Starter-DLL wie in Lab 1a. Der unveränderte Befehl `stdio list` muss das zweite Werkzeug anzeigen. Ersetzen Sie dann in einer Arbeitskopie von `Client/Program.cs` beim Aufruf von `CallToolAsync` den Literalwert `"get_product"` durch `"get_product_currency"`. Nach `dotnet build Client/Client.csproj` zeigen `stdio get 1` und `stdio get 99` den Erfolg (EUR) und den Fachfehler. Beide Eingaben nutzen dasselbe Argument `id`.

## Ergebnisblatt

| Frage | Eintrag der Gruppe |
|---|---|
| Welche Komponente ist Host? Welche ist Server? | |
| Einstiegspunkt, Fachmethode und Verantwortliche | |
| Eingabeschema, ein Erfolgs- und ein Fehlerbeispiel | |
| Woher kommt die Berechtigung? | |
| Wo liegen Datenstand und Workflow-Zustand? | |
| Woran lässt sich der Aufruf im Log erkennen? | |
| Welche Annahme bleibt für den produktiven Betrieb zu prüfen? | |
