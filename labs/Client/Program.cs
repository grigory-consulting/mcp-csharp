using System.Diagnostics;
using ModelContextProtocol;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

if (args is not (["stdio" or "http", "list" or "resources" or "templates" or "prompts"] or
                 ["stdio" or "http", "get" or "structured" or "read" or "prompt", _] or
                 ["stdio" or "http", "prompt", _, _]))
{
    Console.Error.WriteLine("Aufruf aus labs/: Client -- stdio|http list|get <id>|structured <id>|resources|templates|read <uri>|prompts|prompt <first> [second]");
    return 2;
}

using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
var cancel = timeout.Token;
try
{
    using var activity = new Activity("catalog.client").SetIdFormat(ActivityIdFormat.W3C).Start();
    if (args[0] == "http")
        Console.Error.WriteLine($"Client trace={activity.TraceId}");
    IClientTransport transport = args[0] == "stdio" ? CreateStdio() : CreateHttp();
    await using var client = await McpClient.CreateAsync(transport, cancellationToken: cancel);
    switch (args[1])
    {
        case "list":
            foreach (var tool in await client.ListToolsAsync(cancellationToken: cancel))
            {
                Console.WriteLine($"{tool.Name} inputSchema={tool.JsonSchema.GetRawText()}");
                if (tool.ProtocolTool.OutputSchema is { } schema)
                    Console.WriteLine($"outputSchema={schema.GetRawText()}");
            }
            break;
        case "get":
        case "structured":
            if (!int.TryParse(args[2], out var id))
            {
                Console.Error.WriteLine("Die Produkt-ID muss eine Ganzzahl sein.");
                return 2;
            }
            var result = await client.CallToolAsync("get_product",
                new Dictionary<string, object?> { ["id"] = id }, cancellationToken: cancel);
            if (args[1] == "get" || result.IsError == true)
            {
                foreach (var block in result.Content.OfType<TextContentBlock>())
                    Console.WriteLine(block.Text);
            }
            else if (result.StructuredContent is { } value)
                Console.WriteLine(value.GetRawText());
            else
                throw new InvalidDataException("Das Tool lieferte kein structuredContent.");
            return result.IsError == true ? 1 : 0;
        case "resources":
            var resources = await client.ListResourcesAsync(cancellationToken: cancel);
            Console.WriteLine($"Konkrete Ressourcen: {resources.Count}");
            foreach (var resource in resources)
                Console.WriteLine($"{resource.Name} {resource.Uri}");
            break;
        case "templates":
            foreach (var template in await client.ListResourceTemplatesAsync(cancellationToken: cancel))
                Console.WriteLine($"{template.Name} {template.UriTemplate}");
            break;
        case "read":
            var read = await client.ReadResourceAsync(args[2], cancellationToken: cancel);
            foreach (var resource in read.Contents.OfType<TextResourceContents>())
                Console.WriteLine($"{resource.Uri} {resource.MimeType}\n{resource.Text}");
            break;
        case "prompts":
            foreach (var prompt in await client.ListPromptsAsync(cancellationToken: cancel))
            {
                Console.WriteLine(prompt.Name);
                foreach (var argument in prompt.ProtocolPrompt.Arguments ?? [])
                    Console.WriteLine($"{argument.Name} required={argument.Required} {argument.Description}");
            }
            break;
        case "prompt":
            var arguments = new Dictionary<string, object?> { ["first"] = args[2] };
            if (args.Length == 4) arguments["second"] = args[3];
            var instruction = await client.GetPromptAsync("compare_products", arguments, cancellationToken: cancel);
            foreach (var message in instruction.Messages)
                if (message.Content is TextContentBlock text)
                    Console.WriteLine($"{message.Role}: {text.Text}");
            break;
    }
    return 0;
}
catch (McpProtocolException error)
{
    Console.Error.WriteLine($"JSON-RPC {(int)error.ErrorCode}: {error.Message}");
    return 1;
}
catch (Exception error)
{
    Console.Error.WriteLine(error.GetBaseException().Message);
    return 1;
}

static StdioClientTransport CreateStdio()
{
    var dll = Path.GetFullPath(Environment.GetEnvironmentVariable("MCP_SERVER_DLL")
                              ?? "Server/bin/Debug/net10.0/Server.dll");
    if (!File.Exists(dll))
        throw new FileNotFoundException($"Server-DLL fehlt. Bauen Sie den Server und prüfen Sie den Pfad: {dll}");
    return new StdioClientTransport(new StdioClientTransportOptions
    {
        Name = "Katalog",
        Command = "dotnet",
        Arguments = [dll],
        InheritEnvironmentVariables = false,
        EnvironmentVariables = StdioClientTransportOptions.GetDefaultEnvironmentVariables(),
        StandardErrorLines = line => Console.Error.WriteLine(line)
    });
}

static HttpClientTransport CreateHttp()
{
    var token = Environment.GetEnvironmentVariable("MCP_LAB_TOKEN");
    var headers = new Dictionary<string, string>();
    if (!string.IsNullOrWhiteSpace(token))
        headers["Authorization"] = $"Bearer {token}";
    return new HttpClientTransport(new HttpClientTransportOptions
    {
        Endpoint = new Uri("http://127.0.0.1:5088/mcp"),
        TransportMode = HttpTransportMode.StreamableHttp,
        AdditionalHeaders = headers
    });
}
