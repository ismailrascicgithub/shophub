using ShopHub.Payment.Application.Features.Payments.ProcessPayment;
using Microsoft.Extensions.Logging;
using ShopHub.Contracts.Checkout.V1;
using ShopHub.Payment.Application.Provider;
using Wolverine;

namespace ShopHub.Payment.Infrastructure.Messaging;

public static class ProcessPaymentHandler
{
    public static async Task Handle(
        ShopHub.Contracts.Checkout.V1.ProcessPayment message,
        PaymentProcessor processor,
        IMessageBus bus,
        PaymentProcessingOptions options,
        TimeProvider clock,
        ILogger<ProcessPaymentHandlerMarker> logger,
        CancellationToken cancellationToken)
    {
        using var scope = logger.BeginScope(
            new Dictionary<string, object>
            {
                ["OrderId"] = message.OrderId,
                ["CorrelationId"] = message.CorrelationId
            });

        var command = new ProcessPaymentCommand(
            message.OrderId,
            message.UserId,
            message.Amount,
            message.Currency,
            message.SimulateFailure,
            message.ChargeBefore,
            message.CancelRequested);

        var startedAt = clock.GetUtcNow();
        var payment = await processor.ProcessAsync(
            command,
            cancellationToken);

        if (payment is null)
        {
            logger.LogInformation("Skipped expired charge permission for order {OrderId}", message.OrderId);
            return;
        }

        switch (payment.Status)
        {
            case "Succeeded":
                await bus.PublishAsync(
                    new PaymentSucceeded(
                        message.OrderId,
                        payment.Id,
                        payment.TransactionReference
                            ?? throw new InvalidOperationException(
                                "Payment reference is missing."),
                        message.CorrelationId));

                break;

            case "Failed":
                await bus.PublishAsync(
                    new PaymentFailed(
                        message.OrderId,
                        payment.Id,
                        payment.FailureReason
                            ?? "Payment was declined.",
                        message.CorrelationId));

                break;

            case "Pending":
                var deadline = payment.CreatedAt + options.PendingTimeout;
                if (startedAt < deadline)
                {
                    // The provider call may have crossed the deadline during the last Order retry.
                    await bus.ScheduleAsync(message, deadline);
                }
                logger.LogWarning("Payment {PaymentId} remains pending", payment.Id);
                return;
            default:
                throw new InvalidOperationException(
                    $"Unexpected payment status '{payment.Status}'.");
        }

        logger.LogInformation(
            "Payment result published with status {PaymentStatus}",
            payment.Status);
    }
}

public sealed class ProcessPaymentHandlerMarker;
