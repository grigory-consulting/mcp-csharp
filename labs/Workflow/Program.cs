using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

var json = new JsonSerializerOptions(JsonSerializerDefaults.Web) { WriteIndented = true };
var de = CultureInfo.GetCultureInfo("de-DE");
try
{
    if (args is ["capture", var directory, var argument] && int.TryParse(argument, out int id) && id > 0)
    {
        var path = Path.GetFullPath(directory);
        Directory.CreateDirectory(path);
        // Am Arbeitsplatz werden alle Befehle im Verzeichnis labs ausgeführt.
        var server = Path.GetFullPath("Server/bin/Debug/net10.0/Server.dll");
        if (!File.Exists(server)) throw new FileNotFoundException("Bitte im Verzeichnis labs starten und Server im Debug-Profil bauen.");
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var transport = new StdioClientTransport(new()
        {
            Name = "workflow-katalog",
            Command = "dotnet",
            Arguments = [server],
            InheritEnvironmentVariables = false,
            EnvironmentVariables = StdioClientTransportOptions.GetDefaultEnvironmentVariables()
        });
        await using var client = await McpClient.CreateAsync(transport, cancellationToken: timeout.Token);
        var result = await client.CallToolAsync("get_product", new Dictionary<string, object?> { ["id"] = id }, cancellationToken: timeout.Token);
        if (result.IsError == true) throw new InvalidDataException($"Katalogaufruf für ID {id} fehlgeschlagen.");
        var text = result.Content.OfType<TextContentBlock>().Single().Text;
        var product = JsonSerializer.Deserialize<Product>(text, json);
        Check(product, id);
        var evidence = new Evidence(1, "get_product", DateTimeOffset.UtcNow, product!);
        var target = Path.Combine(path, $"produkt-{id}.json");
        var temporary = Path.Combine(path, $".{Guid.NewGuid():N}.tmp");
        try
        {
            await File.WriteAllTextAsync(temporary, JsonSerializer.Serialize(evidence, json));
            File.Move(temporary, target, overwrite: false);
        }
        finally { File.Delete(temporary); }
        Console.WriteLine($"Beleg geschrieben: {target}");
    }
    else if (args is ["resume", var state])
    {
        var first = Load(state, 1);
        var second = Load(state, 2);
        var difference = PriceComparison.Difference(first.PriceEur, second.PriceEur);
        Console.WriteLine($"{first.Name} {first.PriceEur.ToString("F2", de)} EUR | {second.Name} {second.PriceEur.ToString("F2", de)} EUR");
        Console.WriteLine($"Preisdifferenz: {difference.ToString("F2", de)} EUR");
    }
    else throw new ArgumentException("Aufruf aus labs: capture <Laufordner> <Produkt-ID> oder resume <Laufordner>");
    return 0;
}
catch (Exception error)
{
    Console.Error.WriteLine(error.Message);
    return 1;
}

Product Load(string directory, int expectedId)
{
    var file = Path.Combine(directory, $"produkt-{expectedId}.json");
    if (!File.Exists(file)) throw new InvalidDataException($"Beleg für ID {expectedId} fehlt. Zuerst capture ausführen.");
    var evidence = JsonSerializer.Deserialize<Evidence>(File.ReadAllText(file), json);
    if (evidence is not { Schema: 1, Source: "get_product" } || evidence.At == default)
        throw new InvalidDataException("Belegversion, Herkunft oder Zeitstempel ungültig.");
    Check(evidence.Product, expectedId);
    return evidence.Product;
}
static void Check(Product? product, int expectedId)
{
    if (product is null || product.Id != expectedId || product.Currency != "EUR" || product.PriceEur < 0 || string.IsNullOrWhiteSpace(product.Name))
        throw new InvalidDataException($"Ungültiger Katalogbeleg für ID {expectedId}.");
}
record Product(
    [property: JsonRequired] int Id,
    [property: JsonRequired] string Name,
    [property: JsonRequired] decimal PriceEur,
    [property: JsonRequired] string Currency);
record Evidence(int Schema, string Source, DateTimeOffset At, Product Product);
