namespace ShopHub.Basket.Features.Baskets;

public sealed record BasketItemResponse(
    Guid Id,
    Guid ProductId,
    int Quantity);

public sealed record BasketResponse(
    Guid? Id,
    IReadOnlyList<BasketItemResponse> Items,
    int TotalItems,
    int DistinctItems,
    DateTimeOffset? CreatedAt,
    DateTimeOffset? UpdatedAt)
{
    public static BasketResponse Empty()
    {
        return new BasketResponse(
            null,
            [],
            0,
            0,
            null,
            null);
    }
}
public sealed record AddBasketItemRequest(
    Guid ProductId,
    int Quantity);

public sealed record UpdateBasketItemRequest(
    int Quantity);