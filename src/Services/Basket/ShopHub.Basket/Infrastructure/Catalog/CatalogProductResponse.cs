namespace ShopHub.Basket.Infrastructure.Catalog;

public sealed record CatalogProductResponse(
    Guid Id,
    Guid CategoryId,
    string CategoryName,
    string Name,
    string Description,
    string Sku,
    decimal Price,
    string? ImageUrl,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);