namespace ShopHub.Payment.Infrastructure.Payments;

public interface IPaymentProvider
{
    Task<PaymentProviderResult> ProcessAsync(
        PaymentProviderRequest request,
        CancellationToken cancellationToken);
}