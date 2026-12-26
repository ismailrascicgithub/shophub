using ShopHub.Payment.Application.Features.Payments.Shared;
using ShopHub.Payment.Application.Features.Payments.GetPayment;
using System.Security.Claims;
using ShopHub.Common.Authentication;
using ShopHub.Common.Exceptions;

namespace ShopHub.Payment.Features.Payments.GetPayment;

public static class GetPaymentEndpoint
{
    public static RouteGroupBuilder MapGetPayment(
        this RouteGroupBuilder group)
    {
        group.MapGet("/order/{orderId:guid}", HandleAsync)
            .WithName("GetPaymentByOrderId")
            .WithSummary("Get payment information for an order")
            .Produces<PaymentResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return group;
    }

    private static async Task<IResult> HandleAsync(
        Guid orderId,
        ClaimsPrincipal principal,
        GetPaymentQuery query,
        CancellationToken cancellationToken)
    {
        var userId = principal.GetRequiredUserId();

        var isAdmin = principal.IsInRole(
            ShopHubRoles.Admin);

        var payment = await query.FindAsync(orderId, userId, isAdmin, cancellationToken);

        if (payment is null)
        {
            throw new NotFoundException(
                "Payment for order",
                orderId);
        }

        return Results.Ok(payment);
    }
}
