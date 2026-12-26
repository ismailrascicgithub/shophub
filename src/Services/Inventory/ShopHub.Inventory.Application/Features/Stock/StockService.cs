using ShopHub.Inventory.Application;
using Microsoft.Extensions.Logging;
using ShopHub.Inventory.Domain;
using ShopHub.Inventory.Domain.Entities;
using ShopHub.Inventory.Application.Catalog;

namespace ShopHub.Inventory.Application.Features.Stock;

public sealed class StockService(
    IStockStore store,
    ICatalogAvailability catalogClient,
    ILogger<StockService> logger)
{
    public async Task<StockListResponse> GetAllAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        if (page is < 1 or > 1_000_000)
        {
            throw new StockValidationException(
                "page",
                "Page must be between 1 and 1000000.");
        }

        if (pageSize is < 1 or > 100)
        {
            throw new StockValidationException(
                "pageSize",
                "Page size must be between 1 and 100.");
        }

        var (stocks, totalCount) = await store.ListAsync(page, pageSize, cancellationToken);

        return new StockListResponse(
            stocks.Select(x => x.ToResponse()).ToList(),
            page,
            pageSize,
            totalCount,
            (int)Math.Ceiling(
                totalCount / (double)pageSize));
    }

    public async Task<StockResponse> GetAsync(
        Guid productId,
        CancellationToken cancellationToken)
    {
        var stock = await store.FindAsync(productId, forUpdate: false, cancellationToken);

        if (stock is null)
        {
            throw new StockNotFoundException(
                "Stock item",
                productId);
        }

        return stock.ToResponse();
    }

    public async Task<StockAvailabilityResponse>
        GetAvailabilityAsync(
            Guid productId,
            CancellationToken cancellationToken)
    {
        if (productId == Guid.Empty)
        {
            throw new StockValidationException(
                "productId",
                "Product ID is required.");
        }

        var availableQuantity =
            await store.GetAvailableQuantityAsync(productId, cancellationToken);

        return new StockAvailabilityResponse(
            productId,
            availableQuantity,
            availableQuantity > 0);
    }

    public async Task<StockResponse> UpdateAsync(
        Guid productId,
        UpdateStockRequest request,
        CancellationToken cancellationToken)
    {
        if (productId == Guid.Empty)
        {
            throw new StockValidationException(
                "productId",
                "Product ID is required.");
        }

        if (request.AvailableQuantity < 0 ||
            request.AvailableQuantity >
                StockItem.MaximumStockQuantity)
        {
            throw new StockValidationException(
                "availableQuantity",
                "Available quantity must be between 0 and 1000000.");
        }

        var stock = await store.FindAsync(productId, forUpdate: true, cancellationToken);

        if (stock is null)
        {
            if (request.RowVersion is not null)
            {
                throw new StockConflictException(
                    "Stock item no longer exists.");
            }

            await EnsureProductAvailableAsync(
                productId,
                cancellationToken);

            stock = StockItem.Create(
                productId,
                request.AvailableQuantity);

            store.AddStock(stock);
        }
        else
        {
            ValidateRowVersion(
                stock,
                request.RowVersion);

            if (request.AvailableQuantity >
                stock.AvailableQuantity)
            {
                await EnsureProductAvailableAsync(
                    productId,
                    cancellationToken);
            }

            stock.SetAvailableQuantity(
                request.AvailableQuantity);
        }

        await store.SaveStockAsync(stock, cancellationToken);

        logger.LogInformation(
            "Stock updated. ProductId: {ProductId}, Available: {AvailableQuantity}, Reserved: {ReservedQuantity}",
            stock.ProductId,
            stock.AvailableQuantity,
            stock.ReservedQuantity);

        return stock.ToResponse();
    }

    private async Task EnsureProductAvailableAsync(
        Guid productId,
        CancellationToken cancellationToken)
    {
        var isAvailable =
            await catalogClient.IsProductAvailableAsync(
                productId,
                cancellationToken);

        if (!isAvailable)
        {
            throw new StockRuleException(
                "The selected product is not available in the catalog.");
        }
    }

    private static void ValidateRowVersion(
        StockItem stock,
        string? rowVersion)
    {
        if (string.IsNullOrWhiteSpace(rowVersion))
        {
            throw new StockValidationException(
                "rowVersion",
                "Row version is required when updating existing stock.");
        }

        byte[] expectedVersion;

        try
        {
            expectedVersion =
                Convert.FromBase64String(rowVersion);
        }
        catch (FormatException)
        {
            throw new StockValidationException(
                "rowVersion",
                "Row version must be valid Base64.");
        }

        if (expectedVersion.Length != 8)
        {
            throw new StockValidationException(
                "rowVersion",
                "Row version has an invalid length.");
        }

        if (!stock.RowVersion.SequenceEqual(
                expectedVersion))
        {
            throw new StockConflictException(
                "Stock has changed. Refresh and try again.");
        }
    }
}