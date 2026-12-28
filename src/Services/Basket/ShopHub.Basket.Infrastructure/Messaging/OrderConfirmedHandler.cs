using ShopHub.Basket.Application.Features.Checkout;
using Microsoft.Extensions.Logging;
using ShopHub.Contracts.Checkout.V1;

namespace ShopHub.Basket.Infrastructure.Messaging;

public static class OrderConfirmedHandler
{
    public static async Task Handle(
        OrderConfirmed message,
        IConfirmedCheckoutStore store,
        ILogger<OrderConfirmed> logger,
        CancellationToken cancellationToken)
    {
        using var scope = logger.BeginScope(new Dictionary<string, object>
        {
            ["OrderId"] = message.OrderId,
            ["CorrelationId"] = message.CorrelationId
        });

        var result = await store.ApplyOnceAsync(message, cancellationToken);
        if (result.Status == ConfirmationStatus.Duplicate)
        {
            logger.LogDebug("Duplicate order confirmation ignored");
            return;
        }

        var legacyItems = message.Items.Count(item => item.BasketItemId is null);
        if (legacyItems > 0)
            logger.LogWarning("Skipped {LegacyItems} order lines without BasketItemId", legacyItems);

        if (result.Changes.Count == 0)
        {
            logger.LogInformation("Order confirmation processed without basket changes: {Reason}", result.Status);
            return;
        }

        foreach (var change in result.Changes)
        {
            logger.LogInformation(
                "Basket item {Action}: {BasketItemId}, product {ProductId}, previous quantity {PreviousQuantity}, " +
                "removed {RemovedQuantity}, remaining {RemainingQuantity}",
                change.RemainingQuantity == 0 ? "removed" : "reduced",
                change.BasketItemId, change.ProductId, change.PreviousQuantity,
                change.RemovedQuantity, change.RemainingQuantity);
        }
    }
}
