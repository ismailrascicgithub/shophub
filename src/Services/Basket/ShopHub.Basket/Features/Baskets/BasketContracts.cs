namespace ShopHub.Basket.Features.Baskets;

using System.Text.Json.Serialization;

[JsonUnmappedMemberHandling(
    JsonUnmappedMemberHandling.Disallow)]
public sealed record AddBasketItemRequest(
    Guid ProductId,
    int Quantity);

[JsonUnmappedMemberHandling(
    JsonUnmappedMemberHandling.Disallow)]
public sealed record UpdateBasketItemRequest(
    int Quantity);

public sealed record BasketItemResponse(
    Guid Id,
    Guid ProductId,
    string? ProductName,
    string? Sku,
    string? ImageUrl,
    decimal? UnitPrice,
    int Quantity,
    decimal? LineTotal,
    bool IsAvailable);

public sealed record BasketResponse(
    Guid? Id,
    IReadOnlyList<BasketItemResponse> Items,
    int TotalItems,
    int DistinctItems,
    int UnavailableItems,
    decimal Subtotal,
    string Currency,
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
            0,
            0m,
            "EUR",
            null,
            null);
    }
}