namespace ShopHub.Inventory.Application;

public sealed class StockNotFoundException(string resource, Guid resourceId) : Exception
{
    public string Resource { get; } = resource;
    public Guid ResourceId { get; } = resourceId;
}
