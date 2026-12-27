using PaymentEntity = ShopHub.Payment.Domain.Entities.Payment;

namespace ShopHub.Payment.Application.Features.Payments.Shared;

public interface IPaymentStore
{
    Task<PaymentEntity?> FindAsync(Guid orderId, CancellationToken cancellationToken);
    Task<PaymentEntity?> FindVisibleAsync(Guid orderId, string userId, bool isAdmin, CancellationToken cancellationToken);
    Task<(PaymentEntity Payment, bool Created)> InsertOrLoadAsync(PaymentEntity payment, bool simulateFailure, CancellationToken cancellationToken);
    bool SimulatesFailure(PaymentEntity payment);
    Task<bool> TrySaveAsync(CancellationToken cancellationToken);
    Task<bool> TryReloadAsync(PaymentEntity payment, CancellationToken cancellationToken);
}
