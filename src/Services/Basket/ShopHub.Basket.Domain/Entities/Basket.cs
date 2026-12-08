namespace ShopHub.Basket.Domain.Entities;

public sealed class Basket
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string UserId { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; } =
        DateTimeOffset.UtcNow;

    public DateTimeOffset UpdatedAt { get; set; } =
        DateTimeOffset.UtcNow;

    public byte[] RowVersion { get; set; } = [];

    public ICollection<BasketItem> Items { get; set; } =
        new List<BasketItem>();

    public void Touch()
    {
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}