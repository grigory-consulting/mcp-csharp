using System.Net;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging.Console;
using ModelContextProtocol.AspNetCore;

if (args.Length == 0)
{
    var builder = Host.CreateApplicationBuilder();
    // stdout gehört dem MCP-Protokoll. Diagnosemeldungen laufen über stderr.
    builder.Logging.ClearProviders();
    builder.Logging.AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace);
    builder.Services.AddSingleton<ProductCatalog>();
    builder.Services.AddMcpServer().WithStdioServerTransport().WithTools<ProductTools>()
        .WithResources<ProductResources>()
        .WithPrompts<ProductPrompts>()
        .WithRequestFilters(ProductPromptValidation.Configure);
    await builder.Build().RunAsync();
    return;
}

if (args is not ["--http"])
    throw new ArgumentException("Start ohne Argument für stdio oder mit --http.");

var token = Environment.GetEnvironmentVariable("MCP_LAB_TOKEN");
if (string.IsNullOrWhiteSpace(token))
    throw new InvalidOperationException("Setzen Sie MCP_LAB_TOKEN vor dem HTTP-Start.");

var expected = Encoding.UTF8.GetBytes($"Bearer {token}");
var web = WebApplication.CreateBuilder();
web.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, 5088));
web.Services.AddSingleton<ProductCatalog>();
web.Services.AddMcpServer()
    .WithHttpTransport(options => options.SessionMode = HttpServerSessionMode.Stateless)
    .WithTools<ProductTools>()
    .WithResources<ProductResources>()
    .WithPrompts<ProductPrompts>()
    .WithRequestFilters(ProductPromptValidation.Configure);

var app = web.Build();
app.Use(async (context, next) =>
{
    var origin = context.Request.Headers.Origin.ToString();
    if (origin.Length > 0 && origin != "http://127.0.0.1:5088")
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return;
    }

    var actual = Encoding.UTF8.GetBytes(context.Request.Headers.Authorization.ToString());
    if (!CryptographicOperations.FixedTimeEquals(actual, expected))
    {
        context.Response.Headers.WWWAuthenticate = "Bearer";
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return;
    }
    await next(context);
});

app.MapMcp("/mcp");
await app.RunAsync();
