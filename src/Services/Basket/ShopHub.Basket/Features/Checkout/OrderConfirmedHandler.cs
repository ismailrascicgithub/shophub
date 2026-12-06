using Microsoft.EntityFrameworkCore;
using ShopHub.Basket.Domain.Entities;
using ShopHub.Basket.Infrastructure.Persistence;
using ShopHub.Contracts.Checkout.V1;

namespace ShopHub.Basket.Features.Checkout;

public static class OrderConfirmedHandler
{
    public static async Task Handle(
        OrderConfirmed message,
        BasketDbContext dbContext,
        ILogger<OrderConfirmed> logger,
        CancellationToken cancellationToken)
    {
        using var scope = logger.BeginScope(
            new Dictionary<string, object>
            {
                ["OrderId"] = message.OrderId,
                ["CorrelationId"] = message.CorrelationId
            });

        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable,
                cancellationToken);

        var alreadyProcessed =
            await dbContext.ProcessedCheckouts.AnyAsync(
                value => value.OrderId == message.OrderId,
                cancellationToken);

        if (alreadyProcessed)
        {
            return;
        }

        var basket = await dbContext.Baskets
            .SingleOrDefaultAsync(
                value => value.UserId == message.UserId,
                cancellationToken);

        if (basket is not null)
        {
            foreach (var item in message.Items)
            {
                await dbContext.Set<BasketItem>()
                    .Where(value =>
                        value.BasketId == basket.Id &&
                        value.ProductId == item.ProductId &&
                        value.Quantity <= item.Quantity)
                    .ExecuteDeleteAsync(cancellationToken);

                await dbContext.Set<BasketItem>()
                    .Where(value =>
                        value.BasketId == basket.Id &&
                        value.ProductId == item.ProductId &&
                        value.Quantity > item.Quantity)
                    .ExecuteUpdateAsync(
                        setters => setters.SetProperty(
                            value => value.Quantity,
                            value => value.Quantity - item.Quantity),
                        cancellationToken);
            }

            await dbContext.Baskets
                .Where(value => value.Id == basket.Id)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(
                        value => value.UpdatedAt,
                        DateTimeOffset.UtcNow),
                    cancellationToken);
        }

        dbContext.ProcessedCheckouts.Add(
            ProcessedCheckout.Create(message.OrderId));

        await dbContext.SaveChangesAsync(
            cancellationToken);

        await transaction.CommitAsync(
            cancellationToken);

        logger.LogInformation(
            "Purchased quantities removed from basket");
    }
}