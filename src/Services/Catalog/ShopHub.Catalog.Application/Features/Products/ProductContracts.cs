namespace ShopHub.Catalog.Application.Features.Products;

public sealed record CreateProductRequest(
    Guid CategoryId,
    string Name,
    string? Description,
    string Sku,
    decimal Price,
    string? ImageUrl,
    bool IsActive = true);

public sealed record UpdateProductRequest(
    Guid CategoryId,
    string Name,
    string? Description,
    string Sku,
    decimal Price,
    string? ImageUrl,
    bool IsActive,
    string RowVersion);

public sealed record ProductResponse(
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
    DateTimeOffset UpdatedAt,
    string RowVersion);
