using OrderEntity = ShopHub.Order.Domain.Entities.Order;

namespace ShopHub.Order.Application.Features.Orders.Shared;

public sealed record OrderResponse(
    Guid Id,
    Guid CheckoutId,
    string Status,
    decimal TotalAmount,
    string Currency,
    ShippingAddressResponse ShippingAddress,
    IReadOnlyList<OrderItemResponse> Items,
    string? FailureReason,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt)
{
    public static OrderResponse FromEntity(OrderEntity order)
    {
        return new OrderResponse(
            order.Id,
            order.CheckoutId,
            order.Status.ToString(),
            order.TotalAmount,
            order.Currency,
            new ShippingAddressResponse(
                order.ShippingAddress.FullName,
                order.ShippingAddress.Street,
                order.ShippingAddress.City,
                order.ShippingAddress.PostalCode,
                order.ShippingAddress.Country,
                order.ShippingAddress.PhoneNumber),
            order.Items.Select(item =>
                new OrderItemResponse(
                    item.ProductId,
                    item.ProductName,
                    item.UnitPrice,
                    item.Quantity,
                    item.TotalPrice))
                .ToList(),
            order.FailureReason,
            order.CreatedAt,
            order.UpdatedAt);
    }
}

public sealed record ShippingAddressResponse(
    string FullName,
    string Street,
    string City,
    string PostalCode,
    string Country,
    string PhoneNumber);

public sealed record OrderItemResponse(
    Guid ProductId,
    string ProductName,
    decimal UnitPrice,
    int Quantity,
    decimal TotalPrice);