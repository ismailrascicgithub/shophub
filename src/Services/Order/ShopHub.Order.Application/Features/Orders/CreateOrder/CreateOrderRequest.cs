namespace ShopHub.Order.Application.Features.Orders.CreateOrder;

public sealed record CreateOrderRequest(
    Guid CheckoutId,
    ShippingAddressRequest? ShippingAddress,
    string? PaymentOutcome,
    ExpectedItem[]? ExpectedItems);

public sealed record ExpectedItem(Guid ProductId, int Quantity, decimal UnitPrice);

public sealed class CheckoutChangedException()
    : Exception("Products, quantities or prices changed. Review the refreshed basket before placing the order.");

public sealed record ShippingAddressRequest(
    string? FullName,
    string? Street,
    string? City,
    string? PostalCode,
    string? Country,
    string? PhoneNumber);
