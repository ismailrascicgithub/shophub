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
    public async Task<StockReservationResult> ReserveAsync(
        ReserveStockRequest request,
        CancellationToken cancellationToken = default)
    {
        ReservationValidator.Validate(request);

        var existingReservations =
            await dbContext.StockReservations
                .Where(x => x.OrderId == request.OrderId)
                .ToListAsync(cancellationToken);

        if (existingReservations.Count > 0)
        {
            throw new ConflictException(
                "Reservations already exist for this order.");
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
            var stock = stocks[item.ProductId];

            stock.Reserve(item.Quantity);

            var reservation =
                StockReservation.Create(
                    request.OrderId,
                    item.ProductId,
                    item.Quantity);

            dbContext.StockReservations.Add(
                reservation);
        }

        try
        {
            await dbContext.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException(
                "Stock changed during reservation. Retry the operation.");
        }
        catch (DbUpdateException exception)
            when (InventoryDatabaseErrors
                .IsUniqueConstraintViolation(exception))
        {
            throw new ConflictException(
                "A reservation already exists for this order.");
        }

        logger.LogInformation(
            "Stock reserved. OrderId: {OrderId}, ProductCount: {ProductCount}",
            request.OrderId,
            request.Items.Count);

        return StockReservationResult.Success(
            request.OrderId);
    }


    public Task ConfirmAsync(
    Guid orderId,
    CancellationToken cancellationToken = default)
    {
        return TransitionAsync(
            orderId,
            ReservationStatus.Confirmed,
            cancellationToken);
    }

    public Task ReleaseAsync(
        Guid orderId,
        CancellationToken cancellationToken = default)
    {
        return TransitionAsync(
            orderId,
            ReservationStatus.Released,
            cancellationToken);
    }

    private async Task TransitionAsync(
        Guid orderId,
        ReservationStatus targetStatus,
        CancellationToken cancellationToken)
    {
        ReservationValidator.ValidateOrderId(orderId);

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
            return;
        }

        if (reservations.Any(
                x => x.Status != ReservationStatus.Reserved))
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
                    stock.Confirm(reservation.Quantity);
                }
            }
            else
            {
                if (reservation.Release())
                {
                    stock.Release(reservation.Quantity);
                }
            }
        }

        try
        {
            await dbContext.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException(
                "Stock changed during reservation transition. Retry the operation.");
        }

        logger.LogInformation(
            "Stock reservation transitioned. OrderId: {OrderId}, Status: {ReservationStatus}",
            orderId,
            targetStatus);
    }
}