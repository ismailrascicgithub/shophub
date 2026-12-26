using ShopHub.Inventory.Application.Features.Reservations;
using ShopHub.Contracts.Checkout.V1;

namespace ShopHub.Inventory.Application.Features.Checkout;

public sealed class InventoryCheckoutOperations(
    ReservationService reservationService)
    : IInventoryCheckoutOperations
{
    public async Task<InventoryCheckoutResult> ReserveAsync(
        Guid orderId,
        CheckoutItem[] items,
        CancellationToken cancellationToken)
    {
        var request = new ReserveStockRequest(
            orderId,
            items.Select(item => new ReservationLine(
                item.ProductId,
                item.Quantity))
                .ToArray());

        var result = await reservationService.ReserveAsync(
            request,
            cancellationToken);

        return result.Succeeded
            ? InventoryCheckoutResult.Success()
            : InventoryCheckoutResult.Rejected(
                result.FailureReason ?? "Insufficient stock.");
    }

    public Task CommitAsync(
        Guid orderId,
        CancellationToken cancellationToken)
    {
        return reservationService.ConfirmAsync(
            orderId,
            cancellationToken);
    }

    public Task ReleaseAsync(
        Guid orderId,
        CancellationToken cancellationToken)
    {
        return reservationService.ReleaseAsync(
            orderId,
            cancellationToken);
    }
}