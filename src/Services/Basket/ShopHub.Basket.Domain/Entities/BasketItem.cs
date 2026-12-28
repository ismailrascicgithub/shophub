namespace ShopHub.Basket.Domain.Entities;

public sealed class BasketItem
{
    private BasketItem() { }

    internal BasketItem(Basket basket, Guid productId, int quantity)
    {
        Basket = basket;
        BasketId = basket.Id;
        ProductId = productId;
        ChangeQuantity(quantity);
    }

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid BasketId { get; private set; }
    public Basket Basket { get; private set; } = null!;
    public Guid ProductId { get; private set; }
    public int Quantity { get; private set; }

    internal void ChangeQuantity(int quantity)
    {
        Basket.ValidateItem(ProductId, quantity);
        Quantity = quantity;
    }
}
