using ShopHub.Inventory.Domain;

namespace ShopHub.Inventory.Application.Features.Reservations;

internal static class ReservationValidator
{
    public static void Validate(
        ReserveStockRequest request)
    {
        ValidateOrderId(request.OrderId);

        if (request.Items is null ||
            request.Items.Count is < 1 or > 50)
        {
            throw new StockValidationException(
                "items",
                "A reservation must contain between 1 and 50 products.");
        }

        var productIds = new HashSet<Guid>();

        foreach (var item in request.Items)
        {
            if (item.ProductId == Guid.Empty)
            {
                throw new StockValidationException(
                    "productId",
                    "Product ID is required.");
            }

            if (item.Quantity is < 1 or > 99)
            {
                throw new StockValidationException(
                    "quantity",
                    "Quantity must be between 1 and 99.");
            }

            if (!productIds.Add(item.ProductId))
            {
                throw new StockValidationException(
                    "items",
                    "Duplicate products are not allowed.");
            }
        }
    }

    public static void ValidateOrderId(Guid orderId)
    {
        if (orderId == Guid.Empty)
        {
            throw new StockValidationException(
                "orderId",
                "Order ID is required.");
        }
    }
}