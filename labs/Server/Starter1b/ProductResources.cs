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
        // Aufgabe 1b: Produkt nachschlagen und bei unbekannter ID InvalidParams melden.
        // Liefern Sie URI, MIME-Typ und die JSON-Textdarstellung des Datensatzes.
        _ = catalog;
        throw new McpProtocolException("Der URI-Zugriff ist noch offen.", McpErrorCode.InvalidParams);
    }
}
