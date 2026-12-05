using Microsoft.EntityFrameworkCore;
using ShopHub.Common.Exceptions;
using ShopHub.Inventory.Domain.Entities;
using ShopHub.Inventory.Domain.Enums;
using ShopHub.Inventory.Infrastructure.Persistence;

namespace ShopHub.Inventory.Features.Reservations;

public sealed class ReservationService(
    InventoryDbContext dbContext,
    ILogger<ReservationService> logger)
{
    private const int MaxAttempts = 5;

    public Task<StockReservationResult> ReserveAsync(
        ReserveStockRequest request,
        CancellationToken cancellationToken = default)
    {
        ReservationValidator.Validate(request);

        return ExecuteWithRetryAsync(
            () => ReserveCoreAsync(
                request,
                cancellationToken),
            request.OrderId,
            cancellationToken);
    }

    public async Task ConfirmAsync(
        Guid orderId,
        CancellationToken cancellationToken = default)
    {
        ReservationValidator.ValidateOrderId(orderId);

        await ExecuteWithRetryAsync(
            async () =>
            {
                await TransitionCoreAsync(
                    orderId,
                    ReservationStatus.Confirmed,
                    cancellationToken);

                return true;
            },
            orderId,
            cancellationToken);
    }

    public async Task ReleaseAsync(
        Guid orderId,
        CancellationToken cancellationToken = default)
    {
        ReservationValidator.ValidateOrderId(orderId);

        await ExecuteWithRetryAsync(
            async () =>
            {
                await TransitionCoreAsync(
                    orderId,
                    ReservationStatus.Released,
                    cancellationToken);

                return true;
            },
            orderId,
            cancellationToken);
    }

    private async Task<StockReservationResult>
        ReserveCoreAsync(
            ReserveStockRequest request,
            CancellationToken cancellationToken)
    {
        var existingReservations =
            await dbContext.StockReservations
                .Where(x => x.OrderId == request.OrderId)
                .OrderBy(x => x.ProductId)
                .ToListAsync(cancellationToken);

        if (existingReservations.Count > 0)
        {
            return HandleExistingReservation(
                request,
                existingReservations);
        }

        var productIds = request.Items
            .Select(x => x.ProductId)
            .ToArray();

        var stocks = await dbContext.StockItems
            .Where(x => productIds.Contains(x.ProductId))
            .OrderBy(x => x.ProductId)
            .ToDictionaryAsync(
                x => x.ProductId,
                cancellationToken);

        foreach (var item in request.Items)
        {
            if (!stocks.TryGetValue(
                    item.ProductId,
                    out var stock) ||
                !stock.CanReserve(item.Quantity))
            {
                logger.LogInformation(
                    "Stock reservation rejected. OrderId: {OrderId}, ProductId: {ProductId}",
                    request.OrderId,
                    item.ProductId);

                return StockReservationResult.Rejected(
                    request.OrderId,
                    $"Insufficient stock for product '{item.ProductId}'.");
            }
        }

        foreach (var item in request.Items
                     .OrderBy(x => x.ProductId))
        {
            stocks[item.ProductId]
                .Reserve(item.Quantity);

            dbContext.StockReservations.Add(
                StockReservation.Create(
                    request.OrderId,
                    item.ProductId,
                    item.Quantity));
        }

        await dbContext.SaveChangesAsync(
            cancellationToken);

        logger.LogInformation(
            "Stock reserved. OrderId: {OrderId}, ProductCount: {ProductCount}",
            request.OrderId,
            request.Items.Count);

        return StockReservationResult.Success(
            request.OrderId);
    }

    private StockReservationResult HandleExistingReservation(
        ReserveStockRequest request,
        IReadOnlyCollection<StockReservation> reservations)
    {
        var requestedItems = request.Items
            .ToDictionary(
                x => x.ProductId,
                x => x.Quantity);

        var matches =
            requestedItems.Count == reservations.Count &&
            reservations.All(x =>
                requestedItems.TryGetValue(
                    x.ProductId,
                    out var quantity) &&
                quantity == x.Quantity);

        if (!matches)
        {
            throw new ConflictException(
                "The order already has reservations with different products or quantities.");
        }

        if (reservations.All(
                x => x.Status ==
                    ReservationStatus.Released))
        {
            return StockReservationResult.Rejected(
                request.OrderId,
                "The order's reservations have already been released.");
        }

        if (reservations.All(
                x => x.Status ==
                    ReservationStatus.Reserved) ||
            reservations.All(
                x => x.Status ==
                    ReservationStatus.Confirmed))
        {
            logger.LogInformation(
                "Duplicate stock reservation ignored. OrderId: {OrderId}",
                request.OrderId);

            return StockReservationResult.Success(
                request.OrderId);
        }

        throw new InvalidOperationException(
            "The order has inconsistent reservation states.");
    }

    private async Task TransitionCoreAsync(
        Guid orderId,
        ReservationStatus targetStatus,
        CancellationToken cancellationToken)
    {
        var reservations =
            await dbContext.StockReservations
                .Where(x => x.OrderId == orderId)
                .OrderBy(x => x.ProductId)
                .ToListAsync(cancellationToken);

        if (reservations.Count == 0)
        {
            throw new NotFoundException(
                "Stock reservations for order",
                orderId);
        }

        if (reservations.All(
                x => x.Status == targetStatus))
        {
            logger.LogInformation(
                "Duplicate reservation transition ignored. OrderId: {OrderId}, Status: {ReservationStatus}",
                orderId,
                targetStatus);

            return;
        }

        if (reservations.Any(
                x => x.Status !=
                    ReservationStatus.Reserved))
        {
            throw new ConflictException(
                "The reservations cannot transition to the requested status.");
        }

        var productIds = reservations
            .Select(x => x.ProductId)
            .ToArray();

        var stocks = await dbContext.StockItems
            .Where(x => productIds.Contains(x.ProductId))
            .OrderBy(x => x.ProductId)
            .ToDictionaryAsync(
                x => x.ProductId,
                cancellationToken);

        foreach (var reservation in reservations)
        {
            if (!stocks.TryGetValue(
                    reservation.ProductId,
                    out var stock))
            {
                throw new InvalidOperationException(
                    "Reserved stock item is missing.");
            }

            if (targetStatus ==
                ReservationStatus.Confirmed)
            {
                if (reservation.Confirm())
                {
                    stock.Confirm(
                        reservation.Quantity);
                }
            }
            else
            {
                if (reservation.Release())
                {
                    stock.Release(
                        reservation.Quantity);
                }
            }
        }

        await dbContext.SaveChangesAsync(
            cancellationToken);

        logger.LogInformation(
            "Stock reservation transitioned. OrderId: {OrderId}, Status: {ReservationStatus}",
            orderId,
            targetStatus);
    }

    private async Task<T> ExecuteWithRetryAsync<T>(
        Func<Task<T>> operation,
        Guid orderId,
        CancellationToken cancellationToken)
    {
        for (var attempt = 1;
             attempt <= MaxAttempts;
             attempt++)
        {
            cancellationToken
                .ThrowIfCancellationRequested();

            // Each attempt must read fresh database state.
            dbContext.ChangeTracker.Clear();

            try
            {
                return await operation();
            }
            catch (DbUpdateException exception)
                when (
                    exception is
                        DbUpdateConcurrencyException ||
                    InventoryDatabaseErrors
                        .IsUniqueConstraintViolation(
                            exception))
            {
                dbContext.ChangeTracker.Clear();

                logger.LogWarning(
                    "Inventory concurrency conflict. OrderId: {OrderId}, Attempt: {Attempt}",
                    orderId,
                    attempt);

                if (attempt == MaxAttempts)
                {
                    throw new InventoryConcurrencyException(
                        exception);
                }

                await Task.Delay(
                    TimeSpan.FromMilliseconds(
                        25 * attempt +
                        Random.Shared.Next(10, 50)),
                    cancellationToken);
            }
        }

        throw new InvalidOperationException(
            "Inventory retry loop ended unexpectedly.");
    }
}