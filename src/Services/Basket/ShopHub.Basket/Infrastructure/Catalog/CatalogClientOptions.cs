namespace ShopHub.Basket.Infrastructure.Catalog;

public sealed class CatalogClientOptions
{
    public const string SectionName = "Services:Catalog";

    public string BaseUrl { get; set; } = string.Empty;

    public int TimeoutSeconds { get; set; } = 5;
}