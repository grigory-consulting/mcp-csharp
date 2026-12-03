using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

[McpServerResourceType]
public sealed class ProductResources(ProductCatalog catalog)
{
    [McpServerResource(UriTemplate = "catalog://products/{id}", Name = "product", MimeType = "application/json")]
    [Description("Der Katalogdatensatz unter der angegebenen Produkt-ID.")]
    public TextResourceContents ReadProduct(int id)
    {
        var product = catalog.Find(id) ?? throw new McpProtocolException(
            $"Kein Produkt unter catalog://products/{id}.", McpErrorCode.InvalidParams);
        return new TextResourceContents
        {
            Uri = $"catalog://products/{id}",
            MimeType = "application/json",
            Text = JsonSerializer.Serialize(product, JsonSerializerOptions.Web)
        };
    }
}
