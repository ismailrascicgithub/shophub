namespace ShopHub.Order.Infrastructure.Clients;

public sealed record BasketResponse(
    IReadOnlyList<BasketItemResponse> Items,
    string? Version = null);

public sealed record BasketItemResponse(
    Guid ProductId,
    int Quantity);
