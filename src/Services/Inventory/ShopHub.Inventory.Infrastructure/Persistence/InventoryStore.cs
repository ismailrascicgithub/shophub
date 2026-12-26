using ShopHub.Inventory.Application.Features.Stock;
using ShopHub.Inventory.Application.Features.Reservations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ShopHub.Inventory.Domain;
using ShopHub.Inventory.Domain.Entities;

namespace ShopHub.Inventory.Infrastructure.Persistence;

public sealed class InventoryStore(InventoryDbContext dbContext, ILogger<InventoryStore> logger)
    : IStockStore, IReservationStore
{
    private const int MaxAttempts = 5;

    public async Task<(List<StockItem> Items, int TotalCount)> ListAsync(
        int page, int pageSize, CancellationToken cancellationToken)
    {
        var query = dbContext.StockItems.AsNoTracking();
        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query.OrderBy(stock => stock.ProductId)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return (items, totalCount);
    }

    public Task<StockItem?> FindAsync(Guid productId, bool forUpdate, CancellationToken cancellationToken)
    {
        var query = forUpdate ? dbContext.StockItems : dbContext.StockItems.AsNoTracking();
        return query.SingleOrDefaultAsync(stock => stock.ProductId == productId, cancellationToken);
    }

    public async Task<int> GetAvailableQuantityAsync(Guid productId, CancellationToken cancellationToken) =>
        await dbContext.StockItems.AsNoTracking()
            .Where(stock => stock.ProductId == productId)
            .Select(stock => (int?)stock.AvailableQuantity)
            .SingleOrDefaultAsync(cancellationToken) ?? 0;

    public void AddStock(StockItem stock) => dbContext.StockItems.Add(stock);

    public async Task SaveStockAsync(StockItem stock, CancellationToken cancellationToken)
    {
        var entry = dbContext.Entry(stock);
        if (entry.State != EntityState.Added)
        {
            entry.Property(item => item.UpdatedAt).IsModified = true;
        }

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new StockConflictException("Stock was modified by another operation. Refresh and try again.");
        }
        catch (DbUpdateException exception) when (InventoryDatabaseErrors.IsUniqueConstraintViolation(exception))
        {
            throw new StockConflictException("Stock was created by another operation. Refresh and try again.");
        }
    }

    public Task<List<StockReservation>> LoadReservationsAsync(Guid orderId, CancellationToken cancellationToken) =>
        dbContext.StockReservations.Where(reservation => reservation.OrderId == orderId)
            .OrderBy(reservation => reservation.ProductId).ToListAsync(cancellationToken);

    public Task<Dictionary<Guid, StockItem>> LoadStockAsync(Guid[] productIds, CancellationToken cancellationToken) =>
        dbContext.StockItems.Where(stock => productIds.Contains(stock.ProductId))
            .OrderBy(stock => stock.ProductId).ToDictionaryAsync(stock => stock.ProductId, cancellationToken);

    public void AddReservation(StockReservation reservation) => dbContext.StockReservations.Add(reservation);

    public Task SaveReservationsAsync(CancellationToken cancellationToken) =>
        dbContext.SaveChangesAsync(cancellationToken);

    public async Task<T> ExecuteWithRetryAsync<T>(
        Func<Task<T>> operation, Guid orderId, CancellationToken cancellationToken)
    {
        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            dbContext.ChangeTracker.Clear();

            try
            {
                return await operation();
            }
            catch (DbUpdateException exception) when (exception is DbUpdateConcurrencyException ||
                InventoryDatabaseErrors.IsUniqueConstraintViolation(exception))
            {
                dbContext.ChangeTracker.Clear();
                logger.LogWarning("Inventory concurrency conflict. OrderId: {OrderId}, Attempt: {Attempt}", orderId, attempt);
                if (attempt == MaxAttempts)
                {
                    throw new InventoryConcurrencyException(exception);
                }

                await Task.Delay(TimeSpan.FromMilliseconds(25 * attempt + Random.Shared.Next(10, 50)), cancellationToken);
            }
        }

        throw new InvalidOperationException("Inventory retry loop ended unexpectedly.");
    }
}
