using ShopHub.Inventory.Domain.Entities;

namespace ShopHub.Inventory.Application.Features.Stock;

internal static class StockMapping
{
    public static StockResponse ToResponse(
        this StockItem stock)
    {
        return new StockResponse(
            stock.Id,
            stock.ProductId,
            stock.AvailableQuantity,
            stock.ReservedQuantity,
            stock.TotalQuantity,
            stock.CreatedAt,
            stock.UpdatedAt,
            Convert.ToBase64String(stock.RowVersion));
    }
}