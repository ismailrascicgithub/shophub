namespace ShopHub.Order.Features.Orders.CreateOrder;

public sealed record CreateOrderRequest(
    Guid CheckoutId,
    ShippingAddressRequest? ShippingAddress,
    string? PaymentOutcome);

public sealed record ShippingAddressRequest(
    string? FullName,
    string? Street,
    string? City,
    string? PostalCode,
    string? Country,
    string? PhoneNumber);