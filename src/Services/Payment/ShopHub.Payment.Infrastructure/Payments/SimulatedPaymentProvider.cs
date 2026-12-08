using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ShopHub.Payment.Application.Provider;

namespace ShopHub.Payment.Infrastructure.Payments;

public sealed class SimulatedPaymentProvider(
    IOptions<PaymentSimulationOptions> options,
    ILogger<SimulatedPaymentProvider> logger)
    : IPaymentProvider
{
    public async Task<PaymentProviderResult> ProcessAsync(
        PaymentProviderRequest request,
        CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Simulating payment {PaymentId} for order {OrderId}",
            request.PaymentId,
            request.OrderId);

        await Task.Delay(
            options.Value.DelayMilliseconds,
            cancellationToken);

        if (request.SimulateFailure)
        {
            logger.LogWarning(
                "Simulated payment failed for order {OrderId}",
                request.OrderId);

            return PaymentProviderResult.Failure(
                "Simulated payment was declined.");
        }

        var transactionReference =
            $"SIM-{request.PaymentId:N}";

        logger.LogInformation(
            "Simulated payment succeeded for order {OrderId}",
            request.OrderId);

        return PaymentProviderResult.Success(
            transactionReference);
    }
}
