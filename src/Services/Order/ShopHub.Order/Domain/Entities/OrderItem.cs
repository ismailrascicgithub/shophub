using ShopHub.Common.Exceptions;

namespace ShopHub.Order.Domain.Entities;

public sealed class OrderItem
{
    private OrderItem()
    {
    }

    public Guid Id { get; private set; }

    public Guid OrderId { get; private set; }

    public Guid ProductId { get; private set; }

    public string ProductName { get; private set; } = string.Empty;

    public decimal UnitPrice { get; private set; }

    public int Quantity { get; private set; }

    public decimal TotalPrice => UnitPrice * Quantity;

    internal static OrderItem Create(
        Guid orderId,
        Guid productId,
        string productName,
        decimal unitPrice,
        int quantity)
    {
        if (productId == Guid.Empty)
        {
            throw new BusinessRuleException(
                "Product identifier is required.");
        }

        if (string.IsNullOrWhiteSpace(productName))
        {
            throw new BusinessRuleException(
                "Product name is required.");
        }

        if (productName.Length > 250)
        {
            throw new BusinessRuleException(
                "Product name cannot exceed 250 characters.");
        }

        if (unitPrice < 0 ||
            unitPrice > 9999999999999999.99m ||
            decimal.Round(unitPrice, 2) != unitPrice)
        {
            throw new BusinessRuleException(
                "Product price is invalid.");
        }

        if (quantity <= 0)
        {
            throw new BusinessRuleException(
                "Order item quantity must be positive.");
        }

        return new OrderItem
        {
            Id = Guid.NewGuid(),
            OrderId = orderId,
            ProductId = productId,
            ProductName = productName.Trim(),
            UnitPrice = unitPrice,
            Quantity = quantity
        };
    }
}