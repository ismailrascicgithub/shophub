using ShopHub.Contracts.Checkout.V1;

namespace ShopHub.Inventory.Application.Features.Checkout;

public interface IInventoryCheckoutOperations
{
    Task<InventoryCheckoutResult> ReserveAsync(
        Guid orderId,
        CheckoutItem[] items,
        CancellationToken cancellationToken);

    Task CommitAsync(
        Guid orderId,
        CancellationToken cancellationToken);

    Task ReleaseAsync(
        Guid orderId,
        CancellationToken cancellationToken);
}