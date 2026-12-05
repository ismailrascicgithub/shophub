using Microsoft.EntityFrameworkCore;
using ShopHub.Common.Exceptions;
using ShopHub.Inventory.Domain.Entities;
using ShopHub.Inventory.Infrastructure.Catalog;
using ShopHub.Inventory.Infrastructure.Persistence;

namespace ShopHub.Inventory.Features.Stock;

public sealed class StockService(
    InventoryDbContext dbContext,
    CatalogClient catalogClient,
    ILogger<StockService> logger)
{
    public async Task<StockListResponse> GetAllAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        if (page is < 1 or > 1_000_000)
        {
            throw new RequestValidationException(
                "page",
                "Page must be between 1 and 1000000.");
        }

        if (pageSize is < 1 or > 100)
        {
            throw new RequestValidationException(
                "pageSize",
                "Page size must be between 1 and 100.");
        }

        var query = dbContext.StockItems
            .AsNoTracking();

        var totalCount = await query.CountAsync(
            cancellationToken);

        var stocks = await query
            .OrderBy(x => x.ProductId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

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
        var stock = await dbContext.StockItems
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.ProductId == productId,
                cancellationToken);

        if (stock is null)
        {
            throw new NotFoundException(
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
            throw new RequestValidationException(
                "productId",
                "Product ID is required.");
        }

        var availableQuantity =
            await dbContext.StockItems
                .AsNoTracking()
                .Where(x => x.ProductId == productId)
                .Select(x => (int?)x.AvailableQuantity)
                .SingleOrDefaultAsync(
                    cancellationToken)
            ?? 0;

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
            throw new RequestValidationException(
                "productId",
                "Product ID is required.");
        }

        if (request.AvailableQuantity < 0 ||
            request.AvailableQuantity >
                StockItem.MaximumStockQuantity)
        {
            throw new RequestValidationException(
                "availableQuantity",
                "Available quantity must be between 0 and 1000000.");
        }

        var stock = await dbContext.StockItems
            .SingleOrDefaultAsync(
                x => x.ProductId == productId,
                cancellationToken);

        if (stock is null)
        {
            if (request.RowVersion is not null)
            {
                throw new ConflictException(
                    "Stock item no longer exists.");
            }

            await EnsureProductAvailableAsync(
                productId,
                cancellationToken);

            stock = StockItem.Create(
                productId,
                request.AvailableQuantity);

            dbContext.StockItems.Add(stock);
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

            dbContext.Entry(stock)
                .Property(x => x.UpdatedAt)
                .IsModified = true;
        }

        try
        {
            await dbContext.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException(
                "Stock was modified by another operation. Refresh and try again.");
        }
        catch (DbUpdateException exception)
            when (InventoryDatabaseErrors
                .IsUniqueConstraintViolation(exception))
        {
            throw new ConflictException(
                "Stock was created by another operation. Refresh and try again.");
        }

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
            throw new BusinessRuleException(
                "The selected product is not available in the catalog.");
        }
    }

    private static void ValidateRowVersion(
        StockItem stock,
        string? rowVersion)
    {
        if (string.IsNullOrWhiteSpace(rowVersion))
        {
            throw new RequestValidationException(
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
            throw new RequestValidationException(
                "rowVersion",
                "Row version must be valid Base64.");
        }

        if (expectedVersion.Length != 8)
        {
            throw new RequestValidationException(
                "rowVersion",
                "Row version has an invalid length.");
        }

        if (!stock.RowVersion.SequenceEqual(
                expectedVersion))
        {
            throw new ConflictException(
                "Stock has changed. Refresh and try again.");
        }
    }
}