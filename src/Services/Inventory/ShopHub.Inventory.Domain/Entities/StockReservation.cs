using ShopHub.Inventory.Domain;
using ShopHub.Inventory.Domain.Enums;

namespace ShopHub.Inventory.Domain.Entities;

public sealed class StockReservation
{
    private StockReservation()
    {
    }

    public Guid Id { get; private set; }

    public Guid OrderId { get; private set; }

    public Guid ProductId { get; private set; }

    public int Quantity { get; private set; }

    public ReservationStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public byte[] RowVersion { get; private set; } = [];

    public static StockReservation Create(
        Guid orderId,
        Guid productId,
        int quantity)
    {
        if (orderId == Guid.Empty)
        {
            throw new StockValidationException(
                "orderId",
                "Order ID is required.");
        }

        if (productId == Guid.Empty)
        {
            throw new StockValidationException(
                "productId",
                "Product ID is required.");
        }

        if (quantity is < 1 or > 99)
        {
            throw new StockValidationException(
                "quantity",
                "Reservation quantity must be between 1 and 99.");
        }

        var now = DateTimeOffset.UtcNow;

        return new StockReservation
        {
            Id = Guid.NewGuid(),
            OrderId = orderId,
            ProductId = productId,
            Quantity = quantity,
            Status = ReservationStatus.Reserved,
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    public bool Confirm()
    {
        if (Status == ReservationStatus.Confirmed)
        {
            return false;
        }

        if (Status != ReservationStatus.Reserved)
        {
            throw new StockConflictException(
                "A released reservation cannot be confirmed.");
        }

        Status = ReservationStatus.Confirmed;

        UpdatedAt = DateTimeOffset.UtcNow;

        return true;
    }

    public bool Release()
    {
        if (Status == ReservationStatus.Released)
        {
            return false;
        }

        if (Status != ReservationStatus.Reserved)
        {
            throw new StockConflictException(
                "A confirmed reservation cannot be released.");
        }

        Status = ReservationStatus.Released;

        UpdatedAt = DateTimeOffset.UtcNow;

        return true;
    }
}