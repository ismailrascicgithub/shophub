using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ShopHub.Payment.Application.Provider;
using ShopHub.Payment.Infrastructure.Persistence;

namespace ShopHub.Payment.Infrastructure.Payments;

public sealed class SimulatedPaymentProvider(
    DbContextOptions<PaymentDbContext> database,
    IOptions<PaymentSimulationOptions> options,
    ILogger<SimulatedPaymentProvider> logger) : IPaymentProvider
{
    public async Task<PaymentProviderResult> GetStatusAsync(Guid paymentId, CancellationToken cancellationToken)
    {
        await using var db = new PaymentDbContext(database);
        var row = await db.Set<SimulatedProviderTransaction>().AsNoTracking()
            .SingleOrDefaultAsync(x => x.PaymentId == paymentId, cancellationToken);

        return row is null
            ? new(PaymentProviderStatus.Missing, null, null)
            : row.TransactionReference is { } reference
                ? PaymentProviderResult.Success(reference)
                : PaymentProviderResult.Failure(row.FailureReason!);
    }

    public Task<PaymentProviderResult> CancelAsync(Guid paymentId, CancellationToken cancellationToken, bool byAdministrator = false) =>
        RecordAsync(paymentId, PaymentProviderResult.Failure(
            byAdministrator ? "Cancelled by administrator." : "Payment timed out."), cancellationToken);

    public async Task<PaymentProviderResult> ProcessAsync(
        PaymentProviderRequest request, CancellationToken cancellationToken)
    {
        logger.LogInformation("Simulating payment {PaymentId} for order {OrderId}",
            request.PaymentId, request.OrderId);

        await Task.Delay(options.Value.DelayMilliseconds, cancellationToken);
        var result = request.SimulateFailure
            ? PaymentProviderResult.Failure("Simulated payment was declined.")
            : PaymentProviderResult.Success($"SIM-{request.PaymentId:N}");

        return await RecordAsync(request.PaymentId, result, cancellationToken, request.ChargeBefore);
    }

    private async Task<PaymentProviderResult> RecordAsync(
        Guid paymentId, PaymentProviderResult result, CancellationToken cancellationToken,
        DateTimeOffset? chargeBefore = null)
    {
        // Commit independently of the caller. The first charge or cancellation wins permanently.
        await using var db = new PaymentDbContext(database);
        // Evaluate expiry at the write, including when a worker resumes mid-call.
        // Cancellation can always establish a terminal result.
        var deadline = chargeBefore ?? DateTimeOffset.MaxValue;
        try
        {
            var inserted = await db.Database.ExecuteSqlAsync($"""
                INSERT INTO [SimulatedProviderTransactions] ([PaymentId], [TransactionReference], [FailureReason])
                SELECT {paymentId}, {result.TransactionReference}, {result.FailureReason}
                WHERE SYSDATETIMEOFFSET() < {deadline}
                """, cancellationToken);
            return inserted == 1 ? result : await GetStatusAsync(paymentId, cancellationToken);
        }
        catch (SqlException ex) when (ex.Number is 2627 or 2601)
        {
            return await GetStatusAsync(paymentId, cancellationToken);
        }
    }
}
