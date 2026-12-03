var builder = Host.CreateApplicationBuilder();
// stdout ist für MCP reserviert. Die Konsole protokolliert auf stderr.
builder.Logging.ClearProviders();
builder.Logging.AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace);
builder.Services.AddSingleton<ProductCatalog>();
var mcp = builder.Services.AddMcpServer().WithStdioServerTransport().WithTools<ProductTools>();
// Aufgabe 1b: Aktivieren Sie die beiden Registrierungen.
// mcp.WithResources<ProductResources>();
// mcp.WithPrompts<ProductPrompts>().WithRequestFilters(ProductPromptValidation.Configure);
await builder.Build().RunAsync();
