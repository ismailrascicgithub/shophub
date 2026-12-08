using Microsoft.Extensions.Logging;
using ShopHub.Payment.Domain.Enums;
using ShopHub.Payment.Features.Payments.Shared;
using ShopHub.Payment.Application.Provider;
using PaymentEntity = ShopHub.Payment.Domain.Entities.Payment;

namespace ShopHub.Payment.Features.Payments.ProcessPayment;

public sealed class PaymentProcessor(
    IPaymentStore store,
    IPaymentProvider paymentProvider,
    ILogger<PaymentProcessor> logger)
{
    public async Task<PaymentResponse> ProcessAsync(
        ProcessPaymentCommand command,
        CancellationToken cancellationToken)
    {
        var payment = await store.FindAsync(command.OrderId, cancellationToken);
        var created = false;

        if (payment is null)
        {
            var candidate = PaymentEntity.Create(
                command.OrderId,
                command.UserId,
                command.Amount,
                command.Currency,
                command.SimulateFailure);

            (payment, created) = await store.InsertOrLoadAsync(candidate, cancellationToken);
        }

        EnsureSamePayment(payment, command);

        if (!created)
        {
            logger.LogInformation(
                "Returning existing payment result " +
                "for order {OrderId}",
                command.OrderId);

            return PaymentResponse.FromEntity(payment);
        }

        var providerRequest = new PaymentProviderRequest(
            payment.Id,
            payment.OrderId,
            payment.Amount,
            payment.Currency,
            payment.SimulateFailure);

        var result = await paymentProvider.ProcessAsync(
            providerRequest,
            cancellationToken);

        if (result.IsSuccessful)
        {
            payment.MarkSucceeded(
                result.TransactionReference ??
                throw new InvalidOperationException(
                    "Payment reference is missing."));
        }
        else
        {
            payment.MarkFailed(
                result.FailureReason ??
                "Payment was declined.");
        }

        if (!await store.TrySaveAsync(cancellationToken))
        {
            if (!await store.TryReloadAsync(payment, cancellationToken) ||
                payment.Status == PaymentStatus.Pending)
            {
                throw new PaymentConflictException(
                    "Payment processing was interrupted. Retry the operation.");
            }

            EnsureSamePayment(payment, command);
        }

        logger.LogInformation(
            "Payment {PaymentId} for order {OrderId} " +
            "completed with status {PaymentStatus}",
            payment.Id,
            payment.OrderId,
            payment.Status);

        return PaymentResponse.FromEntity(payment);
    }

    private static void EnsureSamePayment(
        PaymentEntity payment,
        ProcessPaymentCommand command)
    {
        if (payment.UserId != command.UserId ||
            payment.Amount != command.Amount ||
            payment.Currency != command.Currency ||
            payment.SimulateFailure != command.SimulateFailure)
        {
            throw new PaymentConflictException(
                "A payment already exists for this order " +
                "with different payment data.");
        }
    }
}
