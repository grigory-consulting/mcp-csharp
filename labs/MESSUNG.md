# Lab 6 · Einen Preisvergleich mit der OpenAI API auswerten

**Auftrag.** Beurteilen Sie einen vollständigen Lauf des C#-Agenten für den Einkauf. Liegen die beiden Katalogbelege vor? Stimmt die Preisdifferenz? Wie viele Token und wie viel Zeit hat der Lauf benötigt? Für die Auswertung genügt das in Lab 2 gespeicherte Protokoll.

## Ein Lauf, zwei fachliche Prüfungen

Lesen Sie zuerst das gespeicherte Terminalprotokoll. Falls im Seminar ein zusätzlicher API-Lauf vereinbart ist, starten Sie ihn im Ordner `labs` mit dem vom Trainer bereitgestellten `OPENAI_API_KEY`. Wie Sie den Schlüssel verdeckt eingeben, steht in der [Agentenanleitung](AGENT-LABS.md). Verwenden Sie ausschließlich die synthetischen Artikel des Kurses.

```sh
dotnet run --no-build --project Agent -- compare gpt-6-luna
```

1. Halten Sie die verwendete Modell-ID, den Wortlaut der Frage und die Anzahl der Toolversuche fest. Zum Abschluss brauchen Sie je einen gültigen Beleg für die Tastatur (ID 1) und die Maus (ID 2).
2. Vergleichen Sie den Abschlusstext mit den Belegen. Die Tastatur kostet **49,90 EUR**, die Maus **24,50 EUR**. Die Maus ist damit **25,40 EUR** günstiger. Sind beide Preise belegt und stimmt die Ersparnis, ist der Lauf fachlich bestanden. Bei einem Abbruch notieren Sie den beobachteten Fehler.
3. Lesen Sie für jede API-Runde `Dauer_ms`, `Eingabetokens` und `Ausgabetokens` ab. Bilden Sie getrennte Summen für Eingabe- und Ausgabetoken. Falls die API keinen Wert liefert, tragen Sie „unbekannt“ ein. Lesen Sie die Dauer der gesamten Schleife am Feld `Gesamt_ms` ab.

| Lauf | Modell-ID / Frage | Runden / Toolversuche | Beide Belege? | Berechnung richtig? | Eingabe / Ausgabe (Token) | Gesamt-ms |
|---|---|---|---|---|---|---:|
| A | | | | | | |
| B (optional) | | | | | | |

## Was verraten Zeit und Token?

**Beispielberechnung mit fiktiven Zahlen.** Runde 1 meldet 180 Eingabe- und 36 Ausgabetoken. Runde 2 meldet 290 und 44. Das ergibt **470 Eingabe- und 80 Ausgabetoken**. In der zweiten Runde sendet der Host erneut den Verlauf und die Werkzeugschemata, diesmal zusammen mit den Katalogbelegen. Die API weist den Verbrauch je Anfrage aus. [Chat Completions API](https://developers.openai.com/api/reference/resources/chat/subresources/completions/methods/create)

`Dauer_ms` ist die vom C#-Host gemessene Dauer einer vollständigen HTTP-Modellanfrage einschließlich Netzwerk und Antwortverarbeitung. Der Host misst `Gesamt_ms` vom Ende der Discovery bis zur Abschlussausgabe. Diese Zeit umfasst auch die lokalen Werkzeugaufrufe und die Verarbeitung im Host. `Gesamt_ms` minus Summe aller `Dauer_ms` umfasst mehrere lokale Schritte. Um die Dauer der Katalogabfrage allein zu bestimmen, müssten Sie die Zeit unmittelbar vor und nach `CallToolAsync` erfassen. Im Kurs wartet der Host auf die vollständige Modellantwort. Die Zeit bis zum ersten Token erfasst er dabei nicht.

**Prüffrage.** Angenommen, beide Belege sind richtig und die API formuliert „24,40 EUR günstiger“. Welche Messung deckt den Fehler auf? Weder die Tokenzahl noch die Wartezeit reichen dafür aus. Berechnen Sie die Differenz aus den beiden belegten Preisen und vergleichen Sie sie mit dem Betrag im Abschlusstext.

## Eine Bedingung verändern

Für einen einzelnen zusätzlichen Vergleich können Sie bei identischem Modell die Frage umformulieren. Der Host erwartet weiterhin die IDs 1 und 2.

```sh
dotnet run --no-build --project Agent -- compare gpt-6-luna "Wie viel spare ich bei Artikel 2 gegenüber Artikel 1? Belegen Sie beide Preise."
```

Vergleichen Sie die gewählten Werkzeuge, die verwendeten Belege, das Ergebnis, den Tokenverbrauch und die Laufzeit. Sagt ein einzelner schnellerer Lauf bereits etwas Verlässliches über den neuen Prompt aus? Formulieren Sie einen Folgetest, der Modell, Katalog und Frage bis auf die gewählte Änderung konstant hält. Ein Replay prüft die Zuordnung von Aufrufen ohne API-Zugriff. Ein solcher Versuch gehört als separater Funktionstest ins Protokoll.

Der Trainer kann denselben Fall auf seinem Rechner mit LM Studio demonstrieren. Kennzeichnen Sie diese Messwerte im Protokoll als lokale Vorführung. Laufzeiten der lokalen Demo eignen sich nicht als Sollwert für die OpenAI API.
