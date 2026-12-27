using ShopHub.Inventory.Application.Features.Reservations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using ShopHub.Inventory.Domain;
using ShopHub.Inventory.Domain.Entities;
using ShopHub.Inventory.Domain.Enums;
using ShopHub.Inventory.Infrastructure.Persistence;
using Xunit;

namespace ShopHub.Inventory.IntegrationTests;

public sealed class ReservationTests(
    InventoryDatabaseFixture fixture)
    : IClassFixture<InventoryDatabaseFixture>
{
    [Fact]
    public async Task Reserve_ShouldMoveAvailableStockToReserved()
    {
        var productId = await CreateStockAsync(10);

        var orderId = Guid.NewGuid();

        var result = await ReserveAsync(
            orderId,
            new ReservationLine(productId, 3));

        Assert.True(result.Succeeded);

        var stock = await GetStockAsync(productId);

        Assert.Equal(7, stock.AvailableQuantity);

        Assert.Equal(3, stock.ReservedQuantity);

        Assert.Equal(10, stock.TotalQuantity);

        await using var context =
            fixture.CreateContext();

        var reservation =
            await context.StockReservations
                .SingleAsync(x =>
                    x.OrderId == orderId);

        Assert.Equal(
            ReservationStatus.Reserved,
            reservation.Status);

        Assert.Equal(3, reservation.Quantity);
    }

    [Fact]
    public async Task Reserve_ShouldRejectInsufficientStock()
    {
        var productId = await CreateStockAsync(2);

        var orderId = Guid.NewGuid();

        var result = await ReserveAsync(
            orderId,
            new ReservationLine(productId, 3));

        Assert.False(result.Succeeded);

        var stock = await GetStockAsync(productId);

        Assert.Equal(2, stock.AvailableQuantity);

        Assert.Equal(0, stock.ReservedQuantity);

        await using var context =
            fixture.CreateContext();

        Assert.False(
            await context.StockReservations
                .AnyAsync(x =>
                    x.OrderId == orderId));
    }

    [Fact]
    public async Task Reserve_ShouldBeAtomicForMultipleProducts()
    {
        var firstProduct = await CreateStockAsync(10);

        var secondProduct = await CreateStockAsync(1);

        var orderId = Guid.NewGuid();

        var result = await ReserveAsync(
            orderId,
            new ReservationLine(firstProduct, 3),
            new ReservationLine(secondProduct, 2));

        Assert.False(result.Succeeded);

        var firstStock =
            await GetStockAsync(firstProduct);

        var secondStock =
            await GetStockAsync(secondProduct);

        Assert.Equal(10, firstStock.AvailableQuantity);

        Assert.Equal(0, firstStock.ReservedQuantity);

        Assert.Equal(1, secondStock.AvailableQuantity);

        Assert.Equal(0, secondStock.ReservedQuantity);

        await using var context =
            fixture.CreateContext();

        Assert.False(
            await context.StockReservations
                .AnyAsync(x =>
                    x.OrderId == orderId));
    }

    [Fact]
    public async Task Reserve_ShouldBeIdempotent()
    {
        var productId = await CreateStockAsync(10);

        var orderId = Guid.NewGuid();

        var line = new ReservationLine(
            productId,
            3);

        var firstResult = await ReserveAsync(
            orderId,
            line);

        var secondResult = await ReserveAsync(
            orderId,
            line);

        Assert.True(firstResult.Succeeded);

        Assert.True(secondResult.Succeeded);

        var stock = await GetStockAsync(productId);

        Assert.Equal(7, stock.AvailableQuantity);

        Assert.Equal(3, stock.ReservedQuantity);

        await using var context =
            fixture.CreateContext();

        Assert.Equal(
            1,
            await context.StockReservations
                .CountAsync(x =>
                    x.OrderId == orderId));
    }

    [Fact]
    public async Task Reserve_ShouldRejectChangedPayload()
    {
        var productId = await CreateStockAsync(10);

        var orderId = Guid.NewGuid();

        await ReserveAsync(
            orderId,
            new ReservationLine(productId, 3));

        await Assert.ThrowsAsync<StockConflictException>(
            async () =>
            {
                await ReserveAsync(
                    orderId,
                    new ReservationLine(
                        productId,
                        4));
            });

        var stock = await GetStockAsync(productId);

        Assert.Equal(7, stock.AvailableQuantity);

        Assert.Equal(3, stock.ReservedQuantity);
    }

    [Fact]
    public async Task Confirm_ShouldRemoveReservedStockOnlyOnce()
    {
        var productId = await CreateStockAsync(10);

        var orderId = Guid.NewGuid();

        await ReserveAsync(
            orderId,
            new ReservationLine(productId, 3));

        await ConfirmAsync(orderId);

        await ConfirmAsync(orderId);

        var stock = await GetStockAsync(productId);

        Assert.Equal(7, stock.AvailableQuantity);

        Assert.Equal(0, stock.ReservedQuantity);

        Assert.Equal(7, stock.TotalQuantity);

        await using var context =
            fixture.CreateContext();

        var reservation =
            await context.StockReservations
                .SingleAsync(x =>
                    x.OrderId == orderId);

        Assert.Equal(
            ReservationStatus.Confirmed,
            reservation.Status);
    }

    [Fact]
    public async Task Release_ShouldRestoreAvailableStockOnlyOnce()
    {
        var productId = await CreateStockAsync(10);

        var orderId = Guid.NewGuid();

        await ReserveAsync(
            orderId,
            new ReservationLine(productId, 3));

        await ReleaseAsync(orderId);

        await ReleaseAsync(orderId);

        var stock = await GetStockAsync(productId);

        Assert.Equal(10, stock.AvailableQuantity);

        Assert.Equal(0, stock.ReservedQuantity);

        await using var context =
            fixture.CreateContext();

        var reservation =
            await context.StockReservations
                .SingleAsync(x =>
                    x.OrderId == orderId);

        Assert.Equal(
            ReservationStatus.Released,
            reservation.Status);
    }

    [Fact]
    public async Task Release_ShouldRejectConfirmedReservation()
    {
        var productId = await CreateStockAsync(10);

        var orderId = Guid.NewGuid();

        await ReserveAsync(
            orderId,
            new ReservationLine(productId, 3));

        await ConfirmAsync(orderId);

        await Assert.ThrowsAsync<StockConflictException>(
            () => ReleaseAsync(orderId));

        var stock = await GetStockAsync(productId);

        Assert.Equal(7, stock.AvailableQuantity);

        Assert.Equal(0, stock.ReservedQuantity);
    }

    [Fact]
    public async Task Confirm_ShouldRejectReleasedReservation()
    {
        var productId = await CreateStockAsync(10);

        var orderId = Guid.NewGuid();

        await ReserveAsync(
            orderId,
            new ReservationLine(productId, 3));

        await ReleaseAsync(orderId);

        await Assert.ThrowsAsync<StockConflictException>(
            () => ConfirmAsync(orderId));

        var stock = await GetStockAsync(productId);

        Assert.Equal(10, stock.AvailableQuantity);

        Assert.Equal(0, stock.ReservedQuantity);
    }

    [Fact]
    public async Task ConcurrentReservations_ShouldPreventOverselling()
    {
        var productId = await CreateStockAsync(5);

        var firstOrderId = Guid.NewGuid();

        var secondOrderId = Guid.NewGuid();

        var results = await Task.WhenAll(
            ReserveAsync(
                firstOrderId,
                new ReservationLine(productId, 4)),

            ReserveAsync(
                secondOrderId,
                new ReservationLine(productId, 4)));

        Assert.Single(results, x => x.Succeeded);

        Assert.Single(results, x => !x.Succeeded);

        var stock = await GetStockAsync(productId);

        Assert.Equal(1, stock.AvailableQuantity);

        Assert.Equal(4, stock.ReservedQuantity);

        await using var context =
            fixture.CreateContext();

        var reservations =
            await context.StockReservations
                .Where(x =>
                    x.ProductId == productId)
                .ToListAsync();

        Assert.Single(reservations);

        Assert.Equal(4, reservations[0].Quantity);
    }

    [Fact]
    public async Task ConcurrentDuplicateReservations_ShouldReserveOnce()
    {
        var productId = await CreateStockAsync(10);

        var orderId = Guid.NewGuid();

        var line = new ReservationLine(
            productId,
            3);

        var results = await Task.WhenAll(
            ReserveAsync(orderId, line),
            ReserveAsync(orderId, line));

        Assert.All(
            results,
            result => Assert.True(result.Succeeded));

        var stock = await GetStockAsync(productId);

        Assert.Equal(7, stock.AvailableQuantity);

        Assert.Equal(3, stock.ReservedQuantity);

        await using var context =
            fixture.CreateContext();

        Assert.Equal(
            1,
            await context.StockReservations
                .CountAsync(x =>
                    x.OrderId == orderId));
    }

    [Fact]
    public async Task StaleRowVersion_ShouldRejectDatabaseUpdate()
    {
        var productId = await CreateStockAsync(10);

        await using var firstContext =
            fixture.CreateContext();

        await using var secondContext =
            fixture.CreateContext();

        var firstStock =
            await firstContext.StockItems
                .SingleAsync(x =>
                    x.ProductId == productId);

        var secondStock =
            await secondContext.StockItems
                .SingleAsync(x =>
                    x.ProductId == productId);

        firstStock.Reserve(3);

        secondStock.Reserve(4);

        await firstContext.SaveChangesAsync();

        await Assert.ThrowsAsync<
            DbUpdateConcurrencyException>(
            async () =>
            {
                await secondContext.SaveChangesAsync();
            });

        var finalStock =
            await GetStockAsync(productId);

        Assert.Equal(7, finalStock.AvailableQuantity);

        Assert.Equal(3, finalStock.ReservedQuantity);
    }

    private async Task<Guid> CreateStockAsync(
        int availableQuantity)
    {
        await using var context =
            fixture.CreateContext();

        var productId = Guid.NewGuid();

        context.StockItems.Add(
            StockItem.Create(
                productId,
                availableQuantity));

        await context.SaveChangesAsync();

        return productId;
    }

    private async Task<StockItem> GetStockAsync(
        Guid productId)
    {
        await using var context =
            fixture.CreateContext();

        return await context.StockItems
            .AsNoTracking()
            .SingleAsync(x =>
                x.ProductId == productId);
    }

    private async Task<StockReservationResult>
        ReserveAsync(
            Guid orderId,
            params ReservationLine[] lines)
    {
        await using var context =
            fixture.CreateContext();

        var service = CreateService(context);

        return await service.ReserveAsync(
            new ReserveStockRequest(
                orderId,
                lines));
    }

    private async Task ConfirmAsync(Guid orderId)
    {
        await using var context =
            fixture.CreateContext();

        await CreateService(context)
            .ConfirmAsync(orderId);
    }

    private async Task ReleaseAsync(Guid orderId)
    {
        await using var context =
            fixture.CreateContext();

        await CreateService(context)
            .ReleaseAsync(orderId);
    }

    private static ReservationService CreateService(
        InventoryDbContext context)
    {
        return new ReservationService(
            new InventoryStore(context, NullLogger<InventoryStore>.Instance),
            NullLogger<ReservationService>.Instance);
    }
}
