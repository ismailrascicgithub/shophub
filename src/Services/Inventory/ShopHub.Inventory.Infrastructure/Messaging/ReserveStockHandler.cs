using ShopHub.Inventory.Application.Features.Checkout;
using Microsoft.Extensions.Logging;
using ShopHub.Contracts.Checkout.V1;
using Wolverine;

namespace ShopHub.Inventory.Infrastructure.Messaging;

public static class ReserveStockHandler
{
    public static async Task Handle(
        ReserveStock message,
        IInventoryCheckoutOperations operations,
        IMessageBus bus,
        ILogger<ReserveStock> logger,
        CancellationToken cancellationToken)
    {
        using var scope = logger.BeginScope(
            new Dictionary<string, object>
            {
                ["OrderId"] = message.OrderId,
                ["CorrelationId"] = message.CorrelationId
            });

        var result = await operations.ReserveAsync(
            message.OrderId,
            message.Items,
            cancellationToken);

        if (result.IsSuccessful)
        {
            await bus.PublishAsync(
                new StockReserved(
                    message.OrderId,
                    message.CorrelationId));

            logger.LogInformation(
                "Stock reservation completed");
        }
        else
        {
            await bus.PublishAsync(
                new StockRejected(
                    message.OrderId,
                    result.Reason ?? "Insufficient stock.",
                    message.CorrelationId));

            logger.LogInformation(
                "Stock reservation rejected");
        }
    }
}
