namespace ShopHub.Order.Infrastructure.Clients;

public sealed record CatalogProductResponse(
    Guid Id,
    string Name,
    decimal Price,
    bool IsActive);