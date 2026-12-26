using ShopHub.Inventory.Application.Features.Checkout;
using ShopHub.Inventory.Application;
using Microsoft.Extensions.Logging;
using ShopHub.Contracts.Checkout.V1;
using Wolverine;

namespace ShopHub.Inventory.Infrastructure.Messaging;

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

        try
        {
            await operations.ReleaseAsync(message.OrderId, cancellationToken);
        }
        catch (StockNotFoundException ex) when (message.IfReserved && ex.ResourceId == message.OrderId)
        {
            // A reservation arriving later is compensated by the cancelled saga.
            logger.LogInformation("No reservation exists for the cancelled order");
            return;
        }

        await bus.PublishAsync(
            new StockReleased(
                message.OrderId,
                message.CorrelationId));

        logger.LogInformation(
            "Stock reservation released");
    }
}
