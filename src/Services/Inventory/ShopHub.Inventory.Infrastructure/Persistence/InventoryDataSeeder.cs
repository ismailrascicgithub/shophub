using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ShopHub.Inventory.Domain.Entities;

namespace ShopHub.Inventory.Infrastructure.Persistence;

internal static class InventoryDataSeeder
{
    private static readonly int[] InitialQuantities =
    [
        25, 15, 30, 10,
        20, 50, 12, 8,
        35, 25, 40, 18,
        15, 100, 5, 0
    ];

    public static async Task SeedAsync(
        InventoryDbContext dbContext,
        ILogger logger,
        CancellationToken cancellationToken)
    {
        var products = InitialQuantities
            .Select((quantity, index) => new
            {
                ProductId = Guid.Parse(
                    $"20000000-0000-0000-0000-{index + 1:D12}"),

                Quantity = quantity
            })
            .ToArray();

        var productIds = products
            .Select(x => x.ProductId)
            .ToArray();

        var existingProductIds =
            await dbContext.StockItems
                .Where(x =>
                    productIds.Contains(x.ProductId))
                .Select(x => x.ProductId)
                .ToListAsync(cancellationToken);

        var existingIds =
            existingProductIds.ToHashSet();

        var newStocks = products
            .Where(x =>
                !existingIds.Contains(x.ProductId))
            .Select(x => StockItem.Create(
                x.ProductId,
                x.Quantity))
            .ToList();

        if (newStocks.Count == 0)
        {
            logger.LogInformation(
                "Inventory demonstration data already exists");

            return;
        }

        dbContext.StockItems.AddRange(newStocks);

        await dbContext.SaveChangesAsync(
            cancellationToken);

        logger.LogInformation(
            "Seeded {StockCount} demonstration stock items",
            newStocks.Count);
    }
}
