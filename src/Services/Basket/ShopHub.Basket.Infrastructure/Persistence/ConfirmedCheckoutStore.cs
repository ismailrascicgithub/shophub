using ShopHub.Basket.Application.Features.Checkout;
using Microsoft.EntityFrameworkCore;
using ShopHub.Basket.Domain.Entities;
using ShopHub.Contracts.Checkout.V1;

namespace ShopHub.Basket.Infrastructure.Persistence;

public sealed class ConfirmedCheckoutStore(BasketDbContext dbContext) : IConfirmedCheckoutStore
{
    public async Task<CheckoutConfirmationResult> ApplyOnceAsync(OrderConfirmed message, CancellationToken cancellationToken)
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
            return new(ConfirmationStatus.Duplicate, []);
        }

        var basket = await dbContext.Baskets.Include(b => b.Items)
            .SingleOrDefaultAsync(
                value => value.UserId == message.UserId,
                cancellationToken);

        var wasEmpty = basket?.Items.Count == 0;
        var changes = basket?.RemovePurchasedItems(
            message.Items.Select(item => (item.BasketItemId, item.ProductId, item.Quantity))) ?? [];

        dbContext.ProcessedCheckouts.Add(
            ProcessedCheckout.Create(message.OrderId));

        await dbContext.SaveChangesAsync(
            cancellationToken);

        await transaction.CommitAsync(
            cancellationToken);

        var status = basket is null ? ConfirmationStatus.BasketNotFound
            : wasEmpty ? ConfirmationStatus.EmptyBasket
            : changes.Count == 0 ? ConfirmationStatus.NoMatch
            : ConfirmationStatus.Changed;
        return new(status, changes);
    }
}
