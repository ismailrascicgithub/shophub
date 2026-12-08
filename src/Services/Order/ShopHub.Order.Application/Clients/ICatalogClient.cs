namespace ShopHub.Order.Application.Clients;

public interface ICatalogClient
{
    Task<IReadOnlyDictionary<Guid, CatalogProductResponse>> GetProductsAsync(
        Guid[] productIds, CancellationToken cancellationToken);
}
