using System.Text.Json;
using System.Text.Json.Nodes;

// Ein festes Modellskript fordert dieselben MCP-Werkzeuge an wie der Live-Host.
// Die Resultate kommen bei jedem Replay aus dem gestarteten C#-Katalogserver.
internal static class Replay
{
    public static JsonObject Next(JsonArray messages)
    {
        var calls = messages.OfType<JsonObject>().Where(m => (string?)m["role"] == "tool").ToList();
        if (calls.Count == 0)
            return new JsonObject { ["role"] = "assistant", ["tool_calls"] = new JsonArray(Request("a", 1), Request("b", 2)) };

        // Reihenfolge und Zuordnung der Toolresultate sind sichtbar testbar.
        if (calls.Count != 2 || (string?)calls[0]["tool_call_id"] != "a" || (string?)calls[1]["tool_call_id"] != "b")
            throw new InvalidDataException("Fehlerhafte Zuordnung von Aufruf und Ergebnis.");
        var left = JsonNode.Parse((string)calls[0]["content"]!)!;
        var right = JsonNode.Parse((string)calls[1]["content"]!)!;
        var difference = Math.Abs((decimal)left["priceEur"]! - (decimal)right["priceEur"]!);
        return new JsonObject
        {
            ["role"] = "assistant",
            ["content"] = $"{left["name"]}: {left["priceEur"]} EUR, {right["name"]}: {right["priceEur"]} EUR. Differenz: {difference:F2} EUR."
        };
    }

    private static JsonObject Request(string callId, int id) => new()
    {
        ["id"] = callId, ["type"] = "function",
        ["function"] = new JsonObject { ["name"] = "get_product", ["arguments"] = JsonSerializer.Serialize(new { id }) }
    };
}
