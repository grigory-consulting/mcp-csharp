public sealed record Product(int Id, string Name, decimal PriceEur, string Currency);

public sealed class ProductCatalog
{
    private readonly Dictionary<int, Product> products = new()
    {
        [1] = new Product(1, "Tastatur", 49.90m, "EUR"),
        [2] = new Product(2, "Maus", 24.50m, "EUR"),
        [3] = new Product(3, "Monitor", 199.00m, "EUR")
    };

    public Product? Find(int id) => products.GetValueOrDefault(id);
}
