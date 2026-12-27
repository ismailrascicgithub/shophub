namespace ShopHub.Order.Application.Features.Checkout;

public sealed class CheckoutRecoveryOptions
{
    public const string SectionName = "CheckoutRecovery";
    public int MaxAutomaticAttempts { get; init; } = 3;
    public TimeSpan RetryDelay { get; init; } = TimeSpan.FromSeconds(10);
    public TimeSpan ScanInterval { get; init; } = TimeSpan.FromSeconds(3);
}
