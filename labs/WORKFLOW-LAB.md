# Lab 3 · Zustand zwischen Prozessen übergeben

**Ziel.** Ein Prozess liest die Produkte aus dem Katalog und speichert für jedes Produkt einen Beleg als JSON-Datei mit Versionsangabe. Ein später gestarteter Prozess berechnet daraus die Preisdifferenz. Jeder Aufruf auf der Kommandozeile startet einen neuen Prozess. Das Lab läuft ohne Modell.

**Start.** Öffnen Sie ein Terminal im Ordner `labs`. Arbeiten Sie in einer eigenen Kopie des Pakets. Der Ordner `Workflow` enthält die Referenzlösung. Für die Programmieraufgabe ersetzen Sie in Ihrer Arbeitskopie den Inhalt von `Workflow/PriceComparison.cs` durch den Inhalt von `Workflow/start/PriceComparison.cs.txt`.

1. Implementieren Sie `Difference(decimal first, decimal second)`. Berechnen Sie den absoluten Preisunterschied. Überlegen Sie zuerst, welche Ergebnisse Sie bei vertauschten Preisen und bei gleichen Preisen erwarten. Ersetzen Sie in `Workflow/PriceComparison.cs` die Methode samt Rumpf. Die fertige Methode sieht so aus.

```csharp
    public static decimal Difference(decimal first, decimal second) =>
        Math.Abs(first - second);
```

2. Bauen Sie das Projekt. Erfassen Sie den ersten Beleg und setzen Sie den Lauf mit `resume` fort. Welche Fehlermeldung erwarten Sie, solange der zweite Beleg fehlt?

```sh
dotnet build Workflow/Workflow.csproj
dotnet run --no-build --project Workflow -- capture lauf-a 1
dotnet run --no-build --project Workflow -- resume lauf-a
```

3. Öffnen Sie `lauf-a/produkt-1.json`. Lesen Sie Quelle, Zeitpunkt, ID, Preis und Währung ab. Schließen Sie das Terminal. Öffnen Sie im Ordner `labs` ein neues Terminal und ergänzen Sie den fehlenden Beleg.

```sh
dotnet run --no-build --project Workflow -- capture lauf-a 2
dotnet run --no-build --project Workflow -- resume lauf-a
```

4. Der Vergleich muss 25,40 EUR ergeben. Starten Sie `resume` nochmals. Die beiden vorhandenen Belege reichen zur Wiederholung aus. Was würde sich ändern, wenn der Katalogpreis inzwischen gestiegen wäre?
5. Rufen Sie `capture lauf-a 1` erneut auf. Der Prozess meldet einen Schreibkonflikt. Der erste Beleg bleibt erhalten. Erfassen Sie dieselbe ID in einem neuen Laufordner. Zwei Sammler für unterschiedliche IDs können getrennte Dateien erzeugen.
6. **Vertiefung.** Kopieren Sie den Lauf in einen neuen Ordner. Ändern Sie die Währung eines Belegs auf USD und beobachten Sie den Fehler bei `resume`. Diskutieren Sie, welche Änderungen eine reine Schemaprüfung unentdeckt lässt.

**Musterlösung.** `Math.Abs(first - second)` mit `decimal` ergibt für 49,90 und 24,50 den Wert 25,40. Der Sammler schreibt zunächst eine temporäre Datei. Sobald sie vollständig ist, benennt er sie im selben Verzeichnis um. Pro ID bleibt so der erste erfolgreich gespeicherte Beleg erhalten. Der Auswertungsprozess liest beide Dateien und prüft Version, Quelle, ID, Währung und Wertebereich. Ein Laufordner steht für genau einen Vergleich mit den IDs 1 und 2.

**Grenzen.** Die zwei Erfassungszeitpunkte können auseinanderliegen. Für Preise zu einem verbindlichen Stichtag braucht der Fachservice eine gemeinsame Katalogversion. Der lokale Ordner setzt voraus, dass nur vertrauenswürdige Prozesse die Belege schreiben oder ändern können. Eine Datenbank mit Transaktionen und Autorisierung ist ein möglicher nächster Schritt für mehrere Benutzer.

**Fehlerhilfe.** Fehlt `Server.dll`, führen Sie den Build erneut im Standardprofil Debug aus und prüfen das Arbeitsverzeichnis. Wenn die Zieldateien bereits existieren, verwenden Sie einen neuen Laufordner. Für ein unbekanntes Produkt legt der Sammler keinen Beleg ab.
