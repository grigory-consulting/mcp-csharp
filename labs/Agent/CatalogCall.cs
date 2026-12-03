using System.Text.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

internal static class CatalogCall
{
    public static async Task<string> Execute(McpClient client, JsonObject call, Dictionary<int, string> evidence, CancellationToken cancel)
    {
        var function = call["function"];
        if ((string?)call["type"] != "function" || (string?)function?["name"] != "get_product")
            return Error("Dieses Werkzeug ist im Katalogvergleich nicht freigegeben.");

        int id;
        try
        {
            var arguments = JsonNode.Parse((string?)function?["arguments"] ?? "{}") as JsonObject;
            if (arguments is not { Count: 1 } || arguments["id"] is not JsonValue value ||
                !value.TryGetValue(out id) || id <= 0)
                return Error("get_product erwartet eine positive ganzzahlige id.");
        }
        catch (JsonException) { return Error("arguments enthält ungültiges JSON."); }

        var result = await client.CallToolAsync("get_product", new Dictionary<string, object?> { ["id"] = id }, cancellationToken: cancel);
        string content = string.Join("\n", result.Content.OfType<TextContentBlock>().Select(block => block.Text));
        if (result.IsError == true) return Error(content);
        var product = JsonNode.Parse(content);
        if ((int?)product?["id"] != id || string.IsNullOrWhiteSpace((string?)product?["name"]) ||
            (decimal?)product?["priceEur"] is null || (string?)product?["currency"] != "EUR")
            throw new InvalidDataException("Unerwarteter Katalogdatensatz. Prüfen Sie den Serververtrag.");
        evidence[id] = content;
        return content;
    }

    private static string Error(string message) => new JsonObject { ["error"] = message }.ToJsonString();
}
