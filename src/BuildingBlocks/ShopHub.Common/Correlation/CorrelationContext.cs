namespace ShopHub.Common.Correlation;

public sealed class CorrelationContext
{
    public string? CorrelationId { get; internal set; }
}