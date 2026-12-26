using ShopHub.Payment.Application.Features.Payments.Shared;

namespace ShopHub.Payment.Application.Features.Payments.GetPayment;

public sealed class GetPaymentQuery(IPaymentStore store)
{
    public async Task<PaymentResponse?> FindAsync(
        Guid orderId, string userId, bool isAdmin, CancellationToken cancellationToken)
    {
        var payment = await store.FindVisibleAsync(orderId, userId, isAdmin, cancellationToken);
        return payment is null ? null : PaymentResponse.FromEntity(payment);
    }
}
