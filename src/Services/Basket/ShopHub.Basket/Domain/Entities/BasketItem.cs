namespace ShopHub.Basket.Domain.Entities;

public sealed class BasketItem
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid BasketId { get; set; }

    public Basket Basket { get; set; } = null!;

    public Guid ProductId { get; set; }

    public int Quantity { get; set; }
}