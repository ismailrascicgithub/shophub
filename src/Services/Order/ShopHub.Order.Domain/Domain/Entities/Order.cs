using ShopHub.Order.Domain;
using ShopHub.Order.Domain.Enums;
using ShopHub.Order.Domain.ValueObjects;

namespace ShopHub.Order.Domain.Entities;

public sealed class Order
{
    private readonly List<OrderItem> _items = [];

    private Order()
    {
    }

    public Guid Id { get; private set; }

    public string UserId { get; private set; } = string.Empty;

    public Guid CheckoutId { get; private set; }
    public string? BasketVersion { get; private set; }

    public OrderStatus Status { get; private set; }

    public decimal TotalAmount { get; private set; }

    public string Currency { get; private set; } = "BAM";

    public ShippingAddress ShippingAddress { get; private set; } = null!;

    public PaymentOutcome RequestedPaymentOutcome { get; private set; }

    public string? FailureReason { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public byte[] RowVersion { get; private set; } = [];

    public IReadOnlyCollection<OrderItem> Items =>
        _items.AsReadOnly();

    public static Order Create(
        string userId,
        Guid checkoutId,
        ShippingAddress shippingAddress,
        PaymentOutcome requestedPaymentOutcome,
        string basketVersion)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new OrderRuleException(
                "Order owner is required.");
        }

        if (checkoutId == Guid.Empty)
        {
            throw new OrderRuleException(
                "Checkout identifier is required.");
        }

        if (!Enum.IsDefined(requestedPaymentOutcome))
        {
            throw new OrderRuleException(
                "Payment outcome is invalid.");
        }

        ArgumentNullException.ThrowIfNull(shippingAddress);

        var now = DateTimeOffset.UtcNow;

        return new Order
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            CheckoutId = checkoutId,
            BasketVersion = basketVersion,
            ShippingAddress = shippingAddress,
            RequestedPaymentOutcome = requestedPaymentOutcome,
            Status = OrderStatus.Pending,
            Currency = "BAM",
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    public void AddItem(
        Guid productId,
        string productName,
        decimal unitPrice,
        int quantity)
    {
        EnsureStatus(OrderStatus.Pending);

        if (_items.Any(item => item.ProductId == productId))
        {
            throw new OrderRuleException(
                "The product already exists in the order.");
        }

        var item = OrderItem.Create(
            Id,
            productId,
            productName,
            unitPrice,
            quantity);

        var newTotal = TotalAmount + item.TotalPrice;

        if (newTotal > 9999999999999999.99m)
        {
            throw new OrderRuleException(
                "Order total exceeds the supported amount.");
        }

        _items.Add(item);
        TotalAmount = newTotal;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void EnsureReadyForCheckout()
    {
        EnsureStatus(OrderStatus.Pending);

        if (_items.Count == 0)
        {
            throw new OrderRuleException(
                "An order must contain at least one item.");
        }
    }

    public void MarkStockReserved()
    {
        EnsureReadyForCheckout();
        TransitionTo(OrderStatus.StockReserved);
    }

    public void MarkStockRejected(string reason)
    {
        EnsureStatus(OrderStatus.Pending);
        SetFailureReason(reason);
        TransitionTo(OrderStatus.StockRejected);
    }

    public void MarkPaymentProcessing()
    {
        EnsureStatus(OrderStatus.StockReserved);
        TransitionTo(OrderStatus.PaymentProcessing);
    }

    public void MarkPaymentSucceeded()
    {
        EnsureStatus(OrderStatus.PaymentProcessing);
        TransitionTo(OrderStatus.PaymentSucceeded);
    }

    public void MarkPaymentFailed(string reason)
    {
        EnsureStatus(OrderStatus.PaymentProcessing);
        SetFailureReason(reason);
        TransitionTo(OrderStatus.PaymentFailed);
    }

    public void MarkCompensating()
    {
        EnsureStatus(OrderStatus.PaymentFailed);
        TransitionTo(OrderStatus.Compensating);
    }

    public void MarkConfirmed()
    {
        EnsureStatus(OrderStatus.PaymentSucceeded);
        TransitionTo(OrderStatus.Confirmed);
    }

    public void CancelBeforeReservation(string reason)
    {
        EnsureStatus(OrderStatus.Pending);
        SetFailureReason(reason);
        TransitionTo(OrderStatus.Cancelled);
    }

    public void MarkCancelled()
    {
        if (Status is not OrderStatus.StockRejected
            and not OrderStatus.Compensating)
        {
            throw new OrderRuleException(
                $"An order in status '{Status}' cannot be cancelled.");
        }

        TransitionTo(OrderStatus.Cancelled);
    }

    private void EnsureStatus(OrderStatus expectedStatus)
    {
        if (Status != expectedStatus)
        {
            throw new OrderRuleException(
                $"Expected order status '{expectedStatus}', " +
                $"but current status is '{Status}'.");
        }
    }

    private void TransitionTo(OrderStatus status)
    {
        Status = status;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    private void SetFailureReason(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason) ||
            reason.Length > 500)
        {
            throw new OrderRuleException(
                "Order failure reason is invalid.");
        }

        FailureReason = reason.Trim();
    }
}
