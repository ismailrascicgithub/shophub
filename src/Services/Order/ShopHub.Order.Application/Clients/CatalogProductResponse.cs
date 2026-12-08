namespace ShopHub.Order.Application.Clients;

public sealed record CatalogProductResponse(
    Guid Id,
    string Name,
    decimal Price,
    bool IsActive);