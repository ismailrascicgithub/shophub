namespace ShopHub.Order.Application.Features.Orders.Shared;

public sealed record OrderListResponse(
    IReadOnlyList<OrderSummaryResponse> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages);