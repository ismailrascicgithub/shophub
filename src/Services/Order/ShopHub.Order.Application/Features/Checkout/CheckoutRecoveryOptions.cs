namespace ShopHub.Order.Application.Features.Checkout;

public sealed class CheckoutRecoveryOptions
{
    public const string SectionName = "CheckoutRecovery";
    public int MaxAutomaticAttempts { get; init; } = 3;
    public TimeSpan RetryDelay { get; init; } = TimeSpan.FromSeconds(10);
    // The earliest review is one delay after the final automatic attempt.
    // Admin retries keep the exhausted counter, granting only a single window.
    public DateTimeOffset ChargeBefore(DateTimeOffset issuedAt, int completedAttempts) =>
        issuedAt + RetryDelay * (1d + Math.Max(0, MaxAutomaticAttempts - completedAttempts));

    public TimeSpan ScanInterval { get; init; } = TimeSpan.FromSeconds(3);
}
