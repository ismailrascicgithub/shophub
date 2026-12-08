namespace ShopHub.Inventory.Application.Catalog;

public interface ICatalogAvailability
{
    Task<bool> IsProductAvailableAsync(Guid productId, CancellationToken cancellationToken);
}
