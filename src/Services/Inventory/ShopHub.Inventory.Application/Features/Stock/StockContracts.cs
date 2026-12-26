using System.Text.Json.Serialization;

namespace ShopHub.Inventory.Application.Features.Stock;

[JsonUnmappedMemberHandling(
    JsonUnmappedMemberHandling.Disallow)]
public sealed record UpdateStockRequest(
    int AvailableQuantity,
    string? RowVersion);

public sealed record StockResponse(
    Guid Id,
    Guid ProductId,
    int AvailableQuantity,
    int ReservedQuantity,
    int TotalQuantity,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    string RowVersion);

public sealed record StockAvailabilityResponse(
    Guid ProductId,
    int AvailableQuantity,
    bool IsAvailable);

public sealed record StockListResponse(
    IReadOnlyList<StockResponse> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);