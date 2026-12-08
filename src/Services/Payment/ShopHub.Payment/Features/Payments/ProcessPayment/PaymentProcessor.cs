using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using ShopHub.Common.Exceptions;
using ShopHub.Payment.Domain.Enums;
using ShopHub.Payment.Features.Payments.Shared;
using ShopHub.Payment.Infrastructure.Payments;
using ShopHub.Payment.Infrastructure.Persistence;
using PaymentEntity = ShopHub.Payment.Domain.Entities.Payment;

namespace ShopHub.Payment.Features.Payments.ProcessPayment;

public sealed class PaymentProcessor(
    PaymentDbContext dbContext,
    IPaymentProvider paymentProvider,
    ILogger<PaymentProcessor> logger)
{
    public async Task<PaymentResponse> ProcessAsync(
        ProcessPaymentCommand command,
        CancellationToken cancellationToken)
    {
        var payment = await dbContext.Payments
            .SingleOrDefaultAsync(
                payment => payment.OrderId == command.OrderId,
                cancellationToken);
        var created = false;

        if (payment is null)
        {
            payment = PaymentEntity.Create(
                command.OrderId,
                command.UserId,
                command.Amount,
                command.Currency,
                command.SimulateFailure);

            dbContext.Payments.Add(payment);

            try
            {
                await dbContext.SaveChangesAsync(
                    cancellationToken);
                created = true;
            }
            catch (DbUpdateException exception)
                when (exception.InnerException is SqlException
                {
                    Number: 2601 or 2627
                })
            {
                dbContext.ChangeTracker.Clear();

                payment = await dbContext.Payments
                    .SingleOrDefaultAsync(
                        existing =>
                            existing.OrderId == command.OrderId,
                        cancellationToken);

                if (payment is null)
                {
                    throw;
                }
            }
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

        try
        {
            await dbContext.SaveChangesAsync(
                cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            await dbContext.Entry(payment)
                .ReloadAsync(cancellationToken);

            if (dbContext.Entry(payment).State ==
                    EntityState.Detached ||
                payment.Status == PaymentStatus.Pending)
            {
                throw new ConflictException(
                    "Payment processing was interrupted. " +
                    "Retry the operation.");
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
            throw new ConflictException(
                "A payment already exists for this order " +
                "with different payment data.");
        }
    }
}
