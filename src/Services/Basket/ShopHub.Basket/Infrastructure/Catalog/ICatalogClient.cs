namespace ShopHub.Basket.Infrastructure.Catalog;

public interface ICatalogClient
{
    Task<CatalogProductResponse?> GetProductAsync(
        Guid productId,
        CancellationToken cancellationToken = default);
}