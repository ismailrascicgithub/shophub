namespace ShopHub.Basket.Application.Catalog;

public interface ICatalogClient
{
    Task<CatalogProductResponse?> GetProductAsync(
        Guid productId,
        CancellationToken cancellationToken = default);
}