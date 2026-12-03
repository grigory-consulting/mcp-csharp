using System.Diagnostics;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;

internal sealed class ChatModel : IDisposable
{
    private readonly HttpClient http;
    private readonly bool localDemo;
    public string Provider => localDemo ? "LM Studio (Trainerdemo)" : "OpenAI";

    public static ChatModel OpenAI()
    {
        var key = Environment.GetEnvironmentVariable("OPENAI_API_KEY");
        if (string.IsNullOrWhiteSpace(key))
            throw new InvalidOperationException("Setzen Sie OPENAI_API_KEY im Agententerminal auf den ausgegebenen Schlüssel.");
        return new ChatModel(new Uri("https://api.openai.com/v1/"), key, localDemo: false);
    }

    public static ChatModel LocalTrainerDemo()
    {
        var endpoint = Environment.GetEnvironmentVariable("LM_STUDIO_BASE_URL") ?? "http://127.0.0.1:1234/v1";
        if (!Uri.TryCreate(endpoint.TrimEnd('/') + "/", UriKind.Absolute, out var address) ||
            !address.IsLoopback || address.Scheme is not ("http" or "https") ||
            address.UserInfo.Length != 0 || address.Query.Length != 0 || address.Fragment.Length != 0 ||
            address.AbsolutePath != "/v1/")
            throw new ArgumentException("LM_STUDIO_BASE_URL muss eine Loopback-Adresse mit dem Pfad /v1 sein.");
        return new ChatModel(address, Environment.GetEnvironmentVariable("LM_STUDIO_API_TOKEN"), localDemo: true);
    }

    private ChatModel(Uri address, string? token, bool localDemo)
    {
        this.localDemo = localDemo;
        if (token is not null && token.Any(c => c <= ' ' || c > '~'))
            throw new ArgumentException("Das API-Token enthält Leerzeichen oder ungültige Zeichen.");
        http = new HttpClient(new HttpClientHandler { UseProxy = !localDemo, AllowAutoRedirect = false })
        {
            BaseAddress = address, Timeout = TimeSpan.FromMinutes(3)
        };
        if (!string.IsNullOrEmpty(token))
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    public async Task<IEnumerable<string>> ModelIds(CancellationToken cancel)
    {
        using var response = await http.GetAsync("models", cancel);
        await CheckStatus(response, cancel);
        var result = await response.Content.ReadFromJsonAsync<JsonObject>(cancellationToken: cancel);
        var rows = result?["data"]?.AsArray() ?? throw new InvalidDataException("Die Modellliste enthält kein data-Feld.");
        return rows.Select(row => (string?)row?["id"] ?? throw new InvalidDataException("Modell ohne ID.")).ToList();
    }

    public async Task<JsonObject> Chat(string model, JsonArray messages, JsonArray tools, int round, CancellationToken cancel)
    {
        var watch = Stopwatch.StartNew();
        var request = new Dictionary<string, object?>
        {
            ["model"] = model, ["messages"] = messages, ["tools"] = tools, ["stream"] = false,
            [localDemo ? "max_tokens" : "max_completion_tokens"] = 1024
        };
        if (localDemo) request["temperature"] = 0;
        // Bei GPT-6 Luna unterstützt Chat Completions Function Calling mit deaktiviertem Reasoning.
        else if (model == "gpt-6-luna" || model.StartsWith("gpt-6-luna-", StringComparison.Ordinal))
            request["reasoning_effort"] = "none";
        using var response = await http.PostAsJsonAsync("chat/completions", request, cancel);
        await CheckStatus(response, cancel);
        var result = await response.Content.ReadFromJsonAsync<JsonObject>(cancellationToken: cancel);
        var choice = result?["choices"]?.AsArray().FirstOrDefault();
        if ((string?)choice?["finish_reason"] == "length")
            throw new InvalidDataException("Generierung am Tokenlimit beendet. Prüfen Sie Modell, Prompt und Ausgabelimit.");
        var message = choice?["message"]?.AsObject() ?? throw new InvalidDataException("Antwort enthält keine Assistant-Nachricht.");
        Console.WriteLine($"Modellrunde={round} Dauer_ms={watch.ElapsedMilliseconds} Eingabetokens={result?["usage"]?["prompt_tokens"]} Ausgabetokens={result?["usage"]?["completion_tokens"]}");
        // Die nächste Anfrage enthält die Assistant-Nachricht und die zugehörigen Toolrückgaben.
        var assistant = new JsonObject { ["role"] = "assistant", ["content"] = message["content"]?.DeepClone() };
        if (message["tool_calls"] is JsonArray calls) assistant["tool_calls"] = calls.DeepClone();
        return assistant;
    }

    private async Task CheckStatus(HttpResponseMessage response, CancellationToken cancel)
    {
        if (response.IsSuccessStatusCode) return;
        string hint = (int)response.StatusCode switch
        {
            401 => localDemo ? "Prüfen Sie LM_STUDIO_API_TOKEN." : "Prüfen Sie den Schlüssel in OPENAI_API_KEY.",
            403 => "Prüfen Sie die Berechtigungen für diesen Endpunkt und das Modell.",
            404 => "Prüfen Sie die Modell-ID und den Modellzugriff.",
            429 when !localDemo => await OpenAiLimitHint(response, cancel),
            429 => "Warten Sie kurz und prüfen Sie die Auslastung des lokalen Modellservers.",
            _ => "Prüfen Sie den Endpunkt und die Anfrageparameter."
        };
        throw new HttpRequestException($"{Provider} meldet HTTP {(int)response.StatusCode}. {hint}");
    }

    private static async Task<string> OpenAiLimitHint(HttpResponseMessage response, CancellationToken cancel)
    {
        // Nur bekannte Fehlercodes auswerten. Anbietertexte können Anfrage- oder Schlüsseldetails enthalten.
        try
        {
            var body = await response.Content.ReadFromJsonAsync<JsonNode>(cancellationToken: cancel);
            if (body is JsonObject envelope && envelope["error"] is JsonObject error)
            {
                foreach (var field in new[] { "code", "type" })
                {
                    if (error[field] is not JsonValue value || !value.TryGetValue<string>(out var code)) continue;
                    if (code == "insufficient_quota")
                        return "Das API-Kontingent ist ausgeschöpft. Lassen Sie den Trainer Projektbudget und Abrechnung prüfen.";
                    if (code == "rate_limit_exceeded")
                    {
                        var retry = response.Headers.RetryAfter;
                        if (retry?.Delta is TimeSpan delay)
                            return $"Anfragelimit erreicht. Erneuter Versuch nach {Math.Ceiling(delay.TotalSeconds)} Sekunden.";
                        if (retry?.Date is DateTimeOffset date)
                            return $"Anfragelimit erreicht. Erneuter Versuch ab {date:O}.";
                        return "Anfragelimit erreicht. Warten Sie vor dem nächsten Versuch.";
                    }
                }
            }
        }
        catch (JsonException) { }
        return "Prüfen Sie mit dem Trainer das Projektkontingent und das Anfragelimit.";
    }

    public void Dispose() => http.Dispose();
}
