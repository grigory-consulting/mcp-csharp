using System.ComponentModel;
using System.Globalization;
using ModelContextProtocol;
using ModelContextProtocol.Server;

[McpServerPromptType]
public sealed class ProductPrompts
{
    [McpServerPrompt(Name = "compare_products")]
    [Description("Erzeugt eine Vergleichsanweisung für zwei Produkt-IDs.")]
    public static string CompareProducts(
        [Description("Erste Produkt-ID, z. B. 1")] string first,
        [Description("Zweite Produkt-ID, z. B. 2")] string second)
    {
        if (!int.TryParse(first, NumberStyles.None, CultureInfo.InvariantCulture, out var a) || a < 1 ||
            !int.TryParse(second, NumberStyles.None, CultureInfo.InvariantCulture, out var b) || b < 1)
            throw new McpProtocolException("first und second müssen positive Produkt-IDs sein.", McpErrorCode.InvalidParams);

        return $"Lies die Katalogprodukte mit den IDs {a} und {b}. " +
            "Vergleiche ihre Preise in EUR und nenne für jeden Preis die zugehörige Produkt-ID.";
    }
}
