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
        // Aufgabe 1b: Prüfen Sie beide IDs und setzen Sie sie in eine Vergleichsanweisung ein.
        throw new McpProtocolException("Die Vergleichsvorlage ist noch offen.", McpErrorCode.InvalidParams);
    }
}
