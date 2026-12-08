using Microsoft.Extensions.Logging;
using ShopHub.Contracts.Checkout.V1;
using Wolverine;

namespace ShopHub.Payment.Features.Payments.ProcessPayment;

public static class ProcessPaymentHandler
{
    public static async Task Handle(
        ShopHub.Contracts.Checkout.V1.ProcessPayment message,
        PaymentProcessor processor,
        IMessageBus bus,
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
            message.SimulateFailure);

        var payment = await processor.ProcessAsync(
            command,
            cancellationToken);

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
                logger.LogWarning("Existing payment is pending; its outcome is unknown");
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
