using System.ComponentModel;
using System.Diagnostics;
using ModelContextProtocol;
using ModelContextProtocol.Server;

[McpServerToolType]
public sealed class ProductTools(ProductCatalog catalog, ILogger<ProductTools> logger)
{
    [McpServerTool(Name = "get_product", ReadOnly = true, Destructive = false,
        Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Liest Name und Preis eines einzelnen Katalogprodukts anhand seiner numerischen ID.")]
    public Product GetProduct([Description("Produkt-ID im Katalog, z. B. 1")] int id)
    {
        using var activity = new Activity("catalog.get_product").Start();
        var product = catalog.Find(id);
        logger.LogInformation("get_product id={Id} treffer={Found} trace={TraceId}",
            id, product is not null, activity.TraceId);
        if (product is null)
            throw new McpException($"Kein Produkt mit ID {id}.");
        return product;
    }
}
