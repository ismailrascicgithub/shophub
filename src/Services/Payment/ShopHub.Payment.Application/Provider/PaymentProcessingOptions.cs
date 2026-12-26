namespace ShopHub.Payment.Application.Provider;

public sealed class PaymentProcessingOptions
{
    public TimeSpan ProviderTimeout { get; init; } = TimeSpan.FromSeconds(5);
    public TimeSpan PendingTimeout { get; init; } = TimeSpan.FromSeconds(30);
}
