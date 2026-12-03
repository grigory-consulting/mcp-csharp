using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol;
using ModelContextProtocol.Server;

[McpServerToolType]
public sealed class ProductTools(ProductCatalog catalog)
{
    [McpServerTool(Name = "get_product", ReadOnly = true)]
    [Description("Liest ein Produkt anhand seiner numerischen ID.")]
    public string GetProduct([Description("Produkt-ID im Katalog")] int id)
    {
        // Aufgabe: Katalog lesen, unbekannte ID als Tool-Fehler behandeln,
        // Treffer mit JsonSerializerOptions.Web serialisieren.
        _ = catalog;
        throw new McpException("Der Produktzugriff ist noch offen.");
    }
}
