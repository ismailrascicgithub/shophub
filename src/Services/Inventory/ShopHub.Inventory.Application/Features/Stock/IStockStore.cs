using ShopHub.Inventory.Domain.Entities;

namespace ShopHub.Inventory.Features.Stock;

public interface IStockStore
{
    Task<(List<StockItem> Items, int TotalCount)> ListAsync(int page, int pageSize, CancellationToken cancellationToken);
    Task<StockItem?> FindAsync(Guid productId, bool forUpdate, CancellationToken cancellationToken);
    Task<int> GetAvailableQuantityAsync(Guid productId, CancellationToken cancellationToken);
    void AddStock(StockItem stock);
    Task SaveStockAsync(StockItem stock, CancellationToken cancellationToken);
}
