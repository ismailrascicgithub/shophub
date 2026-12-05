namespace ShopHub.Payment.Infrastructure.Payments;

public sealed class PaymentSimulationOptions
{
    public const string SectionName = "PaymentSimulation";

    public int DelayMilliseconds { get; init; } = 750;
}