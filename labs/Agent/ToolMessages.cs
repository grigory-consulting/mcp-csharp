using System.Text.Json.Nodes;

internal static class ToolMessages
{
    public static JsonObject ForResult(string callId, string content) => new()
    {
        ["role"] = "tool",
        ["tool_call_id"] = callId,
        ["content"] = content
    };
}
