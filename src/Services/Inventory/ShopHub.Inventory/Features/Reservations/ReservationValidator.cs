using ShopHub.Common.Exceptions;

namespace ShopHub.Inventory.Features.Reservations;

internal static class ReservationValidator
{
    public static void Validate(
        ReserveStockRequest request)
    {
        ValidateOrderId(request.OrderId);

        if (request.Items is null ||
            request.Items.Count is < 1 or > 50)
        {
            throw new RequestValidationException(
                "items",
                "A reservation must contain between 1 and 50 products.");
        }

        var productIds = new HashSet<Guid>();

        foreach (var item in request.Items)
        {
            if (item.ProductId == Guid.Empty)
            {
                throw new RequestValidationException(
                    "productId",
                    "Product ID is required.");
            }

            if (item.Quantity is < 1 or > 99)
            {
                throw new RequestValidationException(
                    "quantity",
                    "Quantity must be between 1 and 99.");
            }

            if (!productIds.Add(item.ProductId))
            {
                throw new RequestValidationException(
                    "items",
                    "Duplicate products are not allowed.");
            }
        }
    }

    public static void ValidateOrderId(Guid orderId)
    {
        if (orderId == Guid.Empty)
        {
            throw new RequestValidationException(
                "orderId",
                "Order ID is required.");
        }
    }
}