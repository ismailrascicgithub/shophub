namespace ShopHub.Order.Application.Features.AdminOrders;

public sealed record AdminOrderSummaryResponse(
    Guid Id,
    string UserId,
    string Status,
    decimal TotalAmount,
    string Currency,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    bool NeedsReview);

public sealed record AdminOrderItemResponse(
    Guid ProductId,
    string ProductName,
    decimal UnitPrice,
    int Quantity,
    decimal TotalPrice);

public sealed record AdminShippingAddressResponse(
    string FullName,
    string Street,
    string City,
    string PostalCode,
    string Country,
    string PhoneNumber);

public sealed record AdminOrderDetailsResponse(
    Guid Id,
    string UserId,
    string Status,
    decimal TotalAmount,
    string Currency,
    AdminShippingAddressResponse ShippingAddress,
    string? FailureReason,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<AdminOrderItemResponse> Items,
    AdminCheckoutRecoveryResponse? CheckoutRecovery)
{
    public AdminCheckoutRecoveryResponse? StockCommitRecovery =>
        CheckoutRecovery?.Phase == "AwaitingStockCommit" ? CheckoutRecovery : null;
}

public sealed record AdminCheckoutRecoveryResponse(
    string Phase,
    int AutomaticAttempts,
    int MaxAutomaticAttempts,
    DateTimeOffset? LastAttemptAt,
    bool NeedsReview,
    bool PaymentCancellationRequested);

public sealed record AdminOrdersPageResponse(
    IReadOnlyList<AdminOrderSummaryResponse> Items,
    int Page,
    int PageSize,
    int TotalCount);
