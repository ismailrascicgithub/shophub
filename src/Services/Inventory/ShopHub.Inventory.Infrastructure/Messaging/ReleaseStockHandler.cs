using Microsoft.Extensions.Logging;
using ShopHub.Contracts.Checkout.V1;
using Wolverine;

namespace ShopHub.Inventory.Features.Checkout;

public static class ReleaseStockHandler
{
    public static async Task Handle(
        ReleaseStock message,
        IInventoryCheckoutOperations operations,
        IMessageBus bus,
        ILogger<ReleaseStock> logger,
        CancellationToken cancellationToken)
    {
        using var scope = logger.BeginScope(
            new Dictionary<string, object>
            {
                ["OrderId"] = message.OrderId,
                ["CorrelationId"] = message.CorrelationId
            });

        await operations.ReleaseAsync(
            message.OrderId,
            cancellationToken);

        await bus.PublishAsync(
            new StockReleased(
                message.OrderId,
                message.CorrelationId));

        logger.LogInformation(
            "Stock reservation released");
    }
}
