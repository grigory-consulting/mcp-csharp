using System.Text.Json.Nodes;

internal static class ToolMessages
{
    // Bilden Sie die Chat-Completions-Nachricht für das Ergebnis eines Tool-Aufrufs.
    public static JsonObject ForResult(string callId, string content)
    {
        throw new NotImplementedException("Ordnen Sie dem Ergebnis die ID des angeforderten Aufrufs zu.");
    }
}
