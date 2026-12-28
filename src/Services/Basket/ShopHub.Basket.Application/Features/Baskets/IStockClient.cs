namespace ShopHub.Basket.Application.Features.Baskets;

public interface IStockClient
{
    Task<int> GetAvailableAsync(Guid productId, CancellationToken cancellationToken);
}

public sealed class StockUnavailableException(Exception inner)
    : Exception("Unable to verify stock. Please try again.", inner);
