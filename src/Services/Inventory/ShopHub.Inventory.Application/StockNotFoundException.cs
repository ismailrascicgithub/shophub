namespace ShopHub.Inventory;

public sealed class StockNotFoundException(string resource, Guid resourceId) : Exception
{
    public string Resource { get; } = resource;
    public Guid ResourceId { get; } = resourceId;
}
