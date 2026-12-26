namespace ShopHub.Payment.Application.Provider;

public interface IPaymentProvider
{
    // Missing means the same idempotency key can safely be submitted again.
    Task<PaymentProviderResult> GetStatusAsync(Guid paymentId, CancellationToken cancellationToken);

    // Return the winning outcome even when execution races cancellation.
    Task<PaymentProviderResult> CancelAsync(Guid paymentId, CancellationToken cancellationToken, bool byAdministrator = false);

    Task<PaymentProviderResult> ProcessAsync(
        PaymentProviderRequest request,
        CancellationToken cancellationToken);
}
