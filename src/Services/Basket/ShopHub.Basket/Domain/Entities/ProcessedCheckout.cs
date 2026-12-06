namespace ShopHub.Basket.Domain.Entities;

public sealed class ProcessedCheckout
{
    private ProcessedCheckout()
    {
    }

    public Guid OrderId { get; private set; }

    public DateTimeOffset ProcessedAt { get; private set; }

    public static ProcessedCheckout Create(Guid orderId)
    {
        return new ProcessedCheckout
        {
            OrderId = orderId,
            ProcessedAt = DateTimeOffset.UtcNow
        };
    }
}