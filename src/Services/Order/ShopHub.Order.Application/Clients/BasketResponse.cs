namespace ShopHub.Order.Application.Clients;

public sealed record BasketResponse(
    IReadOnlyList<BasketItemResponse> Items,
    string? Version = null);

public sealed record BasketItemResponse(
    Guid ProductId,
    int Quantity,
    Guid? BasketItemId = null);
