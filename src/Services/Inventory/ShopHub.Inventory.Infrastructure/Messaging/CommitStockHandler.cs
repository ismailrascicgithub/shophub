using ShopHub.Inventory.Application.Features.Checkout;
using Microsoft.Extensions.Logging;
using ShopHub.Contracts.Checkout.V1;
using Wolverine;

namespace ShopHub.Inventory.Infrastructure.Messaging;

public static class CommitStockHandler
{
    public static async Task Handle(
        CommitStock message,
        IInventoryCheckoutOperations operations,
        IMessageBus bus,
        ILogger<CommitStock> logger,
        CancellationToken cancellationToken)
    {
        using var scope = logger.BeginScope(
            new Dictionary<string, object>
            {
                ["OrderId"] = message.OrderId,
                ["CorrelationId"] = message.CorrelationId
            });

        await operations.CommitAsync(
            message.OrderId,
            cancellationToken);

        await bus.PublishAsync(
            new StockCommitted(
                message.OrderId,
                message.CorrelationId));

        logger.LogInformation(
            "Stock reservation committed");
    }
}
