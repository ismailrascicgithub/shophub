using ShopHub.Common.Authentication;
using ShopHub.Payment.Features.Payments.GetPayment;

namespace ShopHub.Payment.Features.Payments;

public static class PaymentEndpoints
{
    public static WebApplication MapPaymentEndpoints(
        this WebApplication app)
    {
        var group = app.MapGroup("/api/payments")
            .WithTags("Payments")
            .RequireAuthorization(ShopHubPolicies.Customer);

        group.MapGetPayment();

        return app;
    }
}