namespace ShopHub.Basket.Domain.Entities;

public sealed record BasketItemChange(Guid BasketItemId, Guid ProductId, int PreviousQuantity, int RemainingQuantity)
{
    public int RemovedQuantity => PreviousQuantity - RemainingQuantity;
}
