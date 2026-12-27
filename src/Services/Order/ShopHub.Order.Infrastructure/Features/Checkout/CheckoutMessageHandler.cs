using ShopHub.Order.Application.Features.Checkout;
using Microsoft.Extensions.Logging;
using ShopHub.Contracts.Checkout.V1;

namespace ShopHub.Order.Infrastructure.Features.Checkout;

public static class CheckoutMessageHandler
{
    public static Task Handle(
        OrderCreated message,
        CheckoutOrchestrator orchestrator,
        CancellationToken cancellationToken)
    {
        return orchestrator.StartAsync(
            message,
            cancellationToken);
    }

    public static Task Handle(
        StockReserved message,
        CheckoutOrchestrator orchestrator,
        CancellationToken cancellationToken)
    {
        return orchestrator.HandleAsync(
            message,
            cancellationToken);
    }

    public static Task Handle(
        StockRejected message,
        CheckoutOrchestrator orchestrator,
        CancellationToken cancellationToken)
    {
        return orchestrator.HandleAsync(
            message,
            cancellationToken);
    }

    public static Task Handle(
        PaymentSucceeded message,
        CheckoutOrchestrator orchestrator,
        CancellationToken cancellationToken)
    {
        return orchestrator.HandleAsync(
            message,
            cancellationToken);
    }

    public static Task Handle(
        PaymentFailed message,
        CheckoutOrchestrator orchestrator,
        CancellationToken cancellationToken)
    {
        return orchestrator.HandleAsync(
            message,
            cancellationToken);
    }

    public static Task Handle(
        StockCommitted message,
        CheckoutOrchestrator orchestrator,
        CancellationToken cancellationToken)
    {
        return orchestrator.HandleAsync(
            message,
            cancellationToken);
    }

    public static Task Handle(
        StockReleased message,
        CheckoutOrchestrator orchestrator,
        CancellationToken cancellationToken)
    {
        return orchestrator.HandleAsync(
            message,
            cancellationToken);
    }

    public static void Handle(
        OrderCancelled message,
        ILogger<OrderCancelled> logger)
    {
        logger.LogInformation(
            "Order {OrderId} cancelled. " +
            "CorrelationId: {CorrelationId}. Reason: {Reason}",
            message.OrderId,
            message.CorrelationId,
            message.Reason);
    }
}