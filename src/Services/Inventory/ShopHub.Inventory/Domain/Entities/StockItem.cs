using ShopHub.Common.Exceptions;

namespace ShopHub.Inventory.Domain.Entities;

public sealed class StockItem
{
    public const int MaximumStockQuantity = 1_000_000;

    private StockItem()
    {
    }

    public Guid Id { get; private set; }

    public Guid ProductId { get; private set; }

    public int AvailableQuantity { get; private set; }

    public int ReservedQuantity { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public byte[] RowVersion { get; private set; } = [];

    public int TotalQuantity =>
        AvailableQuantity + ReservedQuantity;

    public static StockItem Create(
        Guid productId,
        int availableQuantity)
    {
        if (productId == Guid.Empty)
        {
            throw new RequestValidationException(
                "productId",
                "Product ID is required.");
        }

        ValidateQuantity(availableQuantity);

        var now = DateTimeOffset.UtcNow;

        return new StockItem
        {
            Id = Guid.NewGuid(),
            ProductId = productId,
            AvailableQuantity = availableQuantity,
            ReservedQuantity = 0,
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    public void SetAvailableQuantity(int quantity)
    {
        ValidateQuantity(quantity);

        if ((long)quantity + ReservedQuantity >
            MaximumStockQuantity)
        {
            throw new BusinessRuleException(
                "Total stock exceeds the allowed limit.");
        }

        AvailableQuantity = quantity;

        Touch();
    }

    public bool CanReserve(int quantity)
    {
        return quantity > 0 &&
               AvailableQuantity >= quantity;
    }

    public void Reserve(int quantity)
    {
        ValidatePositiveQuantity(quantity);

        if (!CanReserve(quantity))
        {
            throw new BusinessRuleException(
                "Insufficient available stock.");
        }

        AvailableQuantity -= quantity;

        ReservedQuantity += quantity;

        Touch();
    }

    public void Confirm(int quantity)
    {
        ValidateReservedQuantity(quantity);

        ReservedQuantity -= quantity;

        Touch();
    }

    public void Release(int quantity)
    {
        ValidateReservedQuantity(quantity);

        ReservedQuantity -= quantity;

        AvailableQuantity += quantity;

        Touch();
    }

    private void ValidateReservedQuantity(int quantity)
    {
        ValidatePositiveQuantity(quantity);

        if (ReservedQuantity < quantity)
        {
            throw new BusinessRuleException(
                "Insufficient reserved stock.");
        }
    }

    private static void ValidatePositiveQuantity(
        int quantity)
    {
        if (quantity <= 0)
        {
            throw new RequestValidationException(
                "quantity",
                "Quantity must be greater than zero.");
        }
    }

    private static void ValidateQuantity(int quantity)
    {
        if (quantity < 0 ||
            quantity > MaximumStockQuantity)
        {
            throw new RequestValidationException(
                "availableQuantity",
                "Available quantity must be between 0 and 1000000.");
        }
    }

    private void Touch()
    {
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}