using Microsoft.EntityFrameworkCore;
using ShopHub.Basket.Domain.Entities;
using ShopHub.Basket.Features.Checkout;
using ShopHub.Contracts.Checkout.V1;

namespace ShopHub.Basket.Infrastructure.Persistence;

public sealed class ConfirmedCheckoutStore(BasketDbContext dbContext) : IConfirmedCheckoutStore
{
    public async Task<bool> ApplyOnceAsync(OrderConfirmed message, CancellationToken cancellationToken)
    {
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
            return false;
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

        return true;
    }
}
