var builder = Host.CreateApplicationBuilder();
// stdout ist für MCP reserviert. Die Konsole protokolliert auf stderr.
builder.Logging.ClearProviders();
builder.Logging.AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace);
builder.Services.AddSingleton<ProductCatalog>();
builder.Services.AddMcpServer().WithStdioServerTransport().WithTools<ProductTools>();
await builder.Build().RunAsync();
