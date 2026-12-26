using ShopHub.Order.Domain.Entities;

namespace ShopHub.Order.Application;

public interface ICheckoutSagaRepository
{
    void AddSaga(CheckoutSaga saga);
    Task<CheckoutSaga?> LoadSagaAsync(Guid orderId, CancellationToken cancellationToken, DateTimeOffset? cutoff = null);
}
