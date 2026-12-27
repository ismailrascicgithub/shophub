using ShopHub.Contracts.Checkout.V1;

namespace ShopHub.Basket.Application.Features.Checkout;

public interface IConfirmedCheckoutStore
{
    Task<bool> ApplyOnceAsync(OrderConfirmed confirmation, CancellationToken cancellationToken);
}
