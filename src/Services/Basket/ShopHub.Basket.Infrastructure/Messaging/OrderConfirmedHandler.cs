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

        if (await store.ApplyOnceAsync(message, cancellationToken))
        {
            logger.LogInformation("Purchased quantities removed from basket");
        }
    }
}
