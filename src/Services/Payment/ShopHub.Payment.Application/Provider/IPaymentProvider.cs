namespace ShopHub.Payment.Application.Provider;

public interface IPaymentProvider
{
    Task<PaymentProviderResult> ProcessAsync(
        PaymentProviderRequest request,
        CancellationToken cancellationToken);
}