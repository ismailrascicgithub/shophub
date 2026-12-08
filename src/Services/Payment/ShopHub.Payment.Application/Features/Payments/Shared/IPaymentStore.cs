using PaymentEntity = ShopHub.Payment.Domain.Entities.Payment;

namespace ShopHub.Payment.Features.Payments.Shared;

public interface IPaymentStore
{
    Task<PaymentEntity?> FindAsync(Guid orderId, CancellationToken cancellationToken);
    Task<PaymentEntity?> FindVisibleAsync(Guid orderId, string userId, bool isAdmin, CancellationToken cancellationToken);
    Task<(PaymentEntity Payment, bool Created)> InsertOrLoadAsync(PaymentEntity payment, CancellationToken cancellationToken);
    Task<bool> TrySaveAsync(CancellationToken cancellationToken);
    Task<bool> TryReloadAsync(PaymentEntity payment, CancellationToken cancellationToken);
}
