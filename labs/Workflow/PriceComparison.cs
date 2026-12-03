internal static class PriceComparison
{
    public static decimal Difference(decimal first, decimal second) =>
        Math.Abs(first - second);
}
