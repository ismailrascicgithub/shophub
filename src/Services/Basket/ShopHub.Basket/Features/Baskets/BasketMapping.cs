namespace ShopHub.Basket.Features.Baskets;

internal static class BasketMapping
{
    public static BasketResponse ToResponse(
        this Domain.Entities.Basket basket)
    {
        var items = basket.Items
            .OrderBy(x => x.ProductId)
            .Select(x => new BasketItemResponse(
                x.Id,
                x.ProductId,
                x.Quantity))
            .ToList();

        return new BasketResponse(
            basket.Id,
            items,
            items.Sum(x => x.Quantity),
            items.Count,
            basket.CreatedAt,
            basket.UpdatedAt);
    }
}